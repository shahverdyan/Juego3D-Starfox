"""Blender -b --factory-startup --python encounters.py -- <FBX folder> [render folder]
Enemy, boss, obstacle, checkpoint and pickup meshes for B. Same conventions as ArtSource/Orbital/dock.py, whose small modelling helpers are
repeated here because that script exports everything when it is loaded: flight coordinates (Y up, +Z travel),
flat faces, paint in vertex colour, a leading + marks a luminous face (second UV coordinate).
Enemies face -Z. Each pivot is the node the Unity builder hangs the mesh from.
"""
import math
from math import cos, sin, tau
from pathlib import Path
import random
import sys
import bpy
import bmesh

args = sys.argv[sys.argv.index("--") + 1:]
destination = Path(args[0]).resolve()
destination.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)

steel, slate, dusk, dark, rubber = "879EB4", "58718A", "455979", "233351", "10192D"
red, scarlet, rust, ochre, ivory, yellow = "E12E21", "FF5C32", "912C20", "EA791D", "D9E1E3", "FFBB37"
ice, lamp, hot, cyan = "FFFBEA", "+FFBB52", "+FF4129", "+14DEFF"
vertices, faces, paints = [], [], []


def sweep(rings, color):
    n, base = len(rings[0]), len(vertices)
    for k, ring in enumerate(rings):
        start = len(vertices)
        vertices.extend((x, z, y) for x, y, z in ring)
        if k:
            for i in range(n):
                j = (i + 1) % n
                faces.append((start - n + i, start - n + j, start + j, start + i))
                paints.append(color)
    faces.extend((tuple(range(base, base + n)), tuple(reversed(range(start, start + n)))))
    paints.extend((color, color))


def chamfer(x, y, w, h, b):
    a, d = w * .5, h * .5
    b = min(b, a * .93, d * .93)
    if not b:
        return [(x-a, y-d), (x+a, y-d), (x+a, y+d), (x-a, y+d)]
    return [(x-a+b, y-d), (x+a-b, y-d), (x+a, y-d+b), (x+a, y+d-b),
            (x+a-b, y+d), (x-a+b, y+d), (x-a, y+d-b), (x-a, y-d+b)]


def profile(sections, c, b=.04):
    """Stations along Z: (z, x, y, width, height)."""
    sweep([[(u, v, z) for u, v in chamfer(x, y, w, h, b)] for z, x, y, w, h in sections], c)


def box(x, y, z, w, h, d, c, b=0):
    profile([(z - d/2, x, y, w, h), (z + d/2, x, y, w, h)], c, b)


def column(stations, c, b=.1):
    """Stations along Y: (y, x, z, width, depth)."""
    sweep([[(u, y, v) for u, v in chamfer(x, z, w, d, b)] for y, x, z, w, d in stations], c)


def tube(x, y, z, r, d, c, n=12, r2=None):
    sweep([[(x + q*cos(tau*i/n), y + q*sin(tau*i/n), v) for i in range(n)]
           for v, q in ((z - d/2, r), (z + d/2, r if r2 is None else r2))], c)


def prism(outline, z, d, c):
    sweep([[(x, y, v) for x, y in outline] for v in (z - d/2, z + d/2)], c)


def arc(start, end, inner, outer, z, depth, c):
    rings = []
    for i in range(5):
        a = start + (end - start) * i / 4
        rings.append([(r*cos(a), r*sin(a), v) for r, v in
                      ((inner, z), (outer, z), (outer, z+depth), (inner, z+depth))])
    sweep(rings, c)


def foil(s, sections, c):
    """Wing stations along the span: (x, y, front z, back z, thickness)."""
    sweep([[(s*x, y+v, z) for v, z in ((0, a), (.5*h, a+.2*(b-a)), (.5*h, b), (-.5*h, b), (-.5*h, a+.2*(b-a)))]
           for x, y, a, b, h in sections], c)


