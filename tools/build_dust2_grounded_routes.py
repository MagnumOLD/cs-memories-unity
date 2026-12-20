#!/usr/bin/env python3
"""Build grounded de_dust2 spawn-to-bombsite route references from a local BSP v30."""
from __future__ import annotations
import argparse, hashlib, heapq, json, math, re, struct
from pathlib import Path
import numpy as np
from numba import njit

EXPECTED_SHA256 = "15945389528d113562ede0a2c80647ebfa799079ed1c05a25379bcf84e4e9286"
SOLID = -2

@njit
def pc(x, y, z, root, planes, clips):
    node, depth = root, 0
    while node >= 0:
        if depth > 128: return -999
        pi, front, back = clips[node]
        side = x*planes[pi,0] + y*planes[pi,1] + z*planes[pi,2] - planes[pi,3]
        node = front if side >= 0 else back
        depth += 1
    return node

@njit
def blocked(x, y, z, world, roots, origins, planes, clips):
    if pc(x,y,z,world,planes,clips) == SOLID: return True
    for i in range(len(roots)):
        o=origins[i]
        if pc(x-o[0],y-o[1],z-o[2],roots[i],planes,clips) == SOLID: return True
    return False

@njit
def scan_nodes(xs,ys,zs,world,roots,origins,planes,clips):
    found=[]
    for ix,x in enumerate(xs):
        for iy,y in enumerate(ys):
            previous=pc(x,y,zs[0]-8,world,planes,clips)
            for iz,z in enumerate(zs):
                current=pc(x,y,z,world,planes,clips)
                if current != SOLID and previous == SOLID and not blocked(x,y,z,world,roots,origins,planes,clips):
                    found.append((ix,iy,iz))
                previous=current
    return found

@njit
def segment_ok(a,b,world,roots,origins,planes,clips):
    dx,dy,dz=b[0]-a[0],b[1]-a[1],b[2]-a[2]
    divisions=max(1,int(math.ceil(math.sqrt(dx*dx+dy*dy+dz*dz)/4.0)))
    for i in range(1,divisions):
        t=i/divisions; x=a[0]+dx*t; y=a[1]+dy*t; z=a[2]+dz*t
        if blocked(x,y,z,world,roots,origins,planes,clips): return False
        supported=False
        for drop in (4.0,8.0,12.0,16.0):
            if pc(x,y,z-drop,world,planes,clips)==SOLID: supported=True; break
        if not supported: return False
    return True

def lump(raw,i):
    off,size=struct.unpack_from('<ii',raw,4+i*8)
    if not size:return b''
    if off<124 or size<0 or off+size>len(raw):raise ValueError(f'Invalid BSP lump {i}')
    return raw[off:off+size]

def entities(raw):
    return [dict(re.findall(r'"([^"\\]+)"\s*"((?:\\.|[^"\\])*)"',b)) for b in re.findall(r'\{([^{}]*)\}',lump(raw,0).decode('latin1'),re.S)]

def components(adj):
    ids=[-1]*len(adj);sizes=[]
    for start in range(len(adj)):
        if ids[start]>=0:continue
        cid=len(sizes);q=[start];ids[start]=cid;n=0
        while q:
            u=q.pop();n+=1
            for v,_ in adj[u]:
                if ids[v]<0:ids[v]=cid;q.append(v)
        sizes.append(n)
    return ids,sizes

def dijkstra(adj,targets):
    dist=[float('inf')]*len(adj);nxt=[-1]*len(adj);q=[]
    for t in targets:dist[t]=0;heapq.heappush(q,(0,t))
    while q:
        du,u=heapq.heappop(q)
        if du!=dist[u]:continue
        for v,w in adj[u]:
            nd=du+w
            if nd<dist[v]:dist[v]=nd;nxt[v]=u;heapq.heappush(q,(nd,v))
    return dist,nxt

