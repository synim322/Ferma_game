"""Blender 4.3: rig, four looping Actions and Unity FBX for the island musician."""
import bpy, math
from math import sin,cos,pi,radians
from mathutils import Vector
from pathlib import Path
src=Path(__file__).resolve().parent
dest=src.parents[1]/'Island/Assets/Models/Resources/Musician.fbx'
bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene
sc.render.fps=30
ops=bpy.ops
ops.object.armature_add(enter_editmode=True)
rig=bpy.context.object
rig.name='Pico'
bones=rig.data.edit_bones
bones.remove(bones[0])
def joint(name,p,parent=None):
    b=bones.new(name);b.head=p;b.tail=Vector(p)+Vector((0,.1,0))
    if parent:b.parent=bones[parent]
joint('Hip',(0,0,.49))
joint('Chest',(0,0,.54),'Hip')
joint('Head',(0,0,1.02),'Chest')
for side,s in [('L',1),('R',-1)]:
    joint('Arm'+side,(s*.325,0,.86),'Chest')
    joint('Elbow'+side,(s*.41,0,.67),'Arm'+side)
    joint('Thigh'+side,(s*.165,0,.50),'Hip')
    joint('Knee'+side,(s*.165,0,.31),'Thigh'+side)
    joint('Foot'+side,(s*.165,0,.124),'Knee'+side)
ops.object.mode_set(mode='OBJECT')
parts={};palette={};group='PicoMesh'
red='EF604E';navy='252039';hair='402943';skin='FFBD90';gold='FFBC44';mint='50D0B7';cream='FFF1CE';denim='395077'
def piece(b,c,p,r,rot=(0,0,0),edge=0):
    if edge:ops.mesh.primitive_cube_add(size=2,location=p)
    else:ops.mesh.primitive_uv_sphere_add(segments=16,ring_count=10,location=p)
    o=bpy.context.object;o.scale=r
    ops.object.transform_apply(location=False,rotation=False,scale=True)
    if edge:
        m=o.modifiers.new('Soft edges','BEVEL');m.width=edge;m.segments=3
        ops.object.modifier_apply(modifier=m.name)
        ops.object.shade_smooth_by_angle()
    else:ops.object.shade_smooth()
    o.rotation_euler=tuple(map(radians,rot))
    if c not in palette:
        mat=palette[c]=bpy.data.materials.new('Tint_'+c)
        mat.diffuse_color=tuple((int(c[i:i+2],16)/255)**2.2 for i in (0,2,4))+(1,)
    o.data.materials.append(palette[c])
    o.vertex_groups.new(name=b).add(list(range(len(o.data.vertices))),1,'REPLACE')
    parts.setdefault(group,[]).append(o)
def box(b,c,p,r,edge=.025,rot=(0,0,0)):piece(b,c,p,r,rot,edge)
H='Head';T='Chest'
piece('Hip',denim,(0,0,.48),(.305,.235,.164))
box(T,red,(0,0,.738),(.335,.26,.267),.155)
box(T,'AD3647',(0,0,.535),(.31,.24,.055),.048)
piece(T,gold,(0,0,.958),(.41,.354,.112))
box(T,'AD3647',(0,-.256,.66),(.184,.02,.067),.019)
# Cassette backpack
group='Cassette'
box(T,navy,(0,.27,.745),(.275,.105,.214),.064)
box(T,mint,(0,.35,.746),(.245,.063,.181),.042)
box(T,cream,(0,.413,.782),(.194,.012,.087),.01)
box(T,navy,(0,.428,.787),(.156,.009,.046),.008)
box(T,denim,(0,.419,.638),(.132,.009,.025),.008)
group='PicoMesh'
piece(H,hair,(0,.027,1.427),(.57,.518,.508))
piece(H,skin,(0,-.139,1.374),(.505,.45,.413))
group='Cap'
piece(H,red,(0,.016,1.764),(.592,.55,.321))
piece(H,'AE3342',(0,.008,1.73),(.606,.561,.147))
piece(H,red,(0,-.372,1.755),(.549,.344,.082),(-7,0,0))
piece(H,gold,(0,.01,2.079),(.102,.102,.056))
box(H,cream,(0,-.512,1.863),(.087,.029,.067),.026,(-17,0,0))
piece(H,red,(0,-.547,1.866),(.044,.018,.044))
group='Beanie'
piece(H,red,(0,.018,1.768),(.6,.554,.332))
piece(H,gold,(0,0,1.716),(.615,.57,.122))
piece(H,cream,(0,0,2.127),(.123,.123,.123))
group='Bangs'
for x in [-.32,-.13,.08,.28]:
    piece(H,hair,(x,-.456+abs(x)*.25,1.631),(.141,.122,.167),(0,28,0))
