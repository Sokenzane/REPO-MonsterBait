"""Read the Unity streams independently and check the animated assembly."""
import gzip
import io
import struct
from math import radians, degrees, atan2, asin, hypot
import bpy
import numpy as np
from mathutils import Matrix, Vector
from mathutils.bvhtree import BVHTree
from model import ROOT, PIVOTS


def load():
    raw=gzip.decompress((ROOT/'assets/bait_atlas.bin.gz').read_bytes())
    assert raw[:8]==b'BMA1'+struct.pack('<i',512)
    rgb=np.frombuffer(raw[8:],'u1').reshape(512,512,3)
    f=io.BytesIO(gzip.decompress((ROOT/'assets/bait_mesh.bin.gz').read_bytes()))
    def num():
        return struct.unpack('<I',f.read(4))[0]
    assert f.read(4)==b'BMV1' and num()==9
    meshes={}
    for expected in PIVOTS:
        name=f.read(num()).decode()
        assert name==expected
        vc,ic=num(),num()
        assert 0<vc<65536 and ic%3==0
        data=np.frombuffer(f.read(vc*32),'<f4').reshape(vc,8)
        tri=np.frombuffer(f.read(ic*4),'<i4').reshape(-1,3)
        assert np.isfinite(data).all() and tri.min()>=0 and tri.max()<vc
        assert np.allclose(np.linalg.norm(data[:,3:6],axis=1),1)
        assert np.all((data[:,6:]>=0)&(data[:,6:]<=1))
        a,b,c=data[tri,:3].transpose(1,0,2)
        normals=np.cross(b-a,c-a)
        assert np.all((normals[:,None,:]*data[tri,3:6]).sum(axis=2)>0),name
        meshes[name]=(data[:,[0,2,1]]*1000,data[:,6:],tri[:,[0,2,1]],data[:,[3,5,4]])
    assert not f.read() and sum(len(m[2]) for m in meshes.values())<6000
    return rgb,meshes


RAISE=degrees(atan2(69,42))
CLAP=degrees(atan2(4,hypot(69,42))+asin(45/hypot(69,42,4)))


def rot(axis,angle):
    return Matrix.Rotation(radians(angle),3,axis)


def pose(show='',lift=1,clap=1):
    """Absolute pivot and absolute orientation in Blender, millimetres."""
    result={k:(Vector(v),Matrix.Identity(3)) for k,v in PIVOTS.items()}
    for side,s in [('L',-1),('R',1)]:
        arm='Arm'+side
        grip='Cymbal'+side
        p=Vector(PIVOTS[arm])
        h=Vector(PIVOTS[grip])
        if show=='cymbals':
            r=rot('Z',s*CLAP*clap)@rot('X',RAISE*lift)
            result[arm]=(p,r)
            result[grip]=(p+r@(h-p),rot('X',RAISE*lift))
        if show=='trumpet' and s==1:
            r=rot('Z',44*clap)@rot('X',74*lift)
            t=rot('X',14*lift)
            result[arm]=(p,r)
            result['Trumpet']=(p+r@(h-p)+t@(Vector(PIVOTS['Trumpet'])-h),t)
    return result


def check():
    rgb,meshes=load()
    points={k:v[0]+PIVOTS[k] for k,v in meshes.items()}
    for k,v in points.items():
        print(k,len(meshes[k][2]),v.min(0).round(3),v.max(0).round(3))
    assert abs(points['Body'][:,2].min())<1e-5
    assert abs(points['Head'][:,2].max()-300)<1e-4
    x,y=(meshes['Eyes'][1]*512).astype(int).T
    assert (np.ptp(rgb[y,x],axis=1)==0).all() and rgb[y,x].min()>120
    print(RAISE,CLAP,pose('cymbals')['CymbalR'][0],pose('trumpet')['Trumpet'][0])
    def tree(k,trans):
        p,r=trans[k]
        return BVHTree.FromPolygons((meshes[k][0]@np.array(r).T+np.array(p)).tolist(),
                                    meshes[k][2].tolist(),all_triangles=True)
    still={k:tree(k,pose()) for k in ('Body','Head','Eyes')}
    for show,prop in [('cymbals','CymbalR'),('cymbals','CymbalL'),('trumpet','Trumpet')]:
        errors={}
        for i in range(41):
            trans=pose(show,min(1,i/20),max(0,i/20-1))
            arm=tree('ArmL' if prop=='CymbalL' else 'ArmR',trans)
            held=tree(prop,trans)
            assert arm.overlap(still['Body']) and arm.overlap(held),(prop,i)
            for k,ob in still.items():
                if ob.overlap(held): errors.setdefault(k+' vs '+prop,[]).append(i)
                if k!='Body' and ob.overlap(arm): errors.setdefault(k+' vs arm',[]).append(i)
            if show=='cymbals':
                p,r=trans[prop]
                x=(meshes[prop][0]@np.array(r).T+np.array(p))[:,0]
                edge=(x if prop=='CymbalR' else -x).min()
                assert (edge>.001 if i<40 else abs(edge)<.001)
        assert not errors,errors
        print(prop,'grip and clearance OK')
    for angle in range(0,360,5):
        trans=pose()
        trans['Key']=(trans['Key'][0],rot('Y',angle))
        key=tree('Key',trans)
        assert key.overlap(still['Body']) and not key.overlap(still['Head'])
    # Rigidly attached alternative, first rim contact with no wrist correction.
    lo,hi=0,CLAP
    for _ in range(30):
        mid=(lo+hi)/2
        t=pose('cymbals',1,mid/CLAP)
        p=t['CymbalR'][0]
        r=t['ArmR'][1]
        if (meshes['CymbalR'][0]@np.array(r).T+np.array(p))[:,0].min()>0:
            lo=mid
        else:
            hi=mid
    print('Rigid contact',hi)
    print('Total',sum(len(m[2]) for m in meshes.values()),'triangles')


if __name__=='__main__':
    check()
