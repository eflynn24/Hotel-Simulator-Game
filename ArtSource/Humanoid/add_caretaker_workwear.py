"""Fit original workwear accessories to the CaretakerField bind mesh.

blender -b -t 2 -P add_caretaker_workwear.py -- input.fbx output.fbx
"""
from math import cos, pi, sin, tau
from pathlib import Path
import sys

import bpy
from mathutils import Vector


def add_workwear(source, output):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(source))
    rig = next(obj for obj in bpy.context.scene.objects if obj.type == "ARMATURE")
    outfit = next(obj for obj in bpy.context.scene.objects if obj.type == "MESH")
    materials = {}
    for name, color in {
        "Workwear Leather": (.091, .048, .024),
        "Workwear Thread": (.22, .145, .081),
        "Workwear Metal": (.34, .25, .13),
        "Workwear Canvas": (.112, .094, .059),
        "Workwear Cloth": (.024, .029, .027),
    }.items():
        material = bpy.data.materials.new(name)
        material.diffuse_color = (*color, 1)
        materials[name] = material

    def surface(start, direction):
        origin = outfit.matrix_world.inverted() @ Vector(start)
        inward = outfit.matrix_world.inverted().to_3x3() @ Vector(direction)
        found, point, _, _ = outfit.ray_cast(origin, inward)
        if not found:
            raise RuntimeError(f"Caretaker garment missed at {start}")
        return outfit.matrix_world @ point

    def mesh(name, vertices, faces, material, weights, smooth=False):
        data = bpy.data.meshes.new(name)
        data.from_pydata(vertices, [], faces)
        data.update()
        item = bpy.data.objects.new(name, data)
        bpy.context.collection.objects.link(item)
        item.data.materials.append(materials["Workwear " + material])
        for polygon in data.polygons:
            polygon.use_smooth = smooth
        group = {bone: item.vertex_groups.new(name=bone) for bone in weights(vertices[0])}
        for i, vertex in enumerate(vertices):
            for bone, weight in weights(vertex).items():
                if weight > 0:
                    group[bone].add([i], weight, "REPLACE")
        deform = item.modifiers.new("Workwear skin", "ARMATURE")
        deform.object = rig
        item.select_set(True)
        return item

    def waist(_):
        return {"Hips": .86, "Spine": .14}

    def scarf(point):
        neck = min(.65, max(0, (point.z - 1.49) * 8))
        return {"Spine2": 1 - neck, "Neck": neck}

    def waistline(angle, height, clearance):
        center = Vector((0, .018, height))
        out = Vector((sin(angle), -cos(angle), 0))
        return surface(center + out * .29, -out) + out * clearance

    def band(name, heights, clearance, material):
        steps = 72
        vertices = [waistline(tau * i / steps, height, clearance) for height in heights for i in range(steps)]
        faces = [(i, (i + 1) % steps, (i + 1) % steps + steps, i + steps) for i in range(steps)]
        mesh(name, vertices, faces, material, waist, True)

    band("Fitted work belt", (1.044, 1.081), .009, "Leather")
    band("Belt lower welt", (1.046, 1.050), .011, "Thread")
    band("Belt upper welt", (1.075, 1.079), .011, "Thread")

    def rounded(name, center, dimensions, radius, material, weights=waist, yaw=0):
        bpy.ops.mesh.primitive_cube_add(size=1, location=center)
        item = bpy.context.object
        item.name = name
        item.scale = dimensions
        bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
        bevel = item.modifiers.new("Rounded seams and edges", "BEVEL")
        bevel.width = radius
        bevel.segments = 3
        bpy.ops.object.modifier_apply(modifier=bevel.name)
        item.rotation_euler.z = yaw
        item.data.materials.append(materials["Workwear " + material])
        for bone, weight in weights(Vector(center)).items():
            item.vertex_groups.new(name=bone).add(list(range(len(item.data.vertices))), weight, "REPLACE")
        item.modifiers.new("Workwear skin", "ARMATURE").object = rig

    belt_front = waistline(0, 1.062, .018)
    for x in (-.034, .034):
        rounded("Buckle side", (x, belt_front.y, 1.062), (.009, .014, .047), .0035, "Metal")
    for z in (1.041, 1.083):
        rounded("Buckle edge", (0, belt_front.y, z), (.074, .014, .009), .0035, "Metal")
    rounded("Buckle prong", (0, belt_front.y - .006, 1.064), (.045, .007, .005), .002, "Metal")

    angle = -.94
    pouch_center = waistline(angle, 1.021, .030)
    pouch_center.z = 1.017
    outward = Vector((sin(angle), -cos(angle), 0))
    rounded("Canvas maintenance pouch", pouch_center, (.112, .065, .124), .018, "Canvas", yaw=angle)
    flap = pouch_center + outward * .023 + Vector((0, 0, .031))
    rounded("Pouch leather flap", flap, (.116, .035, .063), .012, "Leather", yaw=angle)
    welt = flap + outward * .017 - Vector((0, 0, .024))
    rounded("Flap stitched edge", welt, (.088, .003, .004), .0012, "Thread", yaw=angle)
    snap = flap + outward * .019 - Vector((0, 0, .012))
    rounded("Pouch snap", snap, (.012, .006, .012), .003, "Metal", yaw=angle)

    # Tuck the triangular cloth into the shirt V and fit its folds against the jacket.
    strip = [
        (1.551, -.060, .063), (1.526, -.069, .069),
        (1.503, -.055, .049), (1.482, -.036, .034), (1.461, -.014, .012),
    ]
    across = 12
    vertices = []
    for j, (z, left, right) in enumerate(strip):
        for i in range(across + 1):
            t = i / across
            height = z + .006 * sin(pi * t + j * .87)
            x = left + (right - left) * t
            point = surface((x, -.33, height), (0, 1, 0))
            point.y -= .004 + .007 * sin(pi * t) * (.65 + .35 * cos(i * 1.35 + j * .7))
            vertices.append(point)
    faces = []
    for row in range(len(strip) - 1):
        for i in range(across):
            k = row * (across + 1) + i
            faces.append((k, k + across + 1, k + across + 2, k + 1))
    mesh("Folded neck cloth", vertices, faces, "Cloth", scarf, True)

    bpy.ops.object.select_all(action="DESELECT")
    for item in bpy.context.scene.objects:
        if item.type == "MESH":
            item.select_set(True)
    bpy.context.view_layer.objects.active = outfit
    bpy.ops.object.join()
    rig.select_set(True)
    bpy.ops.export_scene.fbx(filepath=str(output), use_selection=True, axis_forward="-Z", axis_up="Y",
                            add_leaf_bones=False, bake_anim=False, use_mesh_modifiers=False)


source, output = map(Path, sys.argv[sys.argv.index("--") + 1:])
add_workwear(source, output)
