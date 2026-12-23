"""Run in Blender 4.3 with --background --factory-startup --python."""
import bpy, math, os
from math import sin, cos, pi
from mathutils import Vector, Matrix
from pathlib import Path
src=Path(__file__).resolve().parent
dest=src.parents[1]/'Island/Assets/Models/Resources/Coast'
dest.mkdir(exist_ok=True,parents=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
scene.render.engine='CYCLES'
scene.cycles.samples=6
scene.render.resolution_x=1440
scene.render.resolution_y=720
scene.render.resolution_percentage=100
scene.world=bpy.data.worlds.new('Sky')
scene.world.color=(.5,.57,.72)
scene.view_settings.view_transform='Standard'
palette={}
def mat(h):
    if h not in palette:
        m=bpy.data.materials.new('Tint_'+h)
        m.diffuse_color=tuple((int(h[i:i+2],16)/255)**2.2 for i in (0,2,4))+(1,)
        palette[h]=m
    return palette[h]
V=[]; F=[]; C=[]
def face(points,c):
    F.append(tuple(range(len(V),len(V)+len(points))))
    V.extend(points); C.append(c)
def lathe(p,profile,c,n=24,tilt=0):
    def ring(z,r):
        return [Vector(p)+Matrix.Rotation(tilt,3,'Y')@Vector((r*cos(2*pi*i/n),r*sin(2*pi*i/n),z)) for i in range(n)]
    rings=[ring(*a) for a in profile]
    def color(i,j):return c if isinstance(c,str) else c(i,j)
    face(rings[0][::-1],color(0,0))
    for j,(a,b) in enumerate(zip(rings,rings[1:])):
        for i in range(n):face([a[i-1],a[i],b[i],b[i-1]],color(i,j))
    face(rings[-1],color(0,len(profile)-2))
def finish(name,x):
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata(V,[],F)
    colors=list(dict.fromkeys(C))
    for h in colors:mesh.materials.append(mat(h))
    for f,h in zip(mesh.polygons,C):f.material_index=colors.index(h)
    obj=bpy.data.objects.new(name,mesh)
    scene.collection.objects.link(obj)
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True);bpy.context.view_layer.objects.active=obj
    bpy.ops.object.editmode_toggle()
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.mesh.remove_doubles(threshold=.00001)
    bpy.ops.mesh.normals_make_consistent(inside=False)
    bpy.ops.object.editmode_toggle()
    bpy.ops.export_scene.fbx(filepath=str(dest/(name+'.fbx')),use_selection=True,object_types={'MESH'},bake_anim=False,bake_space_transform=True,axis_forward='-Z',axis_up='Y')
    print(name,len(mesh.vertices),len(mesh.polygons))
    obj.location.x=x
    V.clear(); F.clear(); C.clear()
gold='FFC564'; dark='492D43'; cream='FFF1C9'
for s,h in [(-1,1.43),(1,1.12)]:
    p=(s*.55,0,0)
    lathe(p,[(0,.27),(.06,.3),(.22*h,.33),(.56*h,.45),(.74*h,.47),(h-.1,.436)],lambda i,j: ['BB4244','D45542','EB7350','D45542'][i%4])
    for z,r in [(.02,.31),(.26*h,.37),(h-.155,.473)]:
        lathe(p,[(z,r-.014),(z+.016,r),(z+.068,r),(z+.08,r-.014)],dark)
        lathe(p,[(z+.025,r+.004),(z+.05,r+.004)],gold)
    lathe(p,[(h-.1,.44),(h-.057,.498),(h-.01,.498),(h+.012,.46)],gold)
    lathe(p,[(h-.046,.48),(h+.018,.46),(h+.035,.406)],cream)
    for i in range(8):
        a=i*pi/4
        q=(p[0]+.465*cos(a),.465*sin(a),h-.33)
        lathe(q,[(0,.035),(.06,.049),(.095,.023),(.24,.023)],gold,8)
        lathe(q,[(.03,.05),(.077,.05)],dark,8)
