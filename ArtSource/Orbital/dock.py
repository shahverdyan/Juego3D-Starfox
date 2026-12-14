"""Blender -b --factory-startup --python dock.py -- <FBX folder> [catalog.blend]
Author in flight coordinates. Y is height, +Z is the direction of travel.
Each disconnected solid is flat shaded. The second UV coordinate controls emission.
"""
import math
from math import cos, sin, tau
from pathlib import Path
import sys
import bpy
import bmesh

destination = Path(sys.argv[sys.argv.index("--") + 1])
destination.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
ice, ivory, steel, dusk, dark, rubber = "FFFBEA","D9E1E3","879EB4","455979","233351","10192D"
red, scarlet, rust, ochre, yellow = "E12E21","FF5C32","912C20","EA791D","FFBB37"
cyan, glow, lamp, hot = "+14DEFF","+BFFFFF","+FFBB52","+FF4129"
vertices, faces, paints = [], [], []

def sweep(rings, color):
    n = len(rings[0])
    base = len(vertices)
    for k, ring in enumerate(rings):
        start = len(vertices)
        vertices.extend((x,z,y) for x,y,z in ring)
        if k:
            for i in range(n):
                j=(i+1)%n
                faces.append((start-n+i,start-n+j,start+j,start+i))
                paints.append(color)
    faces.extend((tuple(range(base,base+n)), tuple(reversed(range(start,start+n)))))
    paints.extend((color,color))

def chamfer(x,y,w,h,b):
    a,d = w*.5,h*.5
    b = min(b,a*.93,d*.93)
    if not b:
        return [(x-a,y-d),(x+a,y-d),(x+a,y+d),(x-a,y+d)]
    return [(x-a+b,y-d),(x+a-b,y-d),(x+a,y-d+b),(x+a,y+d-b),
            (x+a-b,y+d),(x-a+b,y+d),(x-a,y+d-b),(x-a,y-d+b)]

def box(x,y,z,w,h,d,c,b=0):
    profile([(z-d/2,x,y,w,h),(z+d/2,x,y,w,h)],c,b)

def profile(sections,c,b=.04):
    sweep([[(u,v,z) for u,v in chamfer(x,y,w,h,b)] for z,x,y,w,h in sections],c)

def tower(x,y,z,w,h,d,c,b=.2):
    sweep([[(u,t,v) for u,v in chamfer(x,z,w,d,b)] for t in (y-h*.5,y+h*.5)],c)

def tube(x,y,z,r,d,c,n=12):
    sweep([[(x+r*cos(tau*i/n),y+r*sin(tau*i/n),v) for i in range(n)] for v in (z-d/2,z+d/2)],c)

def foil(s,sections,c):
    # Spanwise airfoil stations (span, height, trailing edge, leading edge, thickness)
    rings=[]
    for x,y,a,b,h in sections:
        rings.append([(s*x,y+v,z) for v,z in [(0,a),(.54*h,a+.17*(b-a)),(.46*h,b-.22*(b-a)),(0,b),(-.39*h,b-.2*(b-a)),(-.46*h,a+.12*(b-a))]])
    sweep(rings,c)

def finish(name):
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata(vertices,[],faces)
    mesh.update()
    colors=mesh.color_attributes.new(name="Hull",type='BYTE_COLOR',domain='CORNER')
    uv=mesh.uv_layers.new(name="Glow")
    colors=mesh.color_attributes['Hull']
    for poly,paint in zip(mesh.polygons,paints):
        rgb=tuple(x/255 for x in bytes.fromhex(paint.lstrip('+')))
        for i in poly.loop_indices:
            colors.data[i].color_srgb=(*rgb,1)
            uv.data[i].uv=(0,1 if paint.startswith('+') else 0)
    bm=bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    bm.to_mesh(mesh)
    bm.free()
    obj=bpy.data.objects.new(name,mesh)
    bpy.context.collection.objects.link(obj)
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active=obj
    bpy.ops.export_scene.fbx(filepath=str(destination/(name+'.fbx')), use_selection=True,
        axis_forward='-Z', axis_up='Y', bake_space_transform=True, colors_type='SRGB',
        use_triangles=True, bake_anim=False, add_leaf_bones=False)
    print(name,len(vertices),"vertices")
    vertices.clear()
    faces.clear()
    paints.clear()

