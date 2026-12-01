# Packing puzzle 3D item assets

Two existing objects in the 4×4 packing puzzle receive pre-rendered 3D artwork. The game remains 2D: Unity displays the transparent PNG sprites; the OBJ/MTL files remain editable 3D source models. No geometry is generated at runtime.

## Existing objects (no new item IDs)

| Existing definition | Display name | Sprite |
|---|---|---|
| `Assets/Gifts/HeavyBar.asset` | `Тяжёлый поезд` | `ToyTrain_Render.png` |
| `Assets/Gifts/FragileBar.asset` | `Хрупкий шар` | `SnowGlobe_Render.png` |

Both definitions already appear in `Order01_GentleDelivery`. Their existing GUIDs, names, footprints, rotation and weight categories are unchanged. No `GiftDefinition` assets or game objects were added. The legacy `SnowGlobe.asset` was not substituted for the active `FragileBar` item.

## Resources

- `ToyTrain.obj` / `ToyTrain.mtl`: locomotive mesh with a red boiler, cab, blue windows, roof, chimney, six wheels, connecting rods, front lamp and brass details.
- `ToyTrain_Render.png`: 192×192 transparent render imported as a single Sprite.
- `SnowGlobe.obj` / `SnowGlobe.mtl`: turned pedestal, glass dome, snow floor, evergreen tree, miniature cottage, lamp and snow particles. The glass material is explicitly translucent (`d 0.19`).
- `SnowGlobe_Render.png`: 192×192 transparent render imported as a single Sprite.

OBJ meshes use Y-up coordinates and conventional Unity-scale units. Each OBJ references its adjacent MTL file. The PNGs use indexed colour with alpha transparency; the Sprite importer has transparency enabled.

## Display integration

`GiftPieceView` already requests an illustration through `GiftIllustrationFactory.CreateFor`. That factory now uses the Sprite assigned to the existing `HeavyBar` and `FragileBar` definitions only when their existing names match the train or fragile globe. All other gift types keep their old illustration path. This is a presentation-only selection change.

No gameplay rules, item identifiers, puzzle layout, scenes, prefabs, order definitions or campaign data were changed.

## Validation performed

- Reviewed both transparent renders and 192 px downscales for silhouette and small-size readability.
- Confirmed both PNGs are 192×192 and preserve fully transparent exterior pixels and anti-aliased edges.
- Confirmed the OBJ files contain non-empty geometry, valid per-object face index ranges, smoothing declarations and matching `mtllib` references.
- Confirmed every `usemtl` name is present in the corresponding MTL file.
- Confirmed the snow globe MTL defines a translucent `glass` material.
- Unity Editor was **not launched** in this environment. Unity import, material appearance inside the project and in-game play-mode validation are therefore unverified.
