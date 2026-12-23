"""Island Jam storage chest, Blender 4.3. Pivot at the base."""
from pathlib import Path
src=Path(__file__).resolve().parent
exec((src/'living.py').read_text(encoding='utf8').split('# Ground cover')[0])
oak='E98B39'; frame='99432B'; brass='F8AD31'; jade='158F87'
for s in (-1,1):
    for t in (-1,1):
        beam(s*.585,t*.34,0,.19,.17,.81,frame)
for j in range(3):beam(0,0,.184+j*.172,1.29,.82,.165,oak if j!=1 else 'FFAA4B')
for h in (.09,.68):
    beam(0,0,h,1.406,.91,.128,frame)
    for s in (-1,1):
        for t in (-1,1):
            beam(s*.616,t*.382,h-.006,.198,.18,.142,brass)
            pebble((s*.616,t*.481,h+.061),(.04,.023,.04),gold)
def arch(x,w,r,c):
    def point(dx,a):return (x+dx,r*cos(a),.806+.77*r*sin(a))
    for j in range(10):
        a,b=j*pi*.1,(j+1)*pi*.1
        face([point(-w,a),point(-w,b),point(w,b),point(w,a)],c if c!=mint or j%2 else '2CAEAA')
    for s in (-1,1):
        face([point(w*s,j*pi*.1) for j in range(11)][::s],jade if c==mint else brass)
    face([point(-w,pi),point(-w,0),point(w,0),point(w,pi)],c)
arch(0,.68,.433,mint)
for s in (-1,1):
    arch(.408*s,.077,.453,brass)
    for a in (.32,1,1.57,2.14,2.82):
        pebble((.408*s,.451*cos(a),.806+.347*sin(a)),(.04,.04,.04),gold)
    for j in range(12):
        def loop(a):return (.708*s,.126*cos(a),.45+.127*sin(a))
        rod(loop(j*pi/6),loop((j+1)*pi/6),.021,brass)
    beam(s*.687,0,.535,.104,.105,.094,brass)
rod((0,-.413,.51),(0,-.491,.51),.253,brass)
rod((0,-.486,.51),(0,-.51,.51),.212,teal)
beam(0,-.477,.713,.143,.123,.16,gold)
for x in (-.07,.099):
    beam(x,-.523,.444,.029,.035,.157,brass)
    pebble((x-.043,-.533,.435),(.064,.037,.052),gold)
beam(.014,-.523,.586,.196,.035,.053,gold)
save('SongChest')
scene.objects['SongChest'].location.x=0
bpy.ops.wm.save_as_mainfile(filepath=str(src/'Chest.blend'))
