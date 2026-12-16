"""Export one module case. Colored markings appear only in the inventory renders."""
import sys
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parent))
from paf_mesh import *
icons=art.parent/'icons'
group('PAF_Module')
box((0,0,.345),(2.92,3.26,.69),0,.135)
box((0,0,.517),(2.96,3.32,.134),1,.045)
box((0,0,.772),(2.97,3.3,.394),5,.121)
box((0,.146,.97),(2.19,2.29,.134),2,.058)
box((0,.146,1.043),(1.99,2.09,.04),1,top=12)
for x in (-1.297,1.297):
    box((x,0,.989),(.191,2.37,.107),0,.038)
    for y in [-1.347,1.347]:
        rod((x,y,.94),(x,y,1.052),.111,2,8)
        rod((x,y,1.052),(x,y,1.064),.05,1,6)
box((0,-1.346,.977),(1.93,.34,.066),1,top=9)
box((0,-1.694,.337),(1.75,.145,.395),1,.047)
for j in range(7):
    box((.224*(j-3),-1.805,.36),(.117,.147,.197),3,.02)
for j in range(6):
    box((1.473,-.86+.345*j,.337),(.066,.137,.366),1)
for x in [-.757,-.51,-.263]:
    rod((x,1.426,.931),(x,1.426,1.046),.079,14 if x<-.7 else 3,8)
case=finish((0,0,0))
cam=bpy.data.cameras.new('Module camera')
cam.type='ORTHO'
cam.ortho_scale=5.66
s.camera=bpy.data.objects.new('Module camera',cam)
s.collection.objects.link(s.camera)
def aim(ob,pos):
    ob.location=pos
    ob.rotation_euler=(Vector((0,0,.54))-Vector(pos)).to_track_quat('-Z','Y').to_euler()
aim(s.camera,(4,-7,10))
for pos,w,c in [((-4,-5,9),929,(1,.87,.68)),((6,-1,5),682,(.68,.85,1)),((-1,6,8),968,(1,.91,.79))]:
    bpy.ops.object.light_add(type='AREA',location=pos)
    lamp=bpy.context.object
    lamp.data.energy=w; lamp.data.size=5; lamp.data.color=c
    aim(lamp,pos)
s.render.resolution_x=s.render.resolution_y=640
s.cycles.samples=12
s.render.film_transparent=True
s.render.image_settings.color_mode='RGBA'
s.render.filepath=str(art/'Module.png')
bpy.ops.object.select_all(action='DESELECT')
case.select_set(True)
bpy.context.view_layer.objects.active=case
for area in bpy.context.screen.areas:
    if area.type=='VIEW_3D':
        v=area.spaces.active
        v.region_3d.view_distance=6
        v.region_3d.view_location=(0,0,.54)
        v.region_3d.view_rotation=s.camera.rotation_euler.to_quaternion()
        v.shading.color_type='TEXTURE'
        v.overlay.show_overlays=False
bpy.ops.wm.save_as_mainfile(filepath=str(art/'Power Armor Module.blend'))
mesh=out/'PAF_Module.mesh'
assert 'FINISHED' in getattr(bpy.ops,'export').kenshi_ogre_objects(filepath=str(mesh),export_colour=False,
    export_skeleton=False,export_animation=False,export_poses=False,apply_modifiers=False,tangent_format='TANGENT_4')
case.hide_render=True
before=set(s.objects)
assert 'FINISHED' in getattr(bpy.ops,'import').kenshi_ogre_objects(filepath=str(mesh),import_normals=True,use_selected_skeleton=False,import_animations=False)
loaded,=[o for o in set(s.objects)-before if o.type=='MESH']
for ob in [loaded,case]: ob.data.calc_loop_triangles()
assert len(loaded.data.loop_triangles)==len(case.data.loop_triangles) and loaded.data.uv_layers.active
assert (case.dimensions-loaded.dimensions).length<.1
loaded.data.materials.clear()
loaded.data.materials.append(m)
image.image=bpy.data.images.load(str(out/'PAF_Station.dds'))
print('MODULE ROUNDTRIP',len(loaded.data.loop_triangles),flush=True)
bpy.ops.render.render(write_still=True)
# The printed key and color band stay legible at a 2x2 inventory footprint.
s.render.resolution_x=s.render.resolution_y=192
cam.ortho_scale=4.39
aim(s.camera,(1.67,-4.1,11))
def ink(name,rgb):
    mat=bpy.data.materials.new(name)
    mat.diffuse_color=(*rgb,1)
    mat.use_nodes=True
    mat.node_tree.nodes.get("Principled BSDF").inputs["Base Color"].default_value=(*rgb,1)
    return mat
def panel(loc,size,mat):
    bpy.ops.mesh.primitive_cube_add(size=1,location=loc)
    ob=bpy.context.object
    ob.dimensions=size
    ob.data.materials.append(mat)
    return ob
dark=ink('Graphite',(.008,.012,.014))
panel((0,.146,1.07),(2,2.1,.016),dark)
stripe=panel((0,.146,1.088),(1.885,1.963,.018),dark)
panel((0,.146,1.103),(1.664,1.751,.018),dark)
band=panel((0,-1.345,1.023),(2.07,.303,.041),dark)
bpy.ops.object.text_add(location=(0,.139,1.122))
letter=bpy.context.object
letter.data.font=bpy.data.fonts.load('/usr/share/fonts/adobe-source-code-pro-fonts/SourceCodePro-Bold.otf')
letter.data.align_x='CENTER';letter.data.align_y='CENTER'
letter.data.materials.append(dark)
for key,glyph,color in [('strength','S',(.98,.085,.03)),('dexterity','D',(.018,.48,.99)),('toughness','T',(1,.53,.018)),
                         ('generator','+',(.04,.95,.31)),('athletics','A',(.66,.17,1)),
                         ('perception','P',(.015,.88,.96)),('melee_attack','ATK',(.99,.23,.019)),
                         ('martial_arts','MA',(.99,.045,.39)),
                         ('visor','V',(.06,.95,.72)),
                         ('improved_servos','S+',(.99,.47,.035)),
                         ('lightweight_plates','LP',(.56,.78,.99))]:
    pigment=ink(key,color)
    for ob in [stripe,band,letter]: ob.data.materials[0]=pigment
    letter.data.size={1:2.14,2:1.34,3:.87}[len(glyph)]
    letter.data.body=glyph
    s.render.filepath=str(icons/(key+'.png'))
    bpy.ops.render.render(write_still=True)
