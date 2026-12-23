"""Blender 4.3 • render the eight exported FBXs from a clean scene."""
from pathlib import Path
import bpy
from mathutils import Vector
src=Path(__file__).resolve().parent
models=src.parents[1]/'Island/Assets/Models/Resources/Coast'
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
scene.world=bpy.data.worlds.new("Sky")
scene.world.color=(.74,.84,.99)
scene.render.engine='CYCLES'
scene.render.resolution_x=1280
scene.render.resolution_y=502
scene.render.resolution_percentage=100
scene.cycles.samples=4
scene.cycles.max_bounces=2
scene.cycles.use_denoising=True
scene.view_settings.view_transform='AgX'
scene.view_settings.look='AgX - Medium High Contrast'
def put(name,loc,scale=1):
    bpy.ops.import_scene.fbx(filepath=str(models/(name+'.fbx')))
    obj=bpy.context.selected_objects[0]
    obj.location=loc
    obj.scale*=scale
    for m in obj.data.materials:
        if m.name.startswith('Tint_'):
            rgb=tuple((int(m.name[i:i+2],16)/255)**2.2 for i in [5,7,9])
            m.use_nodes=False
            m.diffuse_color=(*rgb,1)
    return obj
for i,name in enumerate(['TideDrum','KotoBloom','NeonLotus']):
    plant=put(name,(-2.01+1.025*i,0,0),1.2)
    small=plant.copy()
    scene.collection.objects.link(small)
    small.scale*=.5
    small.location=(1.61+(i-1)*.465,-.245,.36)
    put('TourPrint'+str(i),(1.61+(i-1)*.465,-.08,.527))
put("TourStand",(1.61,0,0))
put("TourPrize",(1.61,0,1.1))
bpy.ops.mesh.primitive_plane_add(size=40)
mat=bpy.data.materials.new("Sea glass")
mat.diffuse_color=(.21,.41,.42,1)
bpy.context.object.data.materials.append(mat)
bpy.ops.object.camera_add(location=(1.25,-11,4.15))
cam=scene.camera=bpy.context.object
cam.rotation_euler=(Vector((0,0,.68))-cam.location).to_track_quat('-Z','Y').to_euler()
cam.data.type='ORTHO'
cam.data.ortho_scale=5.56
bpy.ops.object.light_add(type='SUN')
sun=bpy.context.object
sun.rotation_euler=(.42,-.57,-.15)
sun.data.energy=3.3
sun.data.angle=.3
sun.data.color=(1,.86,.72)
scene.render.filepath=str(src/'World.png')
bpy.ops.render.render(write_still=True)
