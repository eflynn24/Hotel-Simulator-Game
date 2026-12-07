"""Create near-field tree meshes from the source GLB libraries."""
import bpy
import json
from pathlib import Path

project = Path(__file__).resolve().parents[2]
resources = project / "Assets/Resources/Forest/PineHaven"
source_root = project / "ArtSource/PineForestPipeline/source_models"
runtime_root = resources
specs = [
    ("fir_trees_large", 0.16, "fir_trees_near.glb"),
    ("fir_saplings", 0.35, "fir_saplings_near.glb"),
    ("pine_saplings", 0.35, "pine_saplings_near.glb"),
    ("Pines/pine_02", 0.18, "Pines/pine_02_near.glb"),
    ("Pines/pine_03", 0.14, "Pines/pine_03_near.glb"),
]
reports = []

for source_name, ratio, output_name in specs:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    source_path = source_root / (source_name + ".glb")
    output_path = runtime_root / output_name
    output_path.parent.mkdir(parents=True, exist_ok=True)
    bpy.ops.import_scene.gltf(filepath=str(source_path))
    imported = list(bpy.context.scene.objects)
    before = sum(len(obj.data.vertices) for obj in imported if obj.type == 'MESH')

    for obj in imported:
        if obj.type != 'MESH' or len(obj.data.polygons) < 64:
            continue
        print(f"Decimating {source_name}/{obj.name}: {len(obj.data.vertices)} vertices at ratio {ratio}", flush=True)
        bpy.ops.object.select_all(action='DESELECT')
        obj.select_set(True)
        bpy.context.view_layer.objects.active = obj
        modifier = obj.modifiers.new("Runtime near LOD simplification", 'DECIMATE')
        modifier.ratio = ratio
        modifier.use_collapse_triangulate = False
        bpy.ops.object.modifier_apply(modifier=modifier.name)
        print(f"Finished {source_name}/{obj.name}: {len(obj.data.vertices)} vertices", flush=True)

    after = sum(len(obj.data.vertices) for obj in imported if obj.type == 'MESH')
    bpy.ops.object.select_all(action='DESELECT')
    for obj in imported:
        obj.select_set(True)
    bpy.context.view_layer.objects.active = next((obj for obj in imported if obj.type == 'MESH'), imported[0])
    options = {prop.identifier for prop in bpy.ops.export_scene.gltf.get_rna_type().properties}
    settings = {"filepath": str(output_path), "export_format": "GLB",
                "use_selection": True, "use_active_scene": True,
                "export_apply": True, "export_materials": "EXPORT",
                "export_image_format": "AUTO", "export_yup": True}
    if "export_draco_mesh_compression_enable" in options:
        settings["export_draco_mesh_compression_enable"] = True
    if "export_draco_mesh_compression_level" in options:
        settings["export_draco_mesh_compression_level"] = 6
    bpy.ops.export_scene.gltf(**settings)
    reports.append({"source": str(source_path), "runtime": str(output_path),
                    "ratio": ratio, "verticesBefore": before, "verticesAfter": after,
                    "runtimeBytes": output_path.stat().st_size})
    print(json.dumps(reports[-1]))

report = source_root.parent / "reports/tree_lod_optimization.json"
report.parent.mkdir(parents=True, exist_ok=True)
report.write_text(json.dumps(reports, indent=2), encoding='utf-8')
print(json.dumps({"report": str(report), "trees": len(reports)}, indent=2))