finish('SunsetCongas',-3.1)
for i,(x,y,h,r,a) in enumerate([(0,.1,2.52,.42,0),(-.39,0,1.66,.3,-.48),(.4,0,1.77,.32,.42),(-.14,-.38,.88,.2,-.26),(.26,-.32,.68,.18,.38)]):
    hues=['36B4D9','58DCE4','72EEF6','A5FAF3'] if i%2==0 else ['7656C9','9674EC','BE91F1','F6BDE7']
    lathe((x,y,.04),[(0,r*.59),(.24*h,r),(.72*h,r),(.82*h,r*.87),(h,.008)],lambda k,j:hues[min(3,(k%3)+(j>=2))],6,a)
    lathe((x,y,.04),[(.245*h,r+.014),(.274*h,r+.014)],gold,6,a)
lathe((0,0,0),[(0,.91),(.11,.96),(.18,.84)],'644789',12)
lathe((0,0,0),[(.09,.97),(.125,.96)],gold,12)
finish('PrismChoir',3.1)
for x,y,h,r,a in [(-.22,.04,1.68,.37,-.29),(.27,.12,1.02,.29,.55),(.12,-.23,.82,.22,.11)]:
    lathe((x,y,.04),[(0,r*.42),(.18*h,r),(.63*h,r),(.81*h,r*.72),(h,.009)],
          lambda k,j:['635BAB','8777CF','9C93E7','E3BDFF'][k%3+(j==3)],5,a)
for x,y,r in [(-.46,-.2,.36),(.44,-.21,.39),(0,.22,.51)]:
    lathe((x,y,0),[(0,r),(.32*r,r*.91),(.61*r,r*.5)],'76699E',7)
finish('AmethystBank',5.3)
for i in range(9):
    r=.245-.011*i
    lathe((.17*sin(i*.36),0,i*.34),[(-.04,r*.88),(.24,r),(.32,r*1.1),(.36,r*.87)],lambda k,j:['995138','B6643D','DA8C52'][j],10)
for i in range(11):
    a=2*pi*i/11
    d=Vector((cos(a),sin(a),0)); side=Vector((-sin(a),cos(a),0))
    def section(t):
        center=Vector((0,0,3.04+sin(pi*t)*(.44+.08*(i%3))+t*(.22 if i%2 else -.73)))+d*t*(1.71 if i%2 else 2.21)
        w=.39*sin(pi*t)**.68+.008
        return [center+side*w,center+Vector((0,0,w*.45)),center-side*w,center-Vector((0,0,.035))]
    for j in range(8):
        u=section(j/8);v=section((j+1)/8)
        for k in range(4):face([u[k-1],v[k-1],v[k],u[k]],['167864','57C477','90DA68','218D66'][k] if i%2 else ['176453','2CA270','5CC568','167864'][k])
    face(section(0),'176453');face(section(1),'57C477')
for i in range(5):
    a=i*2*pi/5
    lathe((.26*cos(a),.26*sin(a),2.52+.08*(i%2)),[(0,.09),(.12,.21),(.28,.2),(.42,.09)],'A45132',10)
finish('LagoonPalm',0)
bpy.ops.object.camera_add(location=(1.8,-14,6))
cam=scene.camera=bpy.context.object
cam.rotation_euler=(Vector((1,0,1.6))-cam.location).to_track_quat('-Z','Y').to_euler()
cam.data.type='ORTHO';cam.data.ortho_scale=11.6
bpy.ops.object.light_add(type='AREA',location=(-3,-4,7))
light=bpy.context.object;light.data.energy=570;light.data.shape='DISK';light.data.size=5
light.rotation_euler=(Vector((0,0,1))-light.location).to_track_quat('-Z','Y').to_euler()
scene.render.filepath=str(src/'Coast.png')
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(src/'Coast.blend'))
bpy.ops.render.render(write_still=True)
