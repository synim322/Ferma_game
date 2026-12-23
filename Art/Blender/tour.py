"""Island Jam • 0.19. Blender 4.3, metres. See Tour-concept.png.
Stage deck at .65, front edge y=.55. Aircraft nose points to -Y.
"""
from pathlib import Path
src=Path(__file__).resolve().parent
exec((src/'nursery.py').read_text(encoding='utf8').split('# Pivot at the hips')[0])
bpy.context.preferences.filepaths.save_version=0
navy='283056'; orange='FF743D'; sea='1CA7AF'; ice='66F3FA'
violet='AE64FF'; plum='5C4489'; peach='FFB19D'; red='ED5147'
def disc(x,y,z,r,h,c,n=32):
    lathe((x,y,z),[(0,r),(.88*h,r),(h,.985*r)],c,n)
def save_part(name,x,y=0):
    finish(name,x)
    bpy.data.objects[name].location.y=y

# Twin-float island hopper with separate spinning propeller.
ball((0,0,.12),(.59,1.93,.62),sea,20)
ball((0,-.17,-.16),(.575,1.67,.43),orange,20)
ball((0,-.52,.48),(.51,.81,.41),navy,16)
for k in [-1,1]:
    for j in range(3):
        y=-.52+.44*j
        x=k*.55
        ball((x,y,.17),(.069,.175,.174),cream)
        ball((x+k*.02,y,.17),(.065,.13,.134),navy)
    beam(k*1.72,-.16,.65,2.77,.76,.14,cream)
    ball((k*3.1,-.16,.72),(.28,.38,.075),orange)
    rod((k*.46,-.25,-.13),(k*1.94,-.25,.7),.045,navy)
    for y in [-.79,.61]:
        rod((k*.36,y,-.28),(k*.73,y,-.92),.06,navy)
    ball((k*.73,-.17,-.96),(.22,1.38,.22),cream,16)
    ball((k*.73,-.23,-1.05),(.215,1.32,.16),sea)
    ball((k*.73,-1.42,-.95),(.168,.24,.14),orange)
ball((0,1.51,.27),(1.07,.42,.09),cream)
ball((0,1.56,.63),(.092,.36,.78),orange)
rod((0,-1.5,.1),(0,-1.95,.1),.43,cream,.74)
rod((0,-1.95,.1),(0,-2.05,.1),.32,navy,.88)
save_part('TourPlane',-13,-11)
for i in range(3):
    a=2*pi*i/3
    rod((0,0,0),(sin(a)*.94,0,cos(a)*.94),.085,orange,1.45)
    rod((sin(a)*.94,0,cos(a)*.94),(sin(a)*1.13,0,cos(a)*1.13),.125,cream,.68)
ball((0,-.04,0),(.21,.25,.21),gold)
save_part('TourProp',-13,-13.1)
for x,z,s in [(-1,0,.75),(0,.3,1),(.98,.06,.65),(.3,-.24,.6)]:
    ball((x,0,z),(s*1.27,s,s*.86),'FFF9EE')
save_part('TourCloud',-7,-11)

# Audience variants with rabbit, bear and cat silhouettes.
for i,(coat,fur) in enumerate([(sea,cream),(gold,bark),(orange,navy)]):
    ball((0,0,.34),(.31,.245,.31),coat,10)
    ball((0,0,.66),(.34,.266,.29),fur,10)
    for k in [-1,1]:
        ball((k*.2,0,.88),(.102 if i==0 else .13,.092,(.265,.125,.165)[i]),fur,8)
        ball((k*.11,-.246,.69),(.036,.024,.044),dark,8)
        ball((k*.14,-.056,.09),(.114,.162,.09),navy,8)
        ball((k*.295,0,.434),(.087,.113,.11),fur,8)
    ball((0,.24,.26),(.083,.084,.085),fur,8)
    save_part('TourFan'+str(i),i*1.1,-11)

def bulb(x,y,z,c=gold):
    rod((x,y,z+.21),(x,y,z),.045,navy)
    ball((x,y,z),(.14,.14,.18),c,8)

def arc(radius,height,y,thick,c,flowers=False):
    for i in range(19):
        t=i*pi/18
        p=(radius*cos(t),y,height+radius*sin(t))
        if i: rod(last,p,thick,c)
        last=p
        if flowers:
            ball(p,(.43,.37,.45),leaf if i%2 else teal,8)
            if i%3==0:
                x,_,z=p
                for j in range(5):
                    a=j*pi*.4
                    ball((x+.18*cos(a),y-.33,z+.18*sin(a)),(.148,.09,.148),pink,8)
                ball((x,y-.415,z),(.107,.067,.107),gold,8)
                bulb(x,y,z-.57)
    for k in [-1,1]:rod((k*radius,y,.64),(k*radius,y,height),thick,c)

def cottage(x,y,s):
    beam(x,y,-.3,1.7,1.5,s+.3,cream)
    for k in [-1,1]:
        for i in range(6):
            beam(x+k*(.08+i*.165),y,s+.64-.125*i,.22,1.88,.17,orange if i%2 else red)
    beam(x,y-.768,.0,.54,.04,1.07,teal)
    beam(x+.55,y-.768,.6,.35,.04,.45,gold)

