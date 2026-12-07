"""Render small, comparable reference frames from the official Blender forest."""
import bpy
import json
from mathutils import Vector
from pathlib import Path

scene = bpy.context.scene
output = Path(bpy.data.filepath).resolve().parents[2] / "Builds/Pine Forest Review/Blender"
output.mkdir(parents=True, exist_ok=True)
original_camera = scene.camera
original_engine = scene.render.engine
# The source file uses Cycles, but syncing the full 34k-instance Cycles scene for
# a small review frame exceeds the available renderer memory. Use Eevee only for
# these disposable benchmark renders; never save changes back to the source.
scene.render.engine = 'BLENDER_EEVEE_NEXT'
if hasattr(scene, "eevee") and hasattr(scene.eevee, "taa_render_samples"):
    scene.eevee.taa_render_samples = 8
scene.render.resolution_x = 320
scene.render.resolution_y = 180
scene.render.resolution_percentage = 100
scene.render.image_settings.file_format = 'PNG'
views = []

def render(name, camera, description):
    scene.camera = camera
    scene.render.filepath = str(output / (name + ".png"))
    bpy.ops.render.render(write_still=True)
    views.append({"file": name + ".png", "camera": description})

render("blender_original_camera", original_camera, {
    "position": list(original_camera.matrix_world.translation),
    "rotation": list(original_camera.matrix_world.to_euler()),
    "lensMm": original_camera.data.lens,
})

for name, location, target, lens in [
    ("blender_forest_interior", (0, -12, 4), (0, 45, 5), 25),
    ("blender_elevated_overview", (0, 12, 64), (0, 0, 0), 38),
]:
    data = original_camera.data.copy()
    camera = bpy.data.objects.new("Forest benchmark " + name, data)
    scene.collection.objects.link(camera)
    camera.location = location
    direction = Vector(target) - camera.location
    camera.rotation_euler = direction.to_track_quat('-Z', 'Y').to_euler()
    data.lens = lens
    render(name, camera, {
        "position": list(camera.location),
        "target": list(target),
        "lensMm": data.lens,
    })

report = {
    "source": str(Path(bpy.data.filepath).resolve()),
    "scene": scene.name,
    "sourceRenderEngine": original_engine,
    "renderEngine": scene.render.engine,
    "frame": scene.frame_current,
    "resolution": [scene.render.resolution_x, scene.render.resolution_y],
    "samples": scene.eevee.taa_render_samples if hasattr(scene, "eevee") else None,
    "views": views,
}
(output / "benchmark.json").write_text(json.dumps(report, indent=2), encoding="utf-8")
print(json.dumps(report, indent=2))
