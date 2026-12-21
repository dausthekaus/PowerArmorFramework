"""Print specialty pictograms directly on the existing module case in Blender."""
from pathlib import Path
import bpy,math
from mathutils import Vector
art=Path(__file__).resolve().parent
bpy.ops.wm.open_mainfile(filepath=str(art/'Power Armor Module.blend'),load_ui=False,use_scripts=False)
s=bpy.context.scene
s.render.resolution_x=s.render.resolution_y=192
s.camera.data.ortho_scale=4.39
s.camera.location=(1.67,-4.1,11)
s.camera.rotation_euler=(Vector((0,0,.54))-s.camera.location).to_track_quat('-Z','Y').to_euler()
def ink(name,col):
    m=bpy.data.materials.new(name)
    m.use_nodes=True
    m.node_tree.nodes.get("Principled BSDF").inputs["Base Color"].default_value=(*col,1)
    return m
def panel(loc,size,mat):
    bpy.ops.mesh.primitive_cube_add(size=1,location=loc)
    ob=bpy.context.object
    ob.dimensions=size
    ob.data.materials.append(mat)
    return ob
dark=ink('Graphite',(.008,.012,.014))
pearl=ink('Ivory',(1.,.958,.832))
panel((0,.146,1.07),(2,2.1,.016),dark)
stripe=panel((0,.146,1.088),(1.885,1.963,.018),dark)
panel((0,.146,1.103),(1.664,1.751,.018),dark)
band=panel((0,-1.345,1.023),(2.07,.303,.041),dark)
marks=[]
def mark(mat,z,points):
    mesh=bpy.data.meshes.new('Stencil')
    mesh.from_pydata([(x,y+.146,z) for x,y in points],[],[tuple(range(len(points)))])
    obj=bpy.data.objects.new('Stencil',mesh)
    s.collection.objects.link(obj)
    mesh.materials.append(mat)
    marks.append(obj)
def disc(mat,z,r):
    mark(mat,z,[(r*math.cos(i*math.pi/24),r*math.sin(i*math.pi/24)) for i in range(48)])
def render(key,mat):
    for ob in (stripe,band):ob.data.materials[0]=mat
    s.render.filepath=str(art.parent/'icons'/(key+'.png'))
    bpy.ops.render.render(write_still=True)
    for ob in marks:bpy.data.objects.remove(ob,do_unlink=True)
    marks.clear()
cyan=ink('Scope',(.06,.95,.72))
disc(cyan,1.13,.632)
disc(dark,1.14,.47)
for i in range(4):
    a=math.pi/2*i
    mark(pearl,1.15,[(x*math.cos(a)-y*math.sin(a),x*math.sin(a)+y*math.cos(a)) for x,y in [(-.07,.29),(.07,.29),(.07,.8),(-.07,.8)]])
disc(pearl,1.15,.153)
render('visor',cyan)
orange=ink('Hydraulics',(.99,.39,.018))
def piston(col,z,w,lo,hi):
    mark(col,z,[((x+y)*.707,(y-x)*.707) for x,y in [(-w,lo),(w,lo),(w,hi),(-w,hi)]])
piston(pearl,1.13,.13,-.84,.83)
piston(orange,1.14,.354,-.49,.352)
for h in (-.63,.33):piston(pearl,1.15,.431,h,h+.157)
piston(dark,1.16,.19,-.341,.189)
piston(orange,1.17,.33,.73,.88)
render('improved_servos',orange)
ice=ink('Laminate',(.32,.64,1))
for i,c in enumerate([ice,ice]):
    mark(c,1.13+i*.01,[(x,y+i*.423) for x,y in [(-.78,-.22),(0,-.57),(.78,-.22),(.78,-.455),(0,-.81),(-.78,-.455)]])
mark(pearl,1.17,[(-.78,.425),(0,.789),(.78,.425),(0,.065)])
render('lightweight_plates',ice)
vermilion=ink('Vermilion',(1.,.046,.013))
gold=ink('Amber',(1.,.46,.02))
def both(name,mat,z,points):
    mark(mat,z,points+[(-x,y) for x,y in reversed(points) if x])
both('Mask',pearl,1.13,[(0,-.82),(.27,-.6),(.76,-.24),(.61,.05),(.8,.83),(.29,.54),(0,.59)])
for side in (1,-1):
    def half(name,mat,z,pts):mark(mat,z,[(x*side,y) for x,y in pts])
    half('Ear',vermilion,1.14,[(.39,.4),(.685,.65),(.555,.162)])
    half('Eye',dark,1.15,[(.095,-.19),(.172,.038),(.57,.17),(.397,-.14)])
    half('Cheek',vermilion,1.14,[(.23,-.48),(.38,-.246),(.675,-.19)])
    half('Brow',vermilion,1.14,[(.11,.14),(.21,.35),(.44,.25)])
both('Gem',gold,1.15,[(0,.036),(.115,.275),(0,.526)])
both('Nose',dark,1.15,[(0,-.64),(.157,-.46),(0,-.425)])
render('stealth_girl',vermilion)

# Lazarus: a medical cross flanked by three swept feathers on each side.
jade=ink('Lazarus',(.01,.78,.46))
for side in (-1,1):
    for feather in [
        [(.19,.23),(.77,.66),(.71,.39),(.29,.09)],
        [(.28,.02),(.68,.29),(.59,.06),(.22,-.14)],
        [(.19,-.21),(.53,-.05),(.4,-.26),(.11,-.43)]]:
        mark(pearl,1.13,[(side*x,y) for x,y in feather])
both('Aid',jade,1.14,[(0,.24),(.08,.24),(.08,.08),(.23,.08),(.23,-.08),(.08,-.08),(.08,-.26),(0,-.26)])
for radius,mat,z in [(.245,pearl,1.13),(.165,dark,1.14)]:
    mark(mat,z,[(radius*math.cos(i*math.pi/24),.52+radius*.5*math.sin(i*math.pi/24)) for i in range(48)])
render('lazarus',jade)

# Open padlock and keyway.
brass=ink('Brass',(.99,.57,.045))
arc=[(.36*math.cos(t),.36+.36*math.sin(t)) for t in [math.pi*i/24 for i in range(25)]]
arc+=[(-.36,-.12),(-.2,-.12)]
arc+=[(.20*math.cos(t),.36+.20*math.sin(t)) for t in [math.pi*i/24 for i in range(24,-1,-1)]]
mark(pearl,1.13,arc)
both('Lock',brass,1.14,[(0,.17),(.47,.17),(.55,.09),(.55,-.56),(.45,-.66),(0,-.66)])
mark(dark,1.15,[(.157*math.cos(i*math.pi/24),-.15+.157*math.sin(i*math.pi/24)) for i in range(48)])
mark(dark,1.16,[(-.06,-.18),(.06,-.18),(.115,-.49),(-.115,-.49)])
render('lockpicks',brass)

# Sleep crescent and stars.
violet=ink('Dusk',(.49,.24,1.))
disc(pearl,1.13,.672)
mark(dark,1.14,[(.265+.59*math.cos(i*math.pi/24),.21+.59*math.sin(i*math.pi/24)) for i in range(48)])
for x,y,r in [(.21,.21,.31),(.58,.55,.13),(.54,-.12,.105)]:
    mark(violet if r>.3 else pearl,1.15,[(x+u*r,y+v*r) for u,v in [(0,1),(.25,.25),(1,0),(.25,-.25),(0,-1),(-.25,-.25),(-1,0),(-.25,.25)]])
render('sedative',violet)