def finish(name, scatter=False):
    """scatter: explosion shapes carry a number per face in the first UV coordinate instead of paint flags: random,
    or the ones listed."""
    dice = random.Random(name)
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices, [], faces)
    mesh.update()
    mesh.color_attributes.new(name="Hull", type='BYTE_COLOR', domain='CORNER')
    uv = mesh.uv_layers.new(name="Glow")
    colors = mesh.color_attributes["Hull"]
    for poly, paint in zip(mesh.polygons, paints):
        rgb = tuple(v / 255 for v in bytes.fromhex(paint.lstrip('+')))
        flags = ((scatter[poly.index] if isinstance(scatter, list) else dice.random()), 0) if scatter else (0, 1 if paint.startswith('+') else 0)
        for i in poly.loop_indices:
            colors.data[i].color_srgb = (*rgb, 1)
            uv.data[i].uv = flags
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
    bpy.ops.export_scene.fbx(filepath=str(destination / (name + '.fbx')), use_selection=True,
        axis_forward='-Z', axis_up='Y', bake_space_transform=True, colors_type='SRGB',
        use_triangles=True, bake_anim=False, add_leaf_bones=False)
    low = [min(v[i] for v in vertices) for i in (0, 2, 1)]
    high = [max(v[i] for v in vertices) for i in (0, 2, 1)]
    print("MODEL", name, len(faces), "faces", [round(v, 2) for v in low], [round(v, 2) for v in high])
    vertices.clear()
    faces.clear()
    paints.clear()


# ---- Sentry. Pedestal from the Visual node, inside the hit box (x +-0.6, y -1.9 to 0.6, z -1.15 to 0.55).
column([(-1.82, 0, 0, 1.06, 1.06), (-1.6, 0, 0, 1.06, 1.06), (-1.42, 0, 0, .74, .74)], dark, .24)
column([(-1.44, 0, 0, .56, .56), (-.38, 0, 0, .4, .4)], dusk, .13)
column([(-.95, 0, 0, .62, .62), (-.82, 0, 0, .62, .62)], steel, .17)
column([(-.4, 0, 0, .46, .46), (-.26, 0, 0, .74, .74), (-.12, 0, 0, .74, .74)], dark, .2)
column([(-.215, 0, 0, .78, .78), (-.165, 0, 0, .78, .78)], hot, .21)
for s in (-1, 1):
    for t in (-1, 1):
        # Four buttresses stop the post from reading as one more lamp column.
        sweep([[(s*(x+u), y, t*(x+v)) for u, v in ((-.06, -.06), (.06, -.06), (.06, .06), (-.06, .06))]
               for y, x in ((-1.66, .43), (-1.3, .37), (-.98, .19))], scarlet)
    box(s*.535, -1.71, 0, .05, .1, .5, ochre)
    box(0, -1.71, s*.535, .5, .1, .05, ochre)
finish("SentryBase")

# Head pivots on the pedestal. Muzzles at (+-0.18, 0, -1.08), eye sphere at (0, 0.15, -0.36).
profile([(-.38, 0, .02, .62, .36), (-.2, 0, .03, .86, .5), (.2, 0, .03, .86, .5), (.44, 0, .02, .5, .32)], dusk, .12)
profile([(-.26, 0, .27, .4, .07), (.02, 0, .33, .5, .13), (.36, 0, .24, .3, .1)], scarlet, .03)
tube(0, .15, -.375, .165, .07, rubber, 10)
for s in (-1, 1):
    profile([(-.34, s*.45, .02, .1, .3), (-.12, s*.47, .03, .16, .5), (.26, s*.46, .03, .14, .42)], scarlet, .04)
    box(s*.555, .03, .06, .02, .06, .26, lamp)
    tube(s*.18, 0, -.55, .085, .5, steel, 8)
    tube(s*.18, 0, -.5, .115, .16, dark, 8)
    tube(s*.18, 0, -.83, .062, .34, dark, 8)
    tube(s*.18, 0, -.995, .1, .15, rust, 8)
    tube(s*.18, 0, -1.072, .05, .012, hot, 8)
finish("SentryHead")

