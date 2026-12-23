"""Blender 4.3. Workshop FBX parts in metres, -Y faces the player."""
from pathlib import Path
src=Path(__file__).resolve().parent
exec((src/'living.py').read_text(encoding='utf8').split('# Ground cover')[0])
bpy.context.preferences.filepaths.save_version=0
coral='FA6655'; ivory='FFE6AE'; tan='DA8641'; cedar='994932'; peach='FFB765'
navy='302947'; aqua='46E5E8'; blue='368DBD'; ocean='16777E'; sky='B6F9FF'
violet='9860CE'; mauve='E8ADEA'; ink='211B38'; wax='FFCE41'; white='FFFFEA'
def box(p,s,c,ang=0,axis='Y'):
    start=len(V)
    beam(0,0,-s[2]/2,*s,c)
    rot=Matrix.Rotation(ang,3,axis)
    for i in range(start,len(V)):V[i]=Vector(p)+rot@Vector(V[i])
def eye(x,y,z,r):
    ball((x,y,z),(r,.56*r,r*1.24),ink)
    ball((x-.26*r,y-.5*r,z+.42*r),(.29*r,.15*r,.3*r),white,7)
def sprout(p,s):
    for k in (-1,1):
        leaf_blade(p,k*1.6+1.6,s*.8,s*.8,s*.35,lime if k==1 else leaf)
def bulb(p,r):
    lathe(p,[(-r,.43*r),(0,r),(.86*r,.6*r)],wax,7)
    lathe(p,[(.8*r,.64*r),(1.2*r,.45*r)],cedar,8)
def pot(x,y,z):
    lathe((x,y,z),[(0,.11),(.19,.16),(.23,.17)],cream,8)
    for i in range(7):leaf_blade((x,y,z+.21),2.4*i,.19,.23+.08*(i%3),.085,leaf if i%2 else lime)
def screen(x,y,z,w,h):
    box((x,y,z),(w,.045,h),navy)
    box((x,y-.024,z),(w*.9,.008,h*.83),'174155')
    for i in range(16):
        amp=.09+.56*(.5+.5*cos(i*2.7))**2
        box((x+(i-7.5)*w*.052,y-.032,z),(w*.032,.012,amp*h),aqua if i%4 else wax)
def keys(x,y,z,w):
    for i in range(14):
        box((x+w*(i-6.5)/14,y,z),(w/15,.148,.025),cream)
        if i%7 not in (2,6):box((x+w*(i-6)/14,y+.026,z+.019),(w/25,.092,.02),ink)
def woofer(x,y,z,r):
    for a,b,c in [(0,r,ink),(.014,.83*r,gold),(.027,.43*r,navy)]:
        rod((x,y-a,z),(x,y-b*.08-a-.012,z),b,c)

# A cloth roof with two drapes and a scalloped edge.
for k in (-1,1):
    for j in (-1,1):
        x=k*.96;y=j*.68
        rod((x,y,0),(x*1.03,y,2.13),.052,cedar,.85)
        for z in (1.93,1.98):lathe((x*1.03,y,z),[(0,.079),(.045,.078)],ivory,9)
    rod((k*.99,-.81,1.95),(k*.99,.84,1.95),.038,tan)
    grass(k*.89,-.77,1)
def fold(i,j,d):
    x=i/5;y=j/4
    return (x*1.065,y*.88,1.88+.15*x*x-.14*y*y+.09*x*x*y*y+.013*cos(i*pi)+d)
for i in range(-5,5):
    for j in range(-4,4):
        col=coral if i%2 else ivory
        low=[fold(a,b,-.023) for a,b in [(i,j),(i+1,j),(i+1,j+1),(i,j+1)]]
        high=[(x,y,z+.03) for x,y,z in low]
        face(high,col);face(low[::-1],col)
        for edge,outer in enumerate((j==-4,i==4,j==3,i==-5)):
            if outer:
                n=(edge+1)%4
                face([low[edge],low[n],high[n],high[edge]],col)
    p=fold(i,-4,0);q=fold(i+1,-4,0)
    face([p,q,(q[0],-.9,q[2]-.083),((p[0]+q[0])/2,-.91,(q[2]+p[2])/2-.126),(p[0],-.9,p[2]-.083)],col)
    if i%2==0:bulb((p[0]+.12,-.79,p[2]-.18),.043)
