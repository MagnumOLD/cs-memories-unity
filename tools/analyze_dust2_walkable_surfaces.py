#!/usr/bin/env python3
"""Extract world-model floor, stair and ramp surface references from GoldSrc BSP v30."""
from __future__ import annotations
import argparse, hashlib, json, math, re, struct
from pathlib import Path
from goldsrc_hull_trace import trace_models

EXPECTED_SHA256 = "15945389528d113562ede0a2c80647ebfa799079ed1c05a25379bcf84e4e9286"

def lump(raw, index):
    offset, size = struct.unpack_from("<ii", raw, 4 + index * 8)
    if size == 0: return b""
    if offset < 124 or size < 0 or offset + size > len(raw): raise ValueError(f"Invalid BSP lump {index}")
    return raw[offset:offset + size]

def polygon_metrics(vertices, plane, side):
    n = [0.0, 0.0, 0.0]
    for a, b in zip(vertices, vertices[1:] + vertices[:1]):
        n[0] += (a[1]-b[1])*(a[2]+b[2]); n[1] += (a[2]-b[2])*(a[0]+b[0]); n[2] += (a[0]-b[0])*(a[1]+b[1])
    length = math.sqrt(sum(v*v for v in n))
    if length < 1e-8: return None
    sign = 1.0 if side else -1.0
    normal = [sign*v/length for v in n]
    area = 0.0
    for a, b in zip(vertices, vertices[1:] + vertices[:1]):
        cross = (a[1]*b[2]-a[2]*b[1], a[2]*b[0]-a[0]*b[2], a[0]*b[1]-a[1]*b[0])
        area += sum(cross[i]*plane[i] for i in range(3))
    area = abs(area)*0.5
    center = [sum(p[i] for p in vertices)/len(vertices) for i in range(3)]
    return normal, area, center

def bbox2(vertices):
    return min(p[0] for p in vertices), min(p[1] for p in vertices), max(p[0] for p in vertices), max(p[1] for p in vertices)

def bbox_gap(a, b):
    dx = max(0.0, a[0]-b[2], b[0]-a[2]); dy = max(0.0, a[1]-b[3], b[1]-a[3])
    return math.hypot(dx, dy)

def connected_components(count, links):
    adjacency = [[] for _ in range(count)]
    for a,b in links: adjacency[a].append(b); adjacency[b].append(a)
    seen=set(); groups=[]
    for i in range(count):
        if i in seen: continue
        stack=[i]; seen.add(i); group=[]
        while stack:
            current=stack.pop(); group.append(current)
            for neighbor in adjacency[current]:
                if neighbor not in seen: seen.add(neighbor); stack.append(neighbor)
        groups.append(group)
    return groups

def clip_contents(point, planes, clipnodes, root):
    node = root
    depth = 0
    while node >= 0:
        if depth > 128:
            raise ValueError("Clip-hull traversal exceeded safe depth")
        plane_index, front, back = clipnodes[node]
        nx, ny, nz, distance, _ = planes[plane_index]
        side = point[0] * nx + point[1] * ny + point[2] * nz - distance
        node = front if side >= 0 else back
        depth += 1
    return node


def standing_hull_support_gap(surface_center, planes, clipnodes, root, max_drop=18):
    """Legacy flat-floor probe: hull-1 center is 36 GU above a horizontal floor."""
    origin = (surface_center[0], surface_center[1], surface_center[2] + 36.0)
    if clip_contents(origin, planes, clipnodes, root) == -2:
        return None
    for drop in range(1, max_drop + 1):
        if clip_contents((origin[0], origin[1], origin[2] - drop), planes, clipnodes, root) == -2:
            return drop
    return None


def standing_hull_surface_support_gap(surface_point, normal, planes, clipnodes, root, max_drop=18):
    """Probe hull 1 from its support height above an upward-facing source plane."""
    nx, ny, nz = normal
    if nz < 0.55:
        return None
    support_distance = 16.0 * abs(nx) + 16.0 * abs(ny) + 36.0 * abs(nz)
    center_height = support_distance / nz
    origin = (surface_point[0], surface_point[1], surface_point[2] + center_height + 0.01)
    if clip_contents(origin, planes, clipnodes, root) == -2:
        return None
    for drop in range(1, max_drop + 1):
        if clip_contents((origin[0], origin[1], origin[2] - drop), planes, clipnodes, root) == -2:
            return drop
    return None


