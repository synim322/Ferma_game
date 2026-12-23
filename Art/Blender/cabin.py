"""Blender 4.3. Cutaway cottage, front at -Y. Reuse the workshop's palette and tools."""
from pathlib import Path
src=Path(__file__).resolve().parent
exec((src/'workshop.py').read_text(encoding='utf8').split('# A cloth roof')[0])
sea='72C6AD'; honey='EBA354'; green='359879'; red='D84E49'
def part(name):
    finish(name,0)
    return bpy.data.objects[name]

# Soft dark surround and a raised parquet floor.
box((0,0,-.8),(72,72,.25),'18384C')
lathe((0,0,-.69),[(0,6.45),(.09,6.45),(.12,6.29)],'225064',48)
box((0,0,-.35),(9.6,7.62,.45),cedar)
box((0,0,-.16),(9.67,7.67,.09),peach)
for j in range(19):
    start=-4.75
    for end in (-2.85+(j%3)*.84,.22+(j%3)*.84,3.04+(j%3)*.65,4.75):
        box(((end+start)/2,(j-9)*.39,-.06),(end-start-.013,.382,.12),
            [honey,'F3B568','F8BD72','F6B36A'][rng.randrange(4)])
        start=end
for k in (-1,1):
    box((4.64*k,0,.53),(.17,7.46,1.15),sea)
    box((4.64*k,0,1.1),(.26,7.52,.15),tan)
    box((2.85*k,-3.66,.35),(3.61,.15,.78),sea)
    box((2.85*k,-3.66,.79),(3.62,.23,.13),tan)
    for x in (4.62,1.05):
        box((x*k,-3.66,.56),(.31,.32,1.23),wood)
        box((x*k,-3.66,1.18),(.36,.37,.11),honey)
    for y in (-2,0,2):
        box((4.64*k,y,.58),(.28,.28,1.22),wood)
    for i in range(10):
        p=(k*(4.97+.19*cos(i)),(i-5)*.62,-.52)
        for j in range(6):leaf_blade(p,j*2.35,.38,.48+.34*rng.random(),.16,[green,leaf,lime][j%3])
for i in range(2):box((0,-3.92-.36*i,-.165-.18*i),(2.07,.42,.18),tan if i else peach)
part('CabinFloor')
for i in range(13):
    box(((i-6)*.121,-3.24,.015),(.121,.68,.028),ivory if abs(i-6)==5 else tan)
part('CabinMat')
# Woven flower rug. Keep the centre walkable.
for i in range(12):
    a=pi*i/6
    ball((1.04*cos(a),1.04*sin(a)-.24,.009),(.56,.56,.022),coral,14)
    ball((.93*cos(a),.93*sin(a)-.24,.017),(.52,.52,.021),sun,14)
lathe((0,-.24,.02),[(0,.82),(.024,.82)],ivory,32)
lathe((0,-.24,.043),[(0,.71),(.008,.71)],gold,32)
part('CabinRug')

# Separate rear wall also gives the game a reliable orientation reference after FBX import.
box((0,3.65,1.72),(9.42,.19,3.5),sea)
for k in (-1,1):
    for x in (4.57,2.14):
        box((x*k,3.5,1.72),(.24,.28,3.5),wood)
    box((4.62*k,2.48,1.55),(.19,2.38,3.12),sea)
    box((4.62*k,2.48,3.14),(.28,2.49,.18),tan)
    box((4.62*k,1.28,1.6),(.27,.29,3.28),wood)
    box((4.38*k,3.48,2.92),(.21,.32,1.02),tan,.74*k)
    # Portholes with a little seascape and a brass rim.
    x=k*3.35
    for j,(r,c) in enumerate(((.86,wood),(.78,gold),(.67,sky))):
        rod((x,3.56-.075*j,1.99),(x,3.47-.075*j,1.99),r,c)
    for j in range(12):
        a=j*pi/6
        ball((x+.73*cos(a),3.37,1.99+.73*sin(a)),(.032,.023,.032),ivory,7)
    for j in range(6):
        box((x,3.29,1.92-.096*j),(1.29-.028*j*j,.04,.098),blue if j%2 else aqua)
    ball((x+.2,3.26,2.23),(.18,.035,.18),wax,12)
    ball((x-.22,3.26,2.16),(.27,.025,.065),white,10)