for i in range(9):
    x=(i-4)*.23
    box((x,.68,1.30),(.23,.043,1.11+.17*x*x),coral if i%2 else ivory)
pot(-.79,-.56,.02)
save('Blanket')

# Modules share an origin so upgrades snap directly onto the writing desk.
for k in (-1,1):
    for j in (-1,1):box((k*.753,.24+j*.205,.4),(.095,.108,.8),cedar,k*.053)
    box((0,.24+k*.23,.696),(1.55,.064,.125),wood)
for j in range(3):box((0,.04+j*.205,.802),(1.81,.205,.087),tan if j==1 else peach)
box((0,.078,.868),(.51,.302,.042),'756B83')
screen(0,.222,1.047,.504,.326)
for i in range(4):box((0,i*.04+.047,.894),(.411,.025,.014),navy)
box((0,-.025,.895),(.135,.065,.012),ivory)
lathe((.357,.067,.842),[(0,.08),(.03,.07)],ink,12)
rod((.357,.067,.864),(.357,.067,1.105),.015,ink)
rod((.357,.126,1.11),(.357,.006,1.161),.05,navy)
ball((.357,.004,1.165),(.058,.059,.055),'827995')
for i in range(10):
    a=pi*i/10;b=pi*(i+1)/10
    rod((-.36+.1*cos(a),.04,.91+.13*sin(a)),(-.36+.1*cos(b),.04,.91+.13*sin(b)),.016,navy)
for x in (-.46,-.26):ball((x,.04,.913),(.044,.075,.075),ink)
lathe((0,-.458,.1),[(0,.191),(.072,.148),(.312,.062),(.347,.149)],cedar,10)
lathe((0,-.458,.44),[(0,.212),(.067,.233),(.115,.194)],tan,12)
save('LaptopDesk')
for x in (-.67,.67):
    box((x,.21,1.078),(.351,.303,.46),navy)
    box((x,.213,.87),(.37,.32,.05),cedar)
    woofer(x,.057,1.02,.133)
    rod((x,.063,1.222),(x,.044,1.222),.043,ink)
    bulb((x+.116,.047,1.24),.012)
save('Nearfields')
box((0,.427,1.094),(.061,.083,.46),ink)
screen(0,.395,1.445,.829,.403)
save('WideDisplay')
box((-.384,-.022,.795),(.378,.218,.133),ocean)
for i in range(4):
    x=-.505+i*.078
    rod((x,-.127,.795),(x,-.155,.795),.028,cream if i==0 else ink)
save('SoundCard')
box((-.49,.17,.385),(.408,.406,.536),navy)
woofer(-.49,-.031,.382,.181)
save('Subwoofer')
box((.5,.18,.391),(.32,.44,.556),navy)
for z in (.264,.51):
    rod((.5,-.046,z),(.5,-.066,z),.106,aqua)
    rod((.5,-.066,z),(.5,-.078,z),.079,ocean)
save('StudioTower')
for i in range(2):
    box((.438,-.013,.765-.075*i),(.49,.211,.072),navy)
    for j in range(6):rod((.274+j*.064,-.12,.765-.075*i),(.274+j*.064,-.143,.765-.075*i),.019,coral if j%2 else gold)
save('RackPreamp')
for i in range(4):
    box((.94,-.13,.089+i*.15),(.177,1.325,.135),tan if i%2 else wood)
for y in (-.52,.23):box((.94,y,.341),(.2,.05,.635),ivory)
save('LumberStack')

