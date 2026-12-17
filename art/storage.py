"""Build the four labelled variants of one parts crate and the compact module chest."""
import sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parent))
from paf_mesh import *

m.name = 'PAF_Storage'
image.image = bpy.data.images.load(str(art/'StorageAtlas.png'))
image.image.pack()

def crate(tag):
    # Recessed panels, replaceable skids, steel corner protectors and two over-centre catches.
    box((0,0,4.2),(13.6,10.1,7.45),5,.38)
    box((0,0,1.02),(14,10.45,1.04),0,.16)
    box((0,0,7.46),(14,10.47,.66),1,.1)
    box((0,0,8.15),(14.35,10.8,1.05),0,.23)
    box((0,0,8.66),(13.56,10.12,.28),5,.1)
    box((0,-5.09,4.38),(10.6,.19,4.9),0,.09)
    box((0,-5.24,4.38),(6.84,.19,4.21),2,.07,front=tag)
    box((0,-.15,8.83),(7.26,6,.14),0,.06,top=tag)
    for sign in (-1,1):
        x = sign*5.1
        box((x,0,.42),(2.2,10.57,.84),4,.14)
        box((x,0,8.9),(1.05,10.32,.48),2,.12)
        for y in (-4.59,4.59):
            box((sign*6.24,y,4.39),(1.64,1.57,6.7),0,.17)
            box((sign*6.24,y,1.36),(1.76,1.76,1.63),2,.14)
            box((sign*6.24,y,7.61),(1.85,1.79,1.68),4,.12)
            rod((x,y,9.06),(x,y,9.22),.25,1,6)
        for z in (2.65,5.97): bolt(sign*6.26,-5.39,z,.24)
        box((x,-5.39,6.63),(1.28,.46,3.22),1,.11)
        box((x,-5.68,6.85),(.88,.24,2.28),2,.09)
        rod((x-.65,-5.83,7.76),(x+.65,-5.83,7.76),.24,7)
        box((x,-5.84,5.91),(1.09,.27,.58),3,.06)
        for z in (3.32,4.35,5.38):
            box((sign*6.84,0,z),(.19,6.82,.52),0,.08)
        for y in (-1.9,1.9):
            box((sign*7.02,y,5.81),(.54,.79,1.51),2,.08)
        rod((sign*7.34,-2.21,5.99),(sign*7.34,2.21,5.99),.33,1)
        box((x,5.21,7.16),(1.98,.34,2.43),0,.1)
        rod((x-1.05,5.48,7.58),(x+1.05,5.48,7.58),.34,2)
    box((0,-5.29,1),(7.82,.16,.67),0,front=9)

def chest():
    # A smaller instrument case with a deep seal, hinged lid and a powered lock.
    box((0,0,2.73),(12.4,7.58,4.97),0,.43)
    box((0,0,.57),(12.67,7.82,1.1),1,.23)
    box((0,0,2.59),(12.59,7.72,3),5,.24)
    box((0,0,4.04),(12.83,7.97,.7),2,.13)
    box((0,0,4.5),(12.84,8.02,.35),1,.06)
    box((0,0,5.32),(13.16,8.3,1.47),5,.34)
    box((0,0,6.01),(11.52,6.64,.62),0,.24)
    box((0,0,6.36),(6.72,5.47,.15),2,.06,top=15)
    box((0,-3.94,2.46),(6.78,.33,2.68),1,.14)
    box((0,-4.19,2.51),(5.73,.26,1.78),2,.09)
    box((0,-4.37,2.51),(5.22,.19,1.36),1,.05)
    for j in range(5):
        box((-1.76+.52*j,-4.49,2.51),(.29,.14,.72),14 if j<4 else 5)
    rod((1.52,-4.45,2.54),(1.52,-4.68,2.54),.48,7,10)
    box((1.52,-4.71,2.54),(.14,.1,.64),1)
    for side in (-1,1):
        x=side*4.66
        box((x,0,5.56),(1.24,8.5,1.81),2,.18)
        box((x,-4.08,3.76),(1.63,.58,3.98),1,.13)
        box((x,-4.44,3.92),(1.13,.33,3.13),3,.11)
        rod((x-.75,-4.58,4.52),(x+.75,-4.58,4.52),.24,0)
        bolt(x,-4.62,2.91,.27)
        rod((x-1,4.14,4.46),(x+1,4.14,4.46),.37,2)
        for y in (-2.84,2.84):
            box((side*5.75,y,1.12),(1.46,2.2,2.22),4,.22)
            rod((x,y,6.39),(x,y,6.54),.22,1,6)
        for y in (-1.5,1.5):
            box((side*6.37,y,2.58),(.54,.65,1.42),2,.11)
        rod((side*6.65,-1.64,2.7),(side*6.65,1.64,2.7),.24,1)
    box((0,-4.18,5.38),(6.94,.16,.7),0,front=9)

