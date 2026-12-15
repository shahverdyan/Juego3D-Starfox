"""Blender -b --factory-startup --python ArtSource/World/meteors.py -- Assets/OrbitalWorld/Models
Unit-radius meteors and a unit-height shutter. Use Alloy's sRGB vertex colours and UV.y emission.
"""
from pathlib import Path
from random import Random
import sys
import bpy
import bmesh
from mathutils import Vector

out = Path(sys.argv[sys.argv.index("--") + 1])
out.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
points, faces, paints = [], [], []


def facet(vertices, color):
    faces.append(tuple(range(len(points), len(points) + len(vertices))))
    points.extend(vertices)
    paints.append(color)


def walls(a, b, color):
    for i in range(len(a)):
        facet([a[i-1], a[i], b[i], b[i-1]], color)


def export(name):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(points, [], faces)
    mesh.update()
    mesh.color_attributes.new(name="Hull", type="BYTE_COLOR", domain="CORNER")
    uv = mesh.uv_layers.new(name="Glow")
    colors = mesh.color_attributes["Hull"]
    for poly, paint in zip(mesh.polygons, paints, strict=True):
        rgb = tuple(x/255 for x in bytes.fromhex(paint[-6:]))
        for i in poly.loop_indices:
            colors.data[i].color_srgb = (*rgb, 1)
            uv.data[i].uv = (0, 1 if paint.startswith("+") else 0)
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.export_scene.fbx(filepath=str(out / (name+".fbx")), use_selection=True,
        axis_forward="-Z", axis_up="Y", bake_space_transform=True, colors_type="SRGB",
        use_triangles=True, bake_anim=False, add_leaf_bones=False)
    print(name, len(faces), "facets")
    points.clear()
    faces.clear()
    paints.clear()


def meteor(name, seed, palette, split, heat, pit):
    rng = Random(seed)
    bm = bmesh.new()
    bmesh.ops.create_icosphere(bm, subdivisions=2, radius=1)
    # Large asymmetrical plates over a luminous core. Shared edges inside one plate
    # keep their original positions relative to each other, not a regular triangular grid.
    for v in bm.verts:
        direction = v.co + Vector(rng.uniform(-.13, .13) for _ in range(3))
        v.co = direction.normalized() * rng.uniform(.96, 1.14)
    centers = [v.co.normalized() for v in rng.sample(list(bm.verts), split)]
    for face in bm.faces:
        tri = [v.co.copy() for v in face.verts]
        normal = sum(tri, Vector()).normalized()
        center = max(centers, key=normal.dot)
        base = [v * .905 for v in tri]
        top = [v.lerp(center, .078) for v in tri]
        foot = [v * .881 for v in top]
        facet(base, heat if rng.random() < .72 else "+FC6425")
        walls(foot, top, "732B21")
        stone = rng.choice(palette)
        if rng.random() < pit:
            # Chip away a small irregular crater, leaving a broken six-sided rim.
            mid = sum(top, Vector()) / 3
            rim = []
            for i, v in enumerate(top):
                rim.append(v.lerp(mid, rng.uniform(.44, .68)) * 1.018)
                rim.append(v.lerp(top[(i+1) % 3], .5).lerp(mid, rng.uniform(.16, .43)) * 1.014)
            for i in range(3):
                facet([top[i-1], top[i], rim[2*i-1]], stone)
                facet([top[i], rim[2*i+1], rim[2*i], rim[2*i-1]], stone)
            floor = [v.lerp(mid, .42) * .949 for v in rim]
            walls(rim, floor, "362738")
            facet(floor, heat if rng.random() < .38 else "221F31")
        else:
            facet(top, stone)
    bm.free()
    export(name)


meteor("Basalt", 81, ["45435B", "676377", "494155", "303147", "79778C"], 9, "+FF9334", .09)
meteor("Cinder", 53, ["9F4C36", "CE7854", "914331", "703345", "E29861"], 6, "+FFCF54", .16)
meteor("Ironslag", 147, ["70697A", "A0928A", "615569", "AC9C88", "52465B"], 5, "+FF5626", .39)


def fragment(name, seed, palette):
    """Broken crust around a jagged, freshly exposed incandescent face."""
    rng = Random(seed)
    edge = [(-.98, -.28), (-.36, -.81), (.59, -.57), (.9, .09), (.32, .82), (-.42, .65)]
    crown = [Vector((x, y, rng.uniform(.14, .43))) for x, y in edge]
    root = [Vector((x*.65+.1, y*.72, rng.uniform(-.72, -.42))) for x, y in edge]
    melt = [Vector((x*.74, y*.74, .48)) for x, y in edge]
    for i, v in enumerate(crown):
        facet([root[i-1], root[i], v], rng.choice(palette))
        facet([v, crown[i-1], root[i-1]], rng.choice(palette))
        facet([root[i], root[i-1], (.13, -.15, -.96)], rng.choice(palette))
        facet([v, melt[i], melt[i-1], crown[i-1]], "+FF6921" if i % 2 else "D45425")
        facet([melt[i-1], melt[i], (.18, .16, .37)], rng.choice(["+FF991F", "+FFDC73", "+FF7721"]))
    export(name)


fragment("BasaltChip", 91, ["45435B", "676377", "303147"])
fragment("CinderChip", 45, ["9F4C36", "CE7854", "703345"])
fragment("IronslagChip", 151, ["70697A", "A0928A", "52465B"])


# The lower blade has its illuminated lip at +Y. Turn it upside down for the top.
# In flight coordinates, the front surface faces -Z. Swapping Y and Z reverses winding.
def plate(profile, front, depth, color):
    a = [(x, front, y) for x, y in profile]
    b = [(x, front+depth, y) for x, y in profile]
    facet(a, color)
    facet(b[::-1], color)
    walls(b, a, color)


def bar(x, y, width, height, z, depth, color):
    a, b = width/2, height/2
    plate([(x-a,y-b), (x+a,y-b), (x+a,y+b), (x-a,y+b)], z, depth, color)


bar(0, 0, 10, 1, -.265, .56, "1A2232")
bar(0, -.05, 9.84, .77, -.28, .04, "303341")
for i in range(12):
    x = (i - 5.5) * .765
    plate([(x-.405, -.4), (x-.043, -.4), (x+.405, .305), (x+.043, .305)], -.293, .021, "+EAAE25")
bar(0, .413, 10, .174, -.302, .06, "10192B")
bar(0, .464, 9.98, .055, -.321, .05, "+FFE074")
for side in (-1, 1):
    bar(side*4.79, 0, .38, 1, -.308, .06, "4A6073")
    bar(side*4.79, .04, .23, .55, -.318, .04, "141D31")
    for j in range(3):
        bar(side*4.79, -.125+j*.16, .155, .07, -.33, .04, "+FFC236")
export("SlidePanel")
