"""Blender 4.3 • World-concept.png. Standalone FBX parts in metres, pivot at soil."""
from pathlib import Path
src=Path(__file__).resolve().parent
exec((src/'nursery.py').read_text(encoding='utf8').split('# Pivot at the hips')[0])
bpy.context.preferences.filepaths.save_version=0
aqua='29D4D0'; sea='126068'; plum='503484'; navy='202D58'; coral='F4563B'
brass='EA973F'; rose='FF509B'; pale='FFC0CE'; moss='58853D'

def petal(p,tip,width,c):
    a=Vector(p); d=Vector(tip)-a
    side=d.cross(Vector((0,0,1)))
    if side.length<.001: side=Vector((1,0,0))
    side.normalize()
    u=a+.43*d+Vector((0,0,width*.41))
    b=u-side*width; e=u+side*width
    m=u+Vector((0,0,width*.46))
    t=Vector(tip)
    for v in [(a,b,m),(b,t,m),(t,e,m),(e,a,m),(a,e,t),(t,b,a)]:face(v,c)
def foliage(colors):
    for j in range(10):
        a=j*2*pi/10
        r=.36 if j%2 else .28
        petal((0,0,.04),(r*cos(a),r*sin(a),.18 if j%2 else .35),.112,colors[j%len(colors)])
    lathe((0,0,0),[(0,.13),(.035,.18),(.072,.16)],sea,12)
def disc(p,r,h,c):
    lathe(p,[(0,r),(.86*h,r),(h,.94*r)],c,16)
def cherry(x,y,z,r):
    for j in range(5):
        a=j*2*pi/5
        ball((x+r*.71*cos(a),y,z+r*.71*sin(a)),(r*.58,r*.31,r*.58),pink if j%2 else pale,8)
    ball((x,y-r*.31,z),(.39*r,.31*r,.39*r),gold,8)
def jewels(x,y,z,r,c):
    for i in range(8):
        a=pi*i/4
        ball((x+r*cos(a),y+r*sin(a),z),(.015,.015,.019),c,6)

foliage([sea,mint,teal,'42B5AB'])
for x,z,s in [(-.242,.527,.74),(.235,.452,.74),(0,.72,1)]:
    y=-.03 if x else .05
    rod((0,0,.085),(x*.31,y,.33),.039,teal)
    rod((x*.31,y,.33),(x,y,z),.029,mint,.8)
    ball((x,y,z-.045),(.032,.032,.037),cream,8)
    lathe((x,y,z),[(0,.073*s),(.055*s,.138*s),(.154*s,.167*s)],
          lambda i,j:coral if i%3 else 'DC4730',14)
    disc((x,y,z+.142*s),.18*s,.039*s,brass)
    disc((x,y,z+.174*s),.157*s,.017*s,cream)
    jewels(x,y,z+.132*s,.166*s,gold)
finish("TideDrum",-1.15)

foliage([leaf,moss,lime,teal])
for i in range(7):
    t=i/7
    def p(t):return (-.105+.14*t-.07*sin(pi*t),.04,.17+.62*t)
    rod(p(t),p(t+1/7),.083,wood)
rod((-.08,.06,.27),(.177,.055,.72),.042,bark)
for z,x in [(.199,-.026),(.717,.068)]:
    beam(x,-.033,z,.34,.128,.057,brass)
    for j in range(-2,3):ball((x+j*.061,-.099,z+.027),(.017,.015,.017),gold,6)
for i in range(-2,3):
    rod((-.026+i*.061,-.11,.22),(.068+i*.061,-.11,.745),.007,cream)
for x,z,r in [(.112,.84,.107),(-.194,.671,.076),(.197,.387,.068),(.28,.792,.048)]:
    rod((-.07,.047,z-.16),(x,.005,z),.021,bark,.57)
    cherry(x,0,z,r)
finish("KotoBloom",0)

foliage([aqua,plum,navy,'886AEA',sea])
for j in range(-2,3):
    h=.76-.146*abs(j)
    x=.113*j
    lathe((x,0,.13),[(0,.049),(.16,.075),(h-.035,.063),(h,.04)],
          lambda i,k:[plum,'AF60FF',rose if i%2 else 'FF88C4',pale][k] if k!=1 else [rose,'EB42AE','AD48E7'][i%3],6)
for j in range(32):
    def orbit(i):return (.36*cos(i*pi/16),.32*sin(i*pi/16),.487+.04*sin(i*pi/16))
    rod(orbit(j),orbit(j+1),.012,aqua)
finish("NeonLotus",1.15)

# Separate banners and trophy appear as the player earns them.
for x in [-.73,.73]:
    beam(x,0,0,.096,.11,1.15,bark)
    disc((x,0,1.12),.074,.089,brass)
    ball((x,0,1.24),(.078,.078,.073),gold,8)
beam(0,0,.993,1.71,.135,.105,wood)
beam(0,0,.475,1.5,.082,.55,bark)
beam(0,0,.44,1.53,.1,.07,brass)
beam(0,-.224,0,1.55,.47,.128,wood)
beam(0,-.224,.111,1.63,.51,.049,brass)
for j in [-1,0,1]:
    lathe((.465*j,-.245,.15),[(0,.124),(.165,.185),(.186,.197)],sea,12)
    disc((.465*j,-.245,.309),.195,.044,gold)
    disc((.465*j,-.245,.352),.176,.009,dark)
finish("TourStand",0)
bpy.data.objects['TourStand'].location.y=1.42
for j,c in enumerate([mint,rose,plum]):
    beam(0,0,0,.372,.03,.451,c)
    beam(0,-.019,.386,.34,.026,.023,gold)
    if j==0:
        ball((0,-.044,.216),(.105,.042,.101),coral,8)
        beam(0,-.061,.274,.25,.062,.047,cream)
    elif j==1:cherry(0,-.034,.213,.096)
    else:
        for i in [-1,0,1]:beam(i*.083,-.044,.113,.055,.034,.22-.08*abs(i),aqua)
    name='TourPrint'+str(j)
    finish(name,(j-1)*.465)
    bpy.data.objects[name].location.yz=(1.34,.527)
disc((0,0,0),.165,.078,bark)
disc((0,0,.072),.139,.053,gold)
lathe((0,0,.116),[(0,.086),(.077,.031),(.128,.065),(.214,.142),(.289,.161)],brass,12)
disc((0,0,.389),.168,.034,gold)
ball((-.03,0,.47),(.074,.05,.058),gold,10)
rod((.018,0,.468),(.018,0,.629),.017,gold)
beam(.064,0,.583,.11,.027,.05,gold)
finish("TourPrize",0)
bpy.data.objects["TourPrize"].location.yz=(1.42,1.1)
bpy.ops.wm.save_as_mainfile(filepath=str(src/'World.blend'),compress=True)
