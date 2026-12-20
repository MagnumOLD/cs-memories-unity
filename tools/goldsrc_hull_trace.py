"""Reference implementation of GoldSrc clipnode point-content and hull tracing."""
from __future__ import annotations
SOLID=-2
EMPTY=-1
DIST_EPSILON=0.03125
MAX_RECURSION_DEPTH=256

def point_contents(planes,clipnodes,root,point):
    node=int(root)
    while node>=0:
        plane_index,front,back=clipnodes[node]; plane=planes[plane_index]
        d=plane[0]*point[0]+plane[1]*point[1]+plane[2]*point[2]-plane[3]
        node=front if d>=0.0 else back
    return node

def trace_hull(planes,clipnodes,root,start,end):
    trace={"fraction":1.0,"endpos":[float(v) for v in end],"plane_normal":[0.0,0.0,0.0],
           "plane_dist":0.0,"allsolid":True,"startsolid":False,"inopen":False,"inwater":False}
    def recurse(node,sf,ef,p1,p2,depth):
        if depth>MAX_RECURSION_DEPTH: raise ValueError("GoldSrc clipnode recursion limit exceeded")
        if node<0:
            if node!=SOLID:
                trace["allsolid"]=False
                if node==EMPTY: trace["inopen"]=True
                else: trace["inwater"]=True
            else: trace["startsolid"]=True
            return True
        pi,cfront,cback=clipnodes[node]; plane=planes[pi]
        t1=sum(plane[i]*p1[i] for i in range(3))-plane[3]
        t2=sum(plane[i]*p2[i] for i in range(3))-plane[3]
        if t1>=0.0 and t2>=0.0: return recurse(cfront,sf,ef,p1,p2,depth+1)
        if t1<0.0 and t2<0.0: return recurse(cback,sf,ef,p1,p2,depth+1)
        frac=((t1+DIST_EPSILON) if t1<0.0 else (t1-DIST_EPSILON))/(t1-t2)
        frac=max(0.0,min(1.0,frac)); mf=sf+(ef-sf)*frac
        mid=[p1[i]+frac*(p2[i]-p1[i]) for i in range(3)]
        side=1 if t1<0.0 else 0
        near=cback if side else cfront; far=cfront if side else cback
        if not recurse(near,sf,mf,p1,mid,depth+1): return False
        if point_contents(planes,clipnodes,far,mid)!=SOLID:
            return recurse(far,mf,ef,mid,p2,depth+1)
        if trace["allsolid"]: return False
        trace["plane_normal"]=[-v for v in plane[:3]] if side else list(plane[:3])
        trace["plane_dist"]=-plane[3] if side else plane[3]
        while point_contents(planes,clipnodes,root,mid)==SOLID:
            frac-=0.1
            if frac<0.0:
                trace["fraction"]=mf; trace["endpos"]=mid; return False
            mf=sf+(ef-sf)*frac; mid=[p1[i]+frac*(p2[i]-p1[i]) for i in range(3)]
        trace["fraction"]=mf; trace["endpos"]=mid; return False
    recurse(int(root),0.0,1.0,[float(v) for v in start],[float(v) for v in end],0)
    return trace

def trace_models(planes,clipnodes,model_roots,start,end):
    result={"fraction":1.0,"endpos":[float(v) for v in end],"plane_normal":[0.0,0.0,0.0],
            "plane_dist":0.0,"allsolid":False,"startsolid":False,"inopen":False,"inwater":False,"hit_model_index":None}
    for model_index,root in model_roots:
        hit=trace_hull(planes,clipnodes,root,start,end)
        result["startsolid"]|=hit["startsolid"]; result["allsolid"]|=hit["allsolid"]
        result["inopen"]|=hit["inopen"]; result["inwater"]|=hit["inwater"]
        if hit["fraction"]<result["fraction"]:
            result.update({"fraction":hit["fraction"],"endpos":hit["endpos"],"plane_normal":hit["plane_normal"],
                           "plane_dist":hit["plane_dist"],"hit_model_index":model_index})
    return result
