"""Inspect and benchmark the official Poly Haven pine forest Blender scene.

Run with Blender in background mode, for example:

    blender -b polyhaven_pine_fir_forest.blend \
      --python pine_forest_inspect.py -- \
      --report pine_forest_report.json --render-dir ./Original

The script intentionally never saves the source .blend. It records source
collections, bounds, materials, Geometry Nodes modifiers, evaluated instances,
and dependencies, then renders representative source views for comparison with
the Unity build.
"""

from __future__ import annotations

import argparse
import json
import math
import os
import sys
from collections import Counter
from pathlib import Path

import bpy
from mathutils import Vector


def parse_args() -> argparse.Namespace:
    argv = sys.argv
    if "--" in argv:
        argv = argv[argv.index("--") + 1 :]
    parser = argparse.ArgumentParser()
    parser.add_argument("--report", required=True)
    parser.add_argument("--render-dir", required=True)
    parser.add_argument("--resolution", type=int, default=1280)
    parser.add_argument("--samples", type=int, default=16)
    parser.add_argument("--inventory-only", action="store_true")
    return parser.parse_args(argv)


def vector_dict(value: Vector) -> list[float]:
    return [round(float(component), 4) for component in value]


def object_bounds(obj: bpy.types.Object) -> dict[str, list[float]] | None:
    if obj.type != "MESH" or not obj.bound_box:
        return None
    corners = [obj.matrix_world @ Vector(corner) for corner in obj.bound_box]
    minimum = Vector((min(corner[i] for corner in corners) for i in range(3)))
    maximum = Vector((max(corner[i] for corner in corners) for i in range(3)))
    return {"min": vector_dict(minimum), "max": vector_dict(maximum)}


def collection_report(collection: bpy.types.Collection) -> dict:
    object_types = Counter(obj.type for obj in collection.all_objects)
    return {
        "name": collection.name,
        "objects": len(collection.all_objects),
        "object_types": dict(sorted(object_types.items())),
        "children": [child.name for child in collection.children],
    }


def scene_bounds() -> dict[str, list[float]] | None:
    corners: list[Vector] = []
    for obj in bpy.context.scene.objects:
        bounds = object_bounds(obj)
        if not bounds:
            continue
        corners.extend((Vector(bounds["min"]), Vector(bounds["max"])))
    if not corners:
        return None
    minimum = Vector((min(corner[i] for corner in corners) for i in range(3)))
    maximum = Vector((max(corner[i] for corner in corners) for i in range(3)))
    return {"min": vector_dict(minimum), "max": vector_dict(maximum)}


def geometry_nodes_report(obj: bpy.types.Object) -> list[dict]:
    result = []
    for modifier in obj.modifiers:
        if modifier.type != "NODES":
            continue
        node_group = modifier.node_group
        result.append(
            {
                "object": obj.name,
                "modifier": modifier.name,
                "node_group": node_group.name if node_group else None,
                "nodes": len(node_group.nodes) if node_group else 0,
                "links": len(node_group.links) if node_group else 0,
            }
        )
    return result


def instance_report() -> dict:
    depsgraph = bpy.context.evaluated_depsgraph_get()
    total = 0
    by_source = Counter()
    for instance in depsgraph.object_instances:
        if not instance.is_instance:
            continue
        total += 1
        source = instance.instance_object or instance.object
        by_source[source.name] += 1
    return {"total": total, "by_source": dict(by_source.most_common())}


def render_benchmarks(render_dir: Path, resolution: int, samples: int) -> list[str]:
    render_dir.mkdir(parents=True, exist_ok=True)
    scene = bpy.context.scene
    original_camera = scene.camera
    if scene.render.engine == "CYCLES":
        scene.cycles.device = "CPU"
        scene.cycles.samples = samples
        scene.cycles.use_denoising = True
    scene.render.resolution_x = resolution
    scene.render.resolution_y = int(resolution * 9 / 16)
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.render.film_transparent = False

    camera_objects = [obj for obj in scene.objects if obj.type == "CAMERA"]
    if not camera_objects:
        camera_data = bpy.data.cameras.new("Pine Forest benchmark camera")
        camera = bpy.data.objects.new("Pine Forest benchmark camera", camera_data)
        scene.collection.objects.link(camera)
        camera_objects.append(camera)

    views = []
    if original_camera:
        path = render_dir / "original_00_source_camera.png"
        scene.render.filepath = os.fspath(path)
        bpy.ops.render.render(write_still=True)
        views.append(os.fspath(path))
    for index, (name, location, lens) in enumerate(
        (
            ("wide", (30, -42, 20), 42),
            ("forest_interior", (-10, -8, 8), 48),
            ("elevated", (0, 8, 54), 52),
        )
    ):
        camera = camera_objects[0]
        camera.location = location
        direction = Vector((0, 0, 0)) - camera.location
        camera.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()
        camera.data.lens = lens
        scene.camera = camera
        path = render_dir / f"original_{index + 1:02d}_{name}.png"
        scene.render.filepath = os.fspath(path)
        bpy.ops.render.render(write_still=True)
        views.append(os.fspath(path))

    scene.camera = original_camera
    return views


def main() -> None:
    args = parse_args()
    report_path = Path(args.report)
    report_path.parent.mkdir(parents=True, exist_ok=True)
    report = {
        "source_file": bpy.data.filepath,
        "blender_version": list(bpy.app.version),
        "scene": bpy.context.scene.name,
        "scene_bounds": scene_bounds(),
        "collections": [collection_report(collection) for collection in bpy.data.collections],
        "objects": len(bpy.context.scene.objects),
        "meshes": len(bpy.data.meshes),
        "materials": len(bpy.data.materials),
        "images": len(bpy.data.images),
        "lights": [obj.name for obj in bpy.context.scene.objects if obj.type == "LIGHT"],
        "cameras": [obj.name for obj in bpy.context.scene.objects if obj.type == "CAMERA"],
        "geometry_nodes": [
            item for obj in bpy.context.scene.objects for item in geometry_nodes_report(obj)
        ],
        "evaluated_instances": instance_report(),
        "material_names": sorted(material.name for material in bpy.data.materials),
        "image_names": sorted(image.name for image in bpy.data.images),
    }
    report["benchmark_renders"] = []
    report_path.write_text(json.dumps(report, indent=2), encoding="utf-8")
    if not args.inventory_only:
        report["benchmark_renders"] = render_benchmarks(Path(args.render_dir), args.resolution, args.samples)
    report_path.write_text(json.dumps(report, indent=2), encoding="utf-8")
    print(json.dumps({"report": os.fspath(report_path), "renders": report["benchmark_renders"]}))


if __name__ == "__main__":
    main()