group='Curls'
for i in range(7):
    x=(i-3)*.131
    piece(H,hair,(x,-.434+.82*x*x,1.593+.045*cos(i*2)),(.137,.131,.142))
for s in (-1,1):
    piece(H,hair,(s*.42,.27,1.315),(.213,.18,.28))
group='PicoMesh'
for i in range(-2,3):
    piece(H,hair,(i*.168,.341-abs(i)*.055,1.265),(.157,.162,.22),(0,i*8,0))
group='Phones'
for k in range(-7,8):
    a=k*pi/14
    box(H,navy,(.606*sin(a),.045,1.412+.693*cos(a)),(.075,.067,.028),.02,(0,k*180/14,0))
for s,side in [(1,'L'),(-1,'R')]:
    group='Cassette'
    piece(T,cream,(s*.108,.437,.786),(.031,.01,.031))
    group='PicoMesh'
    piece(T,cream,(s*.089,-.264,.821),(.012,.012,.082),(0,-s*8,0))
    group='Eyes'
    piece(H,navy,(s*.185,-.555,1.373),(.046,.025,.077))
    piece(H,cream,(s*.181,-.578,1.403),(.014,.009,.019))
    group='RoundEyes'
    piece(H,navy,(s*.185,-.555,1.373),(.068,.031,.067))
    piece(H,cream,(s*.178,-.583,1.394),(.021,.009,.021))
    group='PicoMesh'
    piece(H,'F17C70',(s*.302,-.491,1.294),(.068,.014,.033),(0,0,s*31))
    piece(H,hair,(s*.436,-.279,1.506),(.086,.119,.191),(0,s*14,0))
    group='Phones'
    for x,c,r in [(.534,navy,.222),(.616,gold,.19),(.667,mint,.129),(.697,cream,.054)]:
        piece(H,c,(s*x,.021,1.402),(.073 if x<.66 else .038,r,r))
    group='PicoMesh'
    piece('Arm'+side,red,(s*.386,0,.764),(.122,.142,.182),(0,-s*20,0))
    piece('Elbow'+side,red,(s*.423,0,.625),(.113,.12,.133))
    piece('Elbow'+side,gold,(s*.426,0,.573),(.113,.12,.061))
    piece('Elbow'+side,skin,(s*.426,-.008,.498),(.093,.097,.109))
    piece('Elbow'+side,skin,(s*.382,-.081,.524),(.057,.048,.061))
    x=s*.165
    piece('Thigh'+side,denim,(x,0,.401),(.132,.145,.16))
    piece('Knee'+side,navy,(x,0,.246),(.104,.109,.123))
    piece('Knee'+side,cream,(x,0,.21),(.108,.113,.067))
    box('Foot'+side,navy,(x,-.046,.055),(.139,.202,.048),.04)
    box('Foot'+side,cream,(x,-.046,.077),(.141,.203,.044),.037)
    box('Foot'+side,'EE604E',(x,-.031,.137),(.132,.172,.074),.06)
    box('Foot'+side,cream,(x,-.157,.132),(.131,.091,.052),.046)
    box('Foot'+side,gold,(x,.141,.15),(.084,.018,.035),.014)
group='Smile'
for i in range(-3,4):
    piece(H,navy,(i*.013,-.578,1.279+i*i*.0018),(.011,.009,.01))
group='Song'
piece(H,navy,(0,-.574,1.275),(.038,.016,.045))
piece(H,'F17C70',(0,-.587,1.258),(.024,.007,.015))
group='Jacket'
box(T,denim,(0,-.005,.744),(.353,.274,.211),.097)
box(T,gold,(0,-.28,.734),(.017,.012,.186),.009)
for s in (-1,1):
    box(T,cream,(s*.155,-.274,.712),(.071,.014,.038),.01)
group='Satchel'
box(T,hair,(0,.281,.729),(.269,.123,.2),.079)
box(T,gold,(0,.381,.795),(.263,.054,.113),.041)
box(T,cream,(0,.435,.727),(.047,.021,.047),.014)
meshes=[]
for name,objects in parts.items():
    ops.object.select_all(action='DESELECT')
    for o in objects:o.select_set(True)
    bpy.context.view_layer.objects.active=objects[0]
    ops.object.join()
    mesh=bpy.context.object;mesh.name=name
    ops.object.transform_apply(location=True,rotation=True,scale=True)
    mesh.parent=rig
    mesh.modifiers.new('Skin','ARMATURE').object=rig
    meshes.append(mesh)
