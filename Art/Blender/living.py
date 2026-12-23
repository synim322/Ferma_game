"""Blender 4.3 --background --factory-startup --python living.py"""
from pathlib import Path
src=Path(__file__).resolve().parent
# Reuse the island palette, mesh and FBX helpers, without exporting prior assets.
exec((src/'nursery.py').read_text(encoding='utf8').split('# Pivot at the hips')[0])

def pebble(p,s,c):
    start=len(V)
    lathe((0,0,0),[(-1,.22),(-.42,.91),(.25,1),(.81,.66),(1,.19)],c,8)
    for i in range(start,len(V)):
        V[i]=tuple(p[j]+s[j]*V[i][j] for j in range(3))

def leaf_blade(p,a,length,h,width,c):
    def point(t,w,z):
        return (p[0]+length*t*cos(a)-width*w*sin(a),
                p[1]+length*t*sin(a)+width*w*cos(a),p[2]+h*z)
    root=point(0,0,0)
    tip=point(1,0,1)
    left,right=point(.48,1,.65),point(.48,-1,.65)
    for height in (.91,.55):
        mid=point(.48,0,height)
        for u,v in ((root,left),(left,tip),(tip,right),(right,root)):
            face([u,v,mid],c)

def grass(x,y,s):
    for j in range(5):
        leaf_blade((x,y,0),j*2.4,.19*s,(.16+.06*(j%3))*s,.065*s,leaf if j%2 else lime)

def daisy(x,y,z,s,c):
    rod((x,y,0),(x,y,z),.014,leaf)
    for i in range(5):
        a=i*pi*.4
        lathe((x+cos(a)*s,y+sin(a)*s,z),[(0,.55*s),(.33*s,.86*s),(.54*s,.53*s)],c,6)
    lathe((x,y,z),[(0,.7*s),(.8*s,.47*s)],gold,7)

# Ground cover, one small patch per free cell at most.
for b,name in enumerate(('DuneFan','PrismFern','PinkSorrel','DaisyPatch')):
    grass(0,0,1.05)
    if b==0:
        for i in range(6):
            leaf_blade((.08,0,0),i*2.4,.35,.29+.11*(i%3),.12,[mint,leaf][i%2])
        pebble((-.22,-.13,.07),(.17,.13,.11),'FFCE8F')
    elif b==1:
        for i in range(7):
            leaf_blade((0,0,0),i*2.4,.31,.16+.14*(i%3),.096,['76DCDD','A597FF'][i%2])
    else:
        grass(.23,.05,.67)
        for i in range(3):
            daisy(.18*cos(2.1*i),.18*sin(2.1*i),.23+i*.055,.057+i*.009,pink if b==2 else cream)
    save(name)

# Four silhouettes. Keep roots within a single cell.
for b,name in enumerate(('CocoPalm','AmethystTree','CloudCherry','ChorusBells')):
    grass(.16,-.1,1.25)
    if b==0:
        for i in range(7):
            rod((.011*i*i,0,i*.3),(.011*(i+1)**2,0,(i+1)*.3),.18-i*.009,bark if i%2 else 'BD7650',.85)
        for j in range(10):
            a=j*2.4
            leaf_blade((.53,0,2.1),a,1.04 if j%2 else .8,-.52 if j%2 else .55,.235,leaf if j%2 else lime)
        for j in range(3):
            pebble((.53+.16*cos(j*2.1),.16*sin(j*2.1),1.96),(.16,.16,.19),gold)
    elif b in (1,2):
        trunk=cream if b==1 else bark
        lathe((0,0,0),[(0,.35),(.21,.21),(1.2,.15),(2,.07)],trunk,8)
        for i in range(4):
            a=i*2*pi/3
            x,y,z=(.59*cos(a),.59*sin(a),1.52+.16*i) if i<3 else (0,0,2.16)
            rod((0,0,.7+.13*i),(x,y,z),.123,trunk,.64)
            if b==1:
                for j in (-1,0,1):
                    lathe((x+.18*j,y,z-.1),[(0,.11),(.34,.26),(.54,.18),(.94-.28*abs(j),.01)],
                          ['BC92F9','F3BDFF','9381EF'][j+1],5,-.51*j)
            else:
                pebble((x,y,z+.21),(.79,.74,.62),['FE95AC','FFB0BD'][i%2])
                for j in range(4):
                    blossom(x+.53*cos(j*1.6),y+.52*sin(j*1.6),z+.61,.094)
    else:
        for i in range(6):
            leaf_blade((0,0,0),i*2.4,.51,.36+.14*(i%3),.14,leaf if i%2 else lime)
        for i in (-1,0,1):
            x=.38*i
            z=1.46-.31*abs(i)
            rod((0,0,0),(x,0,z),.041,leaf,.8)
            rod((x,0,z),(x,-.21,z-.09),.033,leaf)
            lathe((x,-.21,z),[(-.41,.2),(-.33,.16),(-.15,.132),(-.08,.04)],(pink,gold,'CCA6FF')[i+1],10)
            pebble((x,-.21,z-.44),(.07,.07,.07),gold)
    save(name)

