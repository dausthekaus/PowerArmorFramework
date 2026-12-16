"""Build the component blend, export OGRE meshes, then render the imported meshes and their icons."""
from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).resolve().parent))
from paf_mesh import *

def cap(x,y,z,r=.085,c=2):
    rod((x,y,z),(x,y,z+.055),r,c,6)

group('Microprocessor')
box((0,0,.097),(2.65,3.08,.194),5,.048)
box((0,.13,.245),(1.57,1.99,.195),1,.046)
box((0,.13,.372),(1.19,1.66,.117),2,.044)
box((0,.13,.442),(.98,1.41,.04),0,top=12)
for k in (-1,1):
    for i in range(6):
        y=-.615+i*.304
        box((k*.931,y,.255),(.344,.11,.093),3)
        box((k*1.093,y,.23),(.092,.134,.127),7)
        box((k*1.189,y,.202),(.138,.042,.022),7)
    for y in [-1.303,1.3]:
        cap(k*1.125,y,.186,.113,3)
        cap(k*1.125,y,.243,.06,1)
    for n in range(2):
        box((k*(.43+.31*n),1.245,.245),(.2,.22,.09),6)
for j in range(9):
    box((.205*(j-4),-1.348,.204),(.127,.362,.058),3)
for x in [-.63,-.33,0,.33,.63]:
    box((x,-1.005,.215),(.148,.148,.088),1)
cap(-.939,1.04,.205,.074,14)
finish((0,0,0))

group('Servomotor')
def barrel(a,b,r,c,n=16):
    rod((0,a,1.125),(0,b,1.125),r,c,n)
barrel(-1.18,1.24,1.02,0)
barrel(-1.46,-1.15,1.09,2)
barrel(-1.52,-1.465,.801,5)
barrel(-1.65,-1.52,.545,1)
barrel(-1.72,-1.64,.404,7)
barrel(-2.42,-1.72,.235,2,10)
barrel(-2.45,-2.42,.104,1,10)
barrel(1.18,1.39,1.07,7)
barrel(1.39,1.71,.935,5)
for i in range(12):
    a=(i+.5)*pi/6
    x,z=cos(a),sin(a)
    rod((x,-1.14,1.125+z),(x,1.16,1.125+z),.101,5,6)
for i in range(4):
    a=i*pi/2+pi/4
    x,z=.91*cos(a),1.125+.91*sin(a)
    rod((x,-1.555,z),(x,-1.45,z),.103,0,6)
for y in [-.92,.91]: barrel(y-.105,y+.105,1.129,3)
box((0,0,.099),(2.68,2.13,.188),0,.045)
for x in [-1.108,1.108]:
    for y in [-.795,.795]:cap(x,y,.195,.131)
box((1.027,.47,1.106),(.374,.892,.801),1,.049)
for j,c in enumerate([13,3,1]):
    y=.217+j*.269
    line([(1.182,y,1.14),(1.55,y+.062,1.2),(1.84,y+.326,1.03),(2.003,y+.54,.795),(2.29,y+.53,.746)],.079,c,7)
    rod((2.29,y+.53,.746),(2.51,y+.53,.746),.068,7,7)
finish((-.44,.276,0))

group('Powered Frame')
# Folded load-bearing rails with two telescoping rams and a processor socket.
for k in [-1,1]:
    x=1.317*k
    box((x,0,.377),(.438,4.38,.74),0,.077)
    box((x,.06,.784),(.343,3.41,.109),2,.038)
    for y in [-1.868,1.868]:
        box((x,y,.497),(.755,.771,.94),5,.076)
        cap(x,y,.982,.247,2)
        cap(x,y,1.041,.119,1)
    x=k*.842
    rod((x,-1.678,.69),(x,-.08,.69),.248,7,10)
    rod((x,-.213,.69),(x,1.67,.69),.137,2)
    for y in [-1.338,-.138,1.43]:
        rod((x,y-.094,.69),(x,y+.094,.69),.294,1)
for y in [-1.883,1.883]:
    box((0,y,.51),(2.29,.389,.521),2,.048)
box((0,.052,.368),(.87,3.63,.53),0,.046,top=11)
box((0,.29,.804),(1.331,1.591,.442),5,.086)
box((0,.279,1.06),(1.067,1.286,.13),1,.045)
box((0,.279,1.152),(.788,1.101,.101),3,top=12)
for k in [-1,1]:
    box((k*1.344,.02,.894),(.392,.801,.173),3,.028)
    line([(k*1.322,-1.8,1.054),(k*1.58,-1.303,1.289),(k*1.69,-.53,1.144),(k*1.32,.069,1.058)],.076,13)
finish((0,0,0))

group('Reinforced Plates')
for j in range(3):
    z=.181+.369*j
    box((0,.137*j,z),(3.36,3.92,.34),[0,2,5][j],.128)
for x in [-1.233,1.233]:
    box((x,.265,1.143),(.381,3.755,.193),2,.056)
    for y in [-1.35,.25,1.824]: cap(x,y,1.259,.129,1)
