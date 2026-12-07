# Pine Haven environment

The Poly Haven Pine Forest scene is the primary environmental source for the
MotelExterior world. The original project, its evaluated Geometry Nodes layout,
and the Unity runtime transfer are retained separately.

- [Poly Haven Pine Forest collection](https://polyhaven.com/collections/pine_forest)
- [Complete scene archive](https://dl.polyhaven.org/file/ph-assets/Scenes/pine_forest.zip)
- [Original forest project and artist renders](https://blenderartists.org/t/fir-and-pine-forest/1463567)
- [Poly Haven asset license](https://polyhaven.com/license)

## Source files and license

The official archive was downloaded directly without Asset Store
authentication. Its 2,746,288,533-byte SHA-1 verified against the download
server. The complete extraction and original `.blend` live in
`ArtSource/PineForestSource/`; the source models and conversion scripts remain
under `ArtSource/PineForestPipeline/`. No archive license, attribution,
copyright, or readme file is present. Poly Haven publishes its assets as CC0,
including commercial use and redistribution.

The detailed terrain, distribution, materials, Geometry Nodes, lighting, and
render notes are in
[`ArtSource/PineForestPipeline/reports/source_scene_analysis.md`](ArtSource/PineForestPipeline/reports/source_scene_analysis.md).
The machine-readable reports are in the neighboring `reports/` folder.

## Evaluated scene transfer

Blender 4.5.17 evaluated 34,540 Geometry Nodes instances: 34,539 mesh
placements and one river-water instance. The transfer preserves source
prototype names, positions, rotations, scales, materials, and 50 m tile
coordinates. Blender-to-Unity coordinates use the source exporter basis
conversion `C * matrix * C⁻¹`, where `C` is a −90° X rotation.

The complete source layout is represented in the runtime assets under
`Assets/Resources/Forest/PineHaven/`:

| File | Contents | Runtime use |
| --- | --- | --- |
| `forest_placements.json` | All evaluated source mesh transforms and tile IDs | Rebuilds the authored composition; supports tile culling |
| `PineForestPrototypes.glb` | 24 shared source proxy meshes and their material slots | Batched GPU instancing for authored placement groups |
| `forest_terrain.glb` | Terrain with generated path/river geometry and river water | Shared terrain foundation and navigation collider |
| `forest_hand_placed_assets.glb` | Hand-placed rocks, roots, logs, ferns, and moss groups | Separate static detail set |
| `fir_trees_near.glb`, `fir_saplings_near.glb` | Decimated modeled fir tree LOD assets | Near-view fir detail |
| `Pines/pine_02_near.glb`, `Pines/pine_03_near.glb` | Decimated modeled pine LOD assets | Near-view pine detail |
| `pine_saplings_near.glb` | Decimated modeled pine saplings | Near-view understory detail |

Large original source model GLBs are kept outside `Resources`; the optimized
near LOD mesh libraries preserve UVs/material slots and reduce vertex counts by
about 68% overall. Terrain, path, river, and hand-placed details are separate
from the instanced vegetation, so the whole forest is not flattened into one
large static mesh. The 2.75 GB source archive is outside `Assets` and is not
included in WebGL builds.

## Unity scenes and motel site

`Assets/Scenes/PineForestEnvironment.unity` is a playable forest-only scene
with first-person exploration controls for independent review. It is built to
the review folder using explicit scene build options, leaving the project's
existing CountyMap and MotelExterior launch list and WebGL settings intact.

MotelExterior uses the same placement data and shared forest renderer. Its
existing motel geometry, characters, animations, management interfaces,
controls, and day/evening cycle are retained. The source placements within the
82 m × 60 m motel site are removed for one planned clearing; the source terrain
is graded to the motel forecourt height with a 13 m transition back into its
original relief. Outside that site, the original placements remain. The old
straight highway is replaced in MotelExterior by a winding two-lane forest
route and a tiled driveway connection to the existing parking approach. CountyMap
keeps its separate overview scene.

The forest is organized into the source's 50 m placement regions. Road meshes
are also emitted by 50 m region. This provides a base for later streaming and
connected property locations without adding driving mechanics.

## Visual and performance review

The direct high-detail `.blend` render sync exceeded the review machine's
available memory. The local Blender review images are instead rendered from a
temporary scene built with the exact evaluated source placement data, source
proxy meshes, terrain/path/river exports, source camera, and recorded sun
configuration. They are composition references rather than direct renders of
the original Cycles scene. The artist's finished scene images remain linked
above.

Unity WebGL captures, browser heap, Unity heap, and frame-rate samples are kept
under `Builds/Pine Forest Review/Unity/`; the benchmark script uses headless
SwiftShader, so its frame rate is a software-rendering measurement and not a
desktop GPU performance claim. Review build settings are restored after each
build.
