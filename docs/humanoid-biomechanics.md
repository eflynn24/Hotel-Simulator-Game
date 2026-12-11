# Humanoid biomechanics

The playable Caretaker uses the existing clothes, materials, Humanoid mapping, camera, capsule, and vehicle interaction controller. The character source now has a narrower bind stance and proportionate hands. The shared Mecanim controller uses a relaxed authored idle and two retargeted motion-capture cycles.

## Diagnosis

| Isolated check | Finding |
| --- | --- |
| Original FBX rest skeleton and skin | Left and right leg chains were mapped to the matching side. Knees sat 27 mm forward of the hip-to-ankle axis. The ankle centers were 396 mm apart against 231 mm at the hips. The projected wrist-to-fingertip length was 202 mm. |
| Unity Avatar T-pose | Required bones and finger chains mapped to the expected hierarchy. The T-pose could be sampled independently of the FBX bind pose. The original Humanoid stretch axes allowed a wide range beyond full extension. |
| Original clips, with ground IK disabled | Idle brought the legs near full extension. The original motion lacked a consistent flexed standing knee that a terrain solver could follow. |
| Original locomotion and ground IK combined | The solver could lower the pelvis by up to 230 mm with an unspecified knee pole. Several walking samples placed the bent knee behind the hip-to-ankle plane. Idle showed approximately 21° of backward bend in the isolated full-controller review. |
| Revised FBX | Ankle centers are 266 mm apart. Hand length is approximately 180 mm. The source vertices, wrist-to-finger rest transforms and skin bind matrices were regenerated together. The source pelvis, model height, material slots, and texture assignments were retained. |

The Humanoid Limits preset is applied through `HumanTrait` and `HumanLimit` in the editor. Unity uses muscle coordinates around its calibrated joint center. The knee and elbow stretch ranges therefore differ numerically from anatomical degrees measured from full extension. The preset restricts hinge extension and axial twist and provides ranges for the hips, ankles, toes, shoulders, wrists, and fingers. Remaining axes use Unity's built-in ranges. A relaxed standing pose, recorded pelvis and torso motion, and authored finger curl complement those ranges.

The gameplay foot pass uses a forward knee hint, releases contacts during swing and turns, and bounds pelvis correction. It preserves the captured foot roll on flat terrain. Chair and bench seating use a separate floor contact pass. Driving uses cabin targets, an upward knee guide, and a reach cap at the pedal. The lab also includes Unity Animation Rigging's Two Bone IK Constraint driven by a second, unconstrained sample of the same clip.

The profile gives game characters a functional range of movement. Individual human joint limits vary.

In the source gait cycles, peak knee flexion was 75.5° walking and 94.1° running. Across the captured Play Mode checkpoints, peak flexion was 75.7° walking and 92.7° running. The sampled walking and running knees stayed on the forward side of the hip-to-ankle plane. The motel stair check used the existing ramp collider and visible wood tread heights. Stair motion uses the walk cycle with tread-aware IK.

## Open the lab

Open `Assets/Scenes/HumanoidBiomechanicsLab.unity` and enter Play Mode. Select **Biomechanics Lab** in the Hierarchy. The component contains the following controls.

- **Stage** switches between the FBX bind pose, the configured Avatar T-pose, clip-only motion, isolated Two Bone foot IK, and the gameplay movement controller.
- **Exercise** selects idle, walk, run, turn, stairs in either direction, reach, sit, or the sedan driver seat. The clip-only and isolated IK stages evaluate idle, walk, and run.
- **View** selects front, side, or rear. **Show Skeleton** draws the mapped upper-body and leg chains. Set **Playback** to 0.25 to inspect a stride at quarter speed.

The lab is excluded from the normal build scene list. **Tools → Humanoid → Build Biomechanics Lab** recreates its fixtures. **Tools → Humanoid → Rebuild Gait Blend Tree** applies the joint profile, updates the motion imports, and sets the walk and run cadence against the game speeds.

## Source animation and references

The included motion is based on CMU Graphics Lab subject 35, walk trial 01 and run trial 17. The original human video was inspected for heel strike, swing-knee flexion, and running flight. The game adjusts each cycle for Caretaker limb lengths, controller speed, and terrain contacts. CMU measured the body trajectories. The edited source rig supplies the wrist orientation and finger pose. [CMU data and terms](https://mocap.cs.cmu.edu/), [walk recording](https://mocap.cs.cmu.edu/subjects/35/35_01.mpg), [run recording](https://mocap.cs.cmu.edu/subjects/35/35_17.mpg)

The joint setup uses the published range-of-motion study for flexion and extension targets and ISB conventions for how the lower and upper limbs move about their anatomical axes. Unity's Avatar and animation constraints provide the engine implementation. [CDC range of motion](https://archive.cdc.gov/www_cdc_gov/ncbddd/jointrom/index.html), [ISB lower limb](https://pubmed.ncbi.nlm.nih.gov/11934426/), [ISB upper limb](https://pubmed.ncbi.nlm.nih.gov/15844264/), [OpenSim Rajagopal model](https://github.com/opensim-org/opensim-models/tree/master/Models/Rajagopal), [Unity Avatar Muscles & Settings](https://docs.unity3d.com/6000.0/Documentation/Manual/MuscleDefinitions.html), [Unity Two Bone IK](https://docs.unity3d.com/Packages/com.unity.animation.rigging@1.3/manual/constraints/TwoBoneIKConstraint.html)

The offline Blender scripts live in `ArtSource/Humanoid`. Run the rebind script against the original Caretaker FBX, then give the revised FBX and both source BVH files to the gait exporter. The source arguments are documented at the top of each script. Use the original file when rerunning the rebind so the edits are applied once.