# Wing pivots at the thorax, animated separately in Unity.
for butterfly in (True,False):
    if butterfly:
        pebble((.105,.056,0),(.103,.087,.022),gold)
        pebble((.074,-.063,0),(.077,.061,.018),pink)
        pebble((.14,.08,.019),(.031,.024,.009),cream)
    else:
        leaf_blade((0,0,0),-.27,.46,.12,.105,'48537C')
    save('ButterWing' if butterfly else 'SwiftWing')
    if not butterfly:
        pebble((0,0,0),(.092,.226,.083),'48537C')
        pebble((0,.041,-.028),(.085,.18,.071),cream)
        for sign in (-1,1):
            leaf_blade((0,-.1,0),-pi/2+sign*.4,.26,.033,.049,'48537C')
        rod((0,.19,0),(0,.3,0),.043,gold,.04)
        save('SwiftBody')

# Cottage. Front faces Blender -Y.
beam(0,0,0,1.83,1.62,.24,bark)
beam(0,0,.21,1.76,1.58,1.12,cream)
for y in (-.79,.79):
    face([(-.88,y,1.33),(.88,y,1.33),(0,y,2.28)][::1 if y<0 else -1],cream)
for sign in (-1,1):
    for row in range(5):
        for j in range(5):
            start=len(V)
            beam(0,(j-2)*.389,0,.348,.383,.082,'EF7653' if (row+j)%3 else 'F78B5F')
            for k in range(start,len(V)):
                V[k]=Vector((sign*(.123+.215*row),0,2.26-.227*row))+Matrix.Rotation(sign*.814,3,'Y')@Vector(V[k])
    beam(.826*sign,0,.2,.11,1.66,1.15,wood)
    beam(.64*sign,-.855,.2,.44,.21,.23,wood)
    for j in (-1,0,1):
        daisy(.64*sign+.125*j,-.89,.51,.048,pink)
    beam(sign*.89,0,.6,.05,.66,.57,bark)
    beam(sign*.92,0,.65,.031,.55,.47,gold)
    beam(sign*.943,0,.65,.028,.05,.47,wood)
    beam(sign*.943,0,.856,.028,.55,.05,wood)
beam(0,0,2.304,.15,1.98,.11,wood)
beam(.52,.42,1.67,.32,.34,.68,wood)
beam(.52,.42,2.31,.39,.39,.13,cream)
for y,r,c in ((-.81,.39,bark),(-.85,.33,mint)):
    beam(0,y,.19,2*r,.07,.68,c)
    rod((0,y+.035,.87),(0,y-.035,.87),r,c)
for y,r,c in ((-.8,.236,wood),(-.85,.186,gold)):
    rod((0,y,1.687),(0,y-.06,1.687),r,c)
beam(0,-.915,1.48,.04,.021,.41,wood)
beam(0,-.915,1.67,.4,.021,.04,wood)
pebble((-.084,-.907,.657),(.08,.034,.065),gold)
beam(-.025,-.91,.65,.037,.04,.315,gold)
beam(.04,-.91,.905,.16,.04,.066,gold)
pebble((.233,-.917,.54),(.047,.05,.047),gold)
beam(0,-.971,0,.92,.4,.11,wood)
beam(0,-.91,.11,.81,.26,.106,'F1AA69')
save('SongCottage')

# Water runs along X. Adjacent edges share the same width and elevation.
for layer,(w,z,c) in enumerate(((.724,.013,'FFDC97'),(.622,.025,'51D4CD'),(.486,.031,'39BDC1'))):
    banks=[]
    for i in range(13):
        t=i*pi/6
        banks.append([(-1.2+.2*i,.09*sin(t)+s*(w+.04*sin(t*2)),z) for s in (-1,1)])
    for a,b in zip(banks,banks[1:]):
        face([a[0],b[0],b[1],a[1]],c)
for i in range(9):
    x=rng.uniform(-1,1)
    y=rng.uniform(-.42,.42)
    beam(x,y,.032,.16,.022,.005,'ADF5DF')
for sign in (-1,1):
    grass(sign*.91,sign*.77,.92)
    pebble((sign*.79,sign*.74,.053),(.17,.123,.11),'BD9A89')
    lathe((.92*sign,.28*sign,.037),[(0,.143),(.022,.14)],leaf,9)
    blossom(.92*sign,.28*sign,.066,.052)
save('RippleBrook')
for i in range(-5,6):
    y=i*.216
    beam(0,y,.246-.16*y*y,1.42,.208,.067,'E59258' if i%2 else 'F8B674')
for sign in (-1,1):
    x=.68*sign
    for i in (-1,0,1):
        beam(x,i*.984,.045,.127,.139,.69-.15*i*i,bark)
        lathe((x,i*.984,.724-.15*i*i),[(0,.126),(.065,.112),(.105,.066)],gold,8)
    for i in range(-4,4):
        y=i*.246
        rod((x,y,.665-.165*y*y),(x,y+.246,.665-.165*(y+.246)**2),.046,wood)
save('ArchedBridge')
bpy.ops.wm.save_as_mainfile(filepath=str(src/'Living.blend'))
