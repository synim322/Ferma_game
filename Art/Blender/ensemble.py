"""Island Jam 0.14. Blender 4.3. All pivots in metres, Z up."""
from pathlib import Path
src=Path(__file__).resolve().parent
exec((src/'living.py').read_text(encoding='utf8').split('# Ground cover')[0])
red='EF5364'; blue='8379DF'; sky='80DDF0'; orange='ED8034'; ash='C8B2A7'
def rotate(start,p,a,axis='Y'):
    for i in range(start,len(V)):
        V[i]=Vector(p)+Matrix.Rotation(a,3,axis)@Vector(V[i])
def horn(p,size):
    start=len(V)
    lathe((0,0,0),[(0,.054),(.24,.083),(.43,.19),(.53,.34),(.57,.356),(.57,.316),(.49,.245),(.28,.067)],lambda i,j:gold if j<5 else orange,14)
    for i in range(start,len(V)):V[i]=Vector(V[i])*size
    rotate(start,p,1.08,'X')
def greens():
    for i in range(6):
        leaf_blade((0,0,.03),i*2.4,.51,.23+.14*(i%3),.12,lime if i%2 else leaf)
    daisy(-.34,-.16,.22,.075,cream)
# Four instruments sprout from the same low cluster of leaves.
greens()
for i in range(6):
    x=i*.14-.35
    h=.65+i*.093
    lathe((x,0,0),[(.23,.053),(h-.07,.067),(h,.076),(h,.049),(h-.058,.045)],lambda i,j:gold if j<3 else bark,9)
    lathe((x,0,.43+i*.048),[(0,.076),(.067,.076)],wood,9)
for i in (-1,1):
    rod((0,.1,0),(.46*i,.12,1),.027,mint)
    pebble((.46*i,.12,1),(.078,.08,.19),cream)
save('ReedFlute')
greens()
rod((0,0,0),(.06,.08,1.03),.058,leaf)
for i in range(11):
    start=len(V)
    a=i*2*pi/11
    leaf_blade((0,0,0),a,.53,.105,.115,orange if i%2 else gold)
    rotate(start,(.06,.08,1.03),1.08,'X')
horn((.06,.08,1.03),.94)
save('SunHorn')
greens()
for i in range(-2,3):
    x=.215*i
    h=1.38-.12*abs(i)
    rod((0,0,0),(x,0,h),.027,teal)
    for j in range(4):
        pebble((x+.056*(-1)**j,0,h-.065*j),(.072,.075,.106),blue if j%2 else 'B79BF4')
    if i%2==0:
        rod((x,0,h-.25),(x,-.26,h-.35),.021,mint)
        lathe((x,-.26,h-.35),[(-.48,.01),(-.39,.082),(-.09,.082),(-.055,.091),(0,.018)],lambda i,j:sky if j<2 else gold,6)
save('GlassLavender')
greens()
for s in (-1,1):
    h=.68+.09*s
    rod((0,0,0),(.32*s,0,h),.047,leaf)
    lathe((.32*s,0,h),[(-.23,.19),(-.11,.29),(.12,.31),(.16,.29),(.21,.28),(.232,.25)],lambda i,j:[red,pink,wood,gold,cream][j],14)
    for j in range(8):
        a=j*pi/4
        rod((.32*s+.21*cos(a),.21*sin(a),h-.195),(.32*s+.307*cos(a),.307*sin(a),h+.11),.014,wood)
    leaf_blade((0,.1,.79),s*1.17,.54,.52,.2,lime)
save('DrumSquash')

for i in range(-3,4):
    x=i*.35
    h=.83 if abs(i)==3 else .65
    beam(x,0,0,.185,.16,h,cream)
    lathe((x,0,h),[(0,.145),(.13,.018)],gold,4)
for h in (.18,.49):
    beam(0,-.106,h,2.38,.078,.115,'E79B62')
    for s in (-1,1):pebble((1.05*s,-.152,h+.06),(.038,.02,.038),wood)
save('PicketFence')

for s in (-1,1):
    beam(.92*s,0,0,.193,.24,1.69,wood)
    beam(.92*s,0,0,.34,.36,.25,ash)
    grass(s*.98,-.19,1)
    for j in range(4):leaf_blade((s*.92,0,.52+.29*j),j*2.5,.25,.25,.115,leaf)
for i in range(12):
    def arch(a):return (.92*cos(a),0,1.66+.78*sin(a))
    a=i*pi/12
    rod(arch(a),arch(a+pi/12),.122,bark)
    x,y,z=arch(a)
    pebble((x,0,z),(.202,.19,.175),leaf)
    start=len(V)
    blossom(0,0,0,.096)
    rotate(start,(x,-.153,z),pi/2,'X')
