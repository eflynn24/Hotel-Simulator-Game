"""Rebind the Caretaker FBX in Blender 4.5.

blender -b -t 2 -P rebind_caretaker.py -- original.fbx revised.fbx
"""

import sys

import bpy


def rebind(source, output):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=source)
    armature = next(obj for obj in bpy.context.scene.objects if obj.type == "ARMATURE")
    mesh = next(obj for obj in bpy.context.scene.objects if obj.type == "MESH")
    bpy.context.view_layer.objects.active = armature
    hand_width = .91
    hand_length = .89
    hands = {}
    for side in ("Left", "Right"):
        wrist = armature.data.bones[side + "Hand"].head_local.copy()
        palm_axis = (
            armature.data.bones[side + "HandMiddle1"].head_local - wrist
        ).normalized()
        hands[side + "Hand"] = (wrist, palm_axis)

    def resized_hand(point, wrist, palm_axis):
        radial = point - wrist
        lengthwise = palm_axis * radial.dot(palm_axis)
        return wrist + lengthwise * hand_length + (radial - lengthwise) * hand_width

    bpy.ops.object.mode_set(mode="EDIT")
    bones = armature.data.edit_bones
    leg_widths = {}
    for side, sign in (("Left", 1), ("Right", -1)):
        thigh, shin, ankle, toes, toe_tip = (
            bones[side + suffix] for suffix in ("UpLeg", "Leg", "Foot", "ToeBase", "Toe_End")
        )
        leg_widths[side] = (
            thigh.head.z, shin.head.z, ankle.head.z,
            sign * .130 - shin.head.x, sign * .133 - ankle.head.x,
        )
        # Keep sagittal bend and floor height from the existing shoe silhouette.
        # Shift the entire foot together so its arch and toe axis stay intact.
        ankle_shift = sign * .133 - ankle.head.x
        for bone in (ankle, toes, toe_tip):
            bone.head.x += ankle_shift
            bone.tail.x += ankle_shift
        shin.head.x = thigh.tail.x = sign * .130
        shin.tail.x = ankle.head.x

    for prefix, (wrist, axis) in hands.items():
        for bone in bones:
            if bone.name.startswith(prefix) or bone.name == ("WeaponL" if prefix.startswith("Left") else "WeaponR"):
                bone.head = resized_hand(bone.head, wrist, axis)
                bone.tail = resized_hand(bone.tail, wrist, axis)

    bpy.ops.object.mode_set(mode="OBJECT")
    group_names = {group.index: group.name for group in mesh.vertex_groups}
    mesh_to_arm = armature.matrix_world.inverted() @ mesh.matrix_world
    arm_to_mesh = mesh_to_arm.inverted()
    tip_before, tip_after = 0.0, 0.0
    for vertex in mesh.data.vertices:
        point = mesh_to_arm @ vertex.co
        edited = point.copy()
        # Deform welded and unwelded material boundaries identically. A skin,
        # trouser and shoe vertex at the same position must stay together.
        side = "Left" if point.x > 0 else "Right"
        hip_z, knee_z, ankle_z, knee_shift, ankle_shift = leg_widths[side]
        if point.z < hip_z:
            if point.z >= knee_z:
                shift = knee_shift * (hip_z - point.z) / (hip_z - knee_z)
            else:
                blend = min(1.0, (knee_z - point.z) / (knee_z - ankle_z))
                shift = knee_shift + blend * (ankle_shift - knee_shift)
            edited.x += shift * min(1.0, abs(point.x) / .085)
        for group in vertex.groups:
            name = group_names[group.group]
            for prefix, (wrist, axis) in hands.items():
                if name.startswith(prefix):
                    edited += (resized_hand(point, wrist, axis) - point) * group.weight
                    if group.weight > .5:
                        tip_before = max(tip_before, (point - wrist).dot(axis))
                        tip_after = max(tip_after, (edited - wrist).dot(axis))
        vertex.co = arm_to_mesh @ edited

    print(f"Projected hand length: {tip_before:.3f} m -> {tip_after:.3f} m")
    bpy.ops.export_scene.fbx(
        filepath=output,
        object_types={"ARMATURE", "MESH"},
        add_leaf_bones=False,
        axis_forward="-Z",
        axis_up="Y",
        bake_anim=False,
    )


rebind(*sys.argv[sys.argv.index("--") + 1 :])
