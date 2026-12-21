"""MB-07. Construct in millimetres, facing +Y. All parts in rest space."""
from pathlib import Path
from math import sin, cos, tau, radians
import bpy
import bmesh
from mathutils import Vector as V

ROOT = Path(__file__).resolve().parents[2]
PIVOTS = dict(Body=(0,0,0), Head=(0,0,160), Eyes=(0,0,160),
              ArmL=(-76,15,130), ArmR=(76,15,130),
              CymbalL=(-80,57,61), CymbalR=(80,57,61),
              Trumpet=(55,62.5,96), Key=(0,-38,110))
X,Y,Z = V((1,0,0)), V((0,1,0)), V((0,0,1))
parts = []


def loft(rings, colors, ends=None, cycle=False):
    """Connected profile with optional annular return. Split sharp bevels."""
    n = len(rings[0])
    faces, paint = [], []
    for i in range(len(rings) if cycle else len(rings)-1):
        a,b = i*n, (i+1)%len(rings)*n
        for j in range(n):
            k = (j+1)%n
            faces.append((a+j,a+k,b+k,b+j))
            paint.append(colors if isinstance(colors,str) else colors[i])
    if not cycle:
        last = n*(len(rings)-1)
        faces += [tuple(range(n)), tuple(range(last,last+n))]
        paint.extend(ends or [paint[0],paint[-1]])
    me = bpy.data.meshes.new(node)
    me.from_pydata([p for ring in rings for p in ring], [], faces)
    bm = bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    assert bm.calc_volume(signed=True)>0
    for f in bm.faces:
        f.smooth = True
    for e in bm.edges:
        e.smooth = e.calc_face_angle()<radians(44)
    bm.to_mesh(me)
    bm.free()
    me.update()
    me.calc_loop_triangles()
    parts.append((node,me,paint))


def profile(p,axis,rows,colors,n=12,ends=None,power=1,cycle=False,angle=0):
    """Superellipse loft. Each row gives distance, two radii and optional drift."""
    z = V(axis).normalized()
    x = Y if abs(z.x)>.99 else (X-z*z.x).normalized()
    y = z.cross(x)
    def curve(t):
        return abs(t)**power * (1 if t>0 else -1)
    ring = [(curve(cos(tau*j/n+angle)),curve(sin(tau*j/n+angle))) for j in range(n)]
    rings = []
    for t,w,*opt in rows:
        h = opt[0] if opt else w
        centre = V(p)+z*t+(V(opt[1]) if len(opt)>1 else V())
        rings.append([centre+x*(w*a)+y*(h*b) for a,b in ring])
    loft(rings,colors,ends,cycle)


def helmet():
    global node
    node='Head'
    p=(0,0,230)
    profile(p,Y,[(-66,47,37),(-62,66,50),(-53,79,61),(-37,88,67),
           (-16,92,70),(-9,92,70),(-7,90,68),(-5,92,70),
           (13,92,70),(33,89,67),(48,82,61),(57,76,55),(61,70,50)],
           ['back','back','back','crown','crown','rust','ink','crown','crown',
            'crown','orange','edge'],24,['back','rust'],.79)
    # Rolled ivory surround, rubber seal and smoked faceplate.
    profile((0,0,227),Y,[(49,79,54),(56,79,54),(61,76,51),(63,73,48),
            (63,70,46),(65,69,45),(69,58,39),(71,41,29)],
            ['rust','ivory','cream','ivory','ink','glass','glass'],24,['ink','glass'],.76)
    for s in (-1,1):
        profile((0,0,229),s*X,[(84,28),(91,29),(95,27),(96,24),
                (100,22),(101,18),(102,17)],
                ['ink','iron','ink','ivory','cream','rust'],16,['ink','ear'])
    node='Eyes'
    for s in (-1,1):
        profile((31*s,0,229),Y,[(66,14,22),(71,15,23),(74,13.8,21.5),(76,10,16)],
                'lens',16,power=.91)


