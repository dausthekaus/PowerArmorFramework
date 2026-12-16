"""Run in background Blender with Kenshi IO enabled after atlas.py."""
import sys
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parent))
from paf_mesh import *
group('01 • Welded frame')
for x in [-26.4,7.5]:
    for y in [1.3,13.7]:
        box((x,y,5.2),(1.7,1.7,10),0,.12)
        box((x,y,.45),(2.65,2.65,.86),4,.13)
        box((x,y,2),(1.87,1.87,1.5),5,.08)
    box((x,7.5,2.5),(1.35,13,1.1),0,.08)
    rod((x,2,6.4),(x,6,9.6),.51,2,6)
box((-9.5,13.65,3),(35,1.2,1.6),4,.09)
box((-9.5,7.5,9.53),(36.8,14.8,1.6),0,.14)
box((-9.5,7.5,10.47),(38,16.4,1.28),2,.19,front=4)
box((-10,-.76,10.46),(21,.15,.73),3,.04)
for x in [-27,-25,-21,-18,-8,1,6,8]: bolt(x,-.84,10.47,.22)
box((-10,8,2.35),(32,10.5,.65),0,.08)
box((-19.8,7,5.65),(11.1,12,7.5),5,.21)
for j in range(3):
    z=3.48+2.26*j
    box((-19.8,.82,z),(10.33,.46,2.05),0,.06)
    box((-19.8,.53,z),(9.96,.23,1.79),5,.05)
    box((-19.8,.15,z+.15),(3.1,.6,.45),2,.06)
    box((-23.16,.37,z), (1.52,.11,.72),6)
box((2.4,7,5.45),(8,10,6.2),4,.2,front=11)
for x in [0,1.1,2.2]: rod((x,1.93,7.75),(x,1.68,7.75),.26,14 if x==0 else 3)
for x in [-11,-9,-7]:
    rod((x,6,2.7),(x,6,6.6),.86,7)
    rod((x,6,6.6),(x,6,7.2),.54,1)
finish()

group('02 • Tool wall and task light')
for x in [-27.2,8.2]:
    box((x,14.5,16.5),(1.25,1.6,12.7),0,.12)
    box((x,14.42,12.9),(1.55,1.85,3),4,.08)
    for z in [12.1,13.6,21.9]: bolt(x,13.46,z)
box((-9.5,14.62,16.95),(34.8,.78,10.8),5,.12,front=10)
box((-9.5,14.55,22.58),(37.4,1.9,1.32),5,.14)
box((-8,13.29,20.52),(28,.46,.53),2)
box((-6,12,22.58),(21,3.35,.95),0,.1)
box((-6,10.25,22.36),(19,.28,.47),15)
box((-6,11.64,22.03),(19.3,2.7,.22),15)
for x in [-14,-7,0]:
    box((x,11.93,22.6),(.34,3.81,1.14),4)
# Graduated open-end wrenches, drivers and pliers
for x,k in [(-11,1),(-8.35,.85),(-6,.72)]:
    bolt(x,13.1,20.52)
    rod((x,13.15,19.88),(x,12.46,19.88),.18,7)
    arc((x,12.63,19.87),.47*k,0,2*pi,.18*k,2,8,'XZ')
    z=19.87-5.23*k
    box((x,12.63,(z+19.48)/2),(.47*k,.4,19.52-z),2)
    arc((x,12.63,z),.82*k,-.57,pi+.57,.29*k,2,7,'XZ')
for x in [-3.7,-2.05,-.4]:
    box((x,12.74,18.7),(.45,.7,1.3),1)
    rod((x,12.28,18.46),(x,12.28,20.14),.39,13 if x< -1 else 3)
    rod((x,12.28,14.8),(x,12.28,18.5),.143)
for k in [-1,1]:
    rod((3.1+k*.46,12.7,20.4),(3.1-k*.77,12.7,15.4),.24,2)
    rod((3.1-k*.35,12.7,17.7),(3.1-k*.92,12.7,14.6),.32,13)
bolt(3.1,12.48,18.46,.4)
box((-20,13.96,20.92),(8.2,.38,2.86),0,.04,front=12)
finish()
group('03 • Diagnostic terminal')
box((-20,8.8,11.6),(11,7,.96),1,.19)
box((-20,9.5,14.82),(11.86,7.1,6.9),5,.52)
box((-20,5.85,14.89),(11.2,1.02,6.62),6,.27)
box((-21.1,5.25,14.89),(8.3,.61,5.53),1,.22)
box((-21.1,4.91,14.89),(7.74,.17,4.92),8,.06)
box((-15.86,5.24,15.75),(1.63,.33,3.61),0,.05,front=11)
for z,c in [(12.85,7),(13.51,14)]:
    rod((-15.92,5.24,z),(-15.92,4.83,z),.28,c,10)
for x in [-23.6,-22.6,-21.6,-20.6,-19.6,-18.6,-17.6,-16.6]:
    box((x,9.5,18.28),(.41,3.7,.08),1)
