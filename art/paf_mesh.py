"""Shared scene, materials and low-poly modelling helpers for PAF assets. Z up, front faces -Y."""
import bpy, bmesh, math, os
from mathutils import Vector, Matrix
from pathlib import Path
from math import sin,cos,pi
import xml.etree.ElementTree as ET

art = Path(__file__).resolve().parent
out = art.parent/'workbench'
bpy.ops.wm.read_homefile(use_empty=True)
if not hasattr(getattr(bpy.ops,"export"),"kenshi_ogre_objects"):
    bpy.ops.preferences.addon_enable(module="bl_ext.user_default.kenshi_io_tools")
s=bpy.context.scene
s.render.engine='CYCLES'
s.cycles.samples=10
s.cycles.use_denoising=True
s.render.resolution_x,s.render.resolution_y=1320,860
s.render.resolution_percentage=100
s.render.image_settings.file_format='PNG'
s.render.filepath=str(art/'Station.png')
s.world=bpy.data.worlds.new('Soft sky')
s.world.color=(.35,.42,.48)
s.view_settings.view_transform='AgX'
s.view_settings.look='AgX - Medium High Contrast'
s.render.use_file_extension=True
bpy.context.preferences.filepaths.save_version=0
m=bpy.data.materials.new('PAF_Station')
m.use_nodes=True
nodes=m.node_tree.nodes
image=nodes.new('ShaderNodeTexImage')
image.location=(-470,250)
image.image=bpy.data.images.load(str(art/'StationAtlas.png'))
image.image.pack()
bs=nodes.get('Principled BSDF')
bs.inputs['Roughness'].default_value=.58
bs.inputs['Metallic'].default_value=.25
m.node_tree.links.new(image.outputs[0],bs.inputs['Base Color'])
parts=[]
def group(name):
    global bm,uv,section
    bm=bmesh.new()
    uv=bm.loops.layers.uv.new('StationUV')
    section=name
def finish(offset=(0,4,0)):
    bmesh.ops.translate(bm,verts=list(bm.verts),vec=offset)  # reserve the origin for the worker
    mesh=bpy.data.meshes.new(section)
    for f in bm.faces: f.material_index=0
    bm.to_mesh(mesh); bm.free()
    mesh.materials.append(m)
    ob=bpy.data.objects.new(section,mesh)
    s.collection.objects.link(ob)
    parts.append(ob)
    return ob
def paint(f,idx,points=None):
    if points is None:
        pts=[v.co for v in f.verts]
        f.normal_update()
        axis=max(range(3),key=lambda i:abs(f.normal[i]))
        a,b=[i for i in range(3) if i!=axis]
        def unit(i):
            v=[p[i] for p in pts]
            return [(x-min(v))/max(.0001,max(v)-min(v)) for x in v]
        points=zip(unit(a),unit(b))
    for loop,(u,v) in zip(f.loops,points):
        loop[uv].uv=((idx%4+.023+.954*u)/4,(3-idx//4+.023+.954*v)/4)
def piece(verts,c,bevel=0,front=None,top=None,rot=None):
    vs=set(verts)
    if bevel:
        bmesh.ops.bevel(bm,geom=list({e for v in vs for e in v.link_edges}),offset=bevel,segments=1,affect='EDGES',clamp_overlap=True)
    # Faces are marked immediately after each primitive so bevel trims can share the atlas.
    for f in bm.faces:
        if f.material_index == 1: continue
        f.normal_update()
        idx=front if front is not None and f.normal.y<-.98 else top if top is not None and f.normal.z>.98 else c
        paint(f,idx)
        f.material_index=1
    if rot:
        pivot,angle,axis=rot
        move=Matrix.Translation(Vector(pivot))
        bmesh.ops.transform(bm,verts=list(vs),matrix=move@Matrix.Rotation(angle,4,axis)@move.inverted())
def box(p,d,c=0,b=0,front=None,top=None,angle=0):
    mat=Matrix.Translation(p)@Matrix.Diagonal((*d,1))
    vs=bmesh.ops.create_cube(bm,size=1,matrix=mat)['verts']
    piece(vs,c,b,front,top,(p,angle,'Z') if angle else None)
def rod(a,b,r,c=2,n=8):
    a,b=Vector(a),Vector(b)
    delta=b-a
    mat=Matrix.Translation((a+b)*.5)@delta.to_track_quat('Z','Y').to_matrix().to_4x4()
    vs=bmesh.ops.create_cone(bm,cap_ends=True,cap_tris=False,segments=n,radius1=r,radius2=r,depth=delta.length,matrix=mat)['verts']
    piece(vs,c)
def line(points,r,c,n=7):
    for a,b in zip(points,points[1:]): rod(a,b,r,c,n)
def arc(p,r,alpha,beta,t,c,n=10,plane='YZ'):
    def point(a):
        x,y,z=p
        return (x,y+r*cos(a),z+r*sin(a)) if plane=='YZ' else (x+r*cos(a),y,z+r*sin(a))
    line([point(alpha+(beta-alpha)*i/n) for i in range(n+1)],t,c)
def bolt(x,y,z,r=.19): rod((x,y,z),(x,y-.17,z),r,2,6)
