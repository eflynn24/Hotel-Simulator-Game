# Desert Lantern Motel exterior assets

The exterior uses the existing Built-in Render Pipeline. Unity imports each GLB as a reusable model prefab from `Assets/Resources/Exterior/Models`. Its matching material bindings and textures live in `Bindings` and `Maps`. The motel attaches the prefabs to its existing room, vehicle, and property roots, which own collision and gameplay. The roadside lettering and cabinet, standing-seam reception roof, fitted roof edges and gutters, and utility wire spans are original project work.

## Models

Vinish.Dev created the following models and released them under [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). The motel adaptation extracts texture maps, scales the meshes, and adjusts colors and lighting. Repeated props and scenery use simplified meshes and screen-size culling. It removes the sample mounting wall from the condenser and downspout, removes the staircase's indoor railing, retains the paneled door leaf and handle, and separates the sedan's trunk panel for animation. Source pack pages contain the individual model previews.

| Imported prefab | Original model | Source |
| --- | --- | --- |
| `BalconyRail.glb` | Pipe Handrail | [Balconies and Railings](https://vinish.dev/free-3d-models/balconies-and-railings#pipe-handrail) |
| `StairFlight.glb` | Straight Staircase | [Stairs and Ladders](https://vinish.dev/free-3d-models/stairs-and-ladders#straight-staircase) |
| `RoomDoor.glb` | Panel Door | [Doors](https://vinish.dev/free-3d-models/doors#panel-door) |
| `Sash.glb` | Sash Window | [Windows](https://vinish.dev/free-3d-models/windows#sash-window) |
| `Condenser.glb`, `Downspout.glb`, `TrashCans.glb` | Wall AC Condenser, Drainpipe and Storm Drain, Galvanized Trash Cans | [Urban Alley](https://vinish.dev/free-3d-models/urban-alley) |
| `Meter.glb`, `Disconnect.glb` | Electric Meter, Disconnect Switch | [Electrical Panels](https://vinish.dev/free-3d-models/electrical-panels) |
| `Lantern.glb`, `ParkingLight.glb` | Wall Lantern, Cobra Head Light | [Street Lamps](https://vinish.dev/free-3d-models/street-lamps) |
| `Curb.glb`, `StormDrain.glb` | Granite Curb Stone, Storm Drain Inlet | [Sidewalk and Curb Kit](https://vinish.dev/free-3d-models/sidewalk-and-curb-kit) |
| `PowerPole.glb` | Wooden H-Frame Pole | [Power Lines and Substations](https://vinish.dev/free-3d-models/power-lines-and-substations#wooden-h-frame-pole) |
| `Bench.glb` | Concrete Slat Bench | [Benches](https://vinish.dev/free-3d-models/benches#concrete-slat-bench) |
| `Vending.glb` | Vending Machine | [Street Props](https://vinish.dev/free-3d-models/street-props#vending-machine) |
| `Saguaro.glb` | Saguaro Cactus | [Wild West Props](https://vinish.dev/free-3d-models/wild-west-props#saguaro-cactus) |
| `Sedan.glb`, `Pickup.glb`, `Suv.glb`, `Van.glb` | Sedan 01, Pickup Truck 01, SUV 01, Delivery Van 01 | [Low Poly Cars](https://vinish.dev/free-3d-models/low-poly-cars) |

Poly Haven models below are [CC0 1.0](https://polyhaven.com/license). The motel uses scaled versions with simplified meshes and resized texture maps.

| Imported prefab | Source |
| --- | --- |
| `Rocks.glb` | [Namaqualand Rocks 01](https://polyhaven.com/a/namaqualand_rocks_01) |
| `Shrub.glb` | [Shrub 02](https://polyhaven.com/a/shrub_02) |

## Surfaces

The Poly Haven sets below are [CC0 1.0](https://polyhaven.com/license). The project imports color, normal, and packed ambient occlusion, roughness, and metallic maps. Shared exterior surface sets are 512 px or 1,024 px. Props use maps up to 512 px.

| Folder under `Assets/Resources/Exterior/Finishes` | Source |
| --- | --- |
| `Asphalt` | [Worn Asphalt](https://polyhaven.com/a/worn_asphalt) |
| `Cracked` | [Road Damaged Clean](https://polyhaven.com/a/road_damaged_clean), used for the highway and feathered road patch decals |
| `Roof` | [Roof Slates 03](https://polyhaven.com/a/roof_slates_03) |
| `Concrete` | [Gravel Concrete 03](https://polyhaven.com/a/gravel_concrete_03) |
| `Ground` | [Dry Ground Rocks](https://polyhaven.com/a/dry_ground_rocks) |
| `Stucco` | [Plastered Wall 04](https://polyhaven.com/a/plastered_wall_04) |
| `LedgerStone` | [Sandstone Blocks 05](https://polyhaven.com/a/sandstone_blocks_05) |
| `Galvanized` | [Metal Plate](https://polyhaven.com/a/metal_plate) |

`Exterior/DaySky.jpg` is a tone-mapped 1,024 × 512 version of the CC0 [Kloofendal 48d Partly Cloudy (Pure Sky)](https://polyhaven.com/a/kloofendal_48d_partly_cloudy_puresky) panorama.

`Exterior/Models/DesertBasin.glb` uses the [Tilezen Terrain Tiles](https://registry.opendata.aws/terrain-tiles/) Terrarium tiles covering Monument Valley and Oljato, centered near 36.968°N, 110.104°W. The US elevation data is credited to USGS in the [Tilezen data source list](https://github.com/tilezen/joerd/blob/master/docs/data-sources.md). The mesh rotates and compresses the survey relief, grades the motel pad and highway, and renders as one terrain mesh with 32,768 triangles. The lot and walkways retain their separate gameplay surfaces.

## Architectural references

- [Roadside Motel – Clean and Abandoned](https://assetstore.unity.com/packages/3d/environments/urban/roadside-motel-clean-and-abandoned-427886) informed the layer depth at rooflines and the relationship between signage, parking, and repeated room fronts.
- [80s Motel Environment Kit](https://assetstore.unity.com/packages/3d/environments/urban/third-person-shooter-kit-80s-motel-pickup-truck-and-cover-bots-410402) informed the roadside scale, steel circulation, utility details, and vehicle palette.

The existing structural envelope carries the new modular components. The reception roof uses a folded sheet mesh per slope. Asphalt markings are combined by material and scattered props use screen-size culling.

The additional references informed these visual choices.

- [Arctic Motel Simulator](https://store.steampowered.com/app/3098470/) and [Motel Simulator](https://store.steampowered.com/app/1792100/) for illuminated entrances against a dark landscape.
- [House Flipper 2](https://store.steampowered.com/app/1190970/) and [Denizen](https://store.steampowered.com/app/2010030/) for interior scale and the arrangement of furnishings.
- [Contraband Police](https://store.steampowered.com/app/756800/) and [Internet Cafe Simulator 2](https://store.steampowered.com/app/1563180/) for localized surface wear and functional props.
- [Motel Manager Simulator](https://store.steampowered.com/app/2594540/), [Grand Rock Motel](https://assetstore.unity.com/packages/3d/environments/urban/grand-rock-motel-60492), and [Roadside Motel](https://assetstore.unity.com/packages/3d/environments/roadside-motel-346176) for the forecourt approach and repeated architectural bays.

Unity's [URP 3D Sample](https://unity.com/demos/urp-3d-sample) and [Measured Material Library](https://github.com/Unity-Technologies/MeasuredMaterialLibraryURP) informed the use of decals and material channels. [Boat Attack](https://github.com/Unity-Technologies/BoatAttack), [Vacation Island](https://github.com/saturadev/vacation-island-unity), and [Seaside](https://github.com/raminres/Seaside) served as rendering references for prioritizing the playable foreground and simplifying distant scenery. The implementation uses the project's Built-in Render Pipeline.