box((-19.4,2.39,11.42),(10.6,3.83,.62),6,.14)
box((-19.4,2.39,11.78),(10.1,3.41,.19),1)
for j in range(4):
    for i in range(12):
        if j==0 and i in [3,4,5,6,7]: continue
        box((-23.8+.8*i,1.21+.8*j,11.95),(.67,.61,.31),3 if i==11 else 2)
box((-19.8,1.21,11.95),(3.84,.61,.32),6)
line([(-25,9,14),(-26.68,9,13),(-26.4,6.8,11.54),(-25.5,3.1,11.4),(-24,2,11.45)],.14,1)
line([(-25,10,15),(-28.98,10,14),(-29.4,8,8),(-28.4,5,5),(-25,4,4)],.24,1)
finish()

group('04 • Assembly jig and loose parts')
box((-5.5,5.7,11.24),(13,9.3,.24),5,.06)
for x in [-11.25,-.1]:
    for y in [1.83,9.77]: rod((x,y,11.35),(x,y,11.51),.25,2)
for z,r,c in [(11.5,2.56,1),(11.86,2.27,2),(12.54,1.88,7),(13.1,2.05,0),(13.48,1.45,2),(13.84,.8,1)]:
    rod((-6.9,6,z-.22),(-6.9,6,z+.23),r,c,12)
for i in range(8):
    a=i*pi/4
    x,y=-6.9+1.7*cos(a),6+1.7*sin(a)
    rod((x,y,13.26),(x,y,13.58),.19,3,6)
rod((-3.66,2.46,11.63),(-1.5,7.17,11.63),.23,2)
rod((-3.76,2.3,11.72),(-2.8,4.38,11.72),.39,13)
box((4.6,4.35,11.81),(6,6,1.38),0,.21)
box((4.6,4.35,12.86),(3.1,5.6,1.36),5,.12)
for x in [2.65,6.55]:
    box((x,4.4,13.66),(1.44,5.63,3.2),5,.18)
    box((x,4.4,15.2),(1.69,5.83,.58),2,.1)
rod((1.6,4.4,12.68),(8.5,4.4,12.68),.56,2)
rod((8.5,3.02,11.8),(8.5,5.78,13.56),.19,7)
for x,y in [(2.6,10.4),(5.85,10.4)]:
    rod((x,y,11.09),(x,y,13.52),1.14,4 if x<4 else 7,10)
    for z in [11.32,13.5]: rod((x,y,z-.13),(x,y,z+.13),1.19,2,10)
    rod((x,y,13.6),(x,y,13.92),.62,1)
finish()

group('05 • Armor gantry')
box((19.5,6,.65),(18.6,18.4,1.28),0,.22,front=9,top=10)
for x in (11.7,27.3):
    box((x,6,1.48),(1.98,18,.47),4,.1)
    box((x,10,13.38),(1.73,2.17,24.6),0,.12)
    box((x,10,14.54),(1.88,2.37,12.2),3,.1)
    box((x,10,5.46),(2.55,2.61,8.21),5,.16)
    box((x,10,24.1),(2.5,2.81,4),4,.14)
    box((x,6.95,25.35),(2.01,9.2,1.91),0,.12)
    rod((x,9.6,18.9),(x,3.72,25.05),.74,2,6)
    rod((x,9.56,7.7),(x,.13,1.98),.68,2,6)
    for z in [3,7,12,15,18,23,25]: bolt(x,8.54 if z<9 or z>20 else 8.78,z,.32)
box((19.5,10,25.35),(17.9,2.25,1.98),0,.12)
box((19.5,3.25,25.35),(19.28,2.91,2.36),3,.2,front=9)
box((19.5,1.66,25.35),(6,.36,2.8),0,.05,front=12)
for x in [12.07,26.93]:
    box((x,3.25,25.41),(1.27,3.41,2.84),0,.11)
    bolt(x,1.52,25.35,.4)
for z in [4.2,13.31,21.57]:
    box((19.5,10.33,z),(15.7,1.47,1.29),5,.11)
for x in [15.65,23.35]:
    box((x,3.25,23.53),(2.46,2.3,1.68),0,.19)
    for dx in [-.53,.53]: rod((x+dx,3.25,21.3),(x+dx,3.25,23.03),.18,7)
    rod((x+1,3.25,21.1),(x-1,3.25,21.1),.94,4,12)
    rod((x+1.2,3.25,21.1),(x-1.2,3.25,21.1),.41,2,8)
    rod((x,3.25,21.2),(x,3.25,18.7),.47,2)
    arc((x,1.78,18.75),1.47,0,-pi,.47,2)
    rod((x,.31,18.75),(x,.31,19.62),.53,3)
    box((x,9.33,14.06),(3.4,2.66,4.6),1,.39)
    box((x,7.9,14.06),(2.84,.64,3.82),4,.12)
    box((x,4.72,1.94),(4.42,7,1.13),1,.19,top=11)
    box((x,8.22,2.38),(4.4,.89,1.98),2,.15)
