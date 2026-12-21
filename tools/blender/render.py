"""Preview the decoded BMV1/BMA1. No source geometry is used in the shots."""
import sys
import bpy
import numpy as np
from math import radians, pi
from mathutils import Vector
from model import ROOT
from verify import load,pose

bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene
sc.render.engine='CYCLES'
sc.cycles.samples=4 if '--draft' in sys.argv else 20
sc.cycles.use_denoising=True
sc.cycles.max_bounces=4
sc.render.resolution_percentage=46 if '--draft' in sys.argv else 100
sc.render.image_settings.color_mode='RGB'
sc.world=bpy.data.worlds.new('Studio')
sc.view_settings.view_transform='AgX'
sc.view_settings.look='AgX - Medium High Contrast'
sc.render.use_stamp=False
out=ROOT/('_tmp' if '--draft' in sys.argv else 'docs/preview')
out.mkdir(exist_ok=True,parents=True)


def material(name,color,rough=.7,texture=0):
    m=bpy.data.materials.new(name)
    nt=m.node_tree
    bs=nt.nodes['Principled BSDF']
    bs.inputs['Base Color'].default_value=(*color,1)
    bs.inputs['Roughness'].default_value=rough
    if texture:
        noise=nt.nodes.new('ShaderNodeTexNoise')
        noise.inputs['Scale'].default_value=texture
        noise.inputs['Detail'].default_value=6
        nt.links.new(nt.nodes.new('ShaderNodeTexCoord').outputs['Object'],noise.inputs['Vector'])
        ramp=nt.nodes.new('ShaderNodeValToRGB')
        for e,p,f in zip(ramp.color_ramp.elements,[.31,.69],[.35,1.3]):
            e.position=p
            e.color=(*[c*f for c in color],1)
        nt.links.new(noise.outputs[0],ramp.inputs[0])
        nt.links.new(ramp.outputs[0],bs.inputs['Base Color'])
        bump=nt.nodes.new('ShaderNodeBump')
        bump.inputs['Distance'].default_value=.007
        nt.links.new(noise.outputs[0],bump.inputs['Height'])
        nt.links.new(bump.outputs['Normal'],bs.inputs['Normal'])
    return m


rgb,meshes=load()
im=bpy.data.images.new('bait',512,512,alpha=False)
pixels=np.ones((512,512,4),dtype='f')
pixels[:,:,:3]=rgb/255
im.pixels.foreach_set(pixels.ravel())
im.update()


def obj(name,data,p):
    o=bpy.data.objects.new(name,data)
    sc.collection.objects.link(o)
    o.location=p
    return o


def aim(o,target):
    o.rotation_euler=(Vector(target)-o.location).to_track_quat('-Z','Y').to_euler()


def light(p,w,col,size,target,angle=0):
    d=bpy.data.lights.new('Light','SPOT' if angle else 'AREA')
    d.energy=w
    d.color=col
    if angle:
        d.spot_size=radians(angle)
        d.spot_blend=.81
        d.shadow_soft_size=size
    else: d.size=size
    aim(obj('Light',d,p),target)


def render(name,p,target,lens,w,h,ortho=0):
    cam=bpy.data.cameras.new(name)
    sc.camera=obj(name,cam,p)
    aim(sc.camera,target)
    cam.lens=lens
    cam.clip_start=.015
    if ortho:
        cam.type='ORTHO'
        cam.ortho_scale=ortho
    sc.render.resolution_x=w
    sc.render.resolution_y=h
    sc.render.filepath=str(out/(name+'.png'))
    bpy.ops.render.render(write_still=True)


def cube(p,d,m,b=0):
    bpy.ops.mesh.primitive_cube_add(size=1,location=p)
    o=bpy.context.object
    for v in o.data.vertices:
        v.co=Vector([a*s for a,s in zip(v.co,d)])
    o.data.materials.append(m)
    if b:
        bevel=o.modifiers.new('Corner','BEVEL')
        bevel.width=b
    return o


