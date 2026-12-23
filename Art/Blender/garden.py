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
wood='B96148'; mint='42BDA2'; pink='FF819A'
def beam(x,y,z,w,d,h,c):
    a,b=w/2,d/2
    r=min(a,b,.055)*.55
    path=[(-a+r,-b),(a-r,-b),(a,-b+r),(a,b-r),(a-r,b),(-a+r,b),(-a,b-r),(-a,-b+r)]
    lo=[(x+i,y+j,z) for i,j in path]
    hi=[(X,Y,Z+h) for X,Y,Z in lo]
    face(lo[::-1],c);face(hi,c)
    for i in range(8):face([lo[i-1],lo[i],hi[i],hi[i-1]],c)
def blossom(x,y,z,s):
    for j in range(5):
        a=j*2*pi/5
        lathe((x+s*.76*cos(a),y+s*.76*sin(a),z),[(-.5*s,.22*s),(0,.66*s),(.42*s,.49*s)],pink if j%2 else 'FFB8B8',8)
    lathe((x,y,z),[(0,s*.55),(.65*s,.38*s)],gold,10)

# Seaside tea pavilion, tiled eaves and a scalloped awning.
lathe((0,0,0),[(0,1.02),(.12,1.1),(.2,1.04)],wood,12)
for i in [-1,1]:
    for j in [-1,1]:
        lathe((i*.65,j*.56,.18),[(0,.11),(.16,.12),(.23,.075),(1.6,.074)],wood,10)
        lathe((i*.65,j*.56,1.55),[(0,.1),(.15,.14)],gold,10)
beam(0,-.55,.18,1.48,.21,.6,mint)
beam(0,-.55,.78,1.76,.46,.12,cream)
for i in range(3):lathe((.28*i-.22,-.54,.9),[(0,.07),(.16,.093),(.18,.09)],gold if i==1 else pink)
for z,r in [(1.68,1.22),(1.98,.86),(2.28,.51)]:
    lathe((0,0,z),[(0,r),(.07,r),(.45,r-.44)],lambda i,j:cream if not j else ['209889','51CBA6'][i%2],12)
blossom(0,0,2.77,.19)
finish('TeaHouse',0)
for i in [-1,1]:
    for y in [-.24,.24]:beam(i*.68,y,0,.15,.15,.46,dark)
    beam(i*.68,.24,.4,.12,.12,.67,wood)
for j in range(3):beam(0,(j-1)*.23,.42,1.92,.21,.1,'F5AC62')
for j in range(2):beam(0,.27,.68+j*.21,1.94,.1,.18,mint)
blossom(.69,.24,1.09,.12)
finish('PetalBench',3)
lathe((0,0,0),[(0,.42),(.14,.43),(.23,.19),(.31,.14),(1.31,.1),(1.47,.38)],wood,10)
lathe((0,0,1.47),[(0,.31),(.28,.42),(.64,.31)],'FFE999',8)
lathe((0,0,2.11),[(0,.56),(.11,.53),(.47,.1)],lambda i,j:pink if i%2 else 'E75368',12)
lathe((0,0,2.58),[(0,.07),(.08,.13),(.23,.03)],gold,10)
for j in range(8):
    a=j*pi/4
    lathe((.36*cos(a),.36*sin(a),1.46),[(0,.032),(.68,.032)],dark,6)
finish('PeachLamp',6)
lathe((0,0,0),[(0,.49),(.51,.68),(.55,.74),(.66,.74),(.67,.61)],lambda i,j:cream if j==2 else 'EE805B',16)
lathe((0,0,.67),[(0,.63),(.13,.5),(.2,.25)],'47AD72',16)
for i in range(7):
    a=i*2*pi/6
    h=1.36 if i==6 else .97+.13*(i%2)
    x,y=(0,0) if i==6 else (.44*cos(a),.44*sin(a))
    lathe((x,y,.7),[(0,.035),(h-.7,.025)],'237958',7)
    blossom(x,y,h,.18)
finish('BloomPot',9)
for j in range(7):beam(0,(j-3)*.33,0,2.38,.313,.064,'F2B679' if j%2 else 'DD915E')
for i in [-1,1]:
    for j in [-1,1]:lathe((i,j,.064),[(0,.048),(.01,.04)],wood,8)
finish('CedarWalk',12)
lathe((0,0,0),[(-1.6,11.65),(-.8,12.5),(-.32,12.32),(-.19,12.02)],'F9C384',64)
lathe((0,0,0),[(-.19,11.98),(-.08,11.91),(-.012,11.76)],'96D98C',64)
for i in range(73):
    a=2*pi*i/73
    if sin(a)>.79:continue
    x,y=(11.13+.34*cos(6*a))*cos(a),(11.13+.34*cos(6*a))*sin(a)
    lathe((x,y,-.04),[(0,.45),(.28,.53),(.45+.27*cos(7*a),.26)],'51AD7A' if i%2 else '7FC772',9)
    if i%3==0:blossom(x,y,.53,.2)
finish('LagoonMeadow',27)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(src/'Garden.blend'))
