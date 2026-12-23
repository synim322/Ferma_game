import bpy
from pathlib import Path
src=Path(__file__).resolve().parent
bpy.ops.wm.open_mainfile(filepath=str(src/'Musician.blend'))
sc=bpy.context.scene
sc.render.resolution_percentage=80
sc.cycles.samples=4
sc.render.use_persistent_data=True
sc.render.fps=30
sc.render.image_settings.file_format='FFMPEG'
sc.render.ffmpeg.format='MPEG4'
sc.render.ffmpeg.codec='H264'
sc.render.ffmpeg.constant_rate_factor='HIGH'
sc.render.filepath=str(src/'Walk.mp4')
# Three continuous steps through the same looping action.
for f in bpy.data.actions['Walk'].fcurves:f.modifiers.new('CYCLES')
sc.frame_end=90
bpy.ops.render.render(animation=True)