# Open-front cedar recording room, stained-glass side windows, shingled gable.
for i in range(11):
    box(((i-5)*.198,0,.043),(.194,1.956,.095),peach if i%2 else tan)
    box(((i-5)*.198,.907,1.039),(.199,.103,2.014),wood if i%2 else cedar)
box((0,-.48,.104),(1.334,.884,.024),coral)
for k in (-1,1):
    box((k*.584,-.48,.119),(.029,.796,.01),ivory)
    box((0,-.48+k*.356,.119),(1.163,.025,.01),ivory)
    for j in (-1,1):
        box((k*1.042,j*.91,1.03),(.137,.134,2.06),cedar)
        box((k*.159,-.501+j*.149,.122),(.436,.052,.009),ivory,k*j*.73,'Z')
    for j in range(9):
        x=k*1.046;y=(j-4)*.2
        box((x,y,.418),(.106,.204,.701),wood if j%2 else tan)
        box((x,y,1.799),(.106,.204,.494),wood if j%2 else tan)
        if abs(j-4)>2:box((x,y,1.169),(.106,.204,.851),wood)
        else:box((x,y,1.169),(.054,.202,.832),'FFD86D')
    for y in (-.5,0,.5):box((k*1.048,y,1.17),(.134,.068,.919),cedar)
    for z in (.761,1.171,1.571):box((k*1.048,0,z),(.141,1.09,.075),cedar)
    for j in range(5):
        h=.786+j*.234
        box((k*.666,.792,h),(.461,.143,.208),navy if j%2 else ocean)
    for j in range(5):
        x=(j+.52)*.236
        for n in range(6):
            box((k*x,.896-n*.359,2.697-x*.566-j*.012),(.334,.35,.103),[ocean,mint,'268B87'][(j+n)%3],k*.52)
    for y in (-1.03,.96):
        box((k*.575,y,2.335),(1.432,.139,.142),cedar,k*.55)
    bulb((k*.731,-.775,1.817),.097)
    rod((k*.731,-.775,1.822),(k*.731,-.775,2.212),.012,ink)
for y in (-.949,.922):
    for i in range(11):
        x=(i-5)*.19
        box((x,y,2.01+(1-abs(x))*.294),(.19,.085,.625*(1-abs(x))),wood if i%2 else tan)
    box((0,y,2.034),(2.24,.15,.13),cedar)
box((0,0,2.739),(.157,2.183,.126),mint)
for x in (-.119,.119):
    rod((x,-1.053,2.204),(x,-1.053,2.445+x*.18),.021,wax)
    ball((x-.044,-1.059,2.21),(.075,.035,.056),gold)
box((0,-1.05,2.43),(.266,.05,.065),wax,.176)
pot(-.84,-.743,.091)
box((.83,-.565,.646),(.245,.681,.094),navy)
a=len(V);keys(0,0,0,.617)
for i in range(a,len(V)):V[i]=Vector((.825,-.56,.701))+Matrix.Rotation(pi/2,3,'Z')@Vector(V[i])
for j in (-1,1):rod((.833,-.57+j*.212,.599),(.833,-.57-j*.222,.096),.025,ink)
save('StudioCabin')

# Six placeable ornaments.
lathe((0,0,0),[(0,.39),(.102,.38),(.142,.259),(.5,.121),(.594,.239),(.802,.488),(.883,.484),(.843,.389),(.682,.29)],lambda i,j:ivory if j<5 or i%2 else mint,16)
lathe((0,0,.796),[(0,.378),(.04,.398)],aqua,16)
for k in (-1,1):
    grass(k*.33,-.231,1)
    daisy(k*.295,-.357,.249,.075,coral)
