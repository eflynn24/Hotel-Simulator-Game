"""Retarget CMU joint trajectories to the revised Caretaker rest skeleton.

blender -b -t 2 -P export_cmu_gait.py -- Caretaker.fbx 35_01.bvh 35_17.bvh output_directory
"""

from math import radians
from pathlib import Path
import sys

import bpy
from mathutils import Matrix, Quaternion, Vector


def direction(points, a, b):
    return (points[b] - points[a]).normalized()


def basis(up, across):
    up.normalize()
    across = (across - up * across.dot(up)).normalized()
    forward = up.cross(across)
    return Matrix((across, forward, up)).transposed().to_quaternion()


def palm_frame(along, normal):
    along = along.normalized()
    normal = (normal - along * normal.dot(along)).normalized()
    return Matrix((along, normal, along.cross(normal))).transposed().to_quaternion()


def palm_normal(rest, side):
    cross = direction(rest, side + "Hand", side + "HandMiddle1").cross(
        direction(rest, side + "HandPinky1", side + "HandIndex1")
    )
    # The index-to-little ordering is mirrored. Use the palmar side of the
    # bind mesh so an inward-facing hand puts its thumb in front of the fingers.
    return cross.normalized() * (1 if side == "Left" else -1)


def hand_rotation(rest, bones, side, along, palm):
    hand = side + "Hand"
    rest_along = direction(rest, hand, side + "HandMiddle1")
    return palm_frame(along, palm) @ palm_frame(rest_along, palm_normal(rest, side)).inverted() @ (
        bones[hand].bone.matrix_local.to_quaternion()
    )


def curl_fingers(rest, bones, side, relaxed=True, idle=False):
    normal = palm_normal(rest, side)
    flexion = (.32, .47, .28) if relaxed else (.47, .69, .41)
    middle = direction(rest, side + "HandMiddle1", side + "HandMiddle2")
    for index, finger in enumerate(("Index", "Middle", "Ring", "Pinky")):
        bends = tuple(radians(value + index * increment) for value, increment in
                      zip((4, 7, 3), (2, 4, 2))) if idle else flexion
        for number, bend in enumerate(bends, 1):
            name = f"{side}Hand{finger}{number}"
            joint = bones[name]
            phalanx = direction(rest, name, f"{side}Hand{finger}{number + 1}")
            hinge = phalanx.cross(normal).normalized()
            axis = joint.bone.matrix_local.to_quaternion().inverted() @ hinge
            joint.rotation_mode = "QUATERNION"
            rotation = Quaternion(axis, bend)
            if number == 1:
                swing = phalanx.rotation_difference(phalanx.lerp(middle, .16 if idle else .32).normalized())
                rest_axes = joint.bone.matrix_local.to_quaternion()
                rotation = rest_axes.inverted() @ swing @ rest_axes @ rotation
            joint.rotation_quaternion = rotation

    # A resting thumb falls along the palm. Bake the opposition into
    # locomotion while leaving the authored vehicle grip free to open.
    thumb = bones[side + "HandThumb1"]
    original = direction(rest, thumb.name, side + "HandThumb2")
    goal = original.lerp(middle, .31 if idle else .20 if relaxed else .28) + normal * (0 if idle else .17)
    axes = thumb.bone.matrix_local.to_quaternion()
    thumb.rotation_mode = "QUATERNION"
    thumb.rotation_quaternion = axes.inverted() @ original.rotation_difference(goal.normalized()) @ axes


