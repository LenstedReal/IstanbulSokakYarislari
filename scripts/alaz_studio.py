"""blender -b -t 2 -P scripts/alaz_studio.py -- model.glb /tmp/front.jpg front 1280 12"""
import bpy,math,sys
from mathutils import Vector
src,dest,view,size,samples=sys.argv[sys.argv.index('--')+1:]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=src)
s=bpy.context.scene
s.world=bpy.data.worlds.new('Daylight')
s.world.color=(.52,.57,.65)
s.render.engine='CYCLES'
s.cycles.samples=int(samples);s.cycles.use_denoising=False
s.cycles.max_bounces=3;s.cycles.diffuse_bounces=1;s.cycles.glossy_bounces=2;s.cycles.sample_clamp_indirect=1.7
s.render.resolution_x=int(size);s.render.resolution_y=int(size)*9//16
s.render.resolution_percentage=100
s.render.image_settings.file_format='JPEG';s.render.image_settings.quality=96
s.render.filepath=dest
s.view_settings.view_transform='AgX'
s.view_settings.look='AgX - Medium High Contrast'
s.view_settings.exposure=-.95
for m in bpy.data.materials:
    if m.name=='glass':
        p=m.node_tree.nodes.get('Principled BSDF')
        if p:p.inputs['IOR'].default_value=1.46
    if m.name in ('drl','tl'):
        p=m.node_tree.nodes.get('Principled BSDF')
        if p:p.inputs['Emission Strength'].default_value=5
def aim(obj,target):
    obj.rotation_euler=(Vector(target)-obj.location).to_track_quat('-Z','Y').to_euler()
def light(x,y,z,w,h,power,color):
    bpy.ops.object.light_add(type='AREA',location=(x,y,z))
    a=bpy.context.object;a.data.energy=power;a.data.shape='RECTANGLE'
    a.data.size=w;a.data.size_y=h;a.data.color=color
    aim(a,(0,0,.63))
light(2,-1,5,6,1.4,610,(1,.96,.91))
light(-4,1,3,7,1.1,740,(.82,.9,1))
light(0,5,3,5,2,700,(1,1,1))
light(4,-5,2,3,2,365,(1,.92,.83))
light(5,1,1.7,1,4,260,(.7,.88,1))
if view!='under':
    bpy.ops.mesh.primitive_plane_add(size=180,location=(0,0,-.002))
    floor=bpy.data.materials.new('Porcelain')
    floor.use_nodes=True
    sh=floor.node_tree.nodes.get('Principled BSDF')
    sh.inputs['Base Color'].default_value=(.275,.31,.363,1)
    sh.inputs['Roughness'].default_value=.31
    bpy.context.object.data.materials.append(floor)
else:light(2,0,-4,5,4,560,(1,1,1))
poses={'front':((5.1,-6.27,2.21),(0,-.22,.62),53),'back':((-5.48,6.2,2.64),(0,.18,.6),53),'side':((9,0,1.32),(0,0,.62),57),'under':((1,-2,-8),(0,0,.35),45),'inside':((.02,.302,1.047),(.09,-.45,.54),19),'detail':((1.93,-4.1,1.3),(0,-2,.407),54)}
poses['race']=((6.75,-5.45,1.78),(0,-.11,.647),54)
poses['badge']=((.36,-3.65,.553),(0,-2.46,.36),49)
poses['rearbadge']=((-.4,3.69,.74),(0,2.39,.538),48)
pos,target,lens=poses[view]
bpy.ops.object.camera_add(location=pos)
s.camera=bpy.context.object;aim(s.camera,target);s.camera.data.lens=lens
bpy.ops.render.render(write_still=True)