ball((0,.317,.979),(.142,.129,.15),cream)
ball((.073,.272,1.091),(.093,.093,.092),ivory)
rod((.091,.211,1.095),(.13,.113,1.051),.045,sun,.15)
save('BirdBath')
def hanger():
    box((.338,0,.066),(.442,.442,.132),cedar)
    box((.338,0,.889),(.14,.14,1.747),tan)
    box((0,0,1.524),(1.028,.138,.135),cedar)
    box((.241,0,1.4),(.351,.084,.093),wood,-.743)
    grass(.292,-.163,1.16)
hanger()
for k in (-1,1):rod((-.186+k*.284,0,1.282),(-.186,0,1.512),.012,ivory)
box((-.186,0,1.255),(.665,.146,.069),tan)
for j in range(5):
    x=-.432+j*.126
    rod((x,0,1.3),(x,0,1.123),.013,ivory)
    rod((x,0,1.129),(x,0,.711-.094*(2-abs(j-2))),.046,gold)
rod((-.18,0,.367),(-.18,0,.565),.015,cream)
pebble((-.18,0,.31),(.079,.039,.127),coral)
save('ReedChime')
for k in (-1,1):
    for j in (-1,1):box((k*.275,j*.241,.228),(.096,.097,.456),cedar)
    box((k*.205,0,1.122),(.531,.799,.109),wood,k*.56)
box((0,0,.394),(.82,.758,.095),cedar)
for i in range(4):box((0,0,.518+i*.134),(.696,.623,.131),gold if i%2 else peach)
for i in range(4):box((0,0,1.002+i*.067),(.681-i*.191,.612,.07),tan)
rod((0,-.303,.711),(0,-.338,.711),.102,ink)
box((0,-.371,.568),(.393,.21,.045),tan)
grass(-.291,-.235,1.13)
save('HoneyHive')
for j in range(3):box((0,0,.082+.138*j),(1.17,.532,.131),wood if j%2 else tan)
box((0,0,.413),(1.071,.462,.056),cedar)
for i in range(9):
    x=(i-4)*.117;y=.111*(-1)**i
    daisy(x,y,.596+.116*(i%3),.084,cream if i%3 else wax)
    for k in (-1,1):leaf_blade((x,y,.43),k*1.453,.238,.163,.085,leaf if i%2 else lime)
save('DaisyBox')
hanger()
rod((-.196,0,1.272),(-.196,0,1.534),.025,navy)
lathe((-.196,0,0),[(.739,.103),(.806,.238),(.863,.191)],navy,6)
lathe((-.196,0,0),[(.84,.167),(1.204,.222)],wax,6)
lathe((-.196,0,0),[(1.197,.289),(1.256,.246),(1.391,.075)],navy,6)
for i in range(6):
    x=cos(pi*i/3);y=sin(pi*i/3)
    rod((-.196+.168*x,.168*y,.826),(-.196+.224*x,.224*y,1.215),.015,cedar)
save('GlowPost')
box((0,0,.432),(.171,.172,.84),cedar)
box((0,0,.824),(.68,.772,.095),tan)
box((0,0,1.032),(.568,.727,.331),coral)
rod((0,-.36,1.174),(0,.361,1.174),.282,coral)
box((0,-.373,1.142),(.39,.052,.059),ink)
box((0,-.384,.98),(.243,.042,.062),ivory)
rod((.293,-.194,1.011),(.293,-.194,1.566),.024,gold)
box((.315,-.194,1.514),(.04,.225,.147),wax)
grass(-.153,-.137,1.15);daisy(.14,-.132,.233,.119,gold)
save('PostBox')

# Musical crops. The separate fruit is supplied by the existing grade renderer.
for i in range(9):
    a=2.4*i
    leaf_blade((0,0,.025),a,.53,.27+.1*(i%3),.136,leaf if i%2 else lime)
    if i%2==0:
        x=.313*cos(a);y=.329*sin(a);z=.52+.202*(i%3)
        rod((0,0,.08),(x,y,z),.023,leaf)
        for k in range(5):
            angle=2*pi*k/5
            ball((x+.107*cos(angle),y+.107*sin(angle),z),(.104,.105,.097),coral if k%2 else 'EA3752',7)
        lathe((x,y,z),[(0,.083),(.143,.113),(.171,.08)],ink,8)
        lathe((x,y,z+.167),[(0,.076),(.067,.041)],gold,8)