def standing_hull_nine_position_support(surface_center, normal, planes, clipnodes, root, radius=15):
    """Check nine candidate player-center positions using standing collision hull 1."""
    offsets = ((0, 0), (radius, 0), (-radius, 0), (0, radius), (0, -radius),
               (radius, radius), (radius, -radius), (-radius, radius), (-radius, -radius))
    gaps = []
    if abs(normal[2]) < 1e-6:
        gaps = [None] * len(offsets)
    else:
        for dx, dy in offsets:
            sample_z = surface_center[2] - (normal[0] * dx + normal[1] * dy) / normal[2]
            gaps.append(standing_hull_surface_support_gap(
                (surface_center[0] + dx, surface_center[1] + dy, sample_z),
                normal, planes, clipnodes, root))
    supported = sum(gap is not None for gap in gaps)
    return {"supported": supported == len(offsets), "supported_point_count": supported,
            "sample_point_count": len(offsets),
            "max_support_gap_gu": max((gap for gap in gaps if gap is not None), default=None),
            "support_gaps_gu": gaps}


def _clip_velocity(velocity, normal, stop_epsilon=0.1):
    backoff=sum(velocity[i]*normal[i] for i in range(3))
    return [0.0 if abs(value)<stop_epsilon else value for value in
            (velocity[i]-normal[i]*backoff for i in range(3))]


def _goldsrc_fly_move(origin, velocity, frame_time, trace_fn):
    primal_velocity=list(velocity); original_velocity=list(velocity)
    time_left=frame_time; all_fraction=0.0; planes=[]; position=list(origin)
    for _ in range(4):
        if sum(v*v for v in velocity)<1e-8: break
        end=[position[i]+velocity[i]*time_left for i in range(3)]
        trace=trace_fn(position,end); all_fraction+=trace["fraction"]
        if trace["allsolid"]:
            velocity[2]=0.0
            return position,velocity
        if trace["fraction"]>0.0:
            position=list(trace["endpos"]); original_velocity=list(velocity); planes=[]
        if trace["fraction"]>=1.0: break
        time_left-=time_left*trace["fraction"]
        if len(planes)>=5:
            velocity=[0.0,0.0,0.0]; break
        normal=trace["plane_normal"]
        if sum(v*v for v in normal)<0.5:
            velocity=[0.0,0.0,0.0]; break
        planes.append(normal); candidate_velocity=None
        for i in range(len(planes)):
            candidate=_clip_velocity(original_velocity,planes[i])
            if any(j!=i and sum(candidate[k]*planes[j][k] for k in range(3))<0.0 for j in range(len(planes))):
                continue
            candidate_velocity=candidate; break
        if candidate_velocity is None:
            if len(planes)!=2:
                velocity=[0.0,0.0,0.0]; break
            crease=[planes[0][1]*planes[1][2]-planes[0][2]*planes[1][1],
                    planes[0][2]*planes[1][0]-planes[0][0]*planes[1][2],
                    planes[0][0]*planes[1][1]-planes[0][1]*planes[1][0]]
            length=math.sqrt(sum(v*v for v in crease))
            if length<1e-6:
                velocity=[0.0,0.0,0.0]; break
            crease=[v/length for v in crease]; projection=sum(crease[i]*velocity[i] for i in range(3))
            velocity=[v*projection for v in crease]
        else: velocity=candidate_velocity
        if sum(velocity[i]*primal_velocity[i] for i in range(3))<=0.0:
            velocity=[0.0,0.0,0.0]; break
    if all_fraction==0.0: velocity=[0.0,0.0,0.0]
    return position,velocity