rig.animation_data_create()
def pose(name,x=0,y=0,z=0,offset=(0,0,0)):
    b=rig.pose.bones[name];b.rotation_mode='XYZ'
    b.rotation_euler=tuple(map(radians,(x,y,z)));b.location=offset
    b.keyframe_insert('rotation_euler');b.keyframe_insert('location')
for action,frames in [('Idle',72),('Walk',30),('Run',22),('Dance',38)]:
    act=bpy.data.actions.new(action);act.use_fake_user=True
    rig.animation_data.action=act
    for f in range(frames+1):
        sc.frame_set(f+1);t=f*2*pi/frames
        run=action=='Run';move=action in ('Walk','Run');dance=action=='Dance'
        sway=sin(t);lift=sin(t)**2
        height=.376*(cos(radians(43 if run else 30)*cos(t))-1)+(.05*lift if run else 0)-.006 if move else .036*lift if dance else .005*sway
        pose('Hip',offset=(.045*sway if dance else .013*sway,0,height))
        pose('Chest',10 if run else 3 if move else 0,7*sway if dance else 1.6*sway,6*cos(t) if move else 0)
        pose(H,-7 if run else -2 if move else 2*cos(t*2 if dance else t),-3*sway, -4*cos(t))
        for s,side in [(1,'L'),(-1,'R')]:
            phase=t if s==1 else t+pi
            swing=cos(phase);bend=max(0,-sin(phase))
            knee=(84 if run else 65)*bend if move else 0
            thigh=-(43 if run else 30)*swing-knee*.48 if move else -16*max(0,s*sway) if dance else 0
            pose('Thigh'+side,thigh)
            pose('Knee'+side,knee)
            pose('Foot'+side,-thigh-knee+(6*bend if move else 0))
            pose('Arm'+side,(47 if run else 32)*swing if move else -12 if dance else 3*sway,
                 -s*(68+31*swing if dance else 5+2*sway))
            pose('Elbow'+side,-42 if run else -18 if dance else -9)
    for curve in act.fcurves:
        for key in curve.keyframe_points:key.interpolation='LINEAR'
rig.animation_data.action=bpy.data.actions['Walk']
sc.frame_start=1;sc.frame_end=30;sc.frame_set(1)
ops.object.select_all(action='DESELECT')
for mesh in meshes:mesh.select_set(True)
rig.select_set(True);bpy.context.view_layer.objects.active=rig
ops.export_scene.fbx(filepath=str(dest),use_selection=True,object_types={'ARMATURE','MESH'},apply_scale_options="FBX_SCALE_UNITS",add_leaf_bones=False,bake_anim=True,bake_anim_use_nla_strips=False,bake_anim_use_all_actions=True,bake_anim_simplify_factor=0,axis_forward='-Z',axis_up='Y')
for mesh in meshes:
    if mesh.name in ('Beanie','Curls','RoundEyes','Song','Jacket','Satchel'):
        mesh.hide_render=True;mesh.hide_set(True)
sc.render.engine='CYCLES';sc.cycles.samples=6
sc.render.resolution_x=720;sc.render.resolution_y=800;sc.render.resolution_percentage=100
sc.world=bpy.data.worlds.new('Sky');sc.world.color=(.46,.57,.74)
sc.view_settings.view_transform='Standard'
ops.object.camera_add(location=(2.4,-5.7,2.35))
cam=sc.camera=bpy.context.object
cam.rotation_euler=(Vector((0,0,1.07))-cam.location).to_track_quat('-Z','Y').to_euler()
cam.data.type='ORTHO';cam.data.ortho_scale=2.68
for p,energy in [((-3,-4,5),380),((1,2,3),220)]:
    ops.object.light_add(type='AREA',location=p)
    o=bpy.context.object;o.data.energy=energy;o.data.size=4
    o.rotation_euler=(Vector((0,0,1))-o.location).to_track_quat('-Z','Y').to_euler()
ops.object.select_all(action='DESELECT');rig.select_set(True);bpy.context.view_layer.objects.active=rig
bpy.context.preferences.filepaths.save_version=0
sc.render.filepath=str(src/'Musician.png')
ops.wm.save_as_mainfile(filepath=str(src/'Musician.blend'))
ops.render.render(write_still=True)
