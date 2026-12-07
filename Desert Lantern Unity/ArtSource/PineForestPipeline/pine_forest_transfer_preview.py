"""Render Blender references from exact evaluated Poly Haven transfer data.

The artist-authored .blend scene contains high-detail source assets that exceed
the available memory when Cycles or Eevee syncs every Geometry Nodes object.
This temporary Blender scene uses the exported evaluated placements and shared
proxy meshes, preserving the source layout without saving over the source file.
"""
import bpy
import json
import math
from mathutils import Matrix, Quaternion, Vector
from pathlib import Path

project = Path(__file__).resolve().parents[2]
resources = project / "Assets/Resources/Forest/PineHaven"
reports = project / "ArtSource/PineForestPipeline/reports"
transfer = json.loads((reports / "unity_transfer.json").read_text(encoding="utf-8"))
placement_data = json.loads((resources / "forest_placements.json").read_text(encoding="utf-8"))
output = project / "Builds/Pine Forest Review/Blender"
output.mkdir(parents=True, exist_ok=True)

bpy.ops.object.select_all(action="SELECT")
bpy.ops.object.delete(use_global=False)
for collection in list(bpy.data.collections):
    if collection.name != bpy.context.scene.collection.name:
        bpy.data.collections.remove(collection)
scene = bpy.context.scene
scene.render.engine = "BLENDER_EEVEE_NEXT"
scene.render.resolution_x = 480
scene.render.resolution_y = 270
scene.render.resolution_percentage = 100
scene.render.image_settings.file_format = "PNG"
scene.render.image_settings.color_mode = "RGBA"
scene.eevee.taa_render_samples = 8
scene.render.film_transparent = False
scene.view_settings.view_transform = "AgX"
scene.render.filepath = str(output / "blender_source_camera.png")

terrain_start = set(bpy.data.objects)
bpy.ops.import_scene.gltf(filepath=str(resources / "forest_terrain.glb"))
terrain_objects = set(bpy.data.objects) - terrain_start
for obj in terrain_objects:
    obj.name = "Poly Haven source · " + obj.name

prototype_start = set(bpy.data.objects)
bpy.ops.import_scene.gltf(filepath=str(resources / "PineForestPrototypes.glb"))
prototype_objects = set(bpy.data.objects) - prototype_start
prototypes = {}
for obj in prototype_objects:
    if obj.type == "MESH" and obj.name.startswith("PFProto_"):
        prototypes[obj.name[len("PFProto_"):]] = obj
if len(prototypes) != len(placement_data["prototypeNames"]):
    raise RuntimeError(f"Expected 24 shared prototypes, imported {len(prototypes)}.")

# Unity transfer matrices were C * BlenderWorld * C^-1 with C = Rx(-90deg).
# Apply the inverse basis conversion here to preserve the original Blender layout.
c = Matrix.Rotation(-math.pi / 2.0, 4, "X")
c_inv = c.inverted()
forest_collection = bpy.data.collections.new("Evaluated original forest placements · 50m tiles")
scene.collection.children.link(forest_collection)
tile_collections = {}
for index, item in enumerate(placement_data["placements"]):
    prototype = prototypes[item["i"]]
    tile_key = tuple(item.get("t", [0, 0]))
    collection = tile_collections.get(tile_key)
    if collection is None:
        collection = bpy.data.collections.new(f"Forest tile [{tile_key[0]},{tile_key[1]}]")
        forest_collection.children.link(collection)
        tile_collections[tile_key] = collection
    unity_matrix = Matrix.LocRotScale(
        Vector(item["p"]),
        Quaternion((item["r"][3], item["r"][0], item["r"][1], item["r"][2])),
        Vector(item["s"]))
    blender_matrix = c_inv @ unity_matrix @ c
    instance = bpy.data.objects.new(f"PH instance {index:05d} · {item['i']}", prototype.data)
    collection.objects.link(instance)
    instance.matrix_world = blender_matrix

for obj in prototype_objects:
    obj.hide_render = True
    obj.hide_viewport = True

# Match the original camera transform and the two sun lights recorded during
# source analysis. World lighting uses the source's evening HDRI dependency.
camera_info = transfer["camera"]
camera_data = bpy.data.cameras.new("Source camera")
camera = bpy.data.objects.new("Source camera", camera_data)
scene.collection.objects.link(camera)
camera.location = Vector(camera_info["positionBlender"])
camera.rotation_euler = camera_info["rotationBlender"]
camera.data.lens = camera_info["focalLengthMm"]
scene.camera = camera

for light_info in transfer.get("lights", []):
    light_data = bpy.data.lights.new(light_info["name"], type="SUN")
    light_data.energy = light_info["energyWatts"]
    light_data.color = light_info["color"]
    light_data.angle = light_info["angleRadians"]
    light = bpy.data.objects.new(light_info["name"], light_data)
    scene.collection.objects.link(light)
    light.rotation_euler = light_info["rotationBlender"]

world = bpy.data.worlds.new("Poly Haven source evening world") if not bpy.data.worlds else bpy.data.worlds[0]
scene.world = world
world.use_nodes = True
world.node_tree.nodes.clear()
world_output = world.node_tree.nodes.new("ShaderNodeOutputWorld")
background = world.node_tree.nodes.new("ShaderNodeBackground")
environment = world.node_tree.nodes.new("ShaderNodeTexEnvironment")
hdr = project / "ArtSource/PineForestSource/textures/evening_road_01_puresky_8k.exr"
if hdr.exists():
    environment.image = bpy.data.images.load(str(hdr), check_existing=True)
    world.node_tree.links.new(environment.outputs["Color"], background.inputs["Color"])
    background.inputs["Strength"].default_value = .42
else:
    background.inputs["Color"].default_value = (.22, .29, .35, 1)
    background.inputs["Strength"].default_value = .6
world.node_tree.links.new(background.outputs["Background"], world_output.inputs["Surface"])

views = []

def render_view(name, position=None, target=None, lens=None):
    if position is not None:
        camera.location = position
        direction = Vector(target) - camera.location
        camera.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()
    if lens is not None:
        camera.data.lens = lens
    scene.render.filepath = str(output / (name + ".png"))
    bpy.ops.render.render(write_still=True)
    views.append({
        "file": name + ".png",
        "cameraPositionBlender": list(camera.location),
        "cameraRotationEulerBlender": list(camera.rotation_euler),
        "lensMm": camera.data.lens,
    })

render_view("blender_source_camera")
render_view("blender_forest_interior", (0, -12, 4), (0, 45, 5), 25)
render_view("blender_elevated_overview", (0, 12, 64), (0, 0, 0), 38)
report = {
    "sourceBlend": str(project / "ArtSource/PineForestSource/polyhaven_pine_fir_forest.blend"),
    "renderScene": "Temporary Blender scene reconstructed from the original evaluated Geometry Nodes export",
    "renderEngine": scene.render.engine,
    "resolution": [scene.render.resolution_x, scene.render.resolution_y],
    "samples": scene.eevee.taa_render_samples,
    "evaluatedSourcePlacements": transfer["evaluatedInstanceCount"],
    "renderedMeshPlacements": len(placement_data["placements"]),
    "sharedPrototypes": len(prototypes),
    "terrainGeometryNodes": transfer["terrain"]["geometryNodes"],
    "views": views,
}
(output / "benchmark.json").write_text(json.dumps(report, indent=2), encoding="utf-8")
print(json.dumps(report, indent=2))
