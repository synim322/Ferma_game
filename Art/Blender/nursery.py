"""Blender 4.3, background. Standalone FBX parts for Island Jam 0.12."""
from pathlib import Path
src=Path(__file__).resolve().parent
exec((src/'orchard.py').read_text(encoding='utf8').split('# One continuous beach')[0])
import random
rng=random.Random(12)
def save(name):
    finish(name,2.4*len(scene.objects))
def ball(p,s,c,n=12):
    start=len(V)
    lathe((0,0,0),[(sin(a*pi/10),cos(a*pi/10)) for a in range(-5,6,2)],c,n)
    for i in range(start,len(V)):
        V[i]=tuple(p[j]+s[j]*V[i][j] for j in range(3))
def rod(a,b,r,c,taper=1):
    v=Vector(b)-Vector(a)
    start=len(V)
    lathe((0,0,0),[(0,r),(v.length,r*taper)],c,10)
    q=v.to_track_quat('Z','Y')
    for i in range(start,len(V)):V[i]=Vector(a)+q@V[i]
leaf='8DBD46';lime='B9DE71';teal='25645B';bark='985134';sun='FFA233'
# Pivot at the hips. Blender -Y faces the camera in the source.
lathe((0,0,0),[(.19,.18),(.25,.33),(.4,.41),(.68,.35),(.95,.31),(1,.19)],'A5DB84',16)
ball((0,-.256,.765),(.256,.114,.187),cream,16)
for k in [-1,1]:
    ball((k*.094,-.364,.78),(.031,.024,.048),dark)
    ball((k*.164,-.341,.723),(.04,.018,.03),pink)
    ball((k*.102,-.385,.796),(.01,.008,.01),'FFFFFF',8)
for y in [-.355,.35]:
    rod((-.29,y,.69),(.273,y,.415),.038,bark)
beam(.21,-.37,.32,.32,.16,.22,bark)
beam(.21,-.41,.435,.346,.13,.107,'C46D39')
beam(.21,-.49,.405,.11,.025,.085,gold)
beam(.21,-.51,.425,.065,.01,.045,bark)
lathe((0,0,0),[(.91,.25),(.94,.54),(.99,.564),(1.2,.435),(1.34,.25),(1.38,.1)],lambda i,j:cream if j==0 else 'F78B31',20)
for j in range(7):
    a=j*2*pi/7
    r=.451 if j%2 else .355
    z=1.157 if j%2 else 1.24
    ball((r*cos(a),r*sin(a),z),(.094,.094,.069),cream)
for k in [-1,1]:
    lathe((0,0,1.35),[(0,.02),(.17,.11),(.26,.09),(.38,.003)],lime if k==1 else leaf,7,.8*k)
save('Pip')
ball((0,0,-.092),(.097,.104,.18),'A5DB84')
ball((0,0,-.212),(.101,.107,.081),lime)
save('PipHand')
rod((0,0,0),(0,0,-.143),.071,teal)
ball((0,-.045,-.16),(.119,.155,.095),'214E50')
save('PipBoot')
for x in [-.69,.69]:
    for y in [-.32,.32]:beam(x,y,0,.147,.147,.8,teal)
    beam(x,0,.65,.195,.91,.12,'36866D')
beam(0,0,.23,1.48,.13,.12,'36866D')
for j in range(4):
    beam(0,(j-1.5)*.255,.78,1.93,.246,.13,['FFBC6B','DA8041'][j%2])
    for k in [-1,1]:lathe((k*.69,(j-1.5)*.255,.91),[(0,.023),(.006,.023)],dark,8)
beam(.36,.08,.91,.18,.38,.17,bark)
rod((.35,.08,.99),(-.28,-.16,.94),.045,'AE6337')
save('CraftBench')
for y,z in [(-.153,.14),(.153,.14),(0,.372)]:
    rod((-.43,y,z),(.43,y,z),.15,bark)
    for k in [-1,1]:
        rod((.429*k,y,z),(.444*k,y,z),.118,'FFBD73')
        rod((.444*k,y,z),(.446*k,y,z),.073,'D98542')
for x in [-.085,.085]:
    for i in range(12):
        def loop(a):return (x,.298*cos(a),.266+.266*sin(a))
        rod(loop(i*pi/6),loop((i+1)*pi/6),.028,cream)