def goldsrc_walk_move(origin, displacement, trace_fn, step_height=18.0):
    """Port PM_WalkMove's direct/slide/step selection for a fixed input displacement."""
    velocity=list(displacement); destination=[origin[i]+velocity[i] for i in range(3)]
    direct=trace_fn(origin,destination)
    if direct["fraction"]==1.0: return destination,velocity,"direct"
    down_position,down_velocity=_goldsrc_fly_move(list(origin),list(velocity),1.0,trace_fn)
    up_end=[origin[0],origin[1],origin[2]+step_height]
    up_trace=trace_fn(origin,up_end); up_position=list(origin)
    if not up_trace["startsolid"] and not up_trace["allsolid"]: up_position=list(up_trace["endpos"])
    up_position,up_velocity=_goldsrc_fly_move(up_position,list(velocity),1.0,trace_fn)
    down_end=[up_position[0],up_position[1],up_position[2]-step_height]
    down_trace=trace_fn(up_position,down_end)
    if down_trace["plane_normal"][2]<0.7: return down_position,down_velocity,"slide"
    if not down_trace["startsolid"] and not down_trace["allsolid"]: up_position=list(down_trace["endpos"])
    down_distance=(down_position[0]-origin[0])**2+(down_position[1]-origin[1])**2
    up_distance=(up_position[0]-origin[0])**2+(up_position[1]-origin[1])**2
    if down_distance>up_distance: return down_position,down_velocity,"slide"
    up_velocity[2]=down_velocity[2]
    return up_position,up_velocity,"step"


def _categorize_ground(origin,trace_fn):
    trace=trace_fn(origin,[origin[0],origin[1],origin[2]-2.0])
    if trace["fraction"]>=1.0 or trace["plane_normal"][2]<0.7: return False,origin
    if not trace["startsolid"] and not trace["allsolid"]: return True,list(trace["endpos"])
    return True,origin


def simulate_step_transition(lower,upper,trace_fn,step_height=18.0,frame_displacement=2.5):
    normal=lower["normal"]; nx,ny,nz=normal
    support_height=(16.0*abs(nx)+16.0*abs(ny)+36.0*abs(nz))/nz
    start=lower["center_goldsrc_gu"]; target=upper["center_goldsrc_gu"]
    origin=[start[0],start[1],start[2]+support_height+0.01]
    grounded,origin=_categorize_ground(origin,trace_fn)
    if not grounded: return {"reachable":False,"reason":"lower_tread_has_no_ground_contact","frames":0}
    dx,dy=target[0]-start[0],target[1]-start[1]; distance=math.hypot(dx,dy)
    if distance<1.0: return {"reachable":False,"reason":"tread_centers_too_close","frames":0}
    direction=(dx/distance,dy/distance); frames=math.ceil(distance/frame_displacement)
    progress=0.0; stagnant=0; modes={"direct":0,"step":0,"slide":0}
    for frame in range(frames):
        amount=min(frame_displacement,distance-progress)
        origin,_,mode=goldsrc_walk_move(origin,[direction[0]*amount,direction[1]*amount,0.0],trace_fn,step_height)
        modes[mode]+=1; grounded,origin=_categorize_ground(origin,trace_fn)
        if not grounded:
            return {"reachable":False,"reason":"lost_ground_contact","frames":frame+1,"movement_modes":modes}
        next_progress=(origin[0]-start[0])*direction[0]+(origin[1]-start[1])*direction[1]
        stagnant=stagnant+1 if next_progress<=progress+0.01 else 0
        progress=max(progress,next_progress)
        if stagnant>=3:
            return {"reachable":False,"reason":"blocked_before_upper_tread","frames":frame+1,
                    "progress_gu":round(progress,2),"movement_modes":modes}
    upper_normal=upper["normal"]
    target_height=(16.0*abs(upper_normal[0])+16.0*abs(upper_normal[1])+36.0*abs(upper_normal[2]))/upper_normal[2]
    horizontal_error=math.hypot(origin[0]-target[0],origin[1]-target[1])
    vertical_error=abs(origin[2]-(target[2]+target_height))
    reachable=horizontal_error<=frame_displacement+0.1 and vertical_error<=2.0
    return {"reachable":reachable,"reason":"reached_upper_tread" if reachable else "did_not_reach_upper_tread",
            "frames":frames,"horizontal_error_gu":round(horizontal_error,2),"vertical_error_gu":round(vertical_error,2),
            "movement_modes":modes,"final_center_goldsrc_gu":[round(v,2) for v in origin]}


