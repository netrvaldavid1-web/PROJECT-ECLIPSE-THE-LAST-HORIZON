# glTF (Poly Haven, CC0) -> FBX s LOD0-2 a popis materiálů pro InboxAssets. blender -b -P convert_free.py -- vstup.gltf '<json úloha>' výstup
import bpy, sys, json, os, re, math
from mathutils import Vector
src, job, out = sys.argv[sys.argv.index('--') + 1:]
job = json.loads(job); name = job['name']
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=src)
rx = re.compile(job.get('parts', '.'))
ms = [o for o in bpy.data.objects if o.type == 'MESH' and rx.search(o.name)]
assert ms, 'žádný díl neodpovídá'

def image(sock, hops=6):
    todo = [sock]
    while todo and hops:
        s = todo.pop(0); hops -= 1
        for l in s.links:
            if l.from_node.type == 'TEX_IMAGE': return os.path.basename(l.from_node.image.filepath)
            todo += [i for i in l.from_node.inputs if i.is_linked]
    return ''

mats = {}
for o in ms:
    for sl in o.material_slots:
        m = sl.material
        if m.name in mats: continue
        b = next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED'); I = b.inputs
        glass = 'glass' in m.name.lower() and 'BLEND' in open(src).read()
        c = [float(x) for x in I['Base Color'].default_value][:3]
        mats[m.name] = dict(src=m.name, bc=image(I['Base Color']), nor=image(I['Normal']), arm=image(I['Roughness']), alpha=.28 if glass else 1,
                            color=c, metallic=float(I['Metallic'].default_value), smoothness=1 - float(I['Roughness'].default_value))
        m['key'] = m.name
for o in ms:
    if o.data.users > 1: o.data = o.data.copy()
bpy.ops.object.select_all(action='DESELECT')
for o in ms: o.select_set(True)
bpy.context.view_layer.objects.active = ms[0]
bpy.ops.object.parent_clear(type='CLEAR_KEEP_TRANSFORM')
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
if len(ms) > 1: bpy.ops.object.join()
o0 = bpy.context.object; o0.name = o0.data.name = name + '_LOD0'
for o in list(bpy.data.objects):
    if o != o0: bpy.data.objects.remove(o)
sc = job.get('scale', [1, 1, 1])
for v in o0.data.vertices: v.co = Vector((v.co.x * sc[0], v.co.y * sc[1], v.co.z * sc[2]))
o0.data.update(); bpy.context.view_layer.update()
# počátek doprostřed půdorysu na podlahu
bb = [v.co.copy() for v in o0.data.vertices]
lo = Vector([min(p[i] for p in bb) for i in range(3)]); hi = Vector([max(p[i] for p in bb) for i in range(3)])
off = Vector(((lo.x + hi.x) / 2, (lo.y + hi.y) / 2, lo.z))
for v in o0.data.vertices: v.co -= off
def tris(o): o.data.calc_loop_triangles(); return len(o.data.loop_triangles)
full = tris(o0); res = []
src_mesh = o0.data.copy()
for i, goal in enumerate(job['tris']):
    o = o0 if i == 0 else bpy.data.objects.new(f'{name}_LOD{i}', src_mesh.copy())
    if i: o.data.name = o.name; bpy.context.collection.objects.link(o)
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o
    if goal < full:
        d = o.modifiers.new('d', 'DECIMATE'); d.ratio = goal / full; d.use_collapse_triangulate = True
        bpy.ops.object.modifier_apply(modifier='d')
        if i:
            if o.data.has_custom_normals: bpy.ops.mesh.customdata_custom_splitnormals_clear()
            bpy.ops.object.shade_smooth_by_angle(angle=math.radians(50))
    res.append(tris(o))
for k, x in mats.items():
    key = 'F_' + re.sub(r'[^A-Za-z0-9]', '', k.title())
    x['name'] = key; bpy.data.materials[k].name = key
bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.fbx(filepath=f'{out}/Models/{name}.fbx', use_selection=True, apply_unit_scale=True, apply_scale_options='FBX_SCALE_UNITS',
    bake_space_transform=True, axis_forward='-Z', axis_up='Y', mesh_smooth_type='OFF', use_tspace=False, add_leaf_bones=False, bake_anim=False, path_mode='STRIP')
print('RESULT ' + json.dumps(dict(name=name, full=full, tris=res, size=[round(x, 2) for x in hi - lo], mats=list(mats.values()))))
