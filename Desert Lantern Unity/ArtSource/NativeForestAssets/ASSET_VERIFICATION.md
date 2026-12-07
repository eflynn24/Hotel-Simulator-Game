# Native forest asset verification

The current road, lighting, and browser validation are documented in the [WebGL development review](Verification/WEBGL_REVIEW.md). The build described below is the initial native forest baseline.

Source downloads are under `Downloads/`; the complete 2.75 GB Poly Haven scene is not used by this rebuild.

## Direct model packages

All four Free Game 3D Assets pages identify their packages as CC0 1.0 with commercial use, modification, and redistribution allowed and no attribution required. The downloaded FBX ZIPs contained no separate license/readme/attribution file; the source pages provide the license statement and each manifest provides model/texture metadata.

| Package | Downloaded ZIP | Contents reviewed | Runtime suitability |
| --- | ---: | --- | --- |
| Nature Tree Conifer Kit | 8,897,584 bytes | 3 FBX models (spruce, Scots pine, fir), 2,381 / 2,271 / 2,366 triangles, 14 atlas/bark textures, manifest | Low polygon count; model and material dependencies extracted into `Assets/ForestMotel/Source/Conifers/`. Foliage is alpha-cutout and double-sided. |
| Nature Fern Kit | 2,900,383 bytes | 2 FBX models, 904 / 472 triangles, 9 texture maps, manifest | Low-poly ground cover; fronds use alpha-cutout and double-sided materials. |
| Nature Boulder Rounded Kit | 133,987,740 bytes | 21 FBX models, 63 textures (21 BaseColor/Normal/ORM sets) | Source package is too large to put wholesale in runtime assets; select a few river/mountain variants and their textures. |
| Nature Log Kit | 51,195,632 bytes | 6 FBX models, 18 texture maps, manifest | 544–832 triangles per model; suitable as instanced/static ground details. |

Source pages: [Conifers](https://3d.freegameui.net/en/models/nature-tree-conifer-kit), [Ferns](https://3d.freegameui.net/en/models/nature-fern-kit), [Boulders](https://3d.freegameui.net/en/models/nature-boulder-rounded-kit), [Logs](https://3d.freegameui.net/en/models/nature-log-kit).

Archives (SHA-256):

- Tree kit: `43a0357e0b87818925538757dd7326b053a1364f88e9a739fbfd46334e015f8c`
- Fern kit: `022586e24b4acd18877d346985e9e93654925f10a773fb94b6507054e749e08a`
- Boulder kit: `780773fb6464be3d4148a4da43b3efe9a858df6db5c03380d0b40339c3c446f0`
- Log kit: `74ad8e4d5d5669831359abfbac1f4108c5aeb5fbe497fbfd95020f65e0455b01`

## Poly Haven terrain textures

Poly Haven lists its assets as CC0 and allows commercial use, modification, and redistribution. The 1K JPG Diffuse, OpenGL Normal, Roughness, and AO maps were downloaded for all three requested surfaces. API-reported byte counts were verified against each downloaded file.

- [Forest Ground 04](https://polyhaven.com/a/forest_ground_04)
- [Forest Floor](https://polyhaven.com/a/forest_floor)
- [Forest Ground 01 (source spelling `forrest_ground_01`)](https://polyhaven.com/a/forrest_ground_01)
- [Poly Haven license](https://polyhaven.com/license)

The Unity tree verification scene initially uses Forest Ground 04. Forest Ground 01 is intended as the moss/grass-dominant base layer; Forest Floor is reserved for localized leaf-litter/path patches because its source preview describes dry leaves and sandy dirt.

## Unity verification and native scene

`Assets/Scenes/ForestTreeVerification.unity` was built for WebGL and captured in a real Chromium WebGL session. The committed screenshot is `Verification/forest_tree_webgl.png`. All three full conifer models, their cutout foliage, trunks, ground contact, shadows, and the existing Caretaker character are visible. Measured Unity heights are spruce 19.60 m, Scots pine 18.30 m, fir 19.70 m, and Caretaker 2.17 m.

After this check, `ForestMotelSceneBuilder.BuildWebGL` generated `Assets/Scenes/ForestMotel.unity`. The new scene uses 16 spatial regions, a 320 m native Unity Terrain, three 1K Poly Haven forest ground layers, 830 reusable tree prefab instances, 679 fern instances, 89 boulders, and 51 logs. The motel's existing runtime buildings, characters, room systems, road, and parking lot remain active. `ForestMotel` is first in Build Settings; `CountyMap` is retained for its map UI without constructing its old desert fallback. `MotelExterior` remains on disk as the old scene backup.

The rebuilt WebGL player is under `Builds/ForestMotel/WebGL` (about 112 MB on disk). Actual browser captures are committed as `Verification/forest_motel_webgl.png` and `Verification/county_map_webgl.png`. In headless Chromium using software SwiftShader at 1280×720, the final scene measured a median 1.84 frames per second and a Unity heap of about 300 MB. This is a software-renderer measurement, not a hardware-GPU performance claim; hardware browser performance remains unverified. The build and scene render successfully, but further optimization is needed before calling WebGL performance production-ready.
