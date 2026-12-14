import bpy, math, os, re, struct
from mathutils import Vector

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
OUT = os.path.join(ROOT, "Assets", "Resources", "UI", "BossPortraits")
os.makedirs(OUT, exist_ok=True)

def clear_scene():
    bpy.ops.object.select_all(action='SELECT')
    bpy.ops.object.delete(use_global=False)

def setup_scene():
    scene = bpy.context.scene
    scene.render.engine = 'BLENDER_EEVEE'
    scene.render.resolution_x = 800
    scene.render.resolution_y = 1000
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = 'PNG'
    scene.render.image_settings.color_mode = 'RGBA'
    scene.render.film_transparent = True
    scene.view_settings.view_transform = 'Standard'
    scene.view_settings.look = 'Medium High Contrast'
    scene.view_settings.exposure = 0
    scene.view_settings.gamma = 1
    world = bpy.data.worlds.new('Portrait World') if not bpy.data.worlds else bpy.data.worlds[0]
    scene.world = world
    world.use_nodes = True
    world.node_tree.nodes['Background'].inputs['Color'].default_value = (0.55, 0.59, 0.67, 1)
    world.node_tree.nodes['Background'].inputs['Strength'].default_value = 0.65
    cam_data = bpy.data.cameras.new('Portrait Camera')
    cam = bpy.data.objects.new('Portrait Camera', cam_data)
    scene.collection.objects.link(cam)
    cam.data.type = 'ORTHO'
    cam.data.lens = 50
    scene.camera = cam
    def area(name, loc, color, power, size):
        data = bpy.data.lights.new(name, 'AREA')
        data.energy = power
        data.color = color
        data.shape = 'DISK'
        data.size = size
        obj = bpy.data.objects.new(name, data)
        scene.collection.objects.link(obj)
        obj.location = loc
        return obj
    key = area('Warm Key', (4, -5, 7), (1.0, 0.82, 0.68), 250, 5)
    fill = area('Cool Fill', (-4, -4, 3.5), (0.62, 0.78, 1.0), 160, 4)
    rim = area('Rim Light', (2, 3, 6), (1.0, 0.78, 0.48), 300, 3)
    for light in (key, fill, rim):
        direction = Vector((0, 0, 2.0)) - light.location
        light.rotation_euler = direction.to_track_quat('-Z', 'Y').to_euler()
    return scene, cam

def bounds(objects):
    points = [obj.matrix_world @ Vector(corner) for obj in objects if obj.type in {'MESH', 'CURVE', 'SURFACE'} for corner in obj.bound_box]
    if not points:
        raise RuntimeError('No renderable meshes found')
    return Vector((min(p.x for p in points), min(p.y for p in points), min(p.z for p in points))), Vector((max(p.x for p in points), max(p.y for p in points), max(p.z for p in points)))

def render_portrait(name, front=(0, -1, 0)):
    scene, cam = setup_scene()
    mesh_objects = [obj for obj in scene.objects if obj.type == 'MESH']
    low, high = bounds(mesh_objects)
    height = max(high.z - low.z, 0.5)
    center = (low + high) * 0.5
    target = Vector((center.x, center.y, high.z - height * 0.17))
    cam.data.ortho_scale = height * 0.54
    direction = Vector(front).normalized()
    cam.location = target + direction * max(height * 3.5, 6) + Vector((0, 0, height * 0.035))
    cam.rotation_euler = (target - cam.location).to_track_quat('-Z', 'Y').to_euler()
    scene.render.filepath = os.path.join(OUT, name + '.png')
    bpy.ops.render.render(write_still=True)
    print('PORTRAIT_DONE', name, 'bounds', tuple(low), tuple(high), 'camera', tuple(cam.location))

def import_fbx(path):
    bpy.ops.import_scene.fbx(filepath=path, use_anim=False, ignore_leaf_bones=True)

def import_glb(path):
    bpy.ops.import_scene.gltf(filepath=path)

def unity_material(path):
    text = open(path, encoding='utf-8', errors='ignore').read()
    match = re.search(r'_BaseColor:\s*\{r:\s*([\d.]+),\s*g:\s*([\d.]+),\s*b:\s*([\d.]+),\s*a:\s*([\d.]+)\}', text)
    color = tuple(map(float, match.groups())) if match else (0.8, 0.45, 0.35, 1.0)
    mat = bpy.data.materials.new(os.path.basename(path))
    mat.diffuse_color = color
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get('Principled BSDF')
    bsdf.inputs['Base Color'].default_value = color
    bsdf.inputs['Roughness'].default_value = 0.68
    return mat

