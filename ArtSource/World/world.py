"""Blender -b --factory-startup --python ArtSource/World/world.py -- Assets/OrbitalWorld/Models
Flight coordinates: +Y up, +Z forwards. UV.x selects chase lights, UV.y emission.
"""
import sys
from pathlib import Path
from math import sin, cos, tau
import bpy
import bmesh

out = Path(sys.argv[sys.argv.index("--") + 1])
out.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
ink, navy, slate, blue, trim, shell = "101E32", "203354", "405774", "507896", "93ABBA", "DFE4DE"
sea, rust, ochre, brass = "117889", "98402A", "E77021", "FFC05D"
ice, mint, gold, ember = "+BFF9FF", "+29EAF4", "+FFBB58", "+FF692C"
cold, warm = "*5DF8FF", "*FFAE46"
verts, faces, paints = [], [], []


def loft(sections, color):
    first = len(verts)
    n = len(sections[0])
    for k, ring in enumerate(sections):
        base = len(verts)
        verts.extend((x, z, y) for x, y, z in ring)
        if k:
            for i in range(n):
                a, b = base+i, base+(i+1) % n
                faces.append((a-n, b-n, b, a))
                paints.append(color)
    faces.extend((tuple(range(first, first+n)), tuple(reversed(range(base, base+n)))))
    paints.extend((color, color))


def face(w, h, cut):
    a, b = w/2, h/2
    r = min(cut, a*.94, b*.94)
    if not r:
        return [(-a, -b), (a, -b), (a, b), (-a, b)]
    return [(-a+r,-b), (a-r,-b), (a,-b+r), (a,b-r), (a-r,b), (-a+r,b), (-a,b-r), (-a,-b+r)]


def box(x, y, z, w, h, d, color, cut=0, angle=0):
    loft([[(x+u*cos(angle)-v*sin(angle), y+u*sin(angle)+v*cos(angle), t)
           for u, v in face(w, h, cut)] for t in (z-d/2, z+d/2)], color)


def stack(levels, color, cut=.6):
    loft([[(x+u, y, v) for u, v in face(w, d, cut)] for y, x, w, d in levels], color)


def band(y, w, d, h, color, x=0, cut=.6):
    stack([(y-h/2, x, w, d), (y+h/2, x, w, d)], color, cut)


def drum(levels, color, n=12):
    loft([[(r*cos(i*tau/n), y, r*sin(i*tau/n)) for i in range(n)] for y, r in levels], color)


def arc(start, end, r, outer, z, d, color, n=3):
    sections = []
    for i in range(n+1):
        a = start+(end-start)*i/n
        sections.append([(x*cos(a), x*sin(a), t) for x,t in
                         [(r,z), (outer,z), (outer,z+d), (r,z+d)]])
    loft(sections, color)


def export(name):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(verts, [], faces)
    mesh.update()
    mesh.color_attributes.new(name="Hull", type='BYTE_COLOR', domain='CORNER')
    uv = mesh.uv_layers.new(name="Glow")
    colors = mesh.color_attributes['Hull']
    for poly, paint in zip(mesh.polygons, paints, strict=True):
        rgb = tuple(x/255 for x in bytes.fromhex(paint[-6:]))
        for i in poly.loop_indices:
            colors.data[i].color_srgb = (*rgb, 1)
            uv.data[i].uv = (int(paint.startswith('*')), int(len(paint) == 7))
    bm = bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.export_scene.fbx(filepath=str(out/(name+'.fbx')), use_selection=True,
        axis_forward='-Z', axis_up='Y', bake_space_transform=True, colors_type='SRGB',
        use_triangles=True, bake_anim=False, add_leaf_bones=False)
    print(name, len(verts), "vertices")
    verts.clear()
    faces.clear()
    paints.clear()