def export_cycle(model, source, output, first_frame, last_frame):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(model))
    target = next(obj for obj in bpy.context.scene.objects if obj.type == "ARMATURE")
    bpy.ops.import_anim.bvh(
        filepath=str(source), global_scale=.056, frame_start=1,
        update_scene_fps=True, axis_forward="-Z", axis_up="Y",
    )
    capture = bpy.context.object
    scene = bpy.context.scene
    rest = {bone.name: bone.head_local.copy() for bone in target.data.bones}
    frames = []
    for frame in range(first_frame, last_frame + 1):
        scene.frame_set(frame)
        frames.append({bone.name: capture.matrix_world @ bone.head for bone in capture.pose.bones})
    bpy.data.objects.remove(capture, do_unlink=True)
    for obj in tuple(scene.objects):
        if obj != target:
            bpy.data.objects.remove(obj, do_unlink=True)
    bpy.context.view_layer.objects.active = target
    target.select_set(True)
    scene.frame_start = 1
    scene.frame_end = len(frames)
    target.animation_data_clear()
    initial = frames[0]["Hips"]
    distance = initial.y - frames[-1]["Hips"].y
    duration = (len(frames) - 1) / scene.render.fps
    print(f"{output.stem} source speed {distance / duration:.3f} m/s")
    bind_up = direction(rest, "Hips", "Spine2")
    bind_across = direction(rest, "RightUpLeg", "LeftUpLeg")
    pelvis_basis = basis(bind_up, bind_across)
    bind_chest = basis(direction(rest, "Spine1", "Neck"), direction(rest, "RightArm", "LeftArm"))
    bones = target.pose.bones
    # (destination joint, direction to its child, source joint, direction to child)
    chains = [(s + a, s + b, s + c, s + d) for s in ("Left", "Right") for a, b, c, d in (
        ("UpLeg", "Leg", "UpLeg", "Leg"),
        ("Leg", "Foot", "Leg", "Foot"),
        ("Arm", "ForeArm", "Arm", "ForeArm"),
        ("ForeArm", "Hand", "ForeArm", "Hand"),
    )]
    for frame, points in enumerate(frames, 1):
        scene.frame_set(frame)
        for bone in bones:
            bone.matrix_basis = Matrix.Identity(4)
        hips_rotation = basis(direction(points, "Hips", "Spine1"),
                              direction(points, "RightUpLeg", "LeftUpLeg")) @ pelvis_basis.inverted()
        chest_rotation = basis(direction(points, "Spine1", "Neck1"),
                               direction(points, "RightArm", "LeftArm")) @ bind_chest.inverted()
        hips = bones["Hips"]
        hips_position = rest["Hips"] + points["Hips"] - initial
        # Leave a stable vertical origin. Differences in lower-limb proportions
        # are reconciled against observed stance height below.
        hips.matrix = Matrix.Translation(hips_position) @ hips_rotation.to_matrix().to_4x4() @ (
            Matrix.Translation(-rest["Hips"]) @ hips.bone.matrix_local
        )

        def rotate_to(name, rotation):
            bone = bones[name]
            bpy.context.view_layer.update()
            bone.matrix = Matrix.Translation(bone.head) @ rotation.to_matrix().to_4x4() @ (
                Matrix.Translation(-rest[name]) @ bone.bone.matrix_local
            )

        for joint, blend in (("Spine", .35), ("Spine1", .7), ("Spine2", 1)):
            rotate_to(joint, hips_rotation.slerp(chest_rotation, blend))
        for joint, child, source_joint, source_child in chains:
            bone = bones[joint]
            bpy.context.view_layer.update()
            bind_direction = direction(rest, joint, child)
            current = bone.matrix.to_quaternion() @ bone.bone.matrix_local.to_quaternion().inverted()
            observed = direction(points, source_joint, source_child)
            swing = (current @ bind_direction).rotation_difference(observed)
            # Use the parent reference for roll and the measured joint pair for
            # swing. This avoids copying the capture skeleton's bone axes.
            rotate_to(joint, swing @ current)
        for side, sign in (("Left", 1), ("Right", -1)):
            foot = side + "Foot"
            toe = side + "ToeBase"
            # Keep the foot's coronal reference independent of tibial roll.
            # The capture toe trajectory supplies pitch and toe-out.
            measured = direction(points, foot, toe)
            measured.x = max(-.19, min(.19, measured.x))
            rotate_to(foot, direction(rest, foot, toe).rotation_difference(measured.normalized()))

            hand = bones[side + "Hand"]
            # The CMU dataset measures the forearm, without finger capture.
            # Carry its wrist trajectory through an inward-facing neutral grip.
            wrist_direction = direction(points, side + "ForeArm", side + "Hand")
            palm = Vector((-sign, 0, -.16))
            rotation = hand_rotation(rest, bones, side, wrist_direction, palm)
            rotate_to(hand.name, rotation @ hand.bone.matrix_local.to_quaternion().inverted())
            curl_fingers(rest, bones, side, relaxed=not (output.stem == "CmuRun"))

        bpy.context.view_layer.update()
        # The smaller of the two ankle heights encodes the grounded leg or the
        # flight phase. Carry over that height from the capture after retarget.
        observed = min(points[side + "Foot"].z for side in ("Left", "Right"))
        actual = min(bones[side + "Foot"].head.z for side in ("Left", "Right"))
        hips_location = hips.matrix.copy()
        hips_location.translation += Vector((0, 0, observed - actual))
        hips.matrix = hips_location
        for bone in bones:
            bone.keyframe_insert("rotation_euler" if bone.rotation_mode == "XYZ" else "rotation_quaternion", frame=frame)
        hips.keyframe_insert("location", frame=frame)

    for bone in bones:
        bone.matrix_basis = Matrix.Identity(4)
    bpy.context.view_layer.update()
    bpy.ops.export_scene.fbx(
        filepath=str(output), object_types={"ARMATURE"}, axis_forward="-Z",
        axis_up="Y", add_leaf_bones=False, bake_anim_use_all_actions=False,
        bake_anim_use_nla_strips=False, bake_anim_simplify_factor=.25,
    )


