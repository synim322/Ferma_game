"""Render inventory icons from the game meshes. Index order matches Backpack.cs."""
import bpy
from mathutils import Vector
from pathlib import Path
src=Path(__file__).resolve().parent
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
items=['TeaHouse','PetalBench','PeachLamp','BloomPot','PicketFence','RoseGate','StoneWell','WindTower',
       'BeatCabinet','Gramophone','JamStage','VelvetStool','BeatBloom','BassCap','ChimeTree','BellBush',
       'ReedFlute','SunHorn','GlassLavender','DrumSquash','Hoe','Can','CraftBench','SongChest']
models={}
for book in ('Garden','Nursery','Ensemble','Chest'):
    with bpy.data.libraries.load(str(src/(book+'.blend'))) as (source,target):
        target.objects=[n for n in source.objects if n in items or n=='MillSails']
    models.update({m.name:m for m in target.objects})

def add(data):
    obj=bpy.data.objects.new(data.name,data)
    scene.collection.objects.link(obj)
    return obj
cam=add(bpy.data.cameras.new('Icons'))
cam.location=(7,-15,8)
cam.rotation_euler=(-cam.location).to_track_quat('-Z','Y').to_euler()
cam.data.type='ORTHO'
cam.data.ortho_scale=12
scene.camera=cam
rot=cam.rotation_euler.to_matrix()
for i,name in enumerate(items):
    parts=[(models[name],Vector())]
    if name=='WindTower':parts.append((models['MillSails'],Vector((0,-.81,1.58))))
    points=[rot.transposed()@(v.co+offset) for obj,offset in parts for v in obj.data.vertices]
    low=Vector(tuple(map(min,zip(*points))))
    high=Vector(tuple(map(max,zip(*points))))
    size=1.77/max((high-low).xy)
    center=Vector((2*(i%6)-5,3-2*(i//6),0))-(low+high)*(.5*size)
    for obj,offset in parts:
        scene.collection.objects.link(obj)
        obj.location=rot@center+offset*size
        obj.scale=(size,)*3
        obj.rotation_euler=(0,0,0)
        obj.visible_shadow=False
sun=add(bpy.data.lights.new('Sun','SUN'))
sun.rotation_euler=Vector((3,4,-7)).to_track_quat('-Z','Y').to_euler()
sun.data.energy=2.1
scene.world=bpy.data.worlds.new('Studio')
scene.world.color=(.64,.69,.78)
scene.render.engine='CYCLES'
scene.cycles.samples=32
scene.cycles.max_bounces=0
scene.cycles.use_denoising=True
scene.view_settings.view_transform='Standard'
scene.render.resolution_x=960
scene.render.resolution_y=640
scene.render.resolution_percentage=100
scene.render.film_transparent=True
scene.render.image_settings.color_mode='RGBA'
scene.render.filepath=str(src.parents[1]/'Island/Assets/Models/Resources/Coast/Backpack.png')
bpy.ops.render.render(write_still=True)