# Swift 07. Split tail, twin ceramic exhausts, gull wings, striped port wing.
profile([(-.46,0,.005,.24,.14),(-.19,0,0,.4,.21),(.28,0,0,.29,.16),(.88,0,-.035,.035,.038)],ivory,.062)
profile([(-.485,0,-.025,.22,.11),(-.3,0,-.03,.39,.14),(.55,0,-.043,.12,.08)],dark)
profile([(-.38,0,.08,.19,.075),(-.05,0,.12,.205,.135),(.29,0,.089,.148,.115),(.49,0,.055,.086,.04)],dusk,.048)
profile([(-.22,0,.122,.15,.1),(-.045,0,.145,.181,.118),(.18,0,.13,.138,.093),(.43,0,.072,.088,.048)],"217696",.045)
profile([(-.45,0,.09,.16,.08),(-.21,0,.148,.16,.076),(-.116,0,.169,.155,.05)],ice,.019)
profile([(.4,0,.063,.078,.028),(.79,0,-.006,.034,.013)],red,.008)
for s in [-1,1]:
    foil(s,[(.12,0,-.35,.4,.12),(.42,.035,-.44,.22,.085),(.86,-.015,-.56,-.22,.043),(1.05,.001,-.63,-.43,.017)],ivory)
    foil(s,[(.655,.016,-.519,-.005,.074),(.755,.004,-.55,-.1,.059)],red)
    foil(s,[(.787,0,-.558,-.137,.052),(.81,-.006,-.563,-.161,.052)],rust)
    foil(s,[(.94,-.004,-.6,-.306,.045),(1.06,.02,-.65,-.43,.034),(1.11,.139,-.715,-.58,.018)],red)
    foil(s,[(.446,.018,-.452,-.296,.036),(.91,-.017,-.594,-.47,.026)],dusk)
    box(s*.895,-.01,-.58,.044,.024,.024,cyan)
    x=s*.252
    profile([(-.554,x,0,.236,.21),(-.29,x,.015,.285,.255),(.16,x,.02,.205,.204),(.4,x,0,.098,.107)],red,.054)
    profile([(-.49,x,.04,.234,.166),(-.19,x,.064,.233,.181),(.24,x,.052,.132,.11)],ice,.05)
    profile([(-.56,x,.012,.22,.198),(-.47,x,.018,.238,.218)],dusk,.05)
    for z,r,d,c in [(-.572,.105,.07,rubber),(-.607,.095,.044,steel),(-.636,.083,.045,dark),(-.661,.068,.011,cyan),(-.668,.043,.007,glow)]:
        tube(x,0,z,r,d,c)
    foil(s,[(.296,.107,-.456,-.066,.034),(.363,.279,-.59,-.355,.024),(.389,.34,-.635,-.477,.012)],red)
    foil(s,[(.365,.28,-.605,-.347,.029),(.38,.319,-.63,-.427,.024)],ice)
    for j in range(3):
        box(x,.136+j*.003,-.362+j*.042,.099,.009,.021,dark)
    box(s*.056,.015,-.488,.076,.02,.02,lamp)
finish("Swift")

# Manta. A dark delta frame around a separate pulsing sensor.
profile([(-.59,0,0,.21,.195),(-.2,0,.01,.46,.39),(.25,0,.02,.29,.27),(.65,0,0,.05,.05)],dark,.071)
tube(0,0,-.575,.15,.1,rust,8)
tube(0,0,-.625,.128,.03,rubber,8)
for s in [-1,1]:
    foil(s,[(.09,.025,-.46,.53,.2),(.37,.13,-.32,.37,.11),(.65,.015,-.5,.1,.07),(.81,-.16,-.63,-.28,.031)],scarlet)
    foil(s,[(.15,.061,-.27,.56,.207),(.37,.134,-.16,.41,.13),(.65,.015,-.35,.138,.089),(.8,-.143,-.54,-.22,.036)],dusk)
    foil(s,[(.21,.004,-.513,-.377,.054),(.37,.104,-.372,-.165,.077),(.64,.008,-.53,-.431,.04)],hot)
    foil(s,[(.32,.084,-.22,.18,.062),(.46,.29,-.06,.125,.02)],red)
finish("Manta")

# 10 m service deck, edge lighting, segmented centreline and angled markings.
tower(0,-.55,0,13,1,10,dark,.04)
for s in [-1,1]:
    for j in range(2):
        z=-2.5+5*j
        tower(2.5*s,-.056,z,4.96,.11,4.97,"405474" if j else "384D70",.22)
        tower(4.23*s,.01,z,.075,.025,4.81,ivory,.015)
        for k in range(3):
            tower(s*(3.46+k*.119),.01,z-1.6,.062,.025,.66,dark,.014)
        tower(.16*s,.012,z,.21,.03,1.96,steel,.025)
        for t in [-1,1]:
            tower(1.33*s,.01,z+t*1.77,1.35,.025,.038,dusk,0)
    tower(s*5.73,-.032,0,1.29,.34,9.98,dusk,.12)
    tower(s*5.34,.138,0,.24,.048,9.86,ochre,0)
    tower(s*5.92,.17,0,.55,.31,8.2,dark,.15)
    tower(s*5.9,.34,0,.17,.044,6.8,cyan,.02)
    tower(s*4.74,.026,0,.142,.054,2.52,glow,.035)
    box(s*6.37,0,0,.32,1,9.94,steel,.057)
    box(s*6.37,.68,-3,.29,.94,.51,ochre,.066)
    box(s*6.37,1.16,-3,.23,.093,.37,lamp,.031)
