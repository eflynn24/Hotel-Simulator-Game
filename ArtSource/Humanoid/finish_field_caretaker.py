"""Export the Ara Caretaker mesh and preserve its PBR material inputs for Unity.

blender -b -P finish_field_caretaker.py -- CaretakerField.glb output_directory
"""

from pathlib import Path
import json
import struct
import sys

import bpy


def export_model(source, output):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.gltf(filepath=str(source))
    character = next(obj for obj in bpy.context.scene.objects if obj.type == "MESH" and obj.vertex_groups)

    # Read the source glTF color/roughness values before FBX drops its PBR settings.
    data = source.read_bytes()
    json_length = struct.unpack_from("<I", data, 12)[0]
    gltf = json.loads(data[20:20 + json_length])
    original = {material["name"]: material for material in gltf["materials"]}
    textures = output / "Textures"
    textures.mkdir(parents=True, exist_ok=True)
    mapping = []
    for material in character.data.materials:
        source_name = material.name
        authored = original.get(source_name, {})
        pbr = authored.get("pbrMetallicRoughness", {})
        record = {
            "name": material.name,
            "color": pbr.get("baseColorFactor", list(material.diffuse_color) if not authored else [1, 1, 1, 1]),
            "roughness": pbr.get("roughnessFactor", .72),
            "metallic": pbr.get("metallicFactor", 0),
            "alpha": authored.get("alphaMode", "OPAQUE"),
        }
        for spec, field, suffix in [
            (pbr.get("baseColorTexture"), "albedo", "Albedo"),
            (authored.get("normalTexture"), "normal", "Normal"),
        ]:
            if spec is None:
                continue
            index = gltf["textures"][spec["index"]]["source"]
            name = gltf["images"][index]["name"]
            image = bpy.data.images.get(name) or next((image for image in bpy.data.images if Path(image.name).stem == Path(name).stem), None)
            if image is None:
                raise RuntimeError("Texture missing from Blender import: " + name)
            texture_name = f"{source_name}-{suffix}.png"
            target = textures / texture_name
            if not target.exists():
                # Packed bytes preserve source color and normal channels verbatim.
                if image.packed_file and image.file_format == "PNG":
                    target.write_bytes(image.packed_file.data)
                else:
                    image.file_format = "PNG"
                    image.save(filepath=str(target))
            record[field] = texture_name
        mapping.append(record)
    (output / "materials.json").write_text(json.dumps({"materials": mapping}, indent=2) + "\n")
    bpy.ops.object.select_all(action="DESELECT")
    character.select_set(True)
    character.find_armature().select_set(True)
    bpy.ops.export_scene.fbx(filepath=str(output / "CaretakerField.fbx"), use_selection=True,
        axis_forward="-Z", axis_up="Y", add_leaf_bones=False, bake_anim=False)


export_model(*map(Path, sys.argv[sys.argv.index("--") + 1:]))