box((0,.23,1.116),(1.91,3.44,.2),0,.085)
box((0,.722,1.281),(1.425,1.688,.182),6,.057,top=12)
box((0,-.944,1.281),(1.735,.542,.133),3,top=9)
for y in [-1.302,1.466]:
    box((0,y,.373),(3.51,.274,.726),4,.044)
finish((0,-.14,0))

cam=bpy.data.cameras.new('Components')
cam.type='ORTHO'
s.camera=bpy.data.objects.new('Components',cam)
s.collection.objects.link(s.camera)
def aim(ob,pos,target):
    ob.location=pos
    ob.rotation_euler=(Vector(target)-Vector(pos)).to_track_quat('-Z','Y').to_euler()
def light(pos,power,size,tint):
    bpy.ops.object.light_add(type='AREA',location=pos)
    ob=bpy.context.object
    ob.data.energy=power; ob.data.color=tint
    ob.data.shape='DISK'; ob.data.size=size
    aim(ob,pos,(0,0,0))
light((-5,-6,10),1410,6,(1,.89,.69))
light((7,-2,7),895,5,(.77,.89,1))
light((-2,7,9),1650,5,(1,.84,.65))
s.cycles.samples=14
s.render.image_settings.color_mode='RGBA'
s.render.film_transparent=True
s.render.resolution_x=s.render.resolution_y=192
objects=[]
for ob in parts: ob.hide_render=True
for ob in parts:
    bpy.ops.object.select_all(action='DESELECT')
    ob.select_set(True)
    bpy.context.view_layer.objects.active=ob
    filename='PAF_'+ob.name.replace(' ','')
    mesh=out/(filename+'.mesh')
    result=getattr(bpy.ops,'export').kenshi_ogre_objects(filepath=str(mesh),export_colour=False,export_skeleton=False,
        export_animation=False,export_poses=False,apply_modifiers=False,tangent_format='TANGENT_4')
    assert 'FINISHED' in result
    before=set(s.objects)
    result=getattr(bpy.ops,'import').kenshi_ogre_objects(filepath=str(mesh),import_normals=True,use_selected_skeleton=False,import_animations=False)
    assert 'FINISHED' in result
    loaded,=[v for v in set(s.objects)-before if v.type=='MESH']
    for o in [ob,loaded]: o.data.calc_loop_triangles()
    assert len(loaded.data.loop_triangles)==len(ob.data.loop_triangles) and loaded.data.uv_layers.active
    assert (loaded.dimensions-ob.dimensions).length<.1
    loaded.data.materials.clear()
    loaded.data.materials.append(m)
    if not objects: image.image=bpy.data.images.load(str(out/'PAF_Station.dds'))
    objects.append(loaded)
    print('ROUNDTRIP',ob.name,tuple(loaded.dimensions),len(loaded.data.loop_triangles),flush=True)
    cam.ortho_scale=[4.24,5.98,5.98,5.93][len(objects)-1]
    aim(s.camera,[(3,-5,11),(6,-9,6),(4,-5,10),(4,-6,9)][len(objects)-1],(0,0,ob.dimensions.z*.48))
    s.render.filepath=str(out.parent/'icons'/(filename+'.png'))
    bpy.ops.render.render(write_still=True)
    loaded.hide_render=True
s.render.film_transparent=False
s.render.resolution_x,s.render.resolution_y=1300,820
s.render.filepath=str(art/'Components.png')
cam.ortho_scale=15.1
aim(s.camera,(6,-18,23),(0,0,.54))
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.012))
floor=bpy.context.object
floor.name='Studio floor'
mat=bpy.data.materials.new('Dark basalt')
mat.diffuse_color=(.055,.065,.068,1)
floor.data.materials.append(mat)
for i,(original,loaded) in enumerate(zip(parts,objects)):
    x,y=[(-3.6,1.98),(1.71,2.8),(-1.79,-2.82),(3.32,-1.62)][i]
    for ob in (original,loaded):
        ob.location=(x,y,0)
        ob.rotation_euler.z=[.15,-.6,.04,.13][i]
    loaded.hide_render=False
bpy.ops.render.render(write_still=True)
for ob in objects: bpy.data.objects.remove(ob,do_unlink=True)
image.image=bpy.data.images.get('StationAtlas.png')
floor.hide_set(True)
bpy.ops.object.select_all(action='DESELECT')
for ob in parts:
    ob.hide_render=False
    ob.select_set(True)
bpy.context.view_layer.objects.active=parts[0]
for area in bpy.context.screen.areas:
    if area.type=='VIEW_3D':
        v=area.spaces.active
        v.region_3d.view_distance=14
        v.region_3d.view_location=(0,0,.54)
        v.region_3d.view_rotation=s.camera.rotation_euler.to_quaternion()
        v.shading.color_type='TEXTURE'
        v.overlay.show_overlays=False
bpy.ops.wm.save_as_mainfile(filepath=str(art/'Power Armor Components.blend'))