save('Timber')
lathe((0,0,0),[(0,.49),(.13,.41),(.49,.327),(.55,.35)],lambda i,j:bark if i%2 else 'B56733',10)
for h,r,c in [(0,.305,'E3A65E'),(.008,.231,'CB8143'),(.016,.201,'FFD380'),(.024,.135,'E69D4E'),(.032,.119,'FFD380')]:
    lathe((0,0,.549+h),[(0,r),(.009,r)],c,10)
for i in range(5):
    a=1.2566*i
    rod((.29*cos(a),.29*sin(a),.23),(.57*cos(a),.57*sin(a),.052),.148,bark,.42)
save('DriftStump')
for x,y,s in [(-.22,.04,.73),(.097,.107,1),(.29,-.084,.51),(-.02,-.18,.36)]:
    lathe((x,y,0),[(0,.15*s),(.12*s,.214*s),(.84*s,.16*s),(1.13*s,.006)],lambda i,j:('78CCDD','7080C3','B4F1F1','A58ADF')[(i+j)%4],6,x*1.41)
save('Quartz')
for x,y,s,c in [(0,.12,.39,'7485A5'),(.33,-.1,.23,'A2B9CE'),(-.25,-.2,.196,'97A6BD')]:
    lathe((x,y,0),[(0,s*.85),(.44*s,s),(1.12*s,s*.76),(1.46*s,s*.35)],c,7,.12)
    lathe((x,y,0),[(1.45*s,.36*s),(1.5*s,.29*s)],'D4EBF9',7,.12)
save('Pebbles')
rod((-.43,0,.042),(.35,0,.57),.048,bark)
beam(.35,0,.58,.122,.215,.084,gold)
lathe((.31,0,.535),[(-.31,.14),(-.145,.11),(0,.064)],'8394AA',7,-.51)
save('Hoe')
lathe((0,0,0),[(0,.214),(.045,.23),(.3,.21),(.34,.23),(.36,.2),(.36,.16),(.32,.155)],mint,14)
for i in range(10):
    def arc(a):return (.19*cos(a),0,.34+.21*sin(a))
    rod(arc(i*pi/10),arc((i+1)*pi/10),.026,teal)
rod((.15,0,.083),(.43,0,.32),.072,mint,.61)
rod((.41,0,.31),(.465,0,.36),.098,teal,1.18)
save('Can')
def leaves(z=0):
    for k in [-1,1]:
        lathe((0,0,z),[(0,.013),(.23,.105),(.45,.008)],leaf if k>0 else lime,7,1*k)
leaves(.11)
rod((0,0,.09),(0,0,.87),.06,leaf)
for i in range(9):
    a=2*pi*i/9
    rod((.215*cos(a),.215*sin(a),.76),(.35*cos(a),.35*sin(a),1),.124,gold if i%2 else sun)
lathe((0,0,.75),[(0,.212),(.19,.27),(.24,.225)],cream,16)
for k in [-1,1]:
    rod((0,0,.98),(k*.141,0,1.185),.019,bark)
    ball((k*.141,0,1.185),(.072,)*3,sun)
save('BeatBloom')
for x,s in [(-.09,1),(.34,.51)]:
    lathe((x,0,.1),[(z*s,r*s) for z,r in [(0,.147),(.21,.17),(.65,.088)]],cream)
    lathe((x,0,.1),[(z*s,r*s) for z,r in [(.51,.21),(.56,.44),(.65,.463),(.87,.309),(.976,.14)]],lambda i,j:['FFACBA','8853A8','B173D2','D28AF0'][j],16)
save('BassCap')
leaves(.09)
rod((0,0,.1),(-.127,0,.72),.117,bark,.7)
rod((-.127,0,.72),(.04,0,1.62),.09,bark,.54)
for j,(x,z) in enumerate([(-.45,1.1),(.42,1.32),(-.28,1.68)]):
    rod((0,0,z-.28),(x,0,z),.05,bark,.6)
    ball((x*.7,0,z+.045),(.191,.12,.093),leaf if j%2 else lime)
    lathe((x,0,z),[(-.39,.175),(-.32,.13),(-.16,.1),(-.11,.029)],'3CCABF',10)
    rod((x,0,z),(x,0,z-.14),.023,bark)
    ball((x,0,z-.39),(.072,)*3,gold)