save('RoseGate')

for j in range(3):
    for i in range(12):
        start=len(V)
        beam(.61,0,j*.202,.217,.316,.196,ash if (i+j)%3 else 'E3CABA')
        rotate(start,(0,0,0),(i+.5*j)*pi/6,'Z')
lathe((0,0,0),[(.24,.52),(.28,.52)],mint,16)
for s in (-1,1):
    beam(s*.605,0,.44,.144,.146,1.11,wood)
    for j in range(3):
        start=len(V)
        beam(0,0,0,1.68,.37,.09,red if j%2 else 'E26C49')
        rotate(start,(0,s*(.14+.27*j),1.85-.18*j),-s*.58,'X')
rod((-.66,0,1.13),(.66,0,1.13),.064,bark)
rod((0,0,1.15),(0,0,.7),.018,gold)
lathe((0,0,.58),[(0,.123),(.19,.168),(.22,.176)],wood,12)
grass(-.43,-.62,1.15)
save('StoneWell')

lathe((0,0,0),[(0,.79),(.19,.77),(.22,.72),(1.72,.49),(1.76,.75),(1.9,.75),(2.65,.066)],lambda i,j:[ash,wood,cream,wood,red,'ED704E'][j],12)
pebble((0,0,2.66),(.115,.115,.115),gold)
beam(0,-.69,.06,.47,.128,.49,mint)
rod((0,-.69,.51),(0,-.758,.51),.235,mint)
pebble((.14,-.783,.3),(.04,.04,.04),gold)
for s in (-1,1):grass(.56*s,-.43,1.25)
save('WindTower')
for i in range(4):
    start=len(V)
    beam(.51,0,-.035,1.026,.081,.07,bark)
    beam(.693,0,.03,.655,.063,.234,cream)
    for x in (.384,.672,1.005):beam(x,0,.025,.044,.089,.256,wood)
    rotate(start,(0,0,0),.67+i*pi/2)
rod((0,.085,0),(0,-.14,0),.143,gold)
save('MillSails')

beam(0,0,0,.89,.56,1.37,mint)
for h,r in ((.465,.352),(1.075,.174)):
    for i,c in enumerate((gold,dark,'4C425C',gold)):
        rod((0,-.272-i*.039,h),(0,-.321-i*.039,h),r*(1,.91,.74,.27)[i],c)
for x in (-.39,.39):
    for h in (.01,1.25):beam(x,0,h,.133,.59,.12,gold)
save('BeatCabinet')
beam(0,0,0,1.05,.82,.52,wood)
for h in (.058,.48):beam(0,0,h,1.135,.91,.075,gold)
lathe((-.065,-.04,.55),[(0,.369),(.044,.369)],dark,20)
lathe((-.065,-.04,.59),[(0,.105),(.026,.11)],red,16)
rod((.22,.31,.51),(.22,.31,1.06),.068,orange)
horn((.22,.31,1.05),1.24)
rod((.43,.25,.58),(.175,-.096,.64),.034,gold)
save('Gramophone')

lathe((0,0,0),[(0,.994),(.14,1.03),(.194,1.075),(.211,1.074)],lambda i,j:wood if j==0 else 'F2AD6F',20)
for s in (-1,1):
    beam(.935*s,0,.19,.131,.15,1.89,bark)
    for h in (.21,1.75):beam(.935*s,0,h,.184,.198,.143,gold)
lathe((0,0,0),[(2,1.125),(2.165,1.125),(2.63,.085)],lambda i,j:cream if j==0 else (pink if i%2 else mint),16)
pebble((0,0,2.65),(.104,.104,.104),gold)
for i in range(-4,5):
    x=i*.19
    rod((x,-.41,2.02),(x,-.41,1.78+.29*x*x),.012,wood)
    pebble((x,-.41,1.78+.29*x*x),(.062,.062,.088),gold)
save('JamStage')
for i in range(4):
    a=pi*.5*i+.78
    rod((.387*cos(a),.387*sin(a),.021),(.28*cos(a),.28*sin(a),.56),.072,wood)
lathe((0,0,0),[(.48,.396),(.547,.431),(.58,.429),(.677,.393),(.701,.32)],lambda i,j:[wood,gold,red,pink][j],12)
save('VelvetStool')
bpy.ops.wm.save_as_mainfile(filepath=str(src/'Ensemble.blend'))
