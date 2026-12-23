"""Blender 4.3. See Singers-concept.png. Metres, facing -Y, origin at feet."""
from pathlib import Path
src=Path(__file__).resolve().parent
exec((src/'nursery.py').read_text(encoding='utf8').split('# Pivot at the hips')[0])
bpy.context.preferences.filepaths.save_version=0
ink='27192F'; coral='FF675C';rose='FE8796';lime='87F478';grape='A84BC8'
def arc(points,radii,c,n=8):
    points=[Vector(p) for p in points]
    rings=[]
    for i,p in enumerate(points):
        v=(points[min(i+1,len(points)-1)]-points[max(0,i-1)]).normalized()
        a=v.cross(Vector((0,1,0))).normalized()
        b=a.cross(v)
        rings.append([p+radii[i]*(a*cos(j*2*pi/n)+b*sin(j*2*pi/n)) for j in range(n)])
    face(rings[0],c)
    for a,b in zip(rings,rings[1:]):
        for j in range(n):face([a[j-1],a[j],b[j],b[j-1]],c)
    face(rings[-1],c)
def sing(y,z,dx,size):
    for k in (-1,1):
        x=dx*k
        ball((x,y+.036,z+.085),(.043,.047,.046),ink)
        ball((x-.011,y-.005,z+.103),(.012,.012,.012),'FFFFF3',8)
    ball((0,y-.012,z),(size,.049,size*1.04),'54182B',16)
    ball((0,y-.053,z-size*.5),(size*.66,.011,size*.37),'FF6C72')
# Reef. Spiral on each side so the pattern reads from a rotating camera.
for k in (-1,1):
    for j in (-1,1): ball((k*.157,j*.19,.067),(.09,.098,.067),'16A5A1')
ball((0,0,.255),(.36,.49,.198),'FFBF89')
ball((0,-.214,.47),(.32,.288,.34),'26CDC4',16)
ball((0,-.336,.322),(.244,.17,.23),'FFCC97')
ball((0,.176,.52),(.318,.374,.363),coral,16)
for k in (-1,1):
    arc([(k*.087,-.2,.73),(k*.11,-.19,.93),(k*.17,-.23,1.08)],[.051,.032,.024],'17B1A8')
    ball((k*.17,-.23,1.08),(.092,)*3,coral)
    pts=[]
    for i in range(25):
        a=i*.34-.9;r=.31-i*.0115
        pts.append((k*(.207+i*.005),.175+r*sin(a),.52+r*cos(a)))
    # Fit the spiral in the YZ plane.
    start=len(V)
    arc([(y,x,z) for x,y,z in pts],[.072-i*.0021 for i in range(25)],'FF9580')
    for i in range(start,len(V)):V[i]=(V[i][1],V[i][0],V[i][2])
    arc([(k*.20,-.41,.295),(k*.31,-.27,.232),(k*.34,-.07,.3),(k*.355,.12,.19),(k*.28,.31,.25),(k*.11,.50,.23)],
        [.04,.05,.058,.062,.047,.02],'65E7C3')
    for j in range(3):ball((k*(.26+.021*j),-.36+.1*j,.448-.039*j),(.04,.044,.04),'88EDC9')
sing(-.479,.548,.123,.068)
finish('ReefSinger',-1.42)
# Lychee. Petal shapes taper into curls.
lathe((0,0,0),[(.112,.205),(.234,.33),(.462,.37),(.72,.283),(.93,.163),(.99,.068)],grape,14)
for k in (-1,1):
    ball((k*.162,-.025,.086),(.105,.142,.086),'FF962D')
    arc([(k*.285,0,.48),(k*.44,-.06,.573),(k*.535,-.04,.68)],[.05,.081,.013],'BC52CC')
    ball((k*.181,-.235,.68),(.061,.039,.056),'FFE05D',9)