save('ChimeTree')
leaves(.11)
for k in [-1,0,1]:
    h=.96-.25*abs(k)
    rod((0,0,.1),(.26*k,0,h),.034,leaf)
    lathe((.26*k,0,h),[(-.275,.171),(-.249,.14),(-.052,.102),(0,.037)],'FA89AF' if k else 'FF727B',10)
    ball((.26*k,0,h-.28),(.06,)*3,gold)
save('BellBush')
# Continuous land with concentric faceted transition bands, Blender X mirrored by FBX.
def outline(a):return 1+.055*cos(3*a)+.035*cos(7*a)-.025*cos(5*a)
def ring(size,z):
    return [(29*cos(a)*outline(a)*size,25*sin(a)*outline(a)*size,z) for a in [i*pi/96 for i in range(192)]]
outer=ring(1.055,-1.7)
face(outer[::-1],'C97759')
for s,z,c in [(1.055,-.72,'D48261'),(1.035,-.23,'F3B775'),(1,-.08,'FFE1A0'),(.992,0,'81C875')]:
    inner=ring(s,z)
    for i in range(192):face([outer[i-1],outer[i],inner[i],inner[i-1]],c)
    outer=inner
# UV and world-space masks match IslandLand.Biome. Blender -Y is north.
face(inner,'FDFEFC')
import numpy as np
N=1024
v=(np.arange(N,dtype=np.float32)+.5)*64/N-32
x,z=np.meshgrid(-v,-v-7)
def smooth(t):
    t=np.clip(.5+t/8,0,1)
    return (t*t*(3-2*t))[...,None]
def mix(a,b,t):return a+(b-a)*t
a=x+2.55*np.sin(.29*z)+1.2*np.sin(.57*z+.19*x)+.7*np.cos(.93*z)
b=-8-.43*np.abs(x)-z+2.3*np.sin(.33*x)+1.15*np.cos(.62*x+.18*z)
base=mix(np.array([141,210,131]),np.array([255,203,127]),smooth(-7.8-a))
base=mix(base,np.array([164,159,230]),smooth(a-7.8))
base=mix(base,np.array([238,188,77]),smooth(b))
grain=3*np.sin(x*1.1+z*.8)+2*np.sin(z*1.9-x*.5)+1.5*np.cos(x*3.1+z*2.7)
pixels=np.ones((N,N,4),dtype=np.float32)
pixels[:,:,:3]=np.clip((base+grain[...,None])/255,0,1)
atlas=bpy.data.images.new('BiomeWash',width=N,height=N)
atlas.pixels.foreach_set(pixels.ravel())
atlas.filepath_raw=str(dest/'BiomeWash.png')
atlas.file_format='PNG'
atlas.save()
for j in range(820):
    a=rng.random()*2*pi
    r=rng.random()**.5*.94*outline(a)
    x,y=29*r*cos(a),25*r*sin(a)
    s=rng.uniform(.06,.29)
    face([(x+s*cos(i*pi/4),y+s*.52*sin(i*pi/4),.003+j*.000005) for i in range(8)],rng.choice(['FFF2BA','FFF1D6','F5EDA9']))
save('FourWinds')
land=bpy.data.objects['FourWinds']
mesh=land.data
uv=mesh.uv_layers.new(name='BiomeUV')
for loop in mesh.loops:
    p=mesh.vertices[loop.vertex_index].co
    uv.data[loop.index].uv=(.5+p.x/64,.5+p.y/64)
offset=land.location.x
land.location.x=0
bpy.ops.export_scene.fbx(filepath=str(dest/'FourWinds.fbx'),use_selection=True,object_types={'MESH'},bake_anim=False,bake_space_transform=True,axis_forward='-Z',axis_up='Y')
land.location.x=offset
m=mat('FDFEFC')
m.use_nodes=True
tex=m.node_tree.nodes.new('ShaderNodeTexImage')
tex.image=atlas
m.node_tree.links.new(tex.outputs['Color'],m.node_tree.nodes.get('Principled BSDF').inputs['Base Color'])
atlas.pack()
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(src/'Nursery.blend'))
