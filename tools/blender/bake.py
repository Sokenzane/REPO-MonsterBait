"""Bake contact shading, then write pivot-local BMV1 geometry and BMA1 RGB."""
import gzip
import struct
from math import sqrt,sin,cos,pi
import bpy
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
from model import ROOT,PIVOTS,build
from paint import atlas,uv,transfer,palette,SIZE


def tree(parts,props):
    points,triangles=[],[]
    for name,me,_ in parts:
        if name.startswith(('Cymbal','Trumpet')) and name!=props: continue
        off=len(points)
        triangles.extend(tuple(off+j for j in t.vertices) for t in me.loop_triangles)
        points.extend(v.co.copy() for v in me.vertices)
    return BVHTree.FromPolygons(points,triangles,all_triangles=True)


def occlusion(bvh,p,n,count=48):
    x=n.orthogonal().normalized()
    y=n.cross(x)
    total=0
    for i in range(count):
        a=i*pi*(3-sqrt(5))
        r=sqrt((i+.5)/count)
        v=(x*cos(a)+y*sin(a))*r+n*sqrt(1-r*r)
        d=bvh.ray_cast(p+n*.32,v,32)[3]
        if d is not None: total+=1-d/32
    return total/count


def unity(v):
    return v.x,v.z,v.y


def bake():
    parts=build()
    walls=tree(parts,None)
    blob=bytearray(b'BMV1'+struct.pack('<i',len(PIVOTS)))
    count=0
    for name,pivot in PIVOTS.items():
        bvh=tree(parts,name) if name.startswith(('Cymbal','Trumpet')) else walls
        indices,vertices,lookup=[],[],{}
        for group,me,paint in parts:
            if group!=name: continue
            corners={}
            for t in me.loop_triangles:
                key=paint[t.polygon_index]
                ids=[]
                for l in t.loops:
                    p=me.vertices[me.loops[l].vertex_index].co
                    n=me.corner_normals[l].vector
                    token=(key,tuple(p),tuple(n))
                    if token not in corners:
                        if key in palette:
                            ao=occlusion(bvh,p,n)
                            u=.5+.46*sin(p.x*.22+p.y*.13+p.z*.17)
                            v=.08+ao*.86+.12*max(0,1-p.z/55)
                        else:
                            u,v=transfer(key,p)
                        corners[token]=uv(key,u,v)
                    data=struct.pack('<8f',*unity((p-Vector(pivot))*.001),*unity(n),*corners[token])
                    if data not in lookup:
                        lookup[data]=len(vertices)
                        vertices.append(data)
                    ids.append(lookup[data])
                indices.extend([ids[0],ids[2],ids[1]])
        count+=len(indices)//3
        blob+=struct.pack('<i',len(name))+name.encode()+struct.pack('<ii',len(vertices),len(indices))
        blob+=b''.join(vertices)+np.asarray(indices,dtype='<i4').tobytes()
        print(name,len(vertices),'vertices',len(indices)//3,'triangles',flush=True)
    print(count,'triangles')
    assert count<6000
    rgb=atlas()
    out=ROOT/'assets'
    out.mkdir(exist_ok=True)
    for kind,buf in [('atlas',b'BMA1'+struct.pack('<i',SIZE)+rgb[::-1].tobytes()),('mesh',blob)]:
        (out/('bait_'+kind+'.bin.gz')).write_bytes(gzip.compress(buf,mtime=0))


if __name__=='__main__':
    bake()