def main():
    ap=argparse.ArgumentParser(description=__doc__);ap.add_argument('bsp',type=Path);ap.add_argument('layout',type=Path);ap.add_argument('-o','--output',type=Path,required=True);a=ap.parse_args()
    raw=a.bsp.read_bytes();sha=hashlib.sha256(raw).hexdigest()
    if sha!=EXPECTED_SHA256 or struct.unpack_from('<i',raw)[0]!=30:raise ValueError('Unexpected BSP source or version')
    layout=json.loads(a.layout.read_text(encoding='utf-8'))
    if layout['source']['sha256']!=sha:raise ValueError('Layout and BSP hashes differ')
    planes0=list(struct.iter_unpack('<3ffi',lump(raw,1)));planes=np.asarray([[x,y,z,d] for x,y,z,d,_ in planes0],dtype=np.float64)
    clips=np.asarray(list(struct.iter_unpack('<i2h',lump(raw,9))),dtype=np.int32)
    models=list(struct.iter_unpack('<9f7i',lump(raw,14)));world=models[0][10]
    br=[];bo=[]
    for e in entities(raw):
        if e.get('classname')=='func_breakable':
            m=models[int(e['model'][1:])];origin=tuple(map(float,e.get('origin','0 0 0').split()));br.append(m[10]);bo.append(origin)
    roots=np.asarray(br,dtype=np.int32);origins=np.asarray(bo,dtype=np.float64).reshape((-1,3))
    mins,maxs=models[0][:3],models[0][3:6]
    xs=np.arange(math.ceil((mins[0]-8)/16)*16+8,math.floor((maxs[0]-8)/16)*16+9,16,dtype=np.float64)
    ys=np.arange(math.ceil((mins[1]-8)/16)*16+8,math.floor((maxs[1]-8)/16)*16+9,16,dtype=np.float64)
    zs=np.arange(math.ceil(mins[2]/8)*8,math.floor(maxs[2]/8)*8+1,8,dtype=np.float64)
    idx=scan_nodes(xs,ys,zs,world,roots,origins,planes,clips)
    nodes=[(float(xs[ix]),float(ys[iy]),float(zs[iz])) for ix,iy,iz in idx]
    byxy={}
    for n,(ix,iy,iz) in enumerate(idx):byxy.setdefault((ix,iy),[]).append(n)
    adj=[[] for _ in nodes];edges=0
    for n,p in enumerate(nodes):
        ix,iy=idx[n][0],idx[n][1]
        for ox,oy in ((1,0),(0,1),(1,1),(-1,1)):
            for j in byxy.get((ix+ox,iy+oy),()):
                q=nodes[j]
                if abs(q[2]-p[2])>18:continue
                if not segment_ok(np.asarray(p),np.asarray(q),world,roots,origins,planes,clips):continue
                w=math.dist(p,q);adj[n].append((j,w));adj[j].append((n,w));edges+=1
    ids,sizes=components(adj);main=max(range(len(sizes)),key=sizes.__getitem__)
    spawn_nodes={'CT':[],'T':[]}
    for team,key in (('CT','counter_terrorists'),('T','terrorists')):
        for s in layout['spawns'][key]:
            o=s['goldsrc_origin'];p=(o[0],o[1],o[2]+1)
            ni,sd=min(((i,math.dist(n,p)) for i,n in enumerate(nodes)),key=lambda x:x[1])
            if sd>128 or ids[ni]!=main:raise ValueError(f'Spawn {s["entity_index"]} cannot reach main component')
            spawn_nodes[team].append({'entity_index':s['entity_index'],'node':ni,'snap_distance_gu':sd})
    out_routes={};site_counts={}
    def gap(point):
        for drop in range(1,65):
            if pc(point[0],point[1],point[2]-drop,world,planes,clips)==SOLID:return drop
        return None
    for site in layout['bomb_sites']:
        sid=site['id'];lo=site['goldsrc_bounds']['min'];hi=site['goldsrc_bounds']['max']
        targets=[i for i,p in enumerate(nodes) if ids[i]==main and all(lo[k]<=p[k]<=hi[k] for k in range(3))]
        if not targets:raise ValueError(f'No grounded nodes inside bombsite {sid}')
        site_counts[sid]=len(targets);dist,nxt=dijkstra(adj,targets)
        for team in ('CT','T'):
            arr=sorted([{**s,'distance_gu':dist[s['node']]} for s in spawn_nodes[team]],key=lambda x:x['distance_gu'])
            if len(arr)!=20 or not math.isfinite(arr[-1]['distance_gu']):raise ValueError(f'Not all {team} spawns reach {sid}')
            med=arr[len(arr)//2];path=[];u=med['node'];seen=set()
            while u>=0 and u not in seen:
                seen.add(u);path.append(list(nodes[u]));u=nxt[u]
            simple=[path[0]];cur=0
            while cur<len(path)-1:
                nxt_i=cur+1
                for cand in range(len(path)-1,cur+1,-1):
                    if segment_ok(np.asarray(path[cur]),np.asarray(path[cand]),world,roots,origins,planes,clips):nxt_i=cand;break
                simple.append(path[nxt_i]);cur=nxt_i
            samples=[]
            for p,q in zip(simple,simple[1:]):
                n=max(1,math.ceil(math.dist(p,q)/4))
                for i in range(n):
                    t=i/n;samples.append(tuple(p[k]+(q[k]-p[k])*t for k in range(3)))
            samples.append(tuple(simple[-1]));gaps=[gap(p) for p in samples];valid=[v for v in gaps if v is not None]
            audit={'sample_spacing_gu':4,'support_probe_step_gu':1,'sample_count':len(samples),'ground_supported_within_8_gu':sum(v is not None and v<=8 for v in gaps),'ground_supported_within_16_gu':sum(v is not None and v<=16 for v in gaps),'maximum_support_gap_gu':max(valid),'unsupported_samples':sum(v is None for v in gaps)}
            if audit['ground_supported_within_16_gu']!=audit['sample_count']:raise ValueError(f'Ground support failed for {team} to {sid}')
            key=('info_player_start' if team=='CT' else 'info_player_deathmatch')+'_to_'+sid
            median_m=round(med['distance_gu']*.0254,2)\n            polyline_gu=sum(math.dist(simple[i-1],simple[i]) for i in range(1,len(simple)))\n            polyline_m=round(polyline_gu*.0254,2)\n            polyline_error=round(polyline_m-median_m,2)\n            polyline_error_percent=round(polyline_error/median_m*100,2) if median_m else 0.0\n            out_routes[key]={'reachable_spawn_count':len(arr),'distance_range_m':[round(arr[0]['distance_gu']*.0254,2),round(arr[-1]['distance_gu']*.0254,2)],'median_distance_m':median_m,'median_waypoint_polyline_distance_m':polyline_m,'median_waypoint_polyline_difference_m':polyline_error,'median_waypoint_polyline_difference_percent':polyline_error_percent,'median_spawn_entity_index':med['entity_index'],'spawn_snap_distance_gu':round(med['snap_distance_gu'],2),'target_nodes_in_largest_component':len(targets),'median_route_waypoints_goldsrc_gu':simple,'ground_support_audit':audit}
    polyline_errors=[abs(v['median_waypoint_polyline_difference_percent']) for v in out_routes.values()]\n    output={'schema_version':3,'map':'de_dust2','source_sha256':sha,'method':{'graph':'BSP standing-player clip hull 1; 16 GU horizontal grid offset by 8 GU; 8 GU vertical sampling.','maximum_step_gu':18,'segment_collision_sampling_gu':4,'segment_ground_support_tolerance_gu':16,'breakable_inline_models_as_obstacles':True,'bombsite_destinations':'All grounded nodes inside each source bombsite trigger and the largest connected component.','edge_cost':'3D Euclidean GoldSrc units.','waypoint_polyline_cross_check':'Compare simplified median-route waypoint polyline length against the median graph path length; require <=5% absolute difference.'},'graph_summary':{'node_count':len(nodes),'edge_count':edges,'component_count':len(sizes),'largest_component':sizes[main],'spawn_points_per_team':20,'maximum_spawn_snap_distance_gu':round(max(s['snap_distance_gu'] for team in spawn_nodes.values() for s in team),2),'all_spawns_reachable_to_both_sites':True,'bombsite_destination_nodes':site_counts},'waypoint_validation':{'waypoints_are_ground_following':True,'ground_support_sample_spacing_gu':4,'ground_support_probe_step_gu':1,'ground_support_tolerance_gu':18,'median_waypoint_polyline_error_threshold_percent':5.0,'maximum_median_waypoint_polyline_error_percent':round(max(polyline_errors),2),'all_median_waypoint_polylines_within_threshold':all(value<=5.0 for value in polyline_errors),'routes':{k:v['ground_support_audit'] for k,v in out_routes.items()}},'routes':out_routes,'limitations':['This is a static collision-hull route graph, not a measured live player trajectory.','Ground support is checked at 4 GU intervals; GoldSrc step and floor-following behavior are approximated.','Jump arcs, ladders, dynamic doors, and player acceleration are not simulated.','Route destinations are any grounded node inside the corresponding bombsite trigger volume, not the bombsite center.','Distances are graph estimates in GoldSrc units converted to metres; they are not round-time or traversal-time predictions.']}
    a.output.write_text(json.dumps(output,indent=2)+'\n',encoding='utf-8')
    print(json.dumps({k:{'range_m':v['distance_range_m'],'median_m':v['median_distance_m'],'waypoints':len(v['median_route_waypoints_goldsrc_gu'])} for k,v in out_routes.items()},indent=2))

if __name__=='__main__':main()
