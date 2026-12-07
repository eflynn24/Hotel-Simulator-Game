"""Export the evaluated Poly Haven forest layout for Unity."""
import bpy
import json
import math
from collections import Counter
from mathutils import Matrix
from pathlib import Path

source = Path(bpy.data.filepath).resolve()
project = source.parents[2]
output = project / "Assets/Resources/Forest/PineHaven"
report_dir = project / "ArtSource/PineForestPipeline/reports"
output.mkdir(parents=True, exist_ok=True)
report_dir.mkdir(parents=True, exist_ok=True)
scene = bpy.context.scene
conversion = Matrix.Rotation(-math.pi / 2, 4, 'X')
prototypes = {}
placements = []
counts = Counter()
prototype_sizes = {}
evaluated_instance_count = 0
for instance in bpy.context.evaluated_depsgraph_get().object_instances:
    if not instance.is_instance:
        continue
    evaluated_instance_count += 1
    source_object = instance.instance_object or instance.object
    if source_object.type != 'MESH':
        continue
    name = source_object.name
    counts[name] += 1
    prototypes.setdefault(name, source_object)
    prototype_sizes[name] = [round(float(value), 4) for value in source_object.dimensions]
    matrix = conversion @ instance.matrix_world @ conversion.inverted()
    point = matrix.translation
    rotation = matrix.to_quaternion()
    scale = matrix.to_scale()
    placements.append({
        "i": name,
        "p": [round(point.x, 3), round(point.y, 3), round(point.z, 3)],
        "r": [round(rotation.x, 6), round(rotation.y, 6), round(rotation.z, 6), round(rotation.w, 6)],
        "s": [round(scale.x, 5), round(scale.y, 5), round(scale.z, 5)],
        "t": [math.floor((point.x + 110) / 50), math.floor((point.z + 110) / 50)]
    })

terrain = bpy.data.objects.get("terrain_main")
world_nodes = []
if scene.world and scene.world.node_tree:
    for node in scene.world.node_tree.nodes:
        item = {"name": node.name, "type": node.type}
        image = getattr(node, "image", None)
        if image:
            item["image"] = image.name
            item["path"] = bpy.path.abspath(image.filepath, library=image.library)
        if node.type == 'TEX_SKY':
            item["skyType"] = node.sky_type
        world_nodes.append(item)
geometry_nodes = [{"object": terrain.name, "modifier": modifier.name,
                   "nodeGroup": modifier.node_group.name,
                   "nodes": len(modifier.node_group.nodes), "links": len(modifier.node_group.links)}
                  for modifier in terrain.modifiers
                  if terrain and modifier.type == 'NODES' and modifier.node_group]
lights = [{"name": obj.name, "type": obj.data.type, "energyWatts": obj.data.energy,
           "color": list(obj.data.color), "rotationBlender": list(obj.rotation_euler),
           "angleRadians": obj.data.angle if obj.data.type == 'SUN' else None}
          for obj in scene.objects if obj.type == 'LIGHT']

placement_file = output / "forest_placements.json"
camera_matrix = conversion @ scene.camera.matrix_world @ conversion.inverted()
camera_rotation = camera_matrix.to_quaternion()
placement_file.write_text(json.dumps({
    "coordinateSystem": "Unity Y-up from Blender Z-up",
    "tileSize": 50,
    "instanceCount": len(placements),
    "benchmarkCamera": {
        "position": [round(value, 4) for value in camera_matrix.translation],
        "rotation": [round(camera_rotation.x, 6), round(camera_rotation.y, 6),
                     round(camera_rotation.z, 6), round(camera_rotation.w, 6)],
        "fieldOfViewDegrees": round(math.degrees(scene.camera.data.angle_y), 3),
    },
    "prototypeNames": sorted(prototypes),
    "prototypeHeights": [{"name": name, "height": prototype_sizes[name][2]}
                         for name in sorted(prototypes)],
    "prototypeSizesBlender": prototype_sizes,
    "placements": placements
}, separators=(',', ':')), encoding='utf-8')

temporary_objects = []
material_copies = {}
image_copies = {}
group_copies = {}

def runtime_image(source_image):
    runtime_image_data = image_copies.get(source_image.name_full)
    if runtime_image_data is not None:
        return runtime_image_data
    runtime_image_data = source_image.copy()
    runtime_image_data.name = source_image.name + "_runtime_1k"
    if max(runtime_image_data.size) > 1024:
        runtime_image_data.scale(1024, 1024)
        runtime_image_data.pack()
    image_copies[source_image.name_full] = runtime_image_data
    return runtime_image_data