line([(27.6,9,23.8),(29.2,8,22.6),(29.5,6,15),(29.4,6.2,9.8),(28,7,8),(27.4,9,7.3)],.28,1)
line([(27.6,9,23.4),(28.6,8,22.1),(28.8,7,14.8),(28.8,7.4,10.2),(27.5,9,8)],.16,7)
box((11.68,8.1,12.24),(2.7,1.79,4.54),3,.15)
box((11.68,7.05,12.24),(2.06,.49,3.86),1,.11)
for z,c in [(13.32,14),(12.21,3),(11,13)]:
    rod((11.68,6.95,z),(11.68,6.56,z),.4,c,10)
finish()

root=ET.Element('NXUSTREAM2')
scene=ET.SubElement(ET.SubElement(root,'NxuPhysicsCollection',id='PAF',sdkVersion='285',nxuVersion='103'),'NxSceneDesc',id='Station')
for name,center,half in [('Desk',(-9.5,7.5,5.55),(19,8.2,5.55)),('Panel',(-9.5,14,16.95),(18.7,1.45,5.95)),
                          ('Terminal',(-20,9.35,14.7),(5.92,4.5,3.55)),('Rack',(19.5,6,13.25),(9.42,9.2,13.25))]:
    actor=ET.SubElement(scene,'NxActorDesc',id=name,hasBody='false')
    ET.SubElement(actor,'globalPose').text='1 0 0 0 1 0 0 0 1 0 0 0'
    shape=ET.SubElement(actor,'NxBoxShapeDesc',dimensions=' '.join(map(str,half)))
    ET.SubElement(ET.SubElement(shape,'NxShapeDesc',name=name),'localPose').text='1 0 0 0 1 0 0 0 1 '+' '.join(map(str,(center[0],center[1]+4,center[2])))
ET.indent(root)
ET.ElementTree(root).write(out/'PAF_Station_COL.xml')
def aim(ob,loc,target=(0,10,12)):
    ob.location=loc
    ob.rotation_euler=(Vector(target)-Vector(loc)).to_track_quat('-Z','Y').to_euler()
cam=bpy.data.cameras.new('Workbench')
cam.type='ORTHO'
cam.ortho_scale=78
s.camera=bpy.data.objects.new('Workbench',cam)
s.collection.objects.link(s.camera)
aim(s.camera,(49,-106,65))
for loc,power,size,color in [((-33,-29,60),48000,37,(1,.82,.67)),((32,-19,37),26000,27,(.77,.92,1)),((0,34,51),54000,31,(1,.87,.68))]:
    bpy.ops.object.light_add(type='AREA')
    ob=bpy.context.object
    ob.data.energy=power
    ob.data.color=color
    ob.data.shape='DISK'; ob.data.size=size
    aim(ob,loc)
bpy.ops.mesh.primitive_plane_add(size=800,location=(0,0,-.06))
plane=bpy.context.object
plane.name='Studio floor • exclude from export'
floor=bpy.data.materials.new('Studio slate')
floor.diffuse_color=(.062,.073,.078,1)
plane.data.materials.append(floor)
plane.hide_set(True)
bpy.ops.object.select_all(action='DESELECT')
for p in parts: p.select_set(True)
bpy.context.view_layer.objects.active=parts[0]
for area in bpy.context.screen.areas:
    if area.type=='VIEW_3D':
        area.spaces.active.region_3d.view_distance=70
        area.spaces.active.region_3d.view_location=(0,10,12)
        area.spaces.active.region_3d.view_rotation=s.camera.rotation_euler.to_quaternion()
        area.spaces.active.shading.color_type='TEXTURE'
        area.spaces.active.overlay.show_overlays=False
bpy.ops.wm.save_as_mainfile(filepath=str(art/'Power Armor Workbench.blend'))
bpy.ops.object.join()
station=bpy.context.object
station.name='PAF_Station'
station.data.calc_loop_triangles()
print('STATION',len(station.data.loop_triangles),'triangles',tuple(station.dimensions),flush=True)
result=getattr(bpy.ops,'export').kenshi_ogre_objects(filepath=str(out/'PAF_Station.mesh'),export_colour=False,
    export_skeleton=False,export_animation=False,export_poses=False,apply_modifiers=False,tangent_format='TANGENT_4')
assert 'FINISHED' in result
# Render the actual round-tripped OGRE mesh with its game texture.
station.hide_render=True
before=set(s.objects)
result=getattr(bpy.ops,'import').kenshi_ogre_objects(filepath=str(out/'PAF_Station.mesh'),import_normals=True,
    use_selected_skeleton=False,import_animations=False)
assert 'FINISHED' in result
loaded,=[ob for ob in set(s.objects)-before if ob.type=='MESH']
loaded.data.calc_loop_triangles()
assert len(loaded.data.loop_triangles)==len(station.data.loop_triangles) and loaded.data.uv_layers.active
assert (loaded.dimensions-station.dimensions).length<.1
loaded.data.materials.clear()
loaded.data.materials.append(m)
image.image=bpy.data.images.load(str(out/'PAF_Station.dds'))
print("ROUNDTRIP",loaded.dimensions[:],len(loaded.data.loop_triangles),flush=True)
bpy.ops.render.render(write_still=True)