for z in (.14,3.4):box((0,3.52,z),(9.51,.35,.23),tan)
part('CabinWall')
for j in range(21):
    p=((j-10)*.426,3.14,3.31-.53*abs(sin(j*pi/10)))
    if j:rod(last,p,.018,ink)
    if j%2:
        bulb((p[0],p[1],p[2]-.14),.106)
        rod(p,(p[0],p[1],p[2]-.11),.014,ink)
    last=p
part('CabinLights')

# Condenser, elastic mount, pop filter and tripod.
for k in range(3):
    a=k*2*pi/3
    p=(.38*cos(a),.38*sin(a),.04)
    rod((0,0,.26),p,.029,navy)
    ball(p,(.055,.055,.04),ink)
lathe((0,0,0),[(.05,.032),(.81,.032),(.81,.055),(.94,.055),(.94,.022),(1.39,.022)],ink,12)
lathe((0,0,1.29),[(0,.08),(.3,.098),(.5,.099),(.55,.058)],gold,14)
for i in range(7):
    z=1.6+.032*i
    lathe((0,0,z),[(0,.103),(.012,.103)],wood,16)
for k in range(8):
    a=k*pi/4;b=a+pi/4
    for z in (1.36,1.49):
        rod((.166*cos(a),.166*sin(a),z),(.166*cos(b),.166*sin(b),z),.012,ink)
    rod((.166*cos(a),.166*sin(a),1.36),(.166*cos(b),.166*sin(b),1.49),.009,navy)
rod((0,0,1.13),(.092,-.22,1.52),.018,navy)
rod((.092,-.22,1.65),(.092,-.25,1.65),.176,ink)
rod((.092,-.25,1.65),(.092,-.257,1.65),.15,'575168')
part('CabinMic').location=(-1.85,1.65,0)

for k in (-1,1):
    for j in (-1,1):box((k*.4,j*.35,.14),(.1,.1,.28),wood)
    ball((k*.46,0,.58),(.136,.51,.29),ocean)
ball((0,.29,.8),(.565,.26,.56),ocean)
ball((0,-.06,.42),(.546,.53,.2),mint)
box((.09,.03,.845),(.52,.19,.53),ivory,-.2)
box((-.18,-.116,.77),(.393,.16,.374),coral,.17)
part('CabinChair').location=(-3.65,.0,0)

lathe((0,0,0),[(0,.3),(.48,.412),(.58,.412)],wood,12)
lathe((0,0,.49),[(0,.43),(.103,.43)],coral,12)
lathe((0,0,.577),[(0,.37),(.03,.37)],bark,12)
for i in range(20):
    leaf_blade((0,0,.6),2.4*i,.52-.016*i,.42+i*.056,.177,[lime,green,leaf][i%3])
part('CabinFern').location=(3.65,2.45,0)

for k in range(3):
    a=k*2*pi/3
    rod((.378*cos(a),.378*sin(a),0),(0,0,1.5),.05,wood)
lathe((0,0,1.36),[(0,.421),(.6,.286)],ivory,16)
for z,r in ((1.36,.431),(1.91,.307)):
    lathe((0,0,z),[(0,r),(.05,r)],wax,16)
rod((.29,0,1.44),(.29,0,1.08),.01,ink)
ball((.29,0,1.07),(.044,.044,.063),gold)
part('CabinLamp').location=(-3.65,2.45,0)

