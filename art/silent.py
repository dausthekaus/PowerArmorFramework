# Use the existing PAF module case and stencil with a teal suppression marking.
from pathlib import Path
import bpy
from mathutils import Vector
root=Path(__file__).resolve().parent
art=root
bpy.ops.wm.open_mainfile(filepath=str(art/'Power Armor Module.blend'),load_ui=False,use_scripts=False)
s=bpy.context.scene;cam=s.camera.data
icons=root.parent/'icons'
def aim(ob,pos):
 ob.location=pos
 ob.rotation_euler=(Vector((0,0,.54))-Vector(pos)).to_track_quat('-Z','Y').to_euler()
stencil=(art/'modules.py').read_text().split('# The printed key')[1].split('\n',1)[1]
exec(stencil.split('for key,glyph,color in')[0])
key,glyph,color='c1_silent','STL',(.35,1.,.67)
exec('if True:\n'+'    pigment=ink'+stencil.split('    pigment=ink')[1])