def surface(name,rough,metal):
    m=material(name,(.1,.1,.1),rough)
    nt=m.node_tree
    bs=nt.nodes['Principled BSDF']
    bs.inputs['Metallic'].default_value=metal
    tex=nt.nodes.new('ShaderNodeTexImage')
    tex.image=im
    nt.links.new(tex.outputs[0],bs.inputs['Base Color'])
    return m


enamel=surface('Enamel',.39,.12)
brass=surface('Brass',.31,.64)
eyes=surface('Eyes',.23,.12)
glass=surface('Visor',.24,.26)
models={}
for name,(v,uv,f,normals) in meshes.items():
    me=bpy.data.meshes.new(name)
    me.from_pydata((v*.001).tolist(),[],f.tolist())
    me.materials.append(eyes if name=='Eyes' else brass if name.startswith(('Cymbal','Trumpet','Key')) else enamel)
    me.uv_layers.new().data.foreach_set('uv',uv[f.ravel()].ravel().tolist())
    if name=='Head':
        me.materials.append(glass)
        for t in me.polygons:
            u,tv=uv[f[t.index]].mean(0)*512
            if u<234 and 192<512-tv<352: t.material_index=1
    me.update()
    me.polygons.foreach_set('use_smooth',np.ones(len(f),bool))
    me.normals_split_custom_set_from_vertices(normals.tolist())
    models[name]=me


def stage(show):
    for o in list(sc.objects): bpy.data.objects.remove(o,do_unlink=True)
    bs=eyes.node_tree.nodes['Principled BSDF']
    bs.inputs['Emission Color'].default_value=(1,.72,.36,1)
    bs.inputs['Emission Strength'].default_value=5 if show=='flashlight' else .85
    for k,(p,r) in pose(show).items():
        if k.startswith('Cymbal') and show!='cymbals': continue
        if k=='Trumpet' and show!='trumpet': continue
        o=obj(k,models[k],p*.001)
        o.rotation_euler=r.to_euler()


def studio():
    sc.world.color=(.06,.08,.105)
    floor=material('Slate',(.042,.064,.089),.78)
    cube((0,0,-.04),(140,140,.08),floor)
    light((.43,.46,.74),11,(1,.82,.65),.45,(0,0,.15))
    light((-.4,.31,.44),6,(.62,.78,1),.47,(0,0,.15))
    light((-.06,-.34,.52),8,(.75,.9,1),.29,(0,0,.17))


def shots():
    for k,p in [('rest',(.34,.62,.356)),('cymbals',(-.29,.66,.385)),
                ('trumpet',(.56,.56,.38)),('back',(-.31,-.67,.375))]:
        if requested and k not in requested: continue
        stage(k)
        studio()
        render(k,p,(0,.032 if k=='trumpet' else 0,.15),68,1200,1200)


requested={a for a in sys.argv[1:] if not a.startswith('--')}
shots()


def scale():
    stage('scale')
    sc.world.color=(.26,.34,.42)
    light((.26,.58,.52),7,(1,.85,.68),.44,(0,0,.135))
    light((-.4,1.3,2.4),70,(1,.91,.84),2,(0,0,.8))
    # Front elevation with one shared ground plane and 30 cm graduations.
    wall=material('Stone',(.49,.61,.7))
    cube((0,-.45,1.2),(4,.08,2.8),wall)
    ink=material('Silhouette',(.012,.021,.036))
    outline=[(.035,1.80),(.079,1.779),(.096,1.739),(.099,1.67),(.105,1.66),
             (.098,1.621),(.085,1.615),(.065,1.567),(.072,1.51),(.193,1.467),
             (.227,1.44),(.251,1.365),(.279,1.191),(.305,1.119),(.323, .971),
             (.338,.939),(.342,.866),(.329,.805),(.303,.796),(.293,.843),
             (.289,.886),(.268,.848),(.261,.865),(.278,.93),(.232,1.059),
             (.216,1.152),(.175,1.25),(.154,1.115),(.17,.993),(.18,.914),
             (.173,.798),(.16,.565),(.165,.486),(.175,.394),(.16,.256),
             (.154,.119),(.167,.081),(.205,.04),(.206,0),(.078,0),
             (.075,.074),(.084,.128),(.06,.32),(.061,.423),(.045,.5),
             (.038,.605),(.017,.79),(0,.828)]
    verts=[(-.695+x,0,z) for x,z in outline+[(-x,z) for x,z in outline[-2::-1]]]
    mesh=bpy.data.meshes.new('Scale')
    mesh.from_pydata(verts,[],[list(range(len(verts)))])
    mesh.materials.append(ink)
    obj('1.80 m',mesh,(0,0,0))
    line=material('Gauge',(.018,.029,.041))
    cube((0,0,-.12),(4,.1,.24),line)
    for j in range(7):
        z=.3*j
        cube((-.248,0,z),(.095 if j in (0,1,6) else .043,.003,.006),line)
        if j in (1,6):
            font=bpy.data.curves.new('Height','FONT')
            font.body='0.30 m' if j==1 else '1.80 m'
            font.align_x='RIGHT'
            font.size=.057
            font.materials.append(line)
            label=obj('Height',font,(-.185,.01,z+.018 if j==1 else z-.016))
            label.rotation_euler=(pi/2,0,pi)
    cube((-.248,0,.9),(.003,.003,1.8),line)
    render('scale',(-.41,4,.9),(-.41,0,.9),55,1100,1500,2.04)


