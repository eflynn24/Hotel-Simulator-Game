# Motel visual reconstruction

The benchmark covers the roadside approach, main forecourt, reception, and Room 101. The visual direction is a working Southwestern motel with sandstone and dusty gravel outside, oxidized teal paint and amber signage at the curb, and walnut, clay plaster, and worn vinyl indoors. The day, blue-hour, and night views use the same layout and game clock.

## Visual audit

| Area | Baseline finding | Reconstruction |
| --- | --- | --- |
| Forecourt and desert | Block-shaped display cars dominated the architecture. The foreground cactus sat beyond its planter. The survey ridge read as a single saturated surface. | Modeled a period pickup with a shaped body, pressed wheels, trim, glass, and bed hardware. Added a covered vehicle and scanned rock and vegetation clusters. Grounded the planting and added gravel shoulders, pavement repairs, and varied rock color. |
| Motel façade | Uninterrupted fascia and thin timber posts gave the building a flat repeated rhythm. | Rebuilt the veranda from modeled columns, split-face stone bases, folded and riveted fascia, and recessed masonry courses. Kept the structural openings at their gameplay dimensions. |
| Reception | The desk front read as a uniform plane. | Modeled a recessed walnut counter with a worn toe kick, fluting, and a rolled edge. Added a scanned register and a painted porch bench. The CRT, key rack, and interaction points remain on their original mounts. |
| Room 101 | Beds sat against a plain wainscot. The writing area and nightstand read as display furniture. | Built a continuous fitted headwall with upholstered panels. Added a writing chair and a portable radio. Clay plaster, window reflections, and the room probe add surface depth. |
| Characters and objects | The five humanoids shared the same jacket and cargo-pants silhouette. Luggage was a stack of boxes. | Re-exported the rigged characters in distinct workwear and casual outfits. Added a seated clip and lobby chair interaction, recalibrated walk and run cadence, and eased door motion. Guest luggage uses a scanned case on the existing physics and carry root. |
| Rendering | Interiors rendered through opaque walls. Sunset and night were too similar. | Kept Built-in forward rendering and WebGL 2. Added a photographic evening sky, separate sun and ambient transitions, custom reflection probes, and a presentation cull for rear room interiors. Collision and interaction objects remain available during culling. |

## Art sources

The original [Roadside Joinery.blend](ArtSource/Roadside%20Joinery.blend) contains the pickup, veranda columns and fascias, stone base courses, reception counter front, and guest headwall. The game imports glTF variants grouped by material under `Assets/Resources/Reconstruction/Models`.