for k in (-1,1,0):
    a=1 if not k else k
    f=1.14 if not k else .86
    pts=[(.012,.94),(.055,1.17),(.21,1.34),(.355,1.35),(.442,1.26),(.43,1.17),(.355,1.135),(.32,1.19)]
    arc([(x*a*(1 if k else .59),0 if k else .085,.94+(z-.94)*f) for x,z in pts],
        [.057,.082,.086,.073,.054,.04,.027,.008],lime if k else '44D997')
sing(-.292,.71,.12,.072)
finish('LycheeSinger',0)
# Basalt. A pentagonal crystal crown and a wide resonator.
rock='AA5136'
lathe((0,0,0),[(.12,.235),(.25,.477),(.49,.504),(.77,.39),(.923,.225),(.967,.081)],rock,11)
for j in range(-2,3):
    lathe((j*.126,0,.788-abs(j)*.026),[(0,.073),(.228,.105),(.442-.075*abs(j),.082),(.531-.08*abs(j),.002)],
        lambda a,b:['FFDD50','FFA81D','FFCB29'][b],6,.34*j)
for k in (-1,1):
    lathe((k*.279,-.025,0),[(0,.136),(.063,.138),(.24,.083)],'92412C',9,-.35*k)
    arc([(k*.38,0,.445),(k*.56,-.01,.50),(k*.633,0,.641),(k*.616,0,.704)],[.103,.115,.096,.04],rock)
    arc([(k*.08,-.347,.821),(k*.19,-.309,.869),(k*.299,-.237,.821)],[.034,.046,.032],'422737',5)
for j in range(-4,5):
    a=.29*j
    ball((.484*sin(a),-.484*cos(a),.323+.04*(j%2)),(.05+.026*(j%2),.049,.057),'FFB23E',7)
sing(-.443,.627,.172,.137)
finish('BasaltSinger',1.42)
for ob in scene.objects:
    assert not ob.data.validate() and len(ob.data.polygons)<4800
    print(ob.name,len(ob.data.polygons),'faces')
scene.world.color=(.73,.80,.89)
bpy.ops.object.camera_add(location=(2.65,-9,3.54))
cam=scene.camera=bpy.context.object
cam.rotation_euler=(Vector((0,0,.63))-cam.location).to_track_quat('-Z','Y').to_euler()
cam.data.type='ORTHO';cam.data.ortho_scale=4.52
bpy.ops.object.light_add(type='AREA',location=(-2,-3,5))
bpy.context.object.data.energy=330
bpy.context.object.data.shape='DISK';bpy.context.object.data.size=4
bpy.ops.mesh.primitive_plane_add(size=70,location=(0,0,-.005))
bpy.context.object.data.materials.append(mat('FFE6CB'))
scene.render.resolution_x=1024
scene.render.resolution_y=480
scene.cycles.samples=10
scene.render.filepath=str(src/'Singers.png')
bpy.ops.wm.save_as_mainfile(filepath=str(src/'Singers.blend'))
bpy.ops.render.render(write_still=True)

# Transparent portraits for the scroll book and vocal booth.
bpy.data.objects.remove(bpy.context.object,do_unlink=True)
cam.data.ortho_scale=6
rot=cam.rotation_euler.to_matrix()
for i,name in enumerate(('ReefSinger','LycheeSinger','BasaltSinger')):
    obj=bpy.data.objects[name]
    points=[rot.transposed()@v.co for v in obj.data.vertices]
    lo=Vector(tuple(map(min,zip(*points))))
    hi=Vector(tuple(map(max,zip(*points))))
    scale=1.92/max((hi-lo).xy)
    obj.scale=(scale,)*3
    obj.location=Vector((0,0,.63))+rot@(Vector((2*i-2,0,0))-(lo+hi)*(.5*scale))
scene.render.resolution_x=576
scene.render.resolution_y=192
scene.render.film_transparent=True
scene.render.image_settings.color_mode='RGBA'
scene.cycles.samples=18
scene.render.filepath=str(dest/'SingerIcons.png')
bpy.ops.render.render(write_still=True)