# Slim harbour hotel. The two fins rise above the recessed glass crown.
stack([(-33,0,9,10), (-5,0,7.6,8), (9,0,7.6,8), (14,0,6,6)], navy, 1.5)
for i in range(10):
    y = -14+i*2.35
    band(y, 8.5, 8.9, 1.48, sea if i > 7 else blue, cut=1.8)
    band(y+.65, 8.62, 9.02, .22, trim, cut=1.8)
    for s in (-1, 1):
        for j in range(3):
            col = gold if (i+j*3) % 7 == 0 else "+528CAF" if (i+j) % 3 else mint
            box(4.27*s, y+.1, (j-1)*1.75, .09, .25, 1.36, col)
            box((j-1)*1.57, y+.1, 4.46*s, 1.22, .25, .09, col)
for s in (-1, 1):
    x = s*2.89
    stack([(-24,x,1.08,11), (8,x,1.08,10), (15+s*2,x,.82,5)], shell, .28)
    box(x, -1, -5.38, .32, 15, .55, navy)
    box(x, 4, -5.68, .18, 4, .11, mint)
for y, w, h, col in [(9,7.9,.55,ink), (9.5,7.4,.33,ice), (10.6,7,1.8,sea),
                     (11.7,6.6,.44,trim), (13,4,2,slate), (15,2,2,navy)]:
    band(y, w, w, h, col, cut=1.45)
box(.55, 17.4, 0, .14, 4, .14, trim)
box(.55, 19.5, 0, .17, .24, .17, gold)
export("TideTower")

# Flared cooling stacks with three hoops of radiant heat exchangers.
drum([(-36,6), (-8,5.6), (-3,3.8), (3,3.2), (7,4.6), (8,4.6)], slate)
for y, r, h, col in [(-9,6.2,3,navy), (-7,5.6,.4,ochre), (-4,4.6,.5,trim),
                      (5.4,4.5,1.4,ochre), (6.2,4.6,.18,gold), (7.5,5,1.6,shell),
                      (8.5,5.2,.6,ink), (8.83,4.6,.15,ember)]:
    drum([(y-h/2,r),(y+h/2,r)], col)
for i in range(12):
    a = tau*i/12
    x, z = cos(a)*4.18, sin(a)*4.18
    box(x, .32, z, .43, 9.8, .43, navy)
    box(x*1.04, .52, z*1.04, .28, 6.7, .28, brass)
for y in (-2.4, .1, 2.6):
    drum([(y-.45,4.1),(y-.25,4.62),(y+.12,4.62)], navy)
    drum([(y+.13,4.56),(y+.32,4.56)], warm)
export("Cooler")

# Crane head turns around a vertical spindle. The short end carries a counterweight.
drum([(0,1.6), (.42,1.6), (.72,1.24), (1.7,1.24)], navy)
drum([(.45,1.65), (.58,1.65)], gold)
box(1.33, 2.35, 0, 9.4, 1.05, 1.47, ochre, .25)
box(-2.51, 2.2, 0, 2.61, 2.04, 2.42, slate, .3)
box(0, 3.9, 0, 1.22, 3.3, 1.22, trim, .24)
box(0, 5.57, 0, .64, .21, .64, gold)
for s in (-1, 1):
    box(2.6, 4.04, .5*s, 5.8, .135, .12, shell, 0, -.41)
    box(3.35, 2.39, .75*s, 4.68, .55, .07, navy)
    for j in range(5):
        box(1.65+j*.84, 2.4, .8*s, .33, .54, .08, brass, 0, -.46)
    box(5.35, -.15, .46*s, .1, 4.1, .1, trim)
box(5.35, -2.35, 0, 1.52, .48, 1.42, ochre, .15)
box(5.35, -2.64, 0, .89, .14, .92, ice)
export("Crane")

# Dish, spun around the mast. The bowl opens to +Z.
drum([(0,.85),(.6,.81),(2.5,.39)], ink)
for i in range(12):
    a = tau*i/12
    loft([[(r*cos(b), 2.6+r*sin(b), z) for r,z in [(.22,-.25),(2.45,.64),(2.45,.85),(.22,.12)]]
          for b in (a+.012, a+.51)], shell if i % 4 else sea)