# ---- Scout. Lit edges laid over A's Manta, so its dark delta reads against a dark tunnel.
for s in (-1, 1):
    foil(s, [(.19, .0, -.57, -.38, .1), (.37, .105, -.43, -.2, .12), (.65, .01, -.58, -.4, .085), (.83, -.168, -.68, -.4, .05)], hot)
    foil(s, [(.4, .19, -.17, .04, .075), (.47, .32, -.1, .08, .05)], hot)
finish("ScoutTrim")

# ---- Charger. Ram-shaped hull, capsule radius 0.45, z -1.5 to 0.9. Eye at (0, 0.18, -0.62).
profile([(-.74, 0, -.02, .34, .26), (-.5, 0, 0, .68, .56), (.1, 0, .02, .86, .74), (.55, 0, .01, .7, .58), (.74, 0, 0, .4, .34)], dark, .17)
profile([(-.52, 0, .23, .34, .1), (-.2, 0, .33, .56, .17), (.2, 0, .37, .52, .15), (.5, 0, .28, .28, .1)], scarlet, .04)
profile([(-.1, 0, .41, .07, .1), (.2, 0, .5, .07, .2), (.46, 0, .46, .05, .26), (.56, 0, .42, .04, .12)], red, .01)
tube(0, .18, -.585, .2, .13, rubber, 10)
for s in (-1, 1):
    profile([(-.42, s*.36, -.02, .14, .34), (-.1, s*.44, 0, .18, .5), (.36, s*.4, 0, .16, .42)], dusk, .05)
    box(s*.535, .02, .05, .02, .07, .4, hot)
    box(s*.385, -.01, -.435, .09, .32, .04, hot, .02)
    tube(s*.17, -.04, .78, .15, .14, steel, 8)
    tube(s*.17, -.04, .855, .115, .02, lamp, 8)
for i in range(3):
    box(0, -.36, -.28 + i*.24, .42, .06, .1, rust, .015)
finish("ChargerHull")

# Right pincer, pivot at (0.35, 0, -0.9). The left one is mirrored by the builder.
profile([(.42, 0, 0, .17, .26), (.1, .09, 0, .19, .3), (-.2, .07, 0, .15, .24), (-.44, -.06, 0, .08, .14), (-.58, -.16, 0, .025, .04)], scarlet, .035)
profile([(.4, -.055, 0, .06, .12), (.08, .0, 0, .06, .14), (-.2, -.01, 0, .05, .1), (-.42, -.1, 0, .03, .05)], rubber, .012)
tube(.02, 0, .34, .15, .18, steel, 8)
# Lit outer edge: the jaws are what closes in on the ship.
profile([(.12, .185, 0, .05, .13), (-.2, .145, 0, .05, .12), (-.44, -.015, 0, .05, .09), (-.57, -.15, 0, .035, .05)], hot, .01)
finish("ChargerPincer")

# ---- Warden. Crown arm along +Y, centred at radius 3.2 (local y -1.2 to 1.2), cradling the warning light at 1.45.
column([(-1.25, 0, .05, .62, .56), (-.75, 0, 0, .46, .46), (.55, 0, 0, .34, .36), (.95, 0, 0, .46, .44)], dark, .09)
column([(-1.0, 0, -.22, .3, .14), (-.5, 0, -.22, .24, .13), (.02, 0, -.19, .14, .1)], dusk, .03)
for s in (-1, 1):
    column([(-.95, s*.29, 0, .12, .34), (-.2, s*.25, 0, .12, .26), (.12, s*.2, 0, .05, .16)], scarlet, .025)
    sweep([[(s*(x+u), y, v) for u, v in ((-.07, -.14), (.07, -.14), (.07, .14), (-.07, .14))]
           for y, x in ((.82, .2), (1.15, .36), (1.5, .37), (1.72, .25))], scarlet)
    box(s*.1, -.5, -.295, .045, .5, .03, lamp)
finish("WardenBeam")

# Repainted red in fury, so it keeps a material with a base colour.
column([(-.11, 0, 0, .5, .52), (.11, 0, 0, .46, .48)], yellow, .1)
finish("WardenStripe")

