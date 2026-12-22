import bpy,sys,glob,math
from mathutils import Vector
blend,srcdir,out=sys.argv[sys.argv.index('--')+1:][:3]
bpy.ops.wm.open_mainfile(filepath=blend)
sc=bpy.context.scene
for m in bpy.data.materials:
    p=m.name.split('_')[-1]; m.use_nodes=True; q=p; p='head' if p=='strands' else p; nt=m.node_tree; b=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED')
    f=glob.glob(f'tex/{blend.split(chr(47))[-1][:-6]}_{p}_BC.*')
    if not f: continue
    t=nt.nodes.new('ShaderNodeTexImage'); t.image=bpy.data.images.load(bpy.path.abspath(f[0]) if False else __import__('os').path.abspath(f[0])); nt.links.new(t.outputs[0],b.inputs['Base Color'])
    for l in list(b.inputs['Alpha'].links): nt.links.remove(l)
    if p=='opacity': nt.links.new(t.outputs[1],b.inputs['Alpha'])
    b.inputs['Roughness'].default_value=.08 if p=='eye' else .5
    n=glob.glob(f'tex/{blend.split(chr(47))[-1][:-6]}_{p}_N.jpg') if q!='strands' else []
    if n:
        i=nt.nodes.new('ShaderNodeTexImage'); i.image=bpy.data.images.load(__import__('os').path.abspath(n[0])); i.image.colorspace_settings.name='Non-Color'
        nm=nt.nodes.new('ShaderNodeNormalMap'); nt.links.new(i.outputs[0],nm.inputs['Color']); nt.links.new(nm.outputs[0],b.inputs['Normal'])
for m in bpy.data.materials:
    if m.name.startswith('Pack'): next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED').inputs['Base Color'].default_value=dict(fabric=(.09,.10,.07,1),strap=(.025,.025,.025,1),roll=(.16,.12,.08,1),buckle=(.01,.01,.01,1))[m.name.split('_')[1]]
w=bpy.data.worlds.new('w'); sc.world=w; w.use_nodes=True; w.node_tree.nodes['Background'].inputs[0].default_value=(.35,.4,.5,1)
sun=bpy.data.objects.new('s',bpy.data.lights.new('s','SUN')); sun.data.energy=3; sun.rotation_euler=(.9,.2,.7); sc.collection.objects.link(sun)
cam=bpy.data.objects.new('c',bpy.data.cameras.new('c')); sc.collection.objects.link(cam); sc.camera=cam; cam.data.lens=85
sc.render.resolution_x=sc.render.resolution_y=640
try: sc.render.engine='BLENDER_EEVEE'
except TypeError: sc.render.engine='BLENDER_EEVEE_NEXT'
obs={o.name.split('_')[-1]:o for o in bpy.data.objects if o.type=='MESH'}
arm=next(o for o in bpy.data.objects if o.type=='ARMATURE'); hd=arm.matrix_world@arm.pose.bones['Bip01 Head'].head
print('HEAD',hd[:])
for l in ('LOD0','LOD1'):
    for k,o in obs.items(): o.hide_render=k!=l and not(k in('Strands','Pack') and l=='LOD0')
    for v,(d,h) in {'face':((.22,-.62,.05),.075),'body':((1.5,-4.6,.2),-.75),'back':((-1.1,2.0,.35),-.35),'front':((.5,-2.2,.1),-.3)}.items():
        t=hd+Vector((0,0,h)); cam.location=t+Vector(d); cam.rotation_euler=(t-cam.location).to_track_quat('-Z','Y').to_euler(); cam.data.lens=85 if v=='face' else 75
        sc.render.filepath=__import__('os').path.abspath(f'{out}_{l}_{v}.png'); bpy.ops.render.render(write_still=True)