def corridor():
    stage('flashlight')
    sc.world.color=(.0004,.0008,.0016)
    mat=material('Concrete',(.077,.086,.093),.65,33)
    trim=material('Channel',(.032,.038,.045),.38,17)
    walls=material('Plaster',(.12,.17,.19),.8,10)
    warning=material('Ochre',(.37,.16,.03),.73,42)
    red=material('Signal',(.22,.015,.003))
    lamp=red.node_tree.nodes['Principled BSDF']
    lamp.inputs['Emission Color'].default_value=(1,.045,.009,1)
    lamp.inputs['Emission Strength'].default_value=4
    for j in range(-10,5):
        for i in range(-1,3):
            cube((.43*i-.13,j*.43+.03,-.034),(.429,.429,.068),mat,.002)
    for x,s in [(-.325,1),(.98,-1)]:
        cube((x,0,.80),(.08,10,1.6),walls)
        cube((x+s*.037,0,.053),(.044,10,.106),trim,.005)
        cube((x+s*.04,0,.36),(.006,10,.03),warning)
        cube((x+s*.13,0,.0001),(.012,10,.0002),warning)
        for j in range(5):
            y=.33-j*.94
            cube((x+s*.059,y,.8),(.07,.1,1.6),trim,.006)
            cube((x+s*.1,y,.234),(.013,.05,.105),trim,.004)
            cube((x+s*.108,y,.235),(.01,.02,.065),red,.003)
    cube((.25,-3.7,1),(2,.1,2),trim)
    light((-.13,.77,.65),34,(1,.82,.57),.023,(.03,0,.078),29)
    light((.05,-1.2,.62),5,(.25,.58,1),.6,(.1,-.28,.1))
    light((.12,-2.8,.72),4,(.2,.45,1),.45,(.1,-2,.1))
    bs=eyes.node_tree.nodes['Principled BSDF']
    bs.inputs['Emission Strength'].default_value=12
    g=bpy.data.node_groups.new('Halation','CompositorNodeTree')
    sc.compositing_node_group=g
    g.interface.new_socket(name='Image',in_out='OUTPUT',socket_type='NodeSocketColor')
    glare=g.nodes.new('CompositorNodeGlare')
    glare.inputs['Type'].default_value='Fog Glow'
    glare.inputs['Strength'].default_value=2.2
    glare.inputs['Size'].default_value=.55
    g.links.new(g.nodes.new('CompositorNodeRLayers').outputs['Image'],glare.inputs['Image'])
    g.links.new(glare.outputs['Image'],g.nodes.new('NodeGroupOutput').inputs['Image'])
    render('flashlight',(-.156,.91,.29),(.043,0,.162),42,1600,1000)


if not requested or 'scale' in requested: scale()
if not requested or 'flashlight' in requested: corridor()