# Back shell, hung from Visual at z 1.4. The bowl closes behind the core.
tube(0, 0, .06, 2.5, .3, dark, 24)
tube(0, 0, -.3, 1.55, .5, rubber, 16, 1.9)
for i in range(16):
    a = i * tau / 16
    arc(a + .02, a + .37, 1.72, 2.42, -.28, .22, dusk if i % 2 else slate)
    arc(a + .06, a + .33, 1.98, 2.1, -.31, .06, hot if i % 4 == 0 else rust)
tube(0, 0, .42, 1.6, .5, dark, 16, 1.0)
tube(0, 0, .69, .7, .06, lamp, 12)
finish("WardenShell")

# Segmented rim, also fury trim.
for i in range(12):
    a = i * tau / 12
    arc(a + .03, a + tau/12 - .03, 2.5, 2.88, -.14, .28, ivory)
    if i % 3 == 0:
        arc(a + .16, a + .36, 2.8, 3.06, -.2, .4, ivory)
finish("WardenRim")

# Right half of the blast door, 1.5 x 2.8 around the pivot. Its inner edge is flat so the pair closes flush.
prism([(-.75, -1.4), (.3, -1.4), (.75, -.95), (.75, .95), (.3, 1.4), (-.75, 1.4)], .02, .3, dark)
prism([(-.6, -1.2), (.2, -1.2), (.58, -.82), (.58, .82), (.2, 1.2), (-.6, 1.2)], -.15, .08, dusk)
prism([(-.42, -.62), (.12, -.62), (.4, -.34), (.4, .34), (.12, .62), (-.42, .62)], -.21, .08, scarlet)
box(-.68, 0, -.16, .13, 2.7, .12, ochre)
for t in (-1, 1):
    for i in range(3):
        x = -.5 + i*.27
        prism([(x, t*.8), (x+.13, t*.8), (x+.23, t*1.06), (x+.1, t*1.06)], -.2, .04, yellow)
    box(.02, t*.29, -.256, .6, .05, .02, rubber)
box(.64, 0, -.15, .06, 1.2, .06, lamp)
finish("WardenPlate")

# Faceted core, radius 1.1. The builder gives it the pulsing core material.
sweep([[(1.1*sin(p)*cos(tau*i/12 + k*.26), 1.1*cos(p), 1.1*sin(p)*sin(tau*i/12 + k*.26)) for i in range(12)]
       for k, p in enumerate(math.pi * (.02 + .96*j/8) for j in range(9))], ochre)
finish("WardenCore")

# ---- Sentry pad, pivot at the centre of the floor. The footing reaches A's lower decks (1.08 below the floor);
# the thrusters under it only show where there is no deck.
column([(-.34, 0, 0, 3.0, 3.0), (-.1, 0, 0, 3.4, 3.4), (0, 0, 0, 3.4, 3.4)], dusk, .75)
column([(-.02, 0, 0, 2.7, 2.7), (.012, 0, 0, 2.7, 2.7)], dark, .6)
column([(0, 0, 0, 1.5, 1.5), (.024, 0, 0, 1.5, 1.5)], slate, .4)
column([(-1.08, 0, 0, 2.5, 2.5), (-.86, 0, 0, 2.5, 2.5), (-.3, 0, 0, 1.7, 1.7)], dark, .5)
column([(-1.3, 0, 0, 1.5, 1.5), (-1.05, 0, 0, 1.9, 1.9)], rubber, .4)
for s in (-1, 1):
    box(s*1.665, -.1, 0, .09, .16, 1.7, scarlet)
    box(0, -.1, s*1.665, 1.7, .16, .09, scarlet)
    box(s*1.715, -.1, 0, .02, .05, 1.3, hot)
    box(0, -.1, s*1.715, 1.3, .05, .02, hot)
    for i in range(4):
        # Hazard bars on the floor, parallel to the edge the ship flies past.
        sweep([[(s*x, y, z) for x, z in ((1.0, -.62+i*.36), (1.26, -.74+i*.36), (1.26, -.58+i*.36), (1.0, -.46+i*.36))]
               for y in (.0, .026)], yellow)
    for t in (-1, 1):
        column([(0, s*1.12, t*1.12, .2, .2), (.16, s*1.12, t*1.12, .14, .14)], steel, .05)
        column([(.16, s*1.12, t*1.12, .1, .1), (.21, s*1.12, t*1.12, .1, .1)], lamp, .02)
        column([(-1.62, s*.72, t*.72, .5, .5), (-1.3, s*.72, t*.72, .34, .34), (-1.0, s*.72, t*.72, .34, .34)], steel, .1)
        column([(-1.66, s*.72, t*.72, .34, .34), (-1.61, s*.72, t*.72, .4, .4)], lamp, .08)
