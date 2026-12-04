# Desert Lantern Motel guest rooms

The guest suite retains the existing motel footprint and room numbers. The sleeping area opens into a short dressing passage with a walk-in closet on the left and a tiled bathroom on the right. The bath opening has a parked pocket panel that leaves a clear 1.1 metre passage for housekeeping. The closet houses the existing luggage and lost-property interactions.

## Design references

- [Blue Swallow Motel, National Trust for Historic Preservation](https://savingplaces.org/stories/blue-swallow-motel-a-historic-route-66-legend) informed the Route 66 fixtures, period lighting and modest room proportions.
- [Austin Motel rooms](https://www.hyatt.com/bunkhouse-hotels/en-US/ausky-austin-motel/rooms) informed the use of recognizable motel furniture and warm color accents.
- [Hotel San José rooms and bathrooms](https://www.hyatt.com/bunkhouse-hotels/en-US/auske-hotel-san-jose/rooms) informed the compact vanity, shower and tile treatment.
- The workspace's `room.jpg` and `reference-images/interior.png` informed the twin-bed arrangement, colored textiles, wood trim and warm sconces.

## Model assets

Models live under `Assets/Resources/GuestRooms/Models`. Their bound PBR materials and maps live in the adjacent `Bindings` and `Maps` directories. The existing reception sash, ceiling fan and desert photograph are reused from `Assets/Resources/Lobby`, and the mounted AC shell from `Assets/Resources/Exterior`.

Vinish.Dev supplies the following models under [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Motel adaptations resize or recolor meshes and materials, extract and resize embedded texture maps, simplify some meshes, separate the single bed's linens for housekeeping, and remove the static suitcase from the folding luggage rack.

| Imported models | Source |
| --- | --- |
| `TwinBed.glb` | [Wooden Single Bed](https://vinish.dev/free-3d-models/beds#wooden-single-bed) |
| `Nightstand.glb`, `Minibar.glb`, `LuggageRack.glb`, `Table.glb` | [Hotel Room](https://vinish.dev/free-3d-models/hotel-room) |
| `ClosetFitout.glb` | [Open Closet System](https://vinish.dev/free-3d-models/wardrobes-and-dressers#open-closet-system) |
| `Toilet.glb`, `Vanity.glb`, `Shower.glb`, `Mirror.glb`, `TowelRail.glb`, `ToiletPaper.glb` | [Bathroom](https://vinish.dev/free-3d-models/bathroom) |
| `Sconce.glb` | [Pleated Shade Sconce](https://vinish.dev/free-3d-models/wall-lights#pleated-shade-sconce) |
| `Curtains.glb` | [Tied-Back Velvet Curtains](https://vinish.dev/free-3d-models/curtains-and-blinds#tied-back-velvet-curtains) |
| `Television.glb` | [CRT Television](https://vinish.dev/free-3d-models/retro-tech#crt-tv) |

The two doorway assemblies and rumpled coverlet are original project models authored in Blender 4.5. They are exported as `BathCasing.glb`, `ClosetCasing.glb`, and `RumpledLinen.glb`. Their editable source is [Guest Room Joinery.blend](ArtSource/Guest%20Room%20Joinery.blend).

## Texture assets

Guest finish maps are under `Assets/Resources/GuestRooms/Finishes`. The wood and plaster reuse the reception's Poly Haven scans. All textures below are [CC0 1.0](https://polyhaven.com/license).

| Finish | Source |
| --- | --- |
| Carpet | [Dirty Carpet](https://polyhaven.com/a/dirty_carpet) |
| Bathroom walls | [Square Tiled Wall](https://polyhaven.com/a/square_tiled_wall) |
| Bathroom floor | [Square Tiles 02](https://polyhaven.com/a/square_tiles_02) |
| Rumpled coverlet and Room 101 woven bedspread | [Rough Linen](https://polyhaven.com/a/rough_linen) |
| Room 101 glazed bathroom walls | [Long White Tiles](https://polyhaven.com/a/long_white_tiles) |