def optimize_node_tree(node_tree):
    if node_tree is None:
        return
    for node in node_tree.nodes:
        if node.type == 'TEX_IMAGE' and node.image is not None:
            node.image = runtime_image(node.image)
        elif node.type == 'GROUP' and node.node_tree is not None:
            source_group = node.node_tree
            key = source_group.as_pointer()
            runtime_group = group_copies.get(key)
            if runtime_group is None:
                runtime_group = source_group.copy()
                group_copies[key] = runtime_group
                optimize_node_tree(runtime_group)
            node.node_tree = runtime_group

def optimize_materials(source_data, runtime_data):
    if not hasattr(source_data, "materials") or not hasattr(runtime_data, "materials"):
        return
    for material_index, source_material in enumerate(source_data.materials):
        if source_material is None:
            continue
        runtime_material = material_copies.get(source_material.name)
        if runtime_material is None:
            runtime_material = source_material.copy()
            material_copies[source_material.name] = runtime_material
            optimize_node_tree(runtime_material.node_tree)
        runtime_data.materials[material_index] = runtime_material

for name, source_object in sorted(prototypes.items()):
    mesh = source_object.data.copy()
    mesh.name = "PFProto_" + name + "_Mesh"
    optimize_materials(source_object.data, mesh)
    prototype = bpy.data.objects.new("PFProto_" + name, mesh)
    scene.collection.objects.link(prototype)
    prototype.select_set(True)
    prototype.location = (0, 0, 0)
    prototype.rotation_euler = (0, 0, 0)
    prototype.scale = (1, 1, 1)
    temporary_objects.append(prototype)
bpy.context.view_layer.objects.active = temporary_objects[0]
available = {item.identifier for item in bpy.ops.export_scene.gltf.get_rna_type().properties}
settings = {"filepath": str(output / "PineForestPrototypes.glb"),
            "export_format": "GLB", "use_selection": True,
            "export_apply": True, "export_materials": "EXPORT",
            "export_image_format": "AUTO", "export_yup": True}
if "use_active_scene" in available:
    settings["use_active_scene"] = True
if "export_draco_mesh_compression_enable" in available:
    settings["export_draco_mesh_compression_enable"] = False
bpy.ops.export_scene.gltf(**settings)
for prototype in temporary_objects:
    mesh = prototype.data
    bpy.data.objects.remove(prototype, do_unlink=True)
    bpy.data.meshes.remove(mesh)

def export_runtime_set(objects, asset_name, compress_meshes):
    copies = []
    for source_object in objects:
        if source_object is None:
            continue
        copy = source_object.copy()
        copy.name = "PFStatic_" + source_object.name
        if source_object.data:
            copy.data = source_object.data.copy()
            optimize_materials(source_object.data, copy.data)
        copy.parent = None
        scene.collection.objects.link(copy)
        copy.matrix_world = source_object.matrix_world.copy()
        copies.append(copy)
    for obj in bpy.context.view_layer.objects:
        obj.select_set(False)
    for copy in copies:
        copy.select_set(True)
    if not copies:
        raise RuntimeError("No source objects were selected for " + asset_name)
    bpy.context.view_layer.objects.active = copies[0]
    temporary_path = output / ("." + asset_name + ".tmp.glb")
    final_path = output / (asset_name + ".glb")
    settings = {"filepath": str(temporary_path), "export_format": "GLB",
                "use_selection": True, "use_active_scene": True,
                "export_apply": True, "export_materials": "EXPORT",
                "export_image_format": "AUTO", "export_yup": True}
    if "export_draco_mesh_compression_enable" in available:
        settings["export_draco_mesh_compression_enable"] = compress_meshes
    bpy.ops.export_scene.gltf(**settings)
    temporary_path.replace(final_path)
    for copy in copies:
        data = copy.data
        bpy.data.objects.remove(copy, do_unlink=True)
        if data and data.users == 0:
            if data.__class__.__name__ == 'Mesh':
                bpy.data.meshes.remove(data)
            elif data.__class__.__name__ == 'Curve':
                bpy.data.curves.remove(data)
    return final_path