def chassis():
    global node
    node='Body'
    profile((0,0,0),Z,[(51,32,25),(56,42,30),(64,44,32),(67,42,30),
            (70,47,33),(92,52,37),(127,55,38),(142,50,35),(148,39,29)],
            ['iron','ink','iron','edge','orange','orange','orange','edge'],16,power=.68)
    profile((0,0,145),Z,[(0,32),(6,34),(9,30),(15,29),(21,26)],
            ['ink','iron','ink','steel'],12)
    profile((0,31,109),Y,[(0,37,32),(6,38,33),(10,35,30)],
            ['rust','cream'],12,['rust','bib'],.48)
    profile((0,-34,110),-Y,[(0,19),(5,19),(8,16),(9,12)],
            ['rust','iron','steel'],12,['ink','ink'])
    for s in (-1,1):
        profile((s*25,0,0),Z,[(22,16),(34,17),(39,15),(45,17),(50,15),(61,16)],
                ['iron','ink','steel','iron','ink'],8)
        profile((s*26,0,0),Z,[(0,20,30,(0,9,0)),(4,23,33,(0,9,0)),
                (10,23,33,(0,9,0)),(13,23,32,(0,9,0)),(23,22,31,(0,8,0)),
                (30,20,22,(0,2,0)),(33,17,18)],['ink','iron','ivory','orange','toe','edge'],
                12,['ink','rust'],.63)
    node='Key'
    profile(PIVOTS[node],-Y,[(0,7),(8,8),(10,6),(26,6),(30,10),(36,9)],
            ['brass','gold','brass','gold','brass'],10)
    for s in (-1,1):
        profile((s*22,-71,110),Y,[(-4,19),(-2,21),(2,21),(4,19),(4,13),
                (2,11),(-4,11)],['gold','brass','gold','brass','gold',
                'bronze','brass'],12,cycle=True)


def arm(s,side):
    global node
    node='Arm'+side
    pivot=V(PIVOTS[node])
    palm=V(PIVOTS['Cymbal'+side])
    elbow=V((s*80,21,92))
    profile(pivot,s*X,[(-29,13),(-17,15),(-14,17),(-10,18),(4,19),
            (12,16),(15,11)],['ink','steel','ink','orange','edge','iron'],
            12,['ink','screw'])
    profile(pivot,elbow-pivot,[(11,12),(21,13),(25,12),(31,12),(38,14),(45,10)],
            ['iron','steel','ink','iron','ink'],8)
    profile(elbow,palm-elbow,[(4,12),(12,16),(27,17),(31,16),(33,14)],
            ['rust','orange','edge','ink'],10)
    # Mitten with inset palm and a tucked thumb.
    profile(palm,s*X,[(-17,10,11),(-11,17,17),(4,19,18),(14,16,15),(18,10,9)],
            ['ivory','cream','cream','ivory'],12,['ivory','ivory'],.81)
    profile(palm-s*X*10+Z*10,Y,[(-8,7),(2,10),(10,9),(15,5)],'ivory',8)
    node='Cymbal'+side
    profile(palm,-s*X,[(9,6),(18,7),(20,5),(23,5)],['bronze','brass','ink'],8)
    profile(palm,-s*X,[(21,6),(22,10),(26,15),(28,27),(28,31),(29,32),
            (31,31),(31,28),(28,15),(24,9),(23,6)],
            ['gold','brass','brass','gold','gold','bronze','gold','brass','bronze','brass'],
            16,['bronze','bronze'])


def horn():
    global node
    node='Trumpet'
    mouth=V(PIVOTS[node])
    axis=V((0,1,-.20)).normalized()
    up=X.cross(axis)
    profile(mouth,axis,[(0,7),(3,7),(8,4),(43,4),(60,6),(75,11),
            (86,21),(88,25),(91,25),(91,22),(78,11),(64,5),(55,3)],
            ['steel','cream','brass','gold','brass','gold','brass','gold','gold',
             'brass','bronze','rust'],12,['iron','ink'])
    # Return bow, running underneath the bell pipe.
    path=[(56,0),(15,0),(8,-3),(5,-9),(6,-16),(13,-21),
          (52,-21),(59,-18),(61,-11),(57,-6),(25,-6)]
    centres=[mouth+axis*t+up*z-X*4 for t,z in path]
    rings=[]
    for i,c in enumerate(centres):
        d=(centres[min(i+1,len(path)-1)]-centres[max(i-1,0)]).normalized()
        rings.append([c+3*(cos(tau*j/6)*X+sin(tau*j/6)*d.cross(X)) for j in range(6)])
    loft(rings,'brass')
    for t in (22,32,42):
        profile(mouth+t*axis,up,[(-25,4),(-22,4),(6,4),(8,2),(14,2),(15,4),(18,4)],
                ['bronze','gold','brass','steel','brass','cream'],6)
    profile(mouth+axis*12-up*22,X,[(-3,4),(10,5),(14,7),(28,7)],
            ['gold','brass','bronze'],8)


def build():
    parts.clear()
    chassis()
    helmet()
    arm(-1,'L')
    arm(1,'R')
    horn()
    return parts


if __name__=='__main__':
    build()
    counts={k:sum(len(m.loop_triangles) for g,m,_ in parts if g==k) for k in PIVOTS}
    print(counts,sum(counts.values()))