finish("SentryPad")

# ---- Hazard post. Fills exactly the 0.6 x 7 x 0.6 volume that hurts.
column([(-3.5, 0, 0, .44, .44), (-3.2, 0, 0, .5, .5), (3.2, 0, 0, .5, .5), (3.5, 0, 0, .44, .44)], dark, .1)
for y in (-3.12, -1.05, 1.05, 3.12):
    column([(y - .17, 0, 0, .6, .6), (y + .17, 0, 0, .6, .6)], dusk, .11)
    column([(y - .05, 0, 0, .598, .598), (y + .05, 0, 0, .598, .598)], hot, .1)
for side in range(4):
    a = side * tau / 4
    turn = lambda x, y, z: (x*cos(a) - z*sin(a), y, x*sin(a) + z*cos(a))
    for middle in (-2.1, 0, 2.1):
        for k in range(3):
            y = middle - .48 + k*.4
            # Upward chevrons, one half per direction.
            for s in (-1, 1):
                sweep([[turn(*v) for v in ((0, y+.16, z), (s*.2, y-.04, z), (s*.2, y+.12, z), (0, y+.32, z))]
                       for z in (-.272, -.24)], yellow)
finish("HazardPost")

# ---- Checkpoint gateway, standing outside the reachable area. Route cyan belongs to the separate light mesh.
for s in (-1, 1):
    column([(-4.7, s*6.0, 0, 1.5, 1.7), (-4.2, s*6.0, 0, 1.5, 1.7), (-3.5, s*5.9, 0, .96, 1.2), (2.6, s*5.75, 0, .78, .96),
            (4.5, s*5.5, 0, .9, 1.0)], dusk, .2)
    column([(-3.2, s*6.25, 0, .5, 1.36), (1.4, s*6.12, 0, .44, 1.12), (2.6, s*6.0, 0, .2, .7)], ivory, .1)
    for y in (-2.6, -.9, .8):
        column([(y, s*5.86, 0, 1.06, 1.3), (y + .2, s*5.86, 0, 1.06, 1.3)], dark, .2)
    sweep([[(s*x, y, z) for x, y in ((5.35, 2.5), (5.35, 3.5), (4.3, 4.5), (3.5, 4.5))] for z in (-.3, .3)], dark)
    profile([(-.62, s*3.3, 4.62, 2.2, .34), (.5, s*3.3, 4.62, 2.2, .34)], ivory, .1)
    sweep([[(s*x, y, z) for x, y in ((4.6, 4.9), (5.9, 4.5), (6.5, 6.0), (6.15, 6.1))] for z in (-.12, .16)], ivory)
profile([(-.5, 0, 4.78, 11.0, .62), (.5, 0, 4.78, 11.0, .62)], dusk, .2)
profile([(-.66, 0, 4.86, 3.6, .9), (.55, 0, 4.86, 3.6, .9)], ivory, .25)
profile([(-.7, 0, 4.9, 2.9, .5), (-.6, 0, 4.9, 2.9, .5)], dark, .14)
finish("CheckpointFrame")

for s in (-1, 1):
    sweep([[(s*(x+u), y, v) for u, v in ((-.07, -.14), (.07, -.14), (.07, .14), (-.07, .14))]
           for y, x in ((-3.4, 5.36), (2.5, 5.28))], cyan)
    for k in range(3):
        x = s*(.95 - k*.42)
        prism([(x, 4.72), (x + s*.2, 4.72), (x + s*.36, 4.9), (x + s*.2, 5.08), (x, 5.08), (x + s*.16, 4.9)], -.72, .05, cyan)