for k in (-1,1):box((k*.474,0,.72),(.077,.53,1.44),wood)
for j in range(3):box((0,0,.11+j*.632),(1.06,.572,.088),tan)
for j in range(12):
    box(((j-5.5)*.07,0,.409),(.057,.464,.504-.024*(j%3)),[aqua,navy,wax,coral,teal][j%5])
for k in (-1,1):
    x=k*.211
    box((x,0,1.063),(.41,.1,.49),ivory if k==1 else peach)
    rod((x,-.052,1.079),(x,-.077,1.079),.193,ink)
    rod((x,-.078,1.079),(x,-.093,1.079),.072,coral if k==-1 else aqua)
pot(.228,0,1.42)
part('CabinVinyl').location=(3.65,0,0)

lathe((0,0,0),[(0,.34),(.114,.36),(.43,.29)],ocean,14)
for i in range(7):
    a=pi*i/3.5
    ball((.29*cos(a),.29*sin(a),.487),(.25,.25,.15),coral,9)
ball((0,0,.54),(.29,.29,.15),wax,12)
part('CabinPouf').location=(2.44,-2.46,0)

# Tabletop turntable on a little bench.
for k in (-1,1):
    for j in (-1,1):rod((k*.412,j*.295,.01),(k*.35,j*.22,.68),.044,wood)
box((0,0,.637),(1.04,.724,.129),tan)
box((0,0,.777),(.956,.66,.17),ocean)
for j,(r,c) in enumerate(((.29,ink),(.24,navy),(.21,ink),(.09,coral),(.025,ivory))):
    lathe((-.111,0,.861+j*.011),[(0,r),(.016,r)],c,24)
rod((.312,.219,.888),(.125,-.108,.932),.023,gold)
for k in range(3):box((.252+.076*k,-.22,.875),(.049,.061,.027),ivory if k else wax)
part('CabinDeck').location=(-2.44,-2.46,0)

# The source scene and its illustration include the level III equipment.
# The game instantiates these same meshes separately according to purchases.
gear=['LaptopDesk','Nearfields','WideDisplay','SoundCard','Subwoofer','StudioTower','RackPreamp']
with bpy.data.libraries.load(str(src/'Workshop.blend')) as (library,local):
    local.meshes=gear.copy()
for mesh in local.meshes:
    unit=bpy.data.objects.new(mesh.name,mesh)
    scene.collection.objects.link(unit)
    unit.location=(0,2.38,0)
    unit.scale=(1.52,)*3
for name,angle in [('CabinChair',math.radians(65)),('CabinVinyl',math.radians(-65)),('CabinDeck',pi),('CabinMic',.31)]:
    bpy.data.objects[name].rotation_euler.z=angle
bpy.data.objects['CabinMic'].scale=(1.12,)*3
bpy.ops.object.camera_add(location=(0,-14,11.93))
scene.camera=cam=bpy.context.object
cam.rotation_euler=(Vector((0,0,1.38))-cam.location).to_track_quat('-Z','Y').to_euler()
cam.data.type='ORTHO'
cam.data.ortho_scale=13
bpy.ops.object.light_add(type='AREA',location=(-3,-3,8))
light=bpy.context.object
light.rotation_euler=(-light.location).to_track_quat('-Z','Y').to_euler()
light.data.energy=760
light.data.size=5
light.data.color=(1,.86,.72)
scene.render.resolution_x=960
scene.render.resolution_y=690
scene.cycles.samples=4
scene.cycles.use_denoising=True
scene.render.filepath=str(src/'Cabin.png')
bpy.ops.wm.save_as_mainfile(filepath=str(src/'Cabin.blend'))
import sys
if '--start' in sys.argv:
    for obj in scene.objects:
        if obj.type=='MESH' and obj.name not in ['CabinWall','CabinFloor','CabinMic']+gear[:4]:
            obj.hide_render=True
    scene.render.filepath=str(src/'Cabin-start.png')
bpy.ops.render.render(write_still=True)
