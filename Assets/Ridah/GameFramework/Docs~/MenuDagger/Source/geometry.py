"""LUO display prop, arbitrary normalized units. Python 3.11, numpy 1.26, Pillow, mapbox-earcut 1.0.3, shapely 2."""
from pathlib import Path
from collections import Counter
import json, struct, math, io
import numpy as np
from PIL import Image
from shapely.geometry import Polygon
from mapbox_earcut import triangulate_float64
ROOT=Path(__file__).resolve().parents[1]
OUT=ROOT.parents[1]/"UI/Menu/Art/LuoDaggerModel"
OUT.mkdir(exist_ok=True,parents=True)
def curve(first,*segs):
    p=[np.array(first,float)]
    for s in segs:
        if len(s)==2:
            p.append(np.array(s,float))
        else:
            a=p[-1]; b,c,d=np.array(s[:6],float).reshape(3,2)
            p.extend((1-t)**3*a+3*t*(1-t)**2*b+3*t*t*(1-t)*c+t**3*d for t in np.arange(1,s[6]+1)/s[6])
    if np.linalg.norm(p[-1]-p[0])<1e-5:p.pop()
    return np.array(p)
def circ(x,y,r,n=64):
    t=np.arange(n)*2*np.pi/n
    return np.c_[x+r*np.cos(t),y+r*np.sin(t)]
def rounded(x0,y0,x1,y1,r):
    out=[]
    for i,(x,y) in enumerate([(x1-r,y1-r),(x0+r,y1-r),(x0+r,y0+r),(x1-r,y0+r)]):
        t=np.linspace(i*np.pi/2,(i+1)*np.pi/2,10)
        out.extend(np.c_[x+r*np.cos(t),y+r*np.sin(t)])
    return np.array(out)
def unit(v):return v/np.maximum(np.linalg.norm(v,axis=-1,keepdims=True),1e-13)
def loop(p,outer):
    if Polygon(p).exterior.is_ccw!=outer:p=p[::-1].copy()
    t=unit(np.roll(p,-1,axis=0)-p)
    n=np.c_[t[:,1],-t[:,0]]
    norm=unit(n+np.roll(n,1,axis=0))
    offset=norm/np.maximum((norm*n).sum(1,keepdims=True),.25)
    return p,norm,offset
