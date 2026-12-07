# Forest Motel WebGL development review

Unity 6000.0.23f1, Built-in Render Pipeline. The build served at `http://127.0.0.1:8769/?build=20261207-031712` is under `Builds/ForestMotel/WebGL-Dev-Final` in the Unity project.

The game opens in `Assets/Scenes/ForestMotel.unity`. The county map can still visit the existing motel. The capture script uses the live gameplay camera with six development-only camera positions while the gameplay HUD stays active. It uses a fresh Chromium profile, disables the HTTP cache, bypasses service workers, and matches Unity's runtime build ID twice, on startup and after visiting from the county map.

On both entries Unity reported zero legacy scenery matches and 47 of 47 road samples hitting the pavement collider. Chromium loaded all four files from the new build over HTTP 200 with no cache hits. The run recorded zero browser errors. Chromium emitted a GPU adapter warning and a SwiftShader driver performance warning. Unity also emitted its existing persistent data synchronization deprecation warning.

The default gameplay camera measured a median 1.28 FPS (783.3 ms per frame) over ten seconds at 960 × 600. The Wasm heap was 300,154,880 bytes. This machine only exposed SwiftShader software rendering, so hardware GPU throughput remains unverified. Unity reported the configured 2× anti-aliasing, but Chromium reported no canvas multisampling and the startup trace saw no multisampled renderbuffer allocations through the core WebGL2 API. The measured frame times for all six camera positions are in [metrics.json](Development/metrics.json).

| Requested view | Browser capture |
| --- | --- |
| Parking lot facing the motel | [01](Development/01-parking-motel.png) |
| Parking lot facing the forest | [02](Development/02-parking-forest.png) |
| Road approaching the motel | [03](Development/03-road-approach.png) |
| Surrounding forest | [04](Development/04-woodland.png) |
| Imported conifer close-up | [05](Development/05-imported-tree.png) |
| Forest floor close-up | [06](Development/06-forest-floor.png) |

The 320 m Terrain spans x and z from −160 m to +160 m. Vegetation is grouped in 16 regions of 80 m each. The spline grade, pavement and planting exclusions use the same route. The two road ends meet the east and west world boundaries, and the road meshes use the same 80 m grid as the vegetation. The existing driveway and forecourt provide continuous pedestrian access. The two lanes have a combined paved width of 7.2 m, with gravel shoulders, a broken yellow centerline, white edges and mesh colliders. The terrain and trees use a TerrainCollider and simple trunk capsules.

The scene contains 881 trees, 842 ferns, 95 boulders and 50 logs. Spruce, Scots pine and fir reuse meshes and materials. Their distant foliage meshes retain complete leaf cards, reducing the total tree triangle counts from 2,381 to 1,957, 2,271 to 1,791 and 2,366 to 1,942 respectively. Ferns, rocks and logs have distance culling. The overcast treatment uses a soft directional light, cool ambient fill, restrained fog and corrected 1K Poly Haven albedo maps. The forest camera has no color grading pass.

| File or asset | Size and treatment |
| --- | --- |
| `pine_forest.zip` | 2,746,288,533 bytes. The original source archive stays outside `Assets` and the player. |
| `nature-boulder-rounded-kit_fbx.zip` | 133,987,740 bytes. The archive stays outside `Assets` and Git. The scene uses two individual boulder prefabs. |
| `T_nature-log-kit_rotten_Normal.png` | 5,664,465 bytes at source. The 2K PNG imports at 1K with compression and accounts for 1,398,272 packed bytes. |
| `Caretaker/Textures/hair_short02.png`, `Caretaker/Textures/look_1vkxd4p.png`, `Guest-Eli/Textures/hair_short04.png`, `Guest-June/Textures/hair_ponytail01.png`, `Guest-Mara/Textures/hair_bob02.png`, `Guest-Vic/Textures/look_y1ejq6.png` | Browser texture footprint. The WebGL-only 1K cap reduced the six packed maps from 33,555,340 to 8,389,516 bytes. |
| `WebGL-Dev-Final.data` | 124,392,751 bytes. This generated development payload exceeds GitHub's regular 100 MiB per-file upload limit. It is kept under the ignored build directory. |
| `WebGL-Dev-Final.wasm` | 77,635,368 bytes. This is the development player executable. Unity reported a total build size of 202,881,894 bytes. |

Unity's optional detailed asset report drove the editor process over 16 GB during packing. The regular report built successfully and supplied the packed sizes above. This editor memory issue is separate from the browser's Wasm heap and the generated data file's Git size limit.