def port():
    for j in range(26):
        y=j*.39-4.9
        beam(0,y,-.24,2*(32-y*y)**.5,.378,.24,wood if j%2 else 'D89460')
    for k in [-1,1]:
        for j in range(5):
            y=j*1.94-4.3
            x=k*((33-y*y)**.5-.14)
            disc(x,y,-1,.21,1.47,bark,10)
            disc(x,y,.28,.218,.1,cream,10)
        rod((k*3.16,2.3,.65),(k*3.16,2.3,4.21),.09,wood)
        ball((k*3.16,2.3,4.28),(.16,.16,.16),gold)
        for j in range(9):
            x=k*j*.35
            z=4.62-.65*sin(j*pi/9)-.055*j
            if j:
                face([a,b,(x,3.8,z+.22),(x,2.3,z)],red if k<0 else cream)
                rod(a,(x,2.3,z),.073,peach)
                if j%3==1:bulb(x,2.3,z-.26)
            a,b=(x,2.3,z),(x,3.8,z+.22)
    cottage(5,3.8,1.91);cottage(6.6,4.6,1.58);cottage(-5,3.9,1.4)
    for x,y in [(5.9,4),(-5,5)]:
        ball((x,y,-.69),(3,2.9,1.05),leaf)
    x,y=-4.5,6.1
    lathe((x,y,0),[(0,1.1),(1.3,1),(2.6,.88),(3.9,.76),(5.2,.65)],lambda i,j:cream if j%2 else red,16)
    disc(x,y,5.2,.98,.17,navy)
    disc(x,y,5.36,.62,.9,gold)
    for j in range(8):
        a=j*pi/4
        disc(x+.68*cos(a),y+.68*sin(a),5.36,.05,.92,navy,8)
    lathe((x,y,6.26),[(0,.89),(.12,.89),(.65,.12)],red)
    disc(x,y,6.9,.086,.36,navy)

def garden():
    disc(0,0,-1,6.35,.86,teal)
    disc(0,0,-.25,6.29,.25,leaf)
    arc(3.12,1.64,3.65,.21,teal,True)
    for k in [-1,1]:
        for j in range(3):
            x,y=k*(5.2-j*.74),.5+j*2.35
            z=2.86+j*1.11
            rod((x,y,-.2),(x,y,z),.23,bark,.51)
            for i in range(6):
                a=i*pi/3
                p=x+cos(a)*.92,y+sin(a)*.92,z+rng.random()*.99
                rod((x,y,z-1),p,.128,bark,.67)
                ball(p,(1.25,1.17,1.23),[pink,peach,'F87099'][i%3],10)
        for j in range(24):
            a=j*pi/24
            x,y=k*cos(a)*5.78,sin(a)*5.78*k
            ball((x,y,.14),(.64,.62,.51),teal if j%3 else lime,8)
            ball((x,y,.56),(.24,.22,.21),gold if j%3 else pink,8)

def city():
    for j in range(13):
        x=(j-6)*1.59
        y=5.9+(j%3)*1.3
        h=2.5+5.9*rng.random()
        c=navy if j%2 else plum
        beam(x,y,-1,1.51,1.51,h+1,c)
        beam(x,y,h,1.18,1.21,.63,c)
        beam(x,y,h+.63,.8,.8,.41,c)
        disc(x,y,h+1,.04,.58,gold,6)
        for a in range(3):
            for b in range(int(h*1.5)):
                if rng.random()<.66:beam(x+(a-1)*.39,y-.767,b*.62,.19,.04,.32,gold if j%2 else pink)
    for z,c,w in [(-1,navy,12),(-.37,ice,12.05),(-.25,plum,12)]:
        beam(0,0,z,w,10,.64 if z==-1 else (.12 if z<-.26 else .25),c)
    for j in range(3):
        arc(2.4+.54*j,1.52,3.83+j*.16,.272,navy)
        arc(2.4+.54*j,1.52,3.54+j*.16,.107,[ice,pink,violet][j])

for i,build in enumerate([port,garden,city]):
    build()
    trim=[gold,cream,ice][i]
    disc(0,2.52,0,3.33,.57,[bark,wood,navy][i])
    disc(0,2.52,.57,3.36,.08,trim)
    disc(0,2.52,.652,3.22,.014,[wood,peach,plum][i])
    for k in [-1,1]:
        beam(k*2.47,1.88,.665,.76,.65,1.46,navy)
        for z,r in [(1.07,.295),(1.74,.22)]:
            rod((k*2.47,1.57,z),(k*2.47,1.52,z),r,trim)
            rod((k*2.47,1.52,z),(k*2.47,1.49,z),r*.81,dark)
            ball((k*2.47,1.49,z),(.079,.05,.079),trim)
        for j in range(3):
            x,y=k*(4.7-.41*j),-.69-1.6*j
            disc(x,y,0,.25,.66,navy,8)
            disc(x,y,.66,.17,.48,trim,8)
            disc(x,y,1.14,.24,.09,navy,8)
    rod((0,.84,.665),(0,.84,1.78),.035,navy)
    disc(0,.84,.665,.23,.05,navy)
    ball((0,.84,1.8),(.087,.15,.087),navy)
    save_part(['TourPort','TourGarden','TourCity'][i],(i-1)*22)

for i,c in enumerate(['53CAD5','4CBAAC','323581']):
    disc(0,0,-1.7,48,.94,c,64)
    for j in range(260):
        a=rng.uniform(0,2*pi);d=rng.uniform(6.5,32)
        beam(cos(a)*d,sin(a)*d,-.765,rng.uniform(.25,1.18),.081,.018,[ice,cream,violet][i])
    save_part('TourSea'+str(i),(i-1)*104,64)
bpy.ops.wm.save_as_mainfile(filepath=str(src/'Tour.blend'))