box(0, 4.4, -.1, 6.8, .12, .5, cyan)
finish("CheckpointLight")

# ---- Route beacon: a small hovering buoy.
column([(-1.05, 0, 0, .05, .05), (-.4, 0, 0, .3, .3), (.2, 0, 0, .34, .34), (.5, 0, 0, .22, .22)], dusk, .08)
column([(-.16, 0, 0, .42, .42), (-.06, 0, 0, .42, .42)], cyan, .11)
column([(.5, 0, 0, .06, .06), (.95, 0, 0, .04, .04)], steel, .01)
column([(.92, 0, 0, .12, .12), (1.05, 0, 0, .12, .12)], cyan, .03)
for s in (-1, 1):
    sweep([[(s*x, y, z) for x, y in ((.14, -.5), (.46, -.2), (.52, .34), (.16, .16))] for z in (-.035, .035)], ivory)
finish("RouteBeacon")

# ---- Pickups. The glow is painted like the other lamps: a bright material washes out to white.
for i in range(8):
    a = i * tau / 8
    arc(a + .09, a + tau/8 - .09, .5, .74, -.13, .26, ivory)
    arc(a - .07, a + .07, .54, .7, -.09, .18, dark)
finish("SupplyHull")
for i in range(8):
    a = i * tau / 8
    arc(a + .14, a + tau/8 - .14, .56, .67, -.17, .34, "+16E868")
box(0, 0, 0, .56, .18, .18, "+16E868", .03)
box(0, 0, 0, .18, .56, .18, "+16E868", .03)
finish("SupplyGlow")

def diamond(outer, inner, depth, c):
    for i in range(4):
        a, b = i * tau / 4, (i + 1) * tau / 4
        sweep([[(r*cos(t), r*sin(t), z) for r, t in ((inner, a), (outer, a), (outer, b), (inner, b))]
               for z in (-depth/2, depth/2)], c)

diamond(.8, .62, .24, ivory)
diamond(.86, .78, .12, dusk)
finish("LaserHull")
for s in (-1, 1):
    for k in range(2):
        y = -.27 + k*.27
        sweep([[(s*x, y + v, z) for x, v in ((0, .13), (.27, -.1), (.27, .03), (0, .26))] for z in (-.1, .1)], cyan)
finish("LaserGlow")

for s in (-1, 1):
    tube(0, 0, s*.36, .3, .16, ivory, 10)
    tube(0, 0, s*.47, .2, .08, dark, 10)
for i in range(5):
    a = i * tau / 5
    sweep([[(r*cos(a+w), r*sin(a+w), z) for r, w in ((.27, -.13), (.36, -.1), (.36, .1), (.27, .13))] for z in (-.34, .34)], dusk)
finish("BombHull")
sweep([[(r*cos(tau*i/10), r*sin(tau*i/10), z) for i in range(10)]
       for z, r in ((-.28, .24), (-.12, .29), (.12, .29), (.28, .24))], "+8B3CFF")
for s in (-1, 1):
    tube(0, 0, s*.52, .1, .05, "+8B3CFF", 8)
finish("BombGlow")

# ---- Explosions. Radius 1, so the Unity builder scales them in world units.
def ball_mesh(detail, rough=0.0):
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=detail, radius=1)
    dice = random.Random(detail)
    for v in bm.verts:
        v.co *= 1 - rough * dice.random()
    bm.verts.ensure_lookup_table()
    vertices.extend(tuple(v.co) for v in bm.verts)
    faces.extend(tuple(v.index for v in f.verts) for f in bm.faces)
    paints.extend([ivory] * len(bm.faces))
    bm.free()

ball_mesh(3, .22)
finish("BlastFire", True)
ball_mesh(3)
finish("BlastShell", True)
# Bright edge with a wake that fades inwards.
bands = []
for inner, outer, light in ((.955, 1, 1), (.88, .955, 0), (.78, .88, -.7), (.66, .78, -1.2)):
    for i in range(64):
        a, b = tau * i / 64, tau * (i + 1) / 64
        vertices.extend((r*cos(t), 0, r*sin(t)) for r, t in ((inner, a), (outer, a), (outer, b), (inner, b)))
        faces.append(tuple(range(len(vertices) - 4, len(vertices))))
        paints.append(ivory)
        bands.append(light)