finish("Deck")

# Refinery stacks. Long stretches of dark cladding punctuated by warm work lights.
for variant in (0,1):
    tower(0,-6,0,7.3,25,7.3,dark,1.15)
    for i in range(4):
        y=-13.5+5.25*i
        tower(0,y,0,7.88,4.85,7.88,dusk if variant else "58718A",1.17)
        tower(0,y+1.79,0,8.09,.39,8.09,steel,.96)
        for s in [-1,1]:
            tower(s*2.39,y,0,.46,4.91,8.02,dark,.1)
            tower(0,y,s*2.39,8.02,4.91,.46,dark,.1)
            for k in range(6):
                a=(k-2.5)*.636
                col=lamp if (i+k+variant)%4==0 else "+6793B1"
                box(a,y+.91,s*3.956,.43,.207,.064,col)
                box(s*3.956,y+.91,a,.064,.207,.43,col)
        for j in range(2):
            tower(0,y-.62-j*.38,0,7.943,.13,7.943,dark,1.2)
    tower(0,6.92,0,8.18,2.09,8.18,ochre if variant else ivory,1.02)
    tower(0,8.12,0,7.37,.46,7.37,rubber,1.2)
    tower(0,8.57,0,7.96,.57,7.96,steel,.86)
    for s in [-1,1]:
        box(s*4.125,7.04,0,.12,.48,5.4,dark)
        box(s*4.194,7.04,0,.069,.17,4.34,glow)
        box(0,7.04,s*4.125,5.4,.48,.12,dark)
        box(0,7.04,s*4.194,4.34,.17,.069,glow)
        tower(s*3,8.99,-2.61,.3,.43,.3,hot)
    if variant:
        tower(.2,12.4,0,4.4,7.8,4.4,dusk,.78)
        for i in range(4):
            tower(.2,10.4+i*1.47,0,4.75,.41,4.75,steel,.83)
        for i in range(3):
            x=i*1.35-1.15
            tower(x,17,0,.35,3+3*(i%2),.35,dark)
            tower(x,18.5+1.5*(i%2),0,.26,.33,.26,hot)
    else:
        tower(-.5,9.46,.63,5.4,1.5,4.65,dusk)
        tower(-1.5,10.8,1,2.4,1.5,2.65,steel)
        tower(-1.5,12,1,.21,3.8,.21,ivory)
        tower(-1.5,13.97,1,.16,.17,.16,hot)
    finish("Spire" if variant else "Silo")

# Hexagonal service gantry with a light well. Interior clear width 11.6.
for s in [-1,1]:
    profile([(-1.24,6.99*s,.4,1.62,13),(-.86,6.99*s,.4,2.31,13),(.86,6.99*s,.4,2.31,13),(1.24,6.99*s,.4,1.62,13)],steel,.28)
    box(s*6.88,.75,0,1.5,7.6,2.78,dark,.25)
    box(s*6.88,.75,-1.421,.82,6.9,.18,ochre,.19)
    for i in range(5):
        box(s*6.88,-1.66+i*1.16,-1.55,.59,.22,.11,lamp,.034)
    box(s*5.84,0,0,.16,5.98,.37,cyan)
    sweep([[(s*x,y,z) for x,y in [(5.75,2.5),(7.5,2.5),(7.5,7),(2.65,7),(2.65,5.65)]] for z in (-1.05,1.05)],dusk)
    box(s*8.01,2,0,.47,8.3,1.4,ochre,.18)
box(0,6.37,0,15.92,1.91,2.33,ivory,.48)
box(0,6.48,-1.18,9.8,1.07,.21,dark,.24)
for i in [-1,0,1]:
    box(i*2.91,6.5,-1.31,2.24,.21,.12,glow,.04)
box(0,5.33,0,5.53,.22,1.31,cyan)
finish("Gantry")

# One shutter half in normalized height. Flip for the upper panel.
box(0,.5,0,10,1,.58,dark,.08)
for s in [-1,1]:
    box(s*2.46,.44,-.299,4.82,.64,.053,dusk,.076)
    for i in range(6):
        x=s*(.39+i*.771)
        sweep([[(x+s*u,y,z) for u,y in [(-.33,.34),(.02,.34),(.33,.664),(-.02,.664)]] for z in (-.351,-.325)],yellow)
    box(s*4.73,.46,-.36,.231,.75,.112,steel)
    box(s*2.34,.138,-.36,4.47,.075,.042,rubber)
