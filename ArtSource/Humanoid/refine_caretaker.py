"""Refine the original caretaker and bake joint-volume targets for Unity linear skinning.

blender -b -t 2 -P refine_caretaker.py -- input.fbx output.fbx
"""
from collections import defaultdict
from math import exp, radians, sin
from pathlib import Path
import sys

import bpy
from mathutils import Matrix, Quaternion, Vector


def smooth(low, high, value):
    t = max(0, min(1, (value - low) / (high - low)))
    return t * t * (3 - 2 * t)


def bump(center, width, value):
    return exp(-((value - center) / width) ** 2)


def refine(source, output):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(source))
    mesh = next(obj for obj in bpy.context.scene.objects if obj.type == 'MESH')
    rig = mesh.find_armature()
    bones = rig.data.bones
    groups = [group.name for group in mesh.vertex_groups]
    vertex_weights = [{groups[g.group]: g.weight for g in v.groups if g.weight > 0}
                      for v in mesh.data.vertices]
    # Keep all copies of a vertex together at UV and material boundaries.
    coincident = defaultdict(list)
    for vertex in mesh.data.vertices:
        coincident[tuple(round(x, 5) for x in vertex.co)].append(vertex.index)
    hands = {}
    for side in ('Left', 'Right'):
        root = bones[side + 'Hand'].head_local.copy()
        direction = (bones[side + 'HandMiddle1'].head_local - root).normalized()
        hands[side] = root, direction

    def fit_hand(point, side):
        root, along = hands[side]
        offset = point - root
        length = offset.dot(along)
        # Blend from the existing wrist, shortening mainly the distal half.
        length_fit = smooth(-.01, .15, length)
        width_fit = smooth(-.006, .075, length)
        return root + along * (length * (1 - .064 * length_fit)) + (
            offset - along * length) * (1 - .039 * width_fit)

    jacket = set()
    for face in mesh.data.polygons:
        if mesh.data.materials[face.material_index].name == 'Outfit':
            jacket.update(face.vertices)
    to_rig = rig.matrix_world.inverted() @ mesh.matrix_world
    for indices in coincident.values():
        index = indices[0]
        p = to_rig @ mesh.data.vertices[index].co
        influence = vertex_weights[index]
        side = 'Left' if p.x > 0 else 'Right'
        hand_weight = sum(w for name, w in influence.items() if name.startswith(side + 'Hand'))
        if hand_weight > 0:
            p = p.lerp(fit_hand(p, side), smooth(.05, .86, hand_weight))
        if any(i in jacket for i in indices) and p.z > 1.08:
            # Shape the cloth around the upper ribs and scapula, then let it
            # fall toward the waist. The open front and armholes retain their edges.
            sleeves = sum(w for n, w in influence.items() if n.endswith(('Arm', 'ForeArm', 'Hand')))
            torso = (1 - smooth(.13, .63, sleeves)) * (1 - smooth(.16, .245, abs(p.x)))
            yoke = bump(1.405, .103, p.z)
            lower_ribs = bump(1.27, .115, p.z)
            above_belt = smooth(1.085, 1.19, p.z)
            if p.y < -.038:
                p.y -= torso * above_belt * (.016 * yoke + .012 * lower_ribs)
                # Seam tension running down from the shoulder and into the pocket.
                p.y += torso * .003 * lower_ribs * sin((abs(p.x) + p.z * .42) * 90)
            elif p.y > .040:
                p.y += torso * above_belt * (.012 * yoke + .004 * lower_ribs)
                p.y += torso * .0035 * bump(1.31 + .30 * abs(p.x), .028, p.z)
            p.x *= 1 + torso * above_belt * (.029 * yoke - .030 * bump(1.19, .105, p.z))
        for i in indices:
            mesh.data.vertices[i].co = to_rig.inverted() @ p

    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode='EDIT')
    bind = {bone.name: (bone.head.copy(), bone.tail.copy()) for bone in rig.data.edit_bones}
    for bone in rig.data.edit_bones:
        for side in hands:
            if bone.name.startswith(side + 'Hand'):
                head, tail = bind[bone.name]
                bone.head = fit_hand(head, side)
                bone.tail = fit_hand(tail, side)
    bpy.ops.object.mode_set(mode='OBJECT')
    bpy.context.view_layer.update()
    mesh.shape_key_add(name='Basis')
    deform = next(mod for mod in mesh.modifiers if mod.type == 'ARMATURE')
    rest = [vertex.co.copy() for vertex in mesh.data.vertices]
    bone_pose = rig.pose.bones
    valid_weights = [[(n, w) for n, w in weights.items() if n in bone_pose] for weights in vertex_weights]
    from_rig = to_rig.inverted()

    def rotate(name, axis, angle):
        bone = bone_pose[name]
        local_axis = bone.bone.matrix_local.to_quaternion().inverted() @ axis.normalized()
        bone.rotation_mode = 'QUATERNION'
        bone.rotation_quaternion = Quaternion(local_axis, radians(angle))

    def volume(name, joint, axis, angle, radius, gain, affected):
        rotate(joint, axis, angle)
        deform.use_deform_preserve_volume = True
        bpy.context.view_layer.update()
        pose = {b.name: from_rig @ b.matrix @ b.bone.matrix_local.inverted() @ to_rig for b in bone_pose}
        evaluated = mesh.evaluated_get(bpy.context.evaluated_depsgraph_get())
        dual = [v.co.copy() for v in evaluated.data.vertices]
        shape = mesh.shape_key_add(name=name)
        center = bones[joint].head_local
        for indices in coincident.values():
            i = indices[0]
            weights = valid_weights[i]
            if len(weights) < 2:
                continue
            distance = ((to_rig @ rest[i]) - center).length
            mask = (1 - smooth(radius * .34, radius, distance)) * gain
            if mask < .003 or sum(w for n, w in weights if n in affected) < .30:
                continue
            total = sum(w for _, w in weights)
            transform = Matrix(tuple(tuple(sum(pose[n][row][col] * w for n, w in weights) / total
                                           for col in range(4)) for row in range(4)))
            delta = transform.inverted_safe() @ dual[i] - rest[i]
            if delta.length < .00040:
                continue
            if delta.length > .020:
                delta *= .020 / delta.length
            for index in indices:
                shape.data[index].co = rest[index] + delta * mask
        bone_pose[joint].matrix_basis = Matrix.Identity(4)
        deform.use_deform_preserve_volume = False
        bpy.context.view_layer.update()
        print(f'{name}: {sum((v.co - rest[i]).length > .0003 for i, v in enumerate(shape.data))} vertices')

    def direction(origin, child):
        return (bones[child].head_local - bones[origin].head_local).normalized()

    for side in ('Left', 'Right'):
        arm, elbow, wrist = (side + suffix for suffix in ('Arm', 'ForeArm', 'Hand'))
        upper = direction(arm, elbow)
        lower = direction(elbow, wrist)
        fingers = direction(wrist, side + 'HandMiddle1')
        forward = Vector((0, -1, 0))
        for label, joint, along, towards, angle, radius, affected in (
            ('Shoulder', arm, upper, forward, 47, .28, {arm, side + 'Shoulder', 'Spine2'}),
            ('Elbow', elbow, lower, forward + Vector((0, 0, 1)), 76, .17, {arm, elbow}),
            ('Wrist', wrist, fingers, Vector((0, 0, -1)), 43, .075, {elbow, wrist}),
        ):
            axis = along.cross(towards)
            volume(side + label, joint, axis, angle, radius, .96, affected)
            if label == 'Wrist':
                volume(side + 'WristExtension', joint, axis, -angle, radius, .91, affected)
    volume('ChestReach', 'Spine2', Vector((1, 0, 0)), 22, .33, .8,
           {'Spine', 'Spine1', 'Spine2', 'LeftShoulder', 'RightShoulder'})
    volume('WaistSeated', 'Spine', Vector((1, 0, 0)), 23, .30, .83, {'Hips', 'Spine', 'Spine1'})

    bpy.ops.object.select_all(action='DESELECT')
    mesh.select_set(True)
    rig.select_set(True)
    bpy.ops.export_scene.fbx(filepath=str(output), use_selection=True, axis_forward='-Z', axis_up='Y',
                            add_leaf_bones=False, bake_anim=False, use_mesh_modifiers=False)


refine(*map(Path, sys.argv[sys.argv.index('--') + 1:]))