finish("BlastRing", bands)

# ---- Pieces of the Warden. Quarter of the back shell and rim, around its own middle; a smaller rib; a strip of plating.
mx, my = 1.9 * cos(tau/8), 1.9 * sin(tau/8)
def wedge(start, end, inner, outer, z, depth, c):
    first = len(vertices)
    arc(start, end, inner, outer, z, depth, c)
    vertices[first:] = [(x - mx, d, y - my) for x, d, y in vertices[first:]]
wedge(.04, 1.5, 1.2, 2.5, -.15, .3, dark)
for i in range(4):
    wedge(i*tau/16 + .05, i*tau/16 + .35, 1.5, 2.4, -.28, .16, dusk if i % 2 else slate)
wedge(.1, .62, 2.5, 2.9, -.14, .28, ivory)
wedge(.8, 1.3, 2.5, 2.9, -.14, .28, ivory)
wedge(.2, 1.3, 1.14, 1.24, -.12, .24, hot)
finish("WreckShell")
profile([(-.8, 0, 0, .3, .2), (-.1, .06, .02, .5, .3), (.7, -.05, 0, .16, .12)], dark, .05)
profile([(-.5, .02, .16, .2, .06), (.2, .02, .17, .26, .06)], scarlet, .02)
box(0, 0, -.82, .16, .08, .03, hot)
finish("WreckRib")
prism([(-.6, -.35), (.2, -.5), (.55, -.1), (.35, .4), (-.3, .45)], 0, .1, dusk)
prism([(-.4, -.2), (.15, -.3), (.35, -.05), (.2, .25), (-.2, .28)], -.07, .06, scarlet)
finish("WreckPlate")