terrain_objects = [bpy.data.objects.get(name) for name in [
    "terrain_main", "path", "river_bed", "river_water",
    "fern_01_a_lod0", "fern_01_b_lod0", "fern_01_c_lod0", "fern_01_d_lod0",
    "rock_moss_set_01_a_lod0", "rock_moss_set_01_b_lod0", "rock_moss_set_01_c_lod0",
    "rock_moss_set_01_d_lod0", "rock_moss_set_01_e_lod0", "rock_moss_set_01_f_lod0",
    "rock_moss_set_02_rock08_lod0", "rock_moss_set_02_rock09_lod0",
    "rock_moss_set_02_rock12_lod0", "rock_moss_set_02_rock13_lod0",
    "rock_moss_set_02_rock10_lod0", "rock_moss_set_02_rock11_lod0",
    "rock_moss_set_02_rock07_lod0", "tree_roots_a_lod0", "tree_roots_b_lod0",
    "dead_tree_lod0", "dry_branches_medium_01_a_lod0",
    "dry_branches_medium_01_b_lod0", "dry_branches_medium_01_c_lod0",
    "moss_patch_01_lod0", "moss_patch_02_lod0", "moss_patch_03_lod0"]]
terrain_asset = export_runtime_set(terrain_objects, "forest_terrain", True)
hand_placed_collection = bpy.data.collections.get("hand_placed_assets")
hand_placed_objects = list(hand_placed_collection.all_objects) if hand_placed_collection else []
hand_placed_asset = export_runtime_set(hand_placed_objects, "forest_hand_placed_assets", True)

materials = {}
for material in bpy.data.materials:
    if not material.node_tree:
        continue
    textures, shaders = [], []
    for node in material.node_tree.nodes:
        if node.type == 'TEX_IMAGE' and node.image:
            textures.append({"image": node.image.name,
                             "path": bpy.path.abspath(node.image.filepath, library=node.image.library),
                             "colorspace": node.image.colorspace_settings.name})
        if node.type == 'BSDF_PRINCIPLED':
            shaders.append({"baseColor": list(node.inputs['Base Color'].default_value),
                            "roughness": node.inputs['Roughness'].default_value,
                            "metallic": node.inputs['Metallic'].default_value,
                            "alpha": node.inputs['Alpha'].default_value})
    if textures or shaders:
        materials[material.name] = {"textures": textures, "principled": shaders}

report = {
    "sourceProject": str(source), "blenderVersion": list(bpy.app.version),
    "scene": scene.name, "sourceSceneObjects": len(scene.objects),
    "evaluatedInstanceCount": evaluated_instance_count,
    "evaluatedMeshInstanceCount": len(placements),
    "instancesByPrototype": dict(counts),
    "prototypeObjectsExported": len(prototypes),
    "prototypeSizesBlender": prototype_sizes,
    "placementFile": str(placement_file),
    "prototypeLibrary": str(output / "PineForestPrototypes.glb"),
    "terrainAsset": str(terrain_asset),
    "handPlacedAsset": str(hand_placed_asset),
    "handPlacedObjectCount": len(hand_placed_objects),
    "sceneBoundsBlender": {"min": [-104.4081, -105.6234, -14.5762],
                            "max": [121.4678, 104.4081, 19.4858]},
    "sceneBoundsUnity": {"min": [-104.4081, -14.5762, -104.4081],
                          "max": [121.4678, 19.4858, 104.4081]},
    "terrain": {"verticesBeforeModifiers": len(terrain.data.vertices),
                "polygonsBeforeModifiers": len(terrain.data.polygons),
                "dimensionsBlender": list(terrain.dimensions),
                "geometryNodes": geometry_nodes},
    "camera": {"positionBlender": list(scene.camera.location),
               "rotationBlender": list(scene.camera.rotation_euler),
               "positionUnity": [scene.camera.location.x, scene.camera.location.z,
                                 -scene.camera.location.y],
               "focalLengthMm": scene.camera.data.lens},
    "lights": lights,
    "world": {"nodes": world_nodes, "fogObject": "fog" if bpy.data.objects.get("fog") else None},
    "render": {"engine": scene.render.engine,
               "resolution": [scene.render.resolution_x, scene.render.resolution_y],
               "fps": scene.render.fps,
               "samples": scene.cycles.samples if scene.render.engine == 'CYCLES' else None},
    "materials": materials, "regionTileSizeMetres": 50,
    "transform": "Unity uses C * evaluated Blender matrix * inverse(C); C is X rotation -90 degrees"
}
(report_dir / "unity_transfer.json").write_text(json.dumps(report, indent=2), encoding='utf-8')
print(json.dumps({"placements": len(placements), "prototypes": len(prototypes),
                  "placementBytes": placement_file.stat().st_size,
                  "prototypeBytes": (output / "PineForestPrototypes.glb").stat().st_size,
                  "report": str(report_dir / "unity_transfer.json")}, indent=2))
