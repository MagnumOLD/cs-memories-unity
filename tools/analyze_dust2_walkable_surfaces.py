#!/usr/bin/env python3
"""Extract world-model floor, stair and ramp surface references from GoldSrc BSP v30."""
from __future__ import annotations
import argparse, hashlib, json, math, struct
from pathlib import Path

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
        stairs.append({"face_indices":sorted(m["face_index"] for m in members),"tread_count":len(members),
          "standing_hull_supported_tread_centers":len(members),
          "elevation_range_gu":[round(min(zs),2),round(max(zs),2)],
          "bounds_goldsrc_gu":{"min":[round(min(m["bounds_goldsrc_gu"]["min"][i] for m in members),2) for i in range(3)],
            "max":[round(max(m["bounds_goldsrc_gu"]["max"][i] for m in members),2) for i in range(3)]},
          "tread_centers_goldsrc_gu":[m["center_goldsrc_gu"] for m in sorted(members,key=lambda x:x["center_goldsrc_gu"][2])]})
    stairs.sort(key=lambda g:(-g["tread_count"],g["bounds_goldsrc_gu"]["min"]))
    ramp_clusters=cluster_ramp_faces(ramps)
    flat_clusters=cluster_flat_surfaces(stair_treads)
    return {"schema_version":4,"map":"de_dust2","source_sha256":digest,
      "method":{"source":"GoldSrc BSP v30 world-model render-face polygons; read-only",
        "world_model_face_range":[first,end-1],"upward_normal_z_min":0.55,"minimum_surface_area_sq_gu":16,
        "nine_position_support":"nine standing-hull center positions at center, axis offsets and diagonal offsets (15 GU); each follows the source face plane and hull-1 support height derived from its normal",
        "standing_hull1_extents_gu":{"mins":[-16,-16,-36],"maxs":[16,16,36]},
        "support_search_depth_gu":18,"minimum_upward_support_normal_z":0.55,
        "ramp_candidates":"world faces with normal.z 0.70–0.985, area >=128 GU², excluding sky; ramp clusters require all nine standing-hull positions to be supported",
        "stair_candidates":"adjacent horizontal world faces with standing-hull center support, 4–24 GU center elevation difference, <=3 GU projected gap, <=96 GU center spacing; groups of >=3 faces and >=12 GU total rise. Geometric candidates only; no step movement is simulated",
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
        "standing_hull_supported_stair_tread_centers":sum(g["standing_hull_supported_tread_centers"] for g in stairs)},
      "limitations":["Render polygons are not the player collision clip hull; visible upward faces may not be walkable.",
        "Inline brush-model faces are analyzed separately by analyze_dust2_inline_breakable_surfaces.py.",
        "Nine candidate player-hull center positions are sampled discretely; they are not a continuous sweep over every possible center position.",
        "Stair clusters are geometric candidates; broad landings and adjacent ledges can create false positives.",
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
