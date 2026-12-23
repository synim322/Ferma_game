"""Render the Blender venue lineup, preserving the original object pivots and files."""
from pathlib import Path
import bpy
from math import pi
from mathutils import Vector

src=Path(__file__).resolve().parent
scene=bpy.context.scene
objects=bpy.data.objects
for ob in list(scene.objects):ob.hide_render=True
with bpy.data.libraries.load(str(src/'Singers.blend'),link=False) as (library,loaded):
    loaded.objects=['ReefSinger','LycheeSinger','BasaltSinger']

def place(name,loc,heading=0,scale=1):
    ob=objects[name].copy()
    ob.location=loc
    ob.rotation_euler.z=heading
    ob.scale=(scale,)*3
    ob.hide_render=False
    scene.collection.objects.link(ob)
    return ob

for i,site in enumerate(['TourPort','TourGarden','TourCity']):
    x=(i-1)*15.8
    place(site,(x,0,0))
    sea=place('TourSea'+str(i),(x,0,0))
    sea.scale=(.162,.162,1)
    place(['ReefSinger','LycheeSinger','BasaltSinger'][i],(x,1.66,.68),scale=1.38)
    for j in range(8<<i):
        n=4 if i==0 else 8
        seat=j*5%(8<<i)
        dx=(seat%n-(n-1)*.5)*(1.32 if n==4 else .95)
        y=-1.38-seat//n*1.04+.048*dx*dx
        place('TourFan'+str(j%3),(x+dx,y,0),pi+dx*.13)
for x,z,s in [(-9,6.6,1.5),(9,5,1.1),(22,7,.82),(-21,6,.86)]:
    place('TourCloud',(x,2,z),0,s)
plane=place('TourPlane',(-8,-2,7.66),-1.08,.93)
prop=place('TourProp',(0,-2.1,.1),0)
prop.parent=plane
plane.rotation_euler.y=-.12
scene.world.color=(.51,.76,.98)
scene.render.resolution_x=1620
scene.render.resolution_y=546
scene.render.resolution_percentage=100
scene.cycles.samples=4
scene.cycles.max_bounces=2
scene.cycles.use_denoising=True
scene.view_settings.view_transform='AgX'
scene.view_settings.look='AgX - Medium High Contrast'
bpy.ops.object.camera_add(location=(0,-54,28))
cam=scene.camera=bpy.context.object
cam.rotation_euler=(Vector((0,0,2.1))-cam.location).to_track_quat('-Z','Y').to_euler()
cam.data.type='ORTHO'
cam.data.ortho_scale=49.3
bpy.ops.object.light_add(type='SUN')
sun=bpy.context.object
sun.rotation_euler=(.42,-.57,-.15)
sun.data.energy=3
sun.data.angle=.3
sun.data.color=(1,.86,.72)
scene.render.filepath=str(src/'Tour.png')
bpy.ops.render.render(write_still=True)