def export_idle(model, output):
    from math import pi, sin

    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(model))
    target = next(obj for obj in bpy.context.scene.objects if obj.type == "ARMATURE")
    for obj in tuple(bpy.context.scene.objects):
        if obj != target:
            bpy.data.objects.remove(obj, do_unlink=True)
    bpy.context.view_layer.objects.active = target
    target.select_set(True)
    bones = target.pose.bones
    rest = {bone.name: bone.head_local.copy() for bone in target.data.bones}
    scene = bpy.context.scene
    scene.render.fps = 30
    scene.frame_start, scene.frame_end = 1, 121
    targets = {}
    for side, sign in (("Left", 1), ("Right", -1)):
        targets[side + "Arm"] = Vector((sign * .12, .030 + sign * .019, -1))
        targets[side + "ForeArm"] = Vector((sign * -.065, -.26 - sign * .035, -1))
        targets[side + "Hand"] = Vector((sign * -.09, -.20 - sign * .035, -1))

    for frame in range(1, 122):
        scene.frame_set(frame)
        for bone in bones:
            bone.matrix_basis = Matrix.Identity(4)
            bone.rotation_mode = "QUATERNION"
        phase = (frame - 1) * pi / 60
        shift = .014 * sin(phase) + .0035 * sin(phase * 2)
        hips = bones["Hips"]
        hips.location = hips.bone.matrix_local.to_quaternion().inverted() @ Vector((shift, .002, 0))
        for side, sign in (("Left", 1), ("Right", -1)):
            # Solve standing legs with the ankle held at the bind floor.
            bpy.context.view_layer.update()
            thigh = bones[side + "UpLeg"]
            shin = bones[side + "Leg"]
            foot = bones[side + "Foot"]
            hip = thigh.head.copy()
            ankle = rest[foot.name]
            axis = (ankle - hip).normalized()
            pole = (Vector((0, -1, 0)) - axis * axis.dot(Vector((0, -1, 0)))).normalized()
            upper = thigh.bone.length
            lower = shin.bone.length
            span = (ankle - hip).length
            along = (upper * upper - lower * lower + span * span) / (2 * span)
            knee = hip + axis * along + pole * max(0, upper * upper - along * along) ** .5
            for joint, vector in ((thigh, knee - hip), (shin, ankle - knee)):
                bpy.context.view_layer.update()
                neutral = joint.bone.matrix_local.to_quaternion()
                rest_direction = (joint.bone.tail_local - joint.bone.head_local).normalized()
                rotation = rest_direction.rotation_difference(vector.normalized()) @ neutral
                joint.matrix = Matrix.Translation(joint.head) @ rotation.to_matrix().to_4x4()
            for joint in (foot, bones[side + "ToeBase"]):
                bpy.context.view_layer.update()
                joint.matrix = Matrix.Translation(joint.head) @ joint.bone.matrix_local.to_quaternion().to_matrix().to_4x4()
            for key, child in (("Arm", "ForeArm"), ("ForeArm", "Hand"), ("Hand", "HandMiddle1")):
                bpy.context.view_layer.update()
                joint = bones[side + key]
                original = direction(rest, joint.name, side + child)
                goal = targets[joint.name] + Vector((.012 * sin(phase), .019 * sin(phase + sign * .65), 0))
                rotation = hand_rotation(rest, bones, side, goal, Vector((-sign, -.08, 0))) if key == "Hand" else (
                    original.rotation_difference(goal.normalized()) @ joint.bone.matrix_local.to_quaternion()
                )
                joint.matrix = Matrix.Translation(joint.head) @ rotation.to_matrix().to_4x4()
            curl_fingers(rest, bones, side, idle=True)
        chest = bones["Spine2"]
        axes = chest.bone.matrix_local.to_quaternion().inverted()
        chest.rotation_quaternion = (
            Quaternion(axes @ Vector((1, 0, 0)), .010 * sin(phase * 2 + .5))
            @ Quaternion(axes @ Vector((0, 1, 0)), -.022 * sin(phase))
            @ Quaternion(axes @ Vector((0, 0, 1)), .027 * sin(phase + .7))
        )
        for bone in bones:
            bone.keyframe_insert("rotation_euler" if bone.rotation_mode == "XYZ" else "rotation_quaternion", frame=frame)
        hips.keyframe_insert("location", frame=frame)

    for bone in bones:
        bone.matrix_basis = Matrix.Identity(4)
    bpy.context.view_layer.update()
    bpy.ops.export_scene.fbx(filepath=str(output), object_types={"ARMATURE"},
        axis_forward="-Z", axis_up="Y", add_leaf_bones=False,
        bake_anim_use_all_actions=False, bake_anim_use_nla_strips=False)


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1 :]
    if args[0] == "--idle":
        export_idle(*map(Path, args[1:]))
    else:
        model, walk, run, target = map(Path, args)
        export_cycle(model, walk, target / "CmuWalk.fbx", 145, 279)
        export_cycle(model, run, target / "CmuRun.fbx", 27, 118)
        export_idle(model, target / "CaretakerIdle.fbx")