box(0, 2.6, .99, .15, .15, 2.45, navy)
box(0, 2.6, 2.14, .52, .52, .42, mint, .18)
export("Radar")

# A moving transfer car with a pressed shell, cab and two freight modules.
for i, col in enumerate((shell, ochre, sea)):
    x = (1-i)*3.95
    box(x, 0, 0, 3.7, 1.52, 1.83, col, .36)
    box(x, -.83, 0, 3.51, .27, 1.51, ink, .08)
    for s in (-1, 1):
        box(x, .27, s*.93, 3.13, .57, .08, navy, .15)
        for k in (-1, 0, 1):
            box(x+k, .29, s*.98, .81, .22, .04, ice if i == 0 else gold, .05)
box(0, -.22, 0, 11.6, .27, 1.31, navy)
box(5.85, .09, 0, .25, .4, 1.14, ice)
export("Shuttle")

# Transit span, local zero at the centre of the track. Supports outside the lane.
for s in (-1, 1):
    box(0, -.54, s*1.1, 39.9, .51, .42, shell, .1)
    box(0, -2.35, s*1.1, 39.9, .57, .51, slate, .14)
    for i in range(-9, 10):
        box(i*2, -1.42, 1.1*s, .33, 2.67, .38, ochre if i % 4 == 0 else trim, .03, (-1)**i*.84)
    box(0, -.53, s*1.35, 18, .16, .12, mint)
    box(0, -.44, s*.6, 40, .62, .31, ink)
    box(11.45*s, -12, 0, 3.28, 19.2, 3.4, navy, .45)
    box(11.45*s, -3, 0, 4.1, 2.05, 3.9, ochre, .33)
    box(11.45*s, -9.1, -1.74, 1.31, 10, .34, trim, .26)
    box(11.45*s, -7, -1.96, .34, 4.87, .15, ice)
    box(9.42*s, -3.76, 0, .73, 4, 2.71, blue, .14, -.71*s)
box(0, -.94, 0, 39.9, .42, 2.04, ink)
export("Skybridge")

# Twin pressure mains on one service tray. Repeats at ten-unit intervals.
for j, dy in enumerate((-.91, .91)):
    for z, d, r, col in [(0,9.98,.8,ochre if j else sea),(-3.9,.8,.99,ink),
                         (-3.92,.17,1.02,gold if j else mint),(1.6,.39,.9,trim)]:
        loft([[(r*cos(tau*i/10), dy+r*sin(tau*i/10), u) for i in range(10)]
              for u in (z-d/2,z+d/2)], col)
box(0, 0, 3.35, 2.13, 4.28, 1, slate, .47)
box(0, 0, 3.33, 2.17, 2.27, .48, navy)
box(0, 0, 3.31, 2.23, .91, .28, cold)
export("PressureLine")

# Valve housing and its plinth. The pipe enters from +Z.
box(0, -6.5, 0, 2.13, 11.6, 1.49, navy, .28)
box(0, -3.76, 0, 2.28, .61, 1.65, trim, .09)
box(0, 0, 0, 2.91, 4.77, 1.52, slate, .52)
box(0, 0, -.81, 2.59, 4.31, .29, ink, .43)
for y, col in ((-.91, sea), (.91, ochre)):
    box(0, y, -1.02, 1.84, 1.57, .22, col, .46)
    box(0, y, -1.17, 1.42, 1.12, .13, navy, .32)
    for i in (-1, 0, 1):
        box(0, y+i*.28, -1.26, .86, .115, .08, trim if i else cold)
for s in (-1, 1):
    box(1.48*s, 0, 0, .14, 2.8, .37, mint)
export("Valve")