box(0,.927,0,10,.146,.695,ochre)
box(0,.96,-.355,9.8,.05,.024,lamp)
finish("Shutter")

# Tapered mineral chunks with broken, exposed blue seams.
import random
rng=random.Random(44)
for index in range(2):
    sections=[]
    for y,r in [(-.97,.25),(-.56,.84),(-.23,.94),(-.14,.91),(.37,.95),(.83,.592),(.93,.31)]:
        sections.append([(r*cos(i*tau/9)*rng.uniform(.8,1.11),y+rng.uniform(-.041,.041),
                         r*sin(i*tau/9)*rng.uniform(.8,1.11)) for i in range(9)])
    sweep(sections,"45405B")
    for i in range(54):
        paints[-56+i]=rng.choice(["3D425D","575674","817688","575168","424D65"]) if i//9!=2 else rng.choice([cyan,"167D9D","126587"])
    finish("Ore"+str(index))

# A segmented orbital collector, with the inner radius clear of the flight corridor.
def arc(start,end,inner,outer,z,depth,c):
    rings=[]
    for i in range(5):
        a=start+(end-start)*i/4
        rings.append([(r*cos(a),r*sin(a),d) for r,d in
                     [(inner,z),(outer,z),(outer,z+depth),(inner,z+depth)]])
    sweep(rings,c)

for i in range(20):
    a=i*tau/20
    arc(a,a+.316,6.6,7.36,0,1.56,dark)
    arc(a+.011,a+.301,6.79,7.97,-.11,1.16,ivory if i%5 else ochre)
    arc(a+.043,a+.264,7.1,7.74,-.18,.13,dusk)
    arc(a+.032,a+.281,6.58,6.69,-.21,.38,cyan)
    if not i%5:
        arc(a+.11,a+.21,7.14,9.7,-.31,1.71,ochre)
        arc(a+.13,a+.19,7.51,9.26,-.33,.16,lamp)
finish("Collector")

# Optional editable catalogue, arranged only after export to keep game pivots at the origin.
args=sys.argv[sys.argv.index("--")+1:]
if len(args)>1:
    from mathutils import Vector
    paint=bpy.data.materials.new("Cobalt enamel")
    paint.use_nodes=True
    nodes=paint.node_tree.nodes
    links=paint.node_tree.links
    color=nodes.new("ShaderNodeVertexColor")
    color.layer_name="Hull"
    color.location=(-540,320)
    uv=nodes.new("ShaderNodeUVMap")
    uv.uv_map="Glow"
    uv.location=(-750,-130)
    channels=nodes.new("ShaderNodeSeparateXYZ")
    channels.location=(-490,-130)
    surface=nodes.get("Principled BSDF")
    links.new(color.outputs["Color"],surface.inputs["Base Color"])
    links.new(color.outputs["Color"],surface.inputs["Emission Color"])
    links.new(uv.outputs[0],channels.inputs[0])
    links.new(channels.outputs["Y"],surface.inputs["Emission Strength"])
    locations={"Swift":(-1.04,0,0),"Manta":(1.12,0,0),"Ore0":(-4.2,1,0),"Ore1":(4.2,1,0),
               "Shutter":(16,3,0),"Gantry":(16,5,0),"Deck":(16,4,-4),
               "Silo":(-14,18,0),"Spire":(14,18,0),"Collector":(0,20,0)}
    for name,position in locations.items():
        obj=bpy.data.objects[name]
        obj.location=position
        obj.data.materials.append(paint)
    bpy.ops.object.select_all(action="DESELECT")
    bpy.context.view_layer.objects.active=bpy.data.objects["Swift"]
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type=="VIEW_3D":
                space=area.spaces.active
                space.shading.type='SOLID'
                space.shading.color_type='VERTEX'
                space.shading.show_cavity=True
                space.overlay.show_floor=False
                space.overlay.show_axis_x=False
                space.overlay.show_axis_y=False
                space.overlay.show_cursor=False
                view=space.region_3d
                view.view_location=(0,0,0)
                view.view_distance=4.55
                view.view_rotation=Vector((.12,-1,.87)).to_track_quat('Z','Y')
                view.view_perspective='ORTHO'
    filepath=str(Path(args[1]).resolve())
    bpy.ops.wm.save_as_mainfile(filepath=filepath,compress=True)
    bpy.ops.wm.open_mainfile(filepath=filepath)
    assert len(bpy.data.objects)==len(locations)
    assert all(obj.data.color_attributes.get("Hull") for obj in bpy.data.objects)
    print("PASS: editable catalogue",filepath)