The following scans are [CC0](https://polyhaven.com/license). Their models were resized, reduced for the browser, and supplied with shared color, normal, and material maps. The guest suitcase uses the closed first variant from its source.

| Use | Poly Haven source |
| --- | --- |
| Forecourt | [Covered Car](https://polyhaven.com/a/covered_car), [Namaqualand Boulder 02](https://polyhaven.com/a/namaqualand_boulder_02), [Othonna Cerarioides](https://polyhaven.com/a/othonna_cerarioides), [Didelta Spinosa](https://polyhaven.com/a/didelta_spinosa) |
| Porch and service area | [Painted Wooden Bench](https://polyhaven.com/a/painted_wooden_bench), [Wooden Broom](https://polyhaven.com/a/wooden_broom), [Wooden Crate 02](https://polyhaven.com/a/wooden_crate_02) |
| Reception and room | [Binder Notebook](https://polyhaven.com/a/binder_notebook), [Portable Cassette Player](https://polyhaven.com/a/portable_cassette_player), [Painted Wooden Chair 02](https://polyhaven.com/a/painted_wooden_chair_02), [Vintage Suitcase](https://polyhaven.com/a/vintage_suitcase) |
| Surfaces and sky | [Sandy Gravel 02](https://polyhaven.com/a/sandy_gravel_02), [Rock Face 03](https://polyhaven.com/a/rock_face_03), [Clay Plaster](https://polyhaven.com/a/clay_plaster), [Fabric Leather 01](https://polyhaven.com/a/fabric_leather_01), [Rogland Sunset](https://polyhaven.com/a/rogland_sunset) |

The caretaking and guest models use the project's [MakeHuman asset library](https://github.com/makehumancommunity/makehuman/blob/master/LICENSE.ASSETS.md) and [Ara 3D Gen](https://github.com/TuriaArt/3d-gen-TU) export rig. The outfit IDs are `male_worksuit01`, `male_casualsuit01`, `female_elegantsuit01`, `female_casualsuit02`, and `male_casualsuit05` for Caretaker, Eli, June, Mara, and Vic respectively. The clips are Idle, Walk, Run, and Sit (passenger). Blender 4.5 exports the generic-rig FBXs.

The [House Flipper 2](https://store.steampowered.com/app/1190970/) reference informed the layered interior joinery and functional clutter. [Contraband Police](https://store.steampowered.com/app/756800/) informed the surfaces that receive wear around traffic and work areas. [Motel Manager Simulator](https://store.steampowered.com/app/2594540/) informed the composition between the road, sign, office, and room frontage.

## Review method

The captures in `Builds/Visual Reconstruction` use matching camera positions, a 1.66 m eye height, 67° vertical field of view, the same clock minutes, and the same frame size. Chromium captures show the actual WebGL player. The rendering budget remains bounded by Built-in forward lights, compact texture sets and distance culling. Probes use static textures. The property builds its geometry at runtime, so scene lightmaps would require a different authoring workflow.

The commercial comparisons are a quality target. The annex, remaining room interiors, and active guest-vehicle chassis are outside this art benchmark.

## Forest Motel realism pass

The play scene stays on Unity 6000.0.23f1 and the Built-in Render Pipeline. The existing room layout, forest terrain, service simulation, saves, and LAN message format remain in use.

- The caretaker and four guest models were refreshed with fitted MakeHuman meshes, textured clothing, and individual body and hair profiles. The bellhop and receptionist have their own rigs and outfits. Housekeeping uses a tinted work uniform. June's hooded jacket was downloaded individually from the source archive. [MakeHuman asset license](https://github.com/makehumancommunity/makehuman/blob/master/LICENSE.ASSETS.md), [Elvaerwyn's hooded sweat jacket, CC BY](https://static.makehumancommunity.org/assets/assetpacks/shirts02.html)
- All seven models use valid Unity Humanoid avatars. `MotelHumanoid.controller` blends the shared Ara 3D Gen idle, walk, run, turns, seated poses, and steering poses. Capsule movement remains authoritative. A humanoid IK pass follows the existing stair treads and adjusts foot, hand, and gaze targets. Guests step out of arriving cars and face the desk or player. Luggage follows the carrier's hand. Reception and housekeeping use the existing assignment and supply rules. [Ara 3D Gen](https://github.com/TuriaArt/3d-gen-TU), [Unity Humanoid retargeting](https://docs.unity3d.com/6000.0/Documentation/Manual/Retargeting.html)
- The player and guest parking use Tevy's Family Sedan LOD1 and LOD2. The imported doors, steering pivots, wheels, and boot remain articulated. The imports use decoded mesh data and PNG textures for the project's existing glTF importer. A textured 1950s station wagon replaces the forecourt display pickup. The forecourt uses a prefiltered Forest Slope reflection cubemap, revised daylight and shadows, and eight instances of the project's fern prefabs. [Tevy Family Sedan, CC0](https://tevy.dev/models/family-sedan), [Mint 1950s station wagon, CC0](https://mint.gg/free-3d-models/1950s-classic-station-wagon), [Poly Haven Forest Slope, CC0](https://polyhaven.com/a/forest_slope)
- Forest County's map, objective, and navigation buttons sit in the upper-left corner. Press **F** or select the on-screen door button to open or close any built room when in reach. Guest check-in, locks, and housekeeping still track their own status. **E** continues to handle context actions.

### Verification

The existing core gameplay suite passed 205 assertions. A live Forest Motel session passed 25 checks, including physically walking through an occupied locked room during an escort, colliding with the closed leaf, reaching the upstairs landing, boarding and exiting the sedan, retargeted motion, hand IK, and a renderer material scan. The final Play Mode console had zero errors. Reference captures are in `Builds/Realism Review`.

### GitHub Pages player

The browser build uses the same Forest Motel scene. Character textures have WebGL-specific size and compression settings, duplicate maps are shared, and superseded textures live outside Unity's Resources folder. The display wagon and sedans use smaller embedded texture maps. The Brotli data payload is 94.3 MiB. [Play Desert Lantern Motel](https://eflynn24.github.io/Hotel-Simulator-Game/)

### Remaining issues

Stairs use blended locomotion and tread IK. Cleaning and door actions use target-based reaches. These motions still have visible pose and prop alignment limits in close-ups. Guest attraction trips still use the existing pedestrian departure loop. The arrival cutaway covers guests getting out of the car, and the playable car supports boarding. Live peer-to-peer LAN and browser performance were outside this Play Mode verification. The project still reports the pre-existing unreachable-code compiler warning in `PropertyView.Lan.cs`.

## Caretaker anatomy and deformation

The source body review measured a 40.4 cm shoulder joint span and a 23.0 cm hip joint span before clothing. The new garment profile follows the upper ribs and shoulder blades and retains the caretaker's existing field outfit. Wrist-to-middle-tip length in the production bind mesh decreased from 16.1 to 15.1 cm. The FBX retains the same 66-bone hierarchy and 21,442 vertex skin-weight sets. The outfit uses the original MakeHuman atlas with dyed fabric, stronger existing seam highlights, and baked cloth relief. The study images guided the workwear silhouette and the grasp references informed the pose library. [MakeHuman asset license](https://github.com/makehumancommunity/makehuman/blob/master/LICENSE.ASSETS.md) · [Blender Studio clothing shapes](https://studio.blender.org/training/realistic-human-research/clothing-shapes/) · [Human grasp taxonomy](https://www.nature.com/articles/s41597-025-04770-x)

The ten corrective shapes store the localized difference between linear skinning and Blender's volume-preserving result at representative joint angles. The character applies them after Humanoid IK from the resolved shoulder, elbow, wrist, chest, and seated pose. The Humanoid Biomechanics Lab provides bind and Avatar inspection, isolated animation and foot IK, and gameplay movement. In Play Mode, select the lab camera and use **Stage**, **Exercise**, **View**, **Framing**, and **Corrective Shapes** to inspect the same rig with close views or to compare deformation. [Unity blend shape API](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/SkinnedMeshRenderer.SetBlendShapeWeight.html)