# Segmented chamber, with windows between ribs and two separate lighting schemes.
for hot in (False, True):
    for i in range(12):
        a = i*tau/12
        arc(a, a+.5236, 7.72, 8.31, -5, .82, navy)
        arc(a+.006, a+.516, 7.54, 7.74, -5, .26, warm if hot else cold)
        arc(a+.019, a+.503, 7.83, 8.35, -4.18, 7.88, rust if hot else slate)
        arc(a+.073, a+.45, 7.73, 7.85, -3.72, 6.68, ink)
        if i % 3 != 1:
            for j in range(4):
                arc(a+.22, a+.303, 7.66, 7.75, -3.56+j*1.65, 1.24, warm if hot else cold)
        else:
            for j in range(6):
                arc(a+.107, a+.412, 7.58, 7.76, -3.45+j*1.03, .44, brass if hot else trim)
        arc(a-.025, a+.025, 7.31, 7.98, -5, 10, navy)
        arc(a-.011, a+.011, 7.24, 7.36, -4, 8, ember if hot else mint)
    export("AmberBore" if hot else "IceBore")

    # Rotating collar. Asymmetric index lines make motion readable at low speed.
    for i in range(8):
        a = tau*i/8
        arc(a, a+.7854, 6.94, 7.18, -.35, .7, ink, 5)
        arc(a+.015, a+.77, 6.67, 7.14, -.56, .42, ochre if hot else shell, 5)
        arc(a+.07, a+.712, 6.74, 7.05, -.59, .08, navy, 5)
        for j in range(1 if i % 2 else 4):
            arc(a+.12+j*.132, a+.185+j*.132, 6.76, 7.03, -.63, .05, gold if hot else ice, 1)
        if i % 2 == 0:
            arc(a+.27, a+.51, 6.42, 6.94, -.67, 1.3, rust if hot else sea)
            arc(a+.32, a+.46, 6.38, 6.5, -.69, 1.35, ember if hot else mint)
    export("AmberClutch" if hot else "IceClutch")

# Excavator flywheel viewed head-on at the edge of the canyon.
for i in range(12):
    a = tau*i/12
    arc(a, a+.5236, 2.8, 3.64, -.42, .84, navy)
    arc(a+.025, a+.47, 2.94, 3.51, -.51, .21, ochre)
    arc(a+.11, a+.27, 3.55, 4.14, -.6, 1.2, trim)
    if i % 2 == 0:
        box(1.7*cos(a), 1.7*sin(a), 0, 2.68, .47, .77, slate, .11, a)
        arc(a+.061, a+.42, 2.76, 2.9, -.6, 1.2, gold)
for r, d, col in [(1.13,1.62,ink),(.83,1.81,ochre),(.43,1.93,navy)]:
    loft([[(r*cos(i*tau/10),r*sin(i*tau/10),z) for i in range(10)]
          for z in (-d/2,d/2)], col)
export("Mill")

# The lift bridge's splayed pylons frame the first sight of the city.
for s in (-1, 1):
    stack([(-17,11*s,4,4),(-5,9*s,3,3),(7,9*s,2.4,2.4),(14,6*s,1.3,1.4)], slate)
    box(9*s,1,-1.6,.47,12,.24,cold)
    for y in (-7,6,9):
        box((8 if y == 9 else 9)*s,y,0,3.8,1.5,4,sea,.5)
        box((8 if y == 9 else 9)*s,y,-2.05,2,.22,.11,ice)
    for i in range(4):
        x = (7.2+i*.45)*s
        end = 7+4*i
        loft([[(x+u,y+v,z) for u,v in face(.15,.16,0)]
              for y,z in [(-5,-end),(11,0),(-5,end)]], trim)
box(0,-6,0,20,2,3,navy,.6)
box(0,12,0,13,1.5,2,shell,.4)
export("LiftPier")

# An orbital observatory. A narrow, dark waist and a cantilevered saucer.
drum([(-45,6),(-16,4),(-14,3),(3,3),(7,5),(9,2),(22,1)],navy)
for i in range(12):
    a = tau*i/12
    box(3*cos(a),-5,3*sin(a),.28,17,.28,mint if i%3==0 else blue)