save('PoppyShaker')
for i in range(11):
    x=(i-5)*.084;z=.396+.641*(1-abs(x)*1.9)
    box((x,0,z/2),(.065,.134,z),mint if i%2 else teal)
    box((x,-.078,z-.043),(.073,.073,.118),ivory)
    for k in (-1,1):leaf_blade((x,0,.05),k*1.371,.395,z*.57,.105,lime if i%2 else leaf)
save('MintKeys')
for j in range(4):
    for k in range(8):
        a=k*pi/4+.391*j
        leaf_blade((0,0,.073+j*.089),a,.773-j*.161,.135+j*.147,.226-.033*j,[teal,pink,mauve,cream][j])
lathe((0,0,.49),[(0,.123),(.33,.102),(.413,.151)],wax,10)
save('EchoLotus')
for j in range(3):
    p=(0,0,.04)
    for k in range(1,11):
        a=k*.621+j*2.094
        q=(.268*cos(a),.268*sin(a),.132*k)
        rod(p,q,.036,teal,.81)
        if k%2:leaf_blade(q,a,.292,.191,.103,leaf if j%2 else mint)
        if k in (6,10):
            ball(q,(.146,.146,.173),violet,8)
            lathe(q,[(.083,.141),(.128,.093)],cream,8)
            pebble((q[0],q[1],q[2]+.197),(.07,.07,.111),sky)
        p=q
save('MoonVine')

# Tiny hovering helpers. The origin is at the centre of mass.
lathe((0,0,0),[(-.307,.109),(-.209,.271),(-.075,.353),(.095,.314),(.283,.177),(.414,.02)],aqua,14)
for k in (-1,1):
    eye(k*.137,-.296,-.006,.061)
    pebble((k*.33,-.046,-.131),(.131,.091,.092),blue)
    ball((k*.206,-.241,-.095),(.046,.025,.026),pink,8)
sprout((0,0,.383),.259)
ball((-.122,-.206,.183),(.048,.025,.071),sky,8)
save('DripSprite')
ball((0,0,0),(.32,.357,.277),wax,14)
for y in (.022,.179):
    r=.321 if y<.1 else .27
    rod((0,y-.044,0),(0,y+.045,0),r,cedar,.913)
rod((0,.25,0),(0,.471,-.044),.126,navy,.01)
for k in (-1,1):
    eye(k*.122,-.315,0,.061)
    ball((k*.279,.188,.166),(.18,.091,.212),sky,9)
    ball((k*.306,.168,-.017),(.142,.092,.102),cream,9)
lathe((0,0,.18),[(0,.388),(.041,.407),(.073,.251),(.191,.197),(.23,.116)],peach,14)
lathe((0,0,.245),[(0,.259),(.053,.229)],coral,14)
for j in range(5):pebble((.154+.062*cos(j*1.257),-.214,.286+.059*sin(j*1.257)),(.049,.029,.048),cream)
save('BeeSprite')
ball((0,0,0),(.366,.302,.355),violet,14)
ball((0,-.118,-.109),(.258,.191,.207),mauve)
for k in (-1,1):
    ball((k*.124,-.226,.07),(.165,.088,.167),ivory)
    eye(k*.134,-.305,.084,.075)
    pebble((k*.32,-.047,-.066),(.119,.164,.149),violet)
    leaf_blade((k*.103,0,.26),1.571*(1-k),.204,.207,.107,lime)