def cluster_ramp_faces(ramps):
    supported = [item for item in ramps if item["standing_hull_nine_position_supported"]]
    links = []
    for index, first in enumerate(supported):
        n1, c1 = first["normal"], first["center_goldsrc_gu"]
        b1 = first["bounds_goldsrc_gu"]
        box1 = (b1["min"][0], b1["min"][1], b1["max"][0], b1["max"][1])
        plane1 = sum(n1[axis] * c1[axis] for axis in range(3))
        for other_index in range(index + 1, len(supported)):
            second = supported[other_index]
            n2, c2 = second["normal"], second["center_goldsrc_gu"]
            dot = sum(n1[axis] * n2[axis] for axis in range(3))
            plane2 = sum(n2[axis] * c2[axis] for axis in range(3))
            if dot < 0.999 or abs(plane1 - plane2) > 4:
                continue
            b2 = second["bounds_goldsrc_gu"]
            box2 = (b2["min"][0], b2["min"][1], b2["max"][0], b2["max"][1])
            if bbox_gap(box1, box2) <= 8 and math.dist(c1, c2) <= 128:
                links.append((index, other_index))
    clusters = []
    for group in connected_components(len(supported), links):
        if len(group) < 2:
            continue
        members = [supported[index] for index in group]
        clusters.append({
            "face_indices": sorted(item["face_index"] for item in members),
            "face_count": len(members),
            "normal": [round(sum(item["normal"][axis] for item in members) / len(members), 5) for axis in range(3)],
            "bounds_goldsrc_gu": {
                "min": [round(min(item["bounds_goldsrc_gu"]["min"][axis] for item in members), 2) for axis in range(3)],
                "max": [round(max(item["bounds_goldsrc_gu"]["max"][axis] for item in members), 2) for axis in range(3)],
            },
        })
    clusters.sort(key=lambda item: (-item["face_count"], item["bounds_goldsrc_gu"]["min"]))
    return clusters


def cluster_flat_surfaces(surfaces):
    links = []
    for index, first in enumerate(surfaces):
        c1 = first["center_goldsrc_gu"]
        b1 = first["bounds_goldsrc_gu"]
        box1 = (b1["min"][0], b1["min"][1], b1["max"][0], b1["max"][1])
        for other_index in range(index + 1, len(surfaces)):
            second = surfaces[other_index]
            c2 = second["center_goldsrc_gu"]
            if abs(c1[2] - c2[2]) > 1:
                continue
            b2 = second["bounds_goldsrc_gu"]
            box2 = (b2["min"][0], b2["min"][1], b2["max"][0], b2["max"][1])
            if bbox_gap(box1, box2) <= 4 and math.hypot(c1[0] - c2[0], c1[1] - c2[1]) <= 128:
                links.append((index, other_index))
    clusters = []
    for group in connected_components(len(surfaces), links):
        if len(group) < 3:
            continue
        members = [surfaces[index] for index in group]
        clusters.append({
            "face_indices": sorted(item["face_index"] for item in members),
            "face_count": len(members),
            "elevation_gu": round(sum(item["center_goldsrc_gu"][2] for item in members) / len(members), 2),
            "bounds_goldsrc_gu": {
                "min": [round(min(item["bounds_goldsrc_gu"]["min"][axis] for item in members), 2) for axis in range(3)],
                "max": [round(max(item["bounds_goldsrc_gu"]["max"][axis] for item in members), 2) for axis in range(3)],
            },
        })
    clusters.sort(key=lambda item: (-item["face_count"], item["bounds_goldsrc_gu"]["min"]))
    return clusters


