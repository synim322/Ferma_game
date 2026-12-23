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

# One continuous beach, grass cap and a low-contrast trail through the garden.
import random
rng=random.Random(811)
def outline(a):
    return 1+.055*cos(3*a)+.035*cos(7*a)-.025*cos(5*a)
def ring(size,z):
    return [(29*cos(a)*outline(a)*size,25*sin(a)*outline(a)*size,z) for a in [i*pi/96 for i in range(192)]]
outer=ring(1.055,-1.7)
face(outer[::-1],'C97759')
for s,z,c in [(1.055,-.72,'D48261'),(1.035,-.23,'F3B775'),(1,-.08,'FFE1A0'),(.992,0,'81C875')]:
    inner=ring(s,z)
    for i in range(192):face([outer[i-1],outer[i],inner[i],inner[i-1]],c)
    outer=inner
face(inner,'9BDA87')
# Broad broken bands of low-growing ground cover toward the two coasts.
for side in [-1,1]:
    for j in range(390):
        x=rng.uniform(8,27)
        y=rng.uniform(-13,13)
        if (x/26)**2+(y/22)**2>.91:continue
        s=rng.uniform(.14,.64)*min(1,(x-7)/9)
        c=rng.choice(['C7E38C','DBE896','B6DB79'] if side<0 else ['96D8AB','A3D8B9','86D1A5'])
        face([(side*x+s*cos(a),y+s*.57*sin(a),.004+.00001*j) for a in [k*pi/4 for k in range(8)]],c)
finish('SakuraLand',0)
for j in range(21):
    y=(j-10)*.46
    x=.31*sin(y*.94)+rng.uniform(-.26,.26)
    for k in range(4):
        dx=x+rng.uniform(-.62,.62)
        dy=y+rng.uniform(-.18,.18)
        r=rng.uniform(.075,.35)
        face([(dx+r*cos(a),dy+.55*r*sin(a),.013+.0001*j+.00003*k) for a in [l*pi/4 for l in range(8)]],rng.choice(['BCD987','C6DD89','D8DB91','ACD780']))
finish('QuietTrail',34)
lathe((0,0,0),[(0,.74),(.095,.8),(.145,.71)],'AB6647',16)
lathe((0,0,.145),[(0,.69),(.025,.61)],'865440',16)
for j in range(12):
    a=j*pi/6
    lathe((.74*cos(a),.74*sin(a),.08),[(0,.11),(.14,.115),(.17,.072)],'F1BB78' if j%2 else 'D7905A',8)
for j in [-1,0,1]:lathe((j*.26,0,.17),[(0,.07),(.045,.044)],'D59B63',8)
finish('SeedBed',37)
for j in range(5):
    a=2*pi*j/5
    lathe((.26*cos(a),.26*sin(a),.18),[(0,.095),(.21,.15),(.39,.045)],'58C785' if j%2 else '94DC65',8)
finish('NewLeaves',40)
for j in range(3):
    a=j*2*pi/3
    x,y=.56*cos(a),.56*sin(a)
    lathe((x,y,.29),[(0,.085),(.15,.16),(.3,.095)],'FF9C44',10)
    lathe((x,y,.57),[(0,.09),(.11,.023)],'4FA969',7)
finish('SoundFruit',43)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(src/'Orchard.blend'))
