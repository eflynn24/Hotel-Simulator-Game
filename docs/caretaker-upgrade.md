# Field Caretaker

The playable Caretaker now wears a dark field jacket over a muted striped shirt, faded brown denim and leather boots. The style reference supplied the weathering, palette, and silhouette. The face, hair, clothing construction, and equipment belong to the motel character.

## Candidate comparison

These figures are from Unity's imported skinned meshes. All five Avatars mapped 52 Humanoid bones, including fingers. Across the imported skin, the maximum was four influences per vertex and the weight sum was 1.0000.

| Model | Vertices | Triangles | Material slots | Result |
| --- | ---: | ---: | ---: | --- |
| Previous Caretaker | 18,461 | 32,854 | 7 | Body and movement baseline |
| Microsoft Rocketbox Adult 07 | 4,679 | 7,588 | 3 | Lightweight rig and a tailored blazer silhouette |
| Microsoft Rocketbox Adult 11 | 4,006 | 6,740 | 2 | Lightweight rig and a short-sleeved casual silhouette |
| Ara fitted-shell prototype | 22,127 | 37,338 | 15 | Closest sleeve length to the reference, with visible shaft-to-shoe gaps in gait |
| Ara field-jacket model | 19,716 | 34,984 | 8 | Selected for modeled fabric folds, continuous cuffs and footwear, natural proportions, and fit in the existing sedan |

Rocketbox candidates were imported and inspected in the comparison project under the repository's MIT license. Renderpeople's samples, Human Generator, and ActorCore were reviewed for fit and distribution terms. Ara's CC0 outputs gave the project a customizable appearance and a clear path to ship the editable Unity assets. [Rocketbox](https://github.com/microsoft/Microsoft-Rocketbox), [Renderpeople](https://renderpeople.com/free-3d-people/), [Human Generator license FAQ](https://humgen3d.com/docs/faq/license-faq), [ActorCore FAQ](https://actorcore.reallusion.com/learn-and-support/faq), [Ara 3D Gen](https://ara3dgen.com/)

The shipped mesh uses Ara 3D Gen revision `3d78dca` and MakeHuman's CC0 body, `casualsuit05`, `shoes01`, and `short02` hair. The wardrobe atlas is recolored with the original cloth seams, abrasion and normal details intact. The FBX was rebound offline to the previously evaluated neutral stance. The character uses the existing Humanoid knee, elbow and finger configuration, and retains the same glove-free interaction targets.

## Locomotion and integration

The existing 1.5 m/s walk, 3.5 m/s run, direction controller, camera, and cabin target system drive the new model. The walk and run use the original CMU trials. Thumb opposition and reduced finger spread are baked into idle and gait, while the existing seated motions continue to control steering and reach. The ground solver locks stance contacts and shares the correction across the pelvis. On the motel staircase, a second support sample at the toe measures whether the boot crosses the higher tread before the ankle. Its required clearance comes from the boot's bind sole plane and current pitch.

ALS-Unity's speed-matched gaits, RealStep's contact sampling, and the Locomotion System's stance and swing analysis informed the motion integration. OpenKCC and Unity's Animation Jobs examples were reviewed for controller and solver architecture. The existing project stack already provides a compatible controller and IK entry points. Quaternius and KinemIQ were reviewed as additional clip sources. The selected CMU recordings retain the established stance timing and matching run stride. [ALS-Unity](https://github.com/schyro/ALS-Unity), [OpenKCC](https://github.com/nicholas-maltbie/OpenKCC), [RealStep](https://github.com/AbyssalAbabeel/RealStep-Dynamic-Foot-Placement), [Locomotion System](https://github.com/runevision/LocomotionSystem), [Unity Animation Jobs samples](https://github.com/Unity-Technologies/animation-jobs-samples), [Quaternius](https://quaternius.itch.io/universal-animation-library), [KinemIQ](https://github.com/Kinemiq/free-game-animations), [CMU motion capture](https://mocap.cs.cmu.edu/)

## Review and performance

The standalone `HumanoidBiomechanicsLab` defaults to the playable Field Caretaker. Assign an FBX to its **Candidate** field to repeat the bind pose, Avatar, animation-only, Two Bone IK, and movement controller stages with another model. The previous Caretaker FBX remains the shared motion-source Avatar and is available for comparison. The selected model was captured through the controller with the existing staircase, chair, reach handle, and sedan fixtures before activation in the gameplay scene.

The integrated actor cleared the motel stairs in both directions, sat below the sedan roof, returned to its capsule on exit, and opened a room door with the existing reach interaction.

The replacement adds 2,130 triangles and one material slot to the playable actor. The browser uses a 1024-pixel skin and 512-pixel wardrobe and normal maps. The uncompressed WebGL data file grew from 133.09 MB to 135.11 MB, an increase of 2.02 MB (1.52%). These figures measure asset and payload cost.

The Riverside update warms the cloth and boot materials and reduces their gloss. The original texture maps, silhouette, skin weights, and controls remain compatible with the existing rig and interactions.

The source preset, the Blender export script, and the wardrobe atlas grading script are under `ArtSource/Humanoid`. The production material recipe lives alongside the FBX. **Tools → Humanoid → Configure Field Caretaker** reapplies the Humanoid limits and Built-in Standard materials. The original CMU acknowledgment remains under `Characters/Gait`.