MATS=['Spectrum','Blade','Edge','BlackChrome','Anodized','Chrome','Socket']
parts=[]
def plate(name,contour,holes,z0,z1,r,face='Spectrum',wall='Edge',taper=False,rounding=3):
    # Outward normals on outer boundary, reversed winding on all bores.
    assert z1-z0>=2*r
    paths=[loop(p,i==0) for i,p in enumerate([contour]+holes)]
    P=[];N=[];F=[];idx=[];cap=[[],[]]
    steps=np.linspace(0,np.pi/2,rounding+1)
    def tri(f,m):F.append(f);idx.append(MATS.index(m))
    for i,(p,n,off) in enumerate(paths):
        count=len(p)
        radius=np.full((count,1),r)
        if taper and i==0:radius*=np.clip((p[:,0:1]+2)/80,.04,1)
        rim=[]
        for side,z in [(-1,z0),(1,z1)]:
            rings=[]
            for ang in steps:
                xy=p-off*radius*(1-math.cos(ang))
                zz=z-side*radius*(1-math.sin(ang))
                rings.append(np.arange(len(P),len(P)+count))
                P.extend(np.c_[xy,zz]);N.extend(np.c_[n*math.cos(ang),np.full(count,side*math.sin(ang))])
            cap[(side+1)//2].append(rings[-1])
            rim.append(rings[0])
            for ra,rb in zip(rings[:-1],rings[1:]):
                if side<0:ra,rb=rb,ra
                for a,b,c,d in zip(ra,np.roll(ra,-1),np.roll(rb,-1),rb):
                    tri((a,b,c),wall);tri((a,c,d),wall)
        ra,rb=rim
        for a,b,c,d in zip(ra,np.roll(ra,-1),np.roll(rb,-1),rb):
            tri((a,b,c),wall);tri((a,c,d),wall)
    P=np.array(P);N=np.array(N)
    for si,rings in enumerate(cap):
        xy=[P[ring,:2] for ring in rings]
        polygon=Polygon(xy[0],xy[1:])
        import shapely
        assert polygon.is_valid,(name,'bad boundary',si,shapely.is_valid_reason(polygon))
        inds=np.hstack(rings)
        ts=triangulate_float64(np.vstack(xy),np.cumsum([len(t) for t in rings]).astype('uint32')).reshape(-1,3)
        for a,b,c in inds[ts]:
            tri((a,b,c) if si else (c,b,a),face)
    F=np.array(F,dtype='int32')
    a,b,c=P[F].transpose(1,0,2)
    normal=np.cross(b-a,c-a)
    dots=(normal*N[F].sum(1)).sum(-1)
    assert dots.min()>0,(name,'inverted',np.sum(dots<=0),P[F[dots.argmin()]])
    edges=Counter((int(a),int(b)) for f in F for a,b in zip(f,(f[1],f[2],f[0])))
    assert all(v==1 and edges[b,a]==1 for (a,b),v in edges.items()),(name,'open edge')
    assert abs((normal*a).sum()/6)>1
    # Slightly oblique colour projection keeps the vertical walls sampleable.
    uv=np.c_[(P[:,0]+16+.0421*P[:,2])/1344,(P[:,1]+170+.0273*P[:,2])/300]
    parts.append((name,((P-[646,-15,0])/1312).astype('<f4'),N.astype('<f4'),uv.astype('<f4'),F,np.array(idx)))
blade=curve((0,0),(96,46,301,65,527,66,32),(580,42),(583,-62),(515,-88),
            (493,-84,462,-91,440,-99,9),(432,-102,429,-95,425,-90,5),
            (423,-86,421,-84,417,-87,4),(411,-91,408,-90,400,-90,4),
            (242,-92,64,-61,0,0,38))
slot=curve((302,23),(302,39,315,44,342,44,10),(392,43,451,38,458,23,14),
           (462,5,422,-3,382,-4,13),(346,-5,302,0,302,23,13))
outer=curve((524,60),(524,69,528,73,537,73,6),(674,75,903,84,1010,85,16),
            (1019,85,1020,81,1028,78,5),(1058,65,1108,65,1139,84,16),
            (1147,89,1154,88,1163,87,6),(1183,86,1206,76,1214,65,8),
            (1220,57,1217,49,1207,49,7),(1192,49,1182,45,1182,35,9),
            (1182,20,1193,14,1206,14,10),(1243,14),
            (1252,14,1256,10,1256,1,6),(1255,-51,1240,-148,1142,-142,28),
            (1133,-142,1121,-139,1112,-136,5),(964,-91,724,-65,578,-104,50),
            (553,-111,544,-92,536,-75,9),(522,-44,518,25,524,60,20))
bores=[(671,0,47),(773,-1,30),(880,-2,46),(984,-16,38),(1093,-26,52)]
holes=[circ(*p) for p in bores]
plate('Blade',blade,[slot],-5,5,3.1,'Blade','Blade',True,4)
# A separate decorative core and liners, with concentric through openings.
def shrink(path,delta):
    p,n,off=loop(path,True)
    return p-off*delta
plate('Recessed_Core',shrink(outer,4),[circ(x,y,r+2) for x,y,r in bores],-7,7,1.45,'BlackChrome','BlackChrome',rounding=2)
for sign,side in [(1,'Front'),(-1,'Back')]:
    def span(a,b):return (a,b) if sign>0 else (-b,-a)
    plate(side+'_Liner',shrink(outer,2),[circ(x,y,r+1) for x,y,r in bores],*span(7,11),1.3,'Anodized','Anodized',rounding=2)
    plate(side+'_Scale',outer,holes,*span(11,25),5.7,'Spectrum','Edge',rounding=4)
    for i,(x,y,r) in enumerate([(571,-13,17),(798,54,15),(1216,-56,15)]):
        prefix=side+'_'+str(i+1)
        plate(prefix+'_Seat',circ(x,y,r+1,36),[],*span(24.7,27.3),1.1,'BlackChrome','BlackChrome',rounding=2)
        plate(prefix+'_Crown',circ(x,y,r,36),[circ(x,y,5.4,6)],*span(27,34),3.35,'Chrome','Chrome',rounding=3)
        plate(prefix+'_Socket',circ(x,y,5.65,6),[],*span(27.1,30.6),.25,'Socket','Socket',rounding=1)
plate('Tail_Loop',rounded(1190,-42,1309,49,13),[rounded(1204,-28,1295,35,5)],-8,8,3.1,'Edge','Edge')
print(len(parts),'closed parts,',sum(len(t[1]) for t in parts),'vertices,',sum(len(t[4]) for t in parts),'triangles')