def collision(name,half):
    root=ET.Element('NXUSTREAM2')
    collection=ET.SubElement(root,'NxuPhysicsCollection',id='PAF',sdkVersion='285',nxuVersion='103')
    scene=ET.SubElement(collection,'NxSceneDesc',id=name)
    actor=ET.SubElement(scene,'NxActorDesc',id=name,hasBody='false')
    ET.SubElement(actor,'globalPose').text='1 0 0 0 1 0 0 0 1 0 0 0'
    shape=ET.SubElement(actor,'NxBoxShapeDesc',dimensions=' '.join(map(str,half)))
    ET.SubElement(ET.SubElement(shape,'NxShapeDesc',name=name),'localPose').text=f'1 0 0 0 1 0 0 0 1 0 {half[1]+3} {half[2]}'
    ET.indent(root)
    ET.ElementTree(root).write(out/f'PAF_{name}_COL.xml')

collision('Crate',(7.6,6,4.61))
collision('Chest',(6.9,4.8,3.27))
for asset,tag,position in [('ProcessorBin',8,(-13,14,0)),('ServoBin',10,(5,14,0)),
                           ('FrameBin',12,(-18,-8,0)),('PlateBin',13,(18,-8,0)),('ModuleChest',15,(0,-10,0))]:
    group('PAF_'+asset)
    if tag==15: chest()
    else: crate(tag)
    ob=finish((0,7.8 if tag==15 else 9,0))
    bpy.ops.object.select_all(action='DESELECT')
    ob.select_set(True)
    bpy.context.view_layer.objects.active=ob
    path=str(out/f'PAF_{asset}.mesh')
    assert 'FINISHED' in getattr(bpy.ops,'export').kenshi_ogre_objects(filepath=path,export_colour=False,
        export_skeleton=False,export_animation=False,export_poses=False,apply_modifiers=False,tangent_format='TANGENT_4')
    before=set(s.objects)
    assert 'FINISHED' in getattr(bpy.ops,'import').kenshi_ogre_objects(filepath=path,import_normals=True,
        use_selected_skeleton=False,import_animations=False)
    loaded,=[obj for obj in set(s.objects)-before if obj.type=='MESH']
    for obj in (ob,loaded): obj.data.calc_loop_triangles()
    assert loaded.data.uv_layers.active and (loaded.dimensions-ob.dimensions).length<.1
    assert len(loaded.data.loop_triangles)==len(ob.data.loop_triangles)<3500
    print(asset, len(loaded.data.loop_triangles), 'triangles', loaded.dimensions[:],flush=True)
    bpy.data.objects.remove(loaded,do_unlink=True)
    ob.location=position

def aim(ob,loc):
    ob.location=loc
    ob.rotation_euler=(Vector((0,10,4))-Vector(loc)).to_track_quat('-Z','Y').to_euler()

cam=bpy.data.cameras.new('Storage')
cam.type='ORTHO'
cam.ortho_scale=63
s.camera=bpy.data.objects.new('Storage',cam)
s.collection.objects.link(s.camera)
aim(s.camera,(29,-96,81))
for loc,power,size,color in [((-30,-29,57),51000,37,(1,.83,.68)),((33,-12,36),25500,24,(.69,.88,1)),((0,44,42),43000,31,(1,.85,.65))]:
    bpy.ops.object.light_add(type='AREA')
    ob=bpy.context.object
    ob.data.energy=power
    ob.data.color=color
    ob.data.shape='DISK'
    ob.data.size=size
    aim(ob,loc)
bpy.ops.mesh.primitive_plane_add(size=400,location=(0,0,-.025))
floor=bpy.data.materials.new('Slate')
floor.diffuse_color=(.048,.063,.069,1)
bpy.context.object.data.materials.append(floor)
bpy.context.object.hide_set(True)
s.render.filepath=str(art/'Storage.png')
s.render.resolution_x,s.render.resolution_y=1440,940
for area in bpy.context.screen.areas:
    if area.type=='VIEW_3D':
        space=area.spaces.active
        space.region_3d.view_distance=56
        space.region_3d.view_location=(0,10,4)
        space.region_3d.view_rotation=s.camera.rotation_euler.to_quaternion()
        space.shading.color_type='TEXTURE'
        space.overlay.show_overlays=False
bpy.ops.wm.save_as_mainfile(filepath=str(art/'Power Armor Storage.blend'))
image.image=bpy.data.images.load(str(out/'PAF_Storage.dds'))
bpy.ops.render.render(write_still=True)
