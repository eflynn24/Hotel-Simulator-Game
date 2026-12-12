"""Refit the existing skinned field outfit without changing its rig or materials.

blender -b -P fit_caretaker_jacket.py -- source.fbx fitted.fbx
"""
from collections import defaultdict
from math import exp
from pathlib import Path
import sys

import bpy


def smooth(low, high, value):
    t = max(0, min(1, (value - low) / (high - low)))
    return t * t * (3 - 2 * t)


def falloff(value, center, width):
    return exp(-((value - center) / width) ** 2)


def refit(source, output):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(source))
    mesh = next(obj for obj in bpy.context.scene.objects if obj.type == 'MESH' and obj.find_armature())
    rig = mesh.find_armature()
    to_rig = rig.matrix_world.inverted() @ mesh.matrix_world
    from_rig = to_rig.inverted()
    garment = set()
    for face in mesh.data.polygons:
        name = mesh.data.materials[face.material_index].name
        if name == 'Outfit' or name.startswith('Workwear '):
            garment.update(face.vertices)

    keys = mesh.data.shape_keys.key_blocks
    welds = defaultdict(list)
    for vertex in mesh.data.vertices:
        welds[tuple(round(value, 5) for value in keys[0].data[vertex.index].co)].append(vertex.index)
    for indices in welds.values():
        if garment.isdisjoint(indices):
            continue
        vertex = mesh.data.vertices[indices[0]]
        sleeve = sum(group.weight for group in vertex.groups
                     if mesh.vertex_groups[group.group].name.endswith(('Arm', 'ForeArm', 'Hand')))
        bind = to_rig @ keys[0].data[vertex.index].co
        # Preserve the shoulder span, sleeve swing, collar edge and pelvis.
        torso = (1 - smooth(.20, .85, sleeve)) * (1 - smooth(.165, .265, abs(bind.x)))
        torso *= smooth(1.045, 1.15, bind.z) * (1 - smooth(1.44, 1.56, bind.z))
        if torso < .001:
            continue
        for key in keys:
            for index in indices:
                point = to_rig @ key.data[index].co
                ribs = falloff(point.z, 1.325, .125)
                abdomen = falloff(point.z, 1.185, .090)
                belt = falloff(point.z, 1.105, .032)
                if point.y < 0:
                    front = smooth(.028, .144, -point.y)
                    point.y += torso * front * (.032 * ribs + .026 * abdomen + .007 * belt)
                else:
                    back = smooth(.030, .132, point.y)
                    point.y -= torso * back * (.019 * ribs + .014 * abdomen + .004 * belt)
                # Pull the jacket in slightly at the waist without widening the chest.
                point.x *= 1 - torso * .024 * abdomen
                key.data[index].co = from_rig @ point

    # FBX exports the mesh coordinates as the basis and the other keys as deltas.
    for vertex in mesh.data.vertices:
        vertex.co = keys[0].data[vertex.index].co
    mesh.data.update()
    bpy.ops.object.select_all(action='DESELECT')
    mesh.select_set(True)
    rig.select_set(True)
    bpy.ops.export_scene.fbx(filepath=str(output), use_selection=True, axis_forward='-Z', axis_up='Y',
                            add_leaf_bones=False, bake_anim=False, use_mesh_modifiers=False)


refit(*map(Path, sys.argv[sys.argv.index('--') + 1:]))
