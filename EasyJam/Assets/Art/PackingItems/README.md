# The Last Gift — 4×4 packing item art

## Integrated static sprites

This folder contains transparent, pre-rendered sprites from the new 3D item designs. The runtime puzzle continues to use its existing `SpriteRenderer` implementation; no meshes or textures are generated during gameplay.

| Existing gift definition | Art | Existing footprint | Campaign use |
|---|---|---:|---|
| `Bear` | `BearCandy/Bear_Render.png` | 2×2 | Catalog asset; not currently in the three fixed 4×4 orders |
| `CandyCane` | `BearCandy/CandyCane_Render.png` | L, 3 cells | Catalog asset; not currently in the three fixed 4×4 orders |
| `HeavyBar` / «Тяжёлый поезд» | `TrainSnowglobe/Train_Render.png` | 4×1 | Orders 1 and 2 |
| `FragileBar` / «Хрупкий шар» | `TrainSnowglobe/SnowGlobe_Render.png` | 4×1 | Orders 1 and 2 |

The four `GiftDefinition` assets keep their original GUIDs, display names, cell arrays, rotation settings, tints and weight categories. Only their Sprite fields are assigned.

## ScarfBook audit

The scarf is used by Misha's story finale, but it is not one of the 4×4 puzzle gifts and has no `GiftDefinition` or 4×4 footprint. The separate scarf model in the existing ScarfBook work therefore remains a story-art resource and is not wired into this puzzle. A book is not present in the active story or 4×4 order data, so no book item is created.

## Implementation scope

- `GiftPieceView` and `PackingBoardController` are unchanged.
- The grid, occupied cells, rotation, drag/drop, overlap checks, placement preview, constraints and order references are unchanged.
- `GiftIllustrationFactory.CreateFor` now prefers an authored `GiftDefinition.Sprite`; definitions without a custom Sprite continue using the existing procedural fallback.
- The train render uses a wide 4:1 composition to fit its existing horizontal four-cell footprint.

The sprites are static PNG assets with transparent backgrounds. They are not runtime-generated UI or gameplay objects.