for y,r,c in [(4,7,sea),(5,9,slate),(6,9,mint),(7,9,ink),(8,8,ice),(9,8,sea),(10,7,shell)]:
    drum([(y-.5,r-.6),(y,r),(y+.5,r)],c)
for i in range(3):
    band(12+i*2,5-i,5-i,.68,trim)
drum([(17,1.6),(21,1),(29,.16)],trim)
band(27,1,1,1,ice)
export("Observatory")

# A torn induction coil. Missing sectors expose the rib ends and copper bus bars.
for i in range(16):
    if i in (0,1,6,7,8,13):
        continue
    a = tau*i/16
    arc(a,a+.39,8,11,-1.6,3.2,navy)
    arc(a+.02,a+.365,8.35,10.8,-1.89,.34,rust if i%2 else slate)
    arc(a+.04,a+.35,8.5,9.8,-2,.15,ink)
    arc(a+.05,a+.32,8.7,8.95,-2.1,.14,warm)
    for j in range(3):
        arc(a-.03,a+.43,9.32+j*.54,9.53+j*.54,-2.14,.32,brass if j!=1 else ochre)
for start,end in ((-.09,.52),(2.62,3.18),(5.07,5.4)):
    arc(start,end,8.13,8.32,-1,.29,trim)
    arc(start,end-.14,9.14,9.39,.33,.41,ember)
export("Rupture")

# Inset stripes travel along the emergency passage. Keep red for incoming fire.
for s in (-1,1):
    box(s*8,0,0,2,13,2.8,ink,.7)
    box(s*8,0,-1.48,1.45,9,.25,rust,.26)
    for i in range(5):
        box(s*8,(i-2)*1.6,-1.66,1.26,.46,.18,warm,.05,s*.46)
    for h in (-1,1):
        box(s*6.9,h*5.7,0,5.4,1.44,3.1,ochre,.35,s*h*-.84)
        box(s*6.9,h*5.7,-1.61,4.7,.34,.18,gold,.1,s*h*-.84)
    box(0,s*7.4,0,13,1.42,2,navy,.36)
    box(0,s*7.4,-1.05,8,.35,.23,warm)
export("WarningRib")

# Turbine blades sweep around a clear axial shaft. Warden enters through this opening.
for i in range(18):
    a = tau*i/18
    arc(a,a+.35,12.4,13.3,-1,2,navy)
    arc(a+.02,a+.32,12.5,12.8,-1.2,.25,"+52AEB7")
    arc(a,a+.35,21,23,-.8,2,ink)
    arc(a+.03,a+.28,21.4,22.7,-1,.32,sea)
    def blade(r, offset, z):
        return (r*cos(a+offset),r*sin(a+offset),z)
    loft([[blade(r,angle,t) for r,angle in [(13,.01),(13,.21),(21.5,.46),(21.5,.39)]]
          for t in (-.64,.52)],blue if i%3 else trim)
    arc(a+.035,a+.17,13.7,14.4,-.79,.24,brass)
export("Turbine")

# Fixed containment wall and cooler fins. The brightest marks stay at the periphery.
for i in range(12):
    a = tau*i/12
    arc(a,a+.524,23.5,27,-6,12,ink,5)
    arc(a+.012,a+.51,23.35,25.9,-6.44,.55,slate,5)
    arc(a+.044,a+.48,23.1,23.62,-6.6,.44,"+5FBEC9",5)
    arc(a-.052,a+.052,22.9,28,-7,14,navy)
    for j in range(5):
        arc(a+.09,a+.432,23.23,23.71,-4+2*j,.58,sea if j%2 else blue)
    for j in range(3):
        arc(a+.12+j*.101,a+.175+j*.101,24.2,25.45,-6.6,.21,gold,1)
export("Containment")