def guid_path_map():
    result = {}
    asset_root = os.path.join(ROOT, 'Assets')
    for folder, _, files in os.walk(asset_root):
        for filename in files:
            if filename.endswith('.meta'):
                path = os.path.join(folder, filename)
                try: text = open(path, encoding='utf-8', errors='ignore').read(500)
                except: continue
                m = re.search(r'guid:\s*([0-9a-f]{32})', text)
                if m: result[m.group(1)] = path[:-5]
    return result

def parse_material_refs(prefab_path, guid_map):
    text = open(prefab_path, encoding='utf-8', errors='ignore').read()
    m = re.search(r'm_Materials:\s*\n((?:\s+- \{fileID: 2100000, guid: [0-9a-f]{32}, type: 2\}\n)+)', text)
    if not m: return []
    guids = re.findall(r'guid: ([0-9a-f]{32})', m.group(1))
    return [unity_material(guid_map[g]) for g in guids if g in guid_map and guid_map[g].endswith('.mat')]

def parse_unity_mesh(asset_path, name, material_paths, transform_scale=1.0):
    text = open(asset_path, encoding='utf-8', errors='ignore').read()
    vertex_count = int(re.search(r'm_VertexCount:\s*(\d+)', text).group(1))
    stride = int(re.search(r'm_DataSize:\s*(\d+)', text).group(1)) // vertex_count
    vertex_hex = re.search(r'_typelessdata:\s*([0-9a-fA-F]+)', text).group(1)
    vertex_data = bytes.fromhex(vertex_hex)
    positions = []
    for i in range(vertex_count):
        x, y, z = struct.unpack_from('<3f', vertex_data, i * stride)
        positions.append((x * transform_scale, y * transform_scale, z * transform_scale))
    index_hex = re.search(r'm_IndexBuffer:\s*([0-9a-fA-F]+)', text).group(1)
    index_data = bytes.fromhex(index_hex)
    section = text.split('  m_SubMeshes:', 1)[1].split('  m_Shapes:', 1)[0]
    submeshes = [(int(a), int(b)) for a,b in re.findall(r'firstByte:\s*(\d+)\s*\n\s*indexCount:\s*(\d+)', section)]
    faces = []
    assignment = []
    for material_index, (first_byte, index_count) in enumerate(submeshes):
        if not index_count: continue
        vals = struct.unpack_from('<' + 'H' * index_count, index_data, first_byte)
        for i in range(0, len(vals)-2, 3):
            a,b,c = vals[i:i+3]
            # Unity Y-up/Z-forward -> Blender Z-up, front remains toward negative Y.
            faces.append((a,c,b))
            assignment.append(material_index)
    me = bpy.data.meshes.new(name)
    me.from_pydata([(x, -z, y) for x,y,z in positions], [], faces)
    me.update()
    obj = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(obj)
    for path in material_paths:
        mat = unity_material(path) if isinstance(path, str) else path
        me.materials.append(mat)
    for poly, mat_index in zip(me.polygons, assignment):
        poly.material_index = min(mat_index, max(0, len(me.materials)-1))
        poly.use_smooth = True
    return obj

def render_queen():
    clear_scene()
    guid_map = guid_path_map()
    folder = os.path.join(ROOT, 'Assets', 'Prefabs', 'Love Bomb Area', 'Elites')
    prefab = open(os.path.join(folder, 'LoveBombQueen.prefab'), encoding='utf-8', errors='ignore').read()
    refs = re.findall(r'm_Materials:\s*\n((?:\s+- \{fileID: 2100000, guid: [0-9a-f]{32}, type: 2\}\n)+)', prefab)
    guids = re.findall(r'guid: ([0-9a-f]{32})', refs[0]) if refs else []
    mats = [guid_map[g] for g in guids if g in guid_map]
    parse_unity_mesh(os.path.join(folder, 'LoveBombQueen.asset'), 'LoveBombQueenMesh', mats, 1.9699367)
    if len(refs) > 1:
        leg_guids = re.findall(r'guid: ([0-9a-f]{32})', refs[1])
        leg_mats = [guid_map[g] for g in leg_guids if g in guid_map]
        parse_unity_mesh(os.path.join(folder, 'LoveBombQueenLegs.asset'), 'LoveBombQueenLegsMesh', leg_mats, 1.9699367)
    render_portrait('LoveBombQueen', front=(0, -1, 0))

def main():
    # Love queen mesh is stored as a Unity Mesh asset; decode it to preserve the in-game model.
    clear_scene(); render_queen()
    clear_scene(); import_fbx(os.path.join(ROOT, 'Assets', 'Prefabs', 'Biomes', 'Goblin', 'GoblinBoss.fbx')); render_portrait('GoblinBoss')
    clear_scene(); import_glb(os.path.join(ROOT, 'Assets', 'Art', 'Biomes', 'Fungi', 'External', 'BogMonster.glb')); render_portrait('FungiBoss')

if __name__ == '__main__': main()