def analyze(path: Path):
    raw=path.read_bytes(); digest=hashlib.sha256(raw).hexdigest()
    if digest != EXPECTED_SHA256: raise ValueError(f"BSP SHA-256 mismatch: {digest}")
    if struct.unpack_from("<i",raw)[0] != 30: raise ValueError("Expected GoldSrc BSP v30")
    planes=list(struct.iter_unpack("<3ffi",lump(raw,1)))
    vertices=list(struct.iter_unpack("<3f",lump(raw,3)))
    edges=list(struct.iter_unpack("<2H",lump(raw,12)))
    surfedges=[v[0] for v in struct.iter_unpack("<i",lump(raw,13))]
    faces=list(struct.iter_unpack("<Hhihh4Bi",lump(raw,7)))
    models=list(struct.iter_unpack("<9f7i",lump(raw,14)))
    clipnodes=list(struct.iter_unpack("<i2h",lump(raw,9)))
    standing_hull_root=models[0][10]
    model_roots=[(0,standing_hull_root)]
    for block in re.findall(r"\{(.*?)\}",lump(raw,0).decode("latin1"),re.S):
        entity=dict(re.findall(r'"([^"]*)"\s*"([^"]*)"',block))
        if entity.get("classname")=="func_breakable" and entity.get("model","").startswith("*"):
            model_index=int(entity["model"][1:])
            if model_index<=0 or model_index>=len(models): raise ValueError(f"Invalid func_breakable model index {model_index}")
            model_roots.append((model_index,models[model_index][10]))
    trace_fn=lambda start,end: trace_models(planes,clipnodes,model_roots,start,end)
    texture_data=lump(raw,2); texture_count=struct.unpack_from("<i",texture_data)[0]
    texture_names=[]
    for i in range(texture_count):
        offset=struct.unpack_from("<i",texture_data,4+i*4)[0]
        texture_names.append(None if offset < 0 else texture_data[offset:offset+16].split(b"\0",1)[0].decode("latin1"))
    texinfo=list(struct.iter_unpack("<8fii",lump(raw,6)))
    first,count=models[0][14],models[0][15]; end=first+count
    surfaces=[]; ramps=[]
    for face_index,face in enumerate(faces):
        plane_index,side,first_edge,edge_count,texinfo_index=face[:5]
        if face_index < first or face_index >= end: continue
        if plane_index>=len(planes) or first_edge<0 or first_edge+edge_count>len(surfedges): raise ValueError(f"Invalid face {face_index}")
        if texinfo_index<0 or texinfo_index>=len(texinfo): raise ValueError(f"Invalid texinfo in face {face_index}")
        polygon=[]
        for se in surfedges[first_edge:first_edge+edge_count]:
            edge=edges[abs(se)]; vertex_index=edge[0] if se>=0 else edge[1]
            polygon.append(tuple(float(v) for v in vertices[vertex_index]))
        metrics=polygon_metrics(polygon,planes[plane_index][:3],side)
        if metrics is None: continue
        normal,area,center=metrics
        support_gap=standing_hull_surface_support_gap(center,normal,planes,clipnodes,standing_hull_root)
        if normal[2]<0.55 or area<16: continue
        footprint=standing_hull_nine_position_support(center,normal,planes,clipnodes,standing_hull_root) if support_gap is not None else {"supported":False,"supported_point_count":0,"sample_point_count":9,"max_support_gap_gu":None,"support_gaps_gu":[None]*9}
        miptex=texinfo[texinfo_index][8]
        texture=texture_names[miptex] if 0<=miptex<len(texture_names) else None
        record={"face_index":face_index,"texture":texture,"area_sq_gu":round(area,2),
          "normal":[round(v,5) for v in normal],"center_goldsrc_gu":[round(v,2) for v in center],
          "standing_hull_center_supported":support_gap is not None,"standing_hull_support_gap_gu":support_gap,
          "standing_hull_nine_position_supported":footprint["supported"],"nine_position_supported_count":footprint["supported_point_count"],
          "nine_position_sample_count":footprint["sample_point_count"],"nine_position_max_support_gap_gu":footprint["max_support_gap_gu"],
          "nine_position_support_gaps_gu":footprint["support_gaps_gu"],
          "bounds_goldsrc_gu":{"min":[round(min(p[i] for p in polygon),2) for i in range(3)],
            "max":[round(max(p[i] for p in polygon),2) for i in range(3)]},
          "vertices_goldsrc_gu":[[round(v,2) for v in p] for p in polygon]}
        surfaces.append(record)
        if texture!="sky" and 0.70<=normal[2]<0.985 and area>=128: ramps.append(record)
    treads=[s for s in surfaces if s["normal"][2]>=0.985 and s["texture"]!="sky"]
    stair_treads=[s for s in treads if s["standing_hull_center_supported"]]
    links=[]
    for i,a in enumerate(stair_treads):
        ca=a["center_goldsrc_gu"]; ba=a["bounds_goldsrc_gu"]
        ab=(ba["min"][0],ba["min"][1],ba["max"][0],ba["max"][1])
        for j in range(i+1,len(stair_treads)):
            b=stair_treads[j]; cb=b["center_goldsrc_gu"]; dz=abs(ca[2]-cb[2])
            if dz<4 or dz>24: continue
            bb=b["bounds_goldsrc_gu"]; bb2=(bb["min"][0],bb["min"][1],bb["max"][0],bb["max"][1])
            if bbox_gap(ab,bb2)<=3 and math.hypot(ca[0]-cb[0],ca[1]-cb[1])<=96: links.append((i,j))
    stairs=[]
    for group in connected_components(len(stair_treads),links):
        if len(group)<3: continue
        members=[stair_treads[i] for i in group]; zs=[m["center_goldsrc_gu"][2] for m in members]
        if max(zs)-min(zs)<12: continue
        group_transitions=[]; member_set=set(group)
        for left,right in links:
            if left not in member_set or right not in member_set: continue
            lower_index,upper_index=(left,right) if stair_treads[left]["center_goldsrc_gu"][2] < stair_treads[right]["center_goldsrc_gu"][2] else (right,left)
            lower,upper=stair_treads[lower_index],stair_treads[upper_index]
            result=simulate_step_transition(lower,upper,trace_fn)
            group_transitions.append({"from_face_index":lower["face_index"],"to_face_index":upper["face_index"],
                "rise_gu":round(upper["center_goldsrc_gu"][2]-lower["center_goldsrc_gu"][2],2),
                "horizontal_center_distance_gu":round(math.hypot(upper["center_goldsrc_gu"][0]-lower["center_goldsrc_gu"][0],upper["center_goldsrc_gu"][1]-lower["center_goldsrc_gu"][1]),2),**result})
        stairs.append({"face_indices":sorted(m["face_index"] for m in members),"tread_count":len(members),
          "standing_hull_supported_tread_centers":len(members),"elevation_range_gu":[round(min(zs),2),round(max(zs),2)],
          "bounds_goldsrc_gu":{"min":[round(min(m["bounds_goldsrc_gu"]["min"][i] for m in members),2) for i in range(3)],
            "max":[round(max(m["bounds_goldsrc_gu"]["max"][i] for m in members),2) for i in range(3)]},
          "tread_centers_goldsrc_gu":[m["center_goldsrc_gu"] for m in sorted(members,key=lambda x:x["center_goldsrc_gu"][2])],
          "step_traversal":{"method":"GoldSrc PM_WalkMove step/slide selection and PM_FlyMove clip-plane sliding; fixed horizontal displacement 2.5 GU per probe frame; hull 1 world plus inline func_breakable obstacles",
            "step_height_gu":18,"tested_adjacent_transitions":len(group_transitions),
            "reachable_transitions":sum(item["reachable"] for item in group_transitions),
            "failed_transitions":sum(not item["reachable"] for item in group_transitions),"transitions":group_transitions}})
    stairs.sort(key=lambda g:(-g["tread_count"],g["bounds_goldsrc_gu"]["min"]))
    ramp_clusters=cluster_ramp_faces(ramps)
    flat_clusters=cluster_flat_surfaces(stair_treads)
    return {"schema_version":5,"map":"de_dust2","source_sha256":digest,
      "method":{"source":"GoldSrc BSP v30 world-model render-face polygons; read-only",
        "world_model_face_range":[first,end-1],"upward_normal_z_min":0.55,"minimum_surface_area_sq_gu":16,
        "nine_position_support":"nine standing-hull center positions at center, axis offsets and diagonal offsets (15 GU); each follows the source face plane and hull-1 support height derived from its normal",
        "standing_hull1_extents_gu":{"mins":[-16,-16,-36],"maxs":[16,16,36]},
        "support_search_depth_gu":18,"minimum_upward_support_normal_z":0.55,
        "ramp_candidates":"world faces with normal.z 0.70–0.985, area >=128 GU², excluding sky; ramp clusters require all nine standing-hull positions to be supported",
        "stair_candidates":"adjacent horizontal world faces with standing-hull center support, 4–24 GU center elevation difference, <=3 GU projected gap, <=96 GU center spacing; groups of >=3 faces and >=12 GU total rise. Each linked transition is tested with the GoldSrc PM_WalkMove step/slide sequence and PM_FlyMove clip-plane solver using hull 1",
        "step_traversal_probe":{"step_height_gu":18,"horizontal_displacement_per_frame_gu":2.5,"world_and_inline_func_breakable_collision":True,"includes_player_acceleration_or_gravity":False},
        "units":"GoldSrc units; 1 GU = 0.0254 metres"},
      "summary":{"world_model_upward_surface_faces":len(surfaces),
        "standing_hull_supported_surface_centers":sum(s["standing_hull_center_supported"] for s in surfaces),
        "standing_hull_nine_position_supported_surfaces":sum(s["standing_hull_nine_position_supported"] for s in surfaces),
        "horizontal_tread_candidates":len(treads),
        "standing_hull_supported_tread_centers":sum(s["standing_hull_center_supported"] for s in treads),
        "standing_hull_nine_position_supported_treads":sum(s["standing_hull_nine_position_supported"] for s in treads),
        "inclined_ramp_face_candidates":len(ramps),
        "standing_hull_supported_ramp_centers":sum(s["standing_hull_center_supported"] for s in ramps),
        "standing_hull_nine_position_supported_ramps":sum(s["standing_hull_nine_position_supported"] for s in ramps),
        "supported_ramp_surface_clusters":len(ramp_clusters),
        "faces_in_supported_ramp_clusters":sum(g["face_count"] for g in ramp_clusters),
        "supported_flat_surface_clusters":len(flat_clusters),
        "faces_in_supported_flat_surface_clusters":sum(g["face_count"] for g in flat_clusters),
        "stair_candidate_groups":len(stairs),"stair_candidate_faces":sum(g["tread_count"] for g in stairs),
        "standing_hull_supported_stair_tread_centers":sum(g["standing_hull_supported_tread_centers"] for g in stairs),
        "step_transition_tests":sum(g["step_traversal"]["tested_adjacent_transitions"] for g in stairs),
        "step_transition_reachable":sum(g["step_traversal"]["reachable_transitions"] for g in stairs),
        "step_transition_failed":sum(g["step_traversal"]["failed_transitions"] for g in stairs)},
      "limitations":["Render polygons are not the player collision clip hull; visible upward faces may not be walkable.",
        "Inline brush-model faces are analyzed separately by analyze_dust2_inline_breakable_surfaces.py.",
        "Nine candidate player-hull center positions are sampled discretely; they are not a continuous sweep over every possible center position.",
        "Stair tread pairs are tested with the GoldSrc step/slide collision sequence, but horizontal input is a fixed 2.5 GU displacement per probe frame; acceleration, gravity, jump input, water, and full command timing are not simulated.",
        "Step transitions use discrete center-to-center paths; they do not prove every possible approach angle or full continuous walkable area.",
        "Ramp candidates are inclined upward render faces, not proof of traversability or a GoldSrc walkable-slope classification.",
        "Detailed source-derived geometry output must remain local-only."],
      "stair_candidates":stairs,"ramp_candidates":ramps,"ramp_surface_clusters":ramp_clusters,"flat_surface_clusters":flat_clusters,"upward_surfaces":surfaces}

def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("bsp",type=Path,help="Approved local original de_dust2 BSP")
    parser.add_argument("-o","--output",type=Path,required=True)
    args=parser.parse_args(); result=analyze(args.bsp)
    args.output.parent.mkdir(parents=True,exist_ok=True)
    args.output.write_text(json.dumps(result,indent=2)+"\n",encoding="utf-8")
    print(json.dumps({"summary":result["summary"],"stair_candidates":[
      {"faces":g["tread_count"],"rise_gu":g["elevation_range_gu"],"bounds":g["bounds_goldsrc_gu"]}
      for g in result["stair_candidates"]]},indent=2))

if __name__=="__main__": main()