rod((0,-.31,.027),(0,-.389,-.05),.064,gold,.12)
box((0,-.289,-.161),(.581,.028,.046),cedar,-.436)
box((-.179,-.327,-.231),(.244,.093,.181),tan,.211)
box((-.179,-.383,-.208),(.189,.016,.093),ivory,.211)
pebble((-.174,-.395,-.213),(.027,.017,.024),coral)
save('OwlSprite')
box((0,0,0),(.406,.046,.428),ivory)
for k in (-1,1):rod((-.264,0,k*.207),(.264,0,k*.207),.045,peach)
for i in range(3):box((0,-.027,.1-.052*i),(.326-.036*i,.011,.018),tan)
rod((0,-.024,-.092),(0,-.061,-.092),.068,coral)
save('RecipeScroll')

decor=['BirdBath','ReedChime','HoneyHive','DaisyBox','GlowPost','PostBox']
plants=['PoppyShaker','MintKeys','EchoLotus','MoonVine']
spirits=['DripSprite','BeeSprite','OwlSprite']
starter=['Blanket','LaptopDesk']
stage2=starter+['Nearfields','WideDisplay','SoundCard']
house=['StudioCabin']+stage2[1:]+['Subwoofer','StudioTower','RackPreamp']
icons=[[n] for n in decor+plants+spirits]+[starter,house,['RecipeScroll']]
meshes={o.name:o.data for o in scene.objects}
for o in list(scene.objects):bpy.data.objects.remove(o,do_unlink=True)
def place(name,mesh,p):
    o=bpy.data.objects.new(name,mesh);scene.collection.objects.link(o);o.location=p
    return o
def camera(scale):
    cam=place('Camera',bpy.data.cameras.new('Camera'),(6,-16,8))
    cam.rotation_euler=(-cam.location).to_track_quat('-Z','Y').to_euler()
    cam.data.type='ORTHO';cam.data.ortho_scale=scale;scene.camera=cam
    light=place('Morning',bpy.data.lights.new('Sun','SUN'),(-4,-6,9))
    light.rotation_euler=(-light.location).to_track_quat('-Z','Y').to_euler()
    light.data.energy=2.2
    return cam
for n,parts in enumerate([starter,stage2,house]):
    for name in parts:place(name,meshes[name],((n-1)*3.25,2.4,0))
for i,name in enumerate(decor):
    place(name,meshes[name],((i//2-1)*3.25+(i%2-.5)*1.46,0,0))
for i,name in enumerate(spirits):place(name,meshes[name],((i-1)*3.25,-.68,1.15))
for i,name in enumerate(plants+['RecipeScroll','LumberStack']):place(name,meshes[name],((i-2.5)*1.6,-2.14,.4 if i==4 else 0))
cam=camera(11.9)
cam.location.z+=.88
scene.render.resolution_y=900
scene.world.color=(.64,.69,.78)
bpy.ops.wm.save_as_mainfile(filepath=str(src/'Workshop.blend'))

# One small transparent icon sheet rendered directly in Blender.
for o in list(scene.objects):
    if o.type=='MESH':bpy.data.objects.remove(o,do_unlink=True)
cam.data.ortho_scale=8
rot=cam.rotation_euler.to_matrix()
for i,names in enumerate(icons):
    pts=[rot.transposed()@v.co for name in names for v in meshes[name].vertices]
    low=Vector(tuple(map(min,zip(*pts))));high=Vector(tuple(map(max,zip(*pts))))
    scale=1.79/max((high-low).xy)
    center=Vector((2*(i%4)-3,3-2*(i//4),0))-(low+high)*(.5*scale)
    for name in names:
        o=place(name,meshes[name],rot@center+Vector((0,0,.88)))
        o.scale=(scale,)*3;o.visible_shadow=False
scene.render.resolution_x=scene.render.resolution_y=640
scene.render.film_transparent=True
scene.render.image_settings.color_mode='RGBA'
scene.cycles.samples=24
scene.cycles.max_bounces=0
scene.cycles.use_denoising=True
scene.render.filepath=str(dest/'WorkshopIcons.png')
bpy.ops.render.render(write_still=True)