# ---- Review renders, assembled like the prefabs.
if len(args) > 1:
    from mathutils import Vector, Matrix
    out = Path(args[1]).resolve()
    out.mkdir(parents=True, exist_ok=True)
    scene = bpy.context.scene

    def glowing(name, color, strength):
        m = bpy.data.materials.new(name)
        m.use_nodes = True
        s = m.node_tree.nodes["Principled BSDF"]
        s.inputs["Base Color"].default_value = (*color, 1)
        s.inputs["Emission Color"].default_value = (*color, 1)
        s.inputs["Emission Strength"].default_value = strength
        return m

    paint = bpy.data.materials.new("Alloy")
    paint.use_nodes = True
    nodes, links = paint.node_tree.nodes, paint.node_tree.links
    color = nodes.new("ShaderNodeVertexColor")
    color.layer_name = "Hull"
    uv = nodes.new("ShaderNodeUVMap")
    uv.uv_map = "Glow"
    split = nodes.new("ShaderNodeSeparateXYZ")
    surface = nodes["Principled BSDF"]
    links.new(color.outputs["Color"], surface.inputs["Base Color"])
    links.new(color.outputs["Color"], surface.inputs["Emission Color"])
    links.new(uv.outputs[0], split.inputs[0])
    links.new(split.outputs["Y"], surface.inputs["Emission Strength"])
    eye, core = glowing("Eye", (1, .2, .03), 2.5), glowing("Core", (1, .2, .02), 1.4)
    trim, rim = glowing("Trim", (1, .5, .03), .1), glowing("Rim", (.7, .75, .78), .02)

    templates = list(bpy.data.objects)
    for o in templates:
        o.hide_render = True
    placed = []

    def put(name, at, spin=0, mirror=False, material=None):
        o = bpy.data.objects[name].copy()
        o.data = o.data.copy()
        o.data.materials.append(material or paint)
        o.hide_render = False
        x, y, z = at
        o.matrix_world = Matrix.Translation((x, z, y)) @ Matrix.Rotation(-spin, 4, 'Y') @ Matrix.Diagonal((-1 if mirror else 1, 1, 1, 1))
        scene.collection.objects.link(o)
        placed.append(o)

    def ball(at, size):
        x, y, z = at
        bpy.ops.mesh.primitive_uv_sphere_add(radius=size/2, location=(x, z, y))
        bpy.context.object.data.materials.append(eye)
        placed.append(bpy.context.object)

    def shot(name, position, target, lens=50):
        camera.location = (position[0], position[2], position[1])
        aim = Vector((target[0], target[2], target[1])) - camera.location
        camera.rotation_euler = aim.to_track_quat('-Z', 'Y').to_euler()
        camera.data.lens = lens
        scene.render.filepath = str(out / (name + ".png"))
        bpy.ops.render.render(write_still=True)

    def clear():
        for o in placed:
            bpy.data.objects.remove(o)
        placed.clear()

    camera = bpy.data.objects.new("Camera", bpy.data.cameras.new("Camera"))
    scene.collection.objects.link(camera)
    scene.camera = camera
    for energy, euler in ((4, (.7, -.5, 0)), (1.6, (1.2, .6, 0))):
        light = bpy.data.objects.new("Sun", bpy.data.lights.new("Sun", 'SUN'))
        light.data.energy = energy
        light.rotation_euler = euler
        scene.collection.objects.link(light)
    scene.world = bpy.data.worlds.new("Space")
    scene.world.use_nodes = True
    back = scene.world.node_tree.nodes.get("Background") or scene.world.node_tree.nodes.new("ShaderNodeBackground")
    back.inputs[0].default_value = (.03, .07, .16, 1)
    scene.render.engine = 'CYCLES'
    scene.cycles.samples = 32
    scene.render.resolution_x, scene.render.resolution_y = 900, 700
    scene.view_settings.view_transform = 'Standard'

    put("SentryBase", (0, 0, 0)); put("SentryHead", (0, .2, 0)); ball((0, .35, -.36), .2)
    shot("sentry", (2.2, .9, -4.4), (0, -.6, 0))
    clear()
    put("ChargerHull", (0, 0, 0)); put("ChargerPincer", (.35, 0, -.9)); put("ChargerPincer", (-.35, 0, -.9), mirror=True)
    ball((0, .18, -.62), .3)
    shot("charger", (1.9, 1.3, -4.2), (0, 0, -.3))
    clear()
    for opened in (0, 1.6):
        for i in range(8):
            a = i * tau / 8
            at = lambda r: (-r*sin(a), r*cos(a), .6)
            put("WardenBeam", at(3.2), a); put("WardenStripe", at(3.5), a, material=trim); ball(at(4.65), .5)
        put("WardenShell", (0, 0, 1.4)); put("WardenRim", (0, 0, 1.55), material=rim); put("WardenCore", (0, 0, 0), material=core)
        put("WardenPlate", (.75 + opened, 0, -1.3)); put("WardenPlate", (-.75 - opened, 0, -1.3), mirror=True)
        shot("warden-open" if opened else "warden-closed", (3, 2, -15), (0, 0, 0))
        clear()

    route = glowing("Route", (.04, .8, 1), 1.6)
    put("SentryPad", (0, -1.82, 0)); put("SentryBase", (0, 0, 0)); put("SentryHead", (0, .2, 0)); ball((0, .35, -.36), .2)
    shot("sentry-pad", (4.2, 2.2, -8), (0, -1.2, 0))
    clear()
    put("HazardPost", (-6.5, 0, 0)); put("RouteBeacon", (-8.5, 0, 0))
    put("CheckpointFrame", (0, 0, 0)); put("CheckpointLight", (0, 0, 0), material=route)
    shot("checkpoint-post-beacon", (-3, 1.5, -19), (-1.4, .3, 0), 40)
    clear()
    for i, kind in enumerate(("Supply", "Laser", "Bomb")):
        put(kind + "Hull", (i*2 - 2, 0, 0)); put(kind + "Glow", (i*2 - 2, 0, 0))
    shot("pickups", (2, 1.6, -6.5), (0, 0, 0), 45)
    clear()
