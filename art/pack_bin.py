"""Weatherproof luggage crate. Same skids and collision envelope as the four parts bins."""
import sys
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parent))
from paf_mesh import *
m.name='PAF_Storage'
image.image=bpy.data.images.load(str(out/'PAF_Storage.dds'))
image.image.pack()
group('PAF_PackBin')
box((0,0,4.2),(13.75,10.35,7.71),5,.39)
box((0,0,1.04),(14.05,10.71,1.13),1,.16)
box((0,0,7.63),(14.18,10.8,.59),1,.1)
box((0,0,8.31),(14.42,11.06,1.04),0,.23)
box((0,0,8.79),(13.55,10.1,.37),5,.11)
for side in (-1,1):
    x=side*5.25
    box((x,0,.42),(2.2,10.57,.84),4,.14)
    box((x,0,4.91),(1.63,11.14,8.57),0,.12)
    box((x,-5.59,6.99),(1.34,.43,2.9),2,.16)
    box((x,-5.85,6.91),(.86,.2,1.89),1,.09)
    box((x,-5.97,6.66),(.71,.1,.57),3,.035)
    for z in (2,4.7):rod((x,-5.5,z),(x,-5.73,z),.24,2,6)
    for y in (-2,2):box((side*6.99,y,5.88),(.63,.8,1.78),1,.14)
    rod((side*7.28,-2.38,5.68),(side*7.28,2.38,5.68),.31,2)
    for z in (2.35,3.31,4.27):box((side*6.9,0,z),(.24,7.52,.53),0,.09)
    box((x,5.64,7.67),(1.32,.46,2),2,.1)
# Embossed rucksack pictogram, legible from the front and from above.
for top in (True,False):
    def badge(x,z,w,h,c,k):
        if top:box((x,z,8.99+.07*k),(w,h,.083),c)
        else:box((x,-5.21-.08*k,4.52+z),(w,.092,h),c)
    badge(0,0,6.76,5.28,1,0)
    badge(0,1.68,1.41,.78,2,1)
    badge(0,1.7,.89,.37,1,2)
    badge(0,-.19,3.03,3.36,2,1)
    badge(0,.55,2.61,.41,0,2)
    badge(0,-.78,2.28,1.08,0,2)
    for x in (-1.98,1.98):badge(x,-.83,.58,1.59,3,1)
ob=finish((0,9,0))
bpy.context.view_layer.objects.active=ob
ob.select_set(True)
assert 'FINISHED' in getattr(bpy.ops,'export').kenshi_ogre_objects(filepath=str(out/'PAF_PackBin.mesh'),export_colour=False,export_skeleton=False,export_animation=False,export_poses=False,apply_modifiers=False,tangent_format='TANGENT_4')
def aim(obj):
    obj.rotation_euler=(Vector((0,9,4.6))-obj.location).to_track_quat('-Z','Y').to_euler()
bpy.ops.object.camera_add(location=(19,-29,29))
s.camera=bpy.context.object
aim(s.camera)
s.camera.data.type='ORTHO';s.camera.data.ortho_scale=23
for loc,power in [((-15,-14,24),18000),((18,0,13),6400),((0,22,22),8000)]:
    bpy.ops.object.light_add(type='AREA',location=loc)
    lamp=bpy.context.object
    lamp.data.energy=power;lamp.data.size=18;aim(lamp)
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.03))
floor=bpy.data.materials.new('Slate')
floor.diffuse_color=(.062,.074,.093,1)
bpy.context.object.data.materials.append(floor)
s.render.resolution_x=s.render.resolution_y=660
s.render.filepath=str(art/'PackBin.png')
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(art/'PackBin.blend'))
bpy.ops.render.render(write_still=True)
