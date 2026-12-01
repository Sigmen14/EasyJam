# The Last Gift — 4×4 packing puzzle

## Campaign
The packing scene contains three authored 4×4 orders. Each card is shown before the board becomes interactive and lists every special rule with an icon and a Russian description.

1. **Бережная доставка** — one rule: fragile gifts may not touch heavy gifts (including diagonally).
2. **Подарочный комплект** — two rules: fragile gifts stay away from heavy gifts, and the toy/accessory pair must touch.
3. **Рождественский финал** — two rules: the main gift belongs entirely inside the central 2×2 cells, and the two companion shapes must touch.

All orders use four tetrominoes (16 cells in total). The order definitions are ScriptableObjects in `Assets/Data/PackingOrders`; reusable item shapes and weights live in `Assets/Gifts`. `PackingPuzzleOrderDefinition.HasFeasibleSolution` exhaustively searches rotations and integer grid anchors before an order is loaded. The Editor smoke test repeats that check across every authored order. The sequence is fixed, not random, and the main story campaign assets and their ~10-minute pacing are not changed.

## Controls
- **Left mouse:** pick up, drag, and release a gift.
- **R / Space / right mouse while dragging:** rotate a rotatable gift clockwise by 90 degrees.
- **V:** manually re-check the full board and every active condition.
- To remove a placed gift, drag it beyond the edge of the box; it returns to its tray position.
- An invalid drop of a placed gift restores its previous position. A gift from the tray returns to the tray if its drop is invalid.

The grid still requires every 4×4 cell to be covered exactly once. Special conditions are checked separately after the regular overlap, bounds, and full-coverage checks. A failed rule blocks completion but never disables dragging: pick up the affected gifts and correct their positions. The HUD shows a green tick for a fulfilled rule, a red cross and a specific correction hint for a violated rule, and a neutral circle while the relevant pieces have not yet been placed.

## Extension
- Add handling metadata to a `GiftDefinition` with `PackingWeightCategory` (`Normal`, `Fragile`, `Heavy`).
- Add a `PackingConstraintDefinition` to an order for `FragileAwayFromHeavy`, `KeepTogether`, or `MustBeInCenter`.
- Use `PackingPuzzleOrderDefinition` assets to author a fixed sequence. The configuration validator checks item references, unique shapes, exact 16-cell area, rule targets and supported rule count. The feasibility search checks that at least one full, non-overlapping 4×4 layout satisfies every rule.

## Existing API
- `SetupBoard(int width, int height, List<GiftDefinition> gifts)` remains available for demos and external callers.
- `TryValidate(out PackingResult result)` preserves the original full-board validation and includes active order constraints.
- Gift dragging, rotations, removal to tray, and invalid-drop restoration are unchanged.


## Verification handoff

The project declares Unity **6000.0.83f1** in `ProjectSettings/ProjectVersion.txt`.

Before considering the change fully verified in the Editor:

1. Open `Assets/Scenes/SampleScene.unity` in that Unity version and wait for asset import and script compilation to finish. Check the Console for compile/import errors.
2. Run **Tools → The Last Gift → Run Packing Constraint Smoke Test**. The expected result is `PASSED` for all three orders.
3. Enter Play Mode. The first order card should appear before the board accepts input. Start it and confirm the tray shows **ТЯЖЁЛЫЙ ПОЕЗД** and **ХРУПКИЙ ШАР**, with recognizable illustrations and readable labels.
4. Test the fragile/heavy rule by placing them adjacent, including diagonally: the HUD should show a red cross and a correction hint. Move them apart: it should turn green. Confirm that a failed rule never prevents dragging.
5. Complete order 1, then order 2 (fragile/heavy separation plus toy/accessory adjacency), then order 3 (main gift fully in the center 2×2 plus the two L-shaped parts touching). Each order must also fill all 16 cells without overlap.
6. Confirm the final completion button loops to order 1 and **ВЕРНУТЬСЯ В ЛАВКУ** returns to the shop normally.

Automated geometry search previously found valid solutions for all orders (8, 8, and 4 layouts respectively). The Editor smoke test and Play Mode have **not** yet been run in this environment; the checklist above is the remaining manual sign-off.

## Christmas piece artwork

The existing 4-cell gift footprints are unchanged. `GiftPieceView` renders shape-aware illustrations by slicing one continuous sprite into the original cell rectangles. Empty parts of L-shaped footprints remain transparent and do not create extra cells. Because slices are children of the existing piece transform, they rotate and drag together with the piece; the board, placement, overlap and order-validation code is unchanged.

The active order artwork is:
- `HeavyBar` / `FragileBar`: a toy train and a snow globe in 4×1 compositions.
- `ToySquare`: a wooden nutcracker; `AccessorySquare`: a Christmas bauble.
- `LeftL` / `RightL`: a knitted stocking and a golden bell using the exact mirrored L footprints.
- `CenterGift` / `RibbonBar`: the existing wrapped-present illustration and a red-and-gold ribbon.

The illustrations are generated by `PackingPieceIllustrationFactory` using fixed drawing commands and cached textures. They do not add objects to the puzzle, alter gift data, or introduce runtime UI. In Unity Editor, visually inspect every order, rotate each rotatable piece by 90° in both tray and board, then drag it to valid and invalid positions to confirm the existing interaction remains intact.


### Artwork transparency and silhouette pass

All packing-piece illustration canvases now start transparent. The generated art no longer paints cream/white cell backgrounds, decorative snow-dot backplates, or per-cell footprint outlines. Only pixels belonging to the illustrated object are visible, so adjacent cell slices read as one continuous object and the gaps around L-shaped pieces remain transparent. The stocking is drawn as one L-shaped knitted object, with stitch texture across both its shaft and turned foot. The demo T/T/L/S pieces in `SampleScene` use matching silhouette-based artwork too.

The tray renderer also skips its three rectangular wood/gold/cream backing layers for any gift with a standalone illustration. Illustrated silhouettes therefore appear directly on the workshop tray; the rectangular card remains only as a fallback for definitions without artwork.


### Silhouette polish after in-game visual review

The four demo tetromino illustrations were redrawn as more cohesive objects:
- The burgundy T is now one continuous T-shaped wrapped parcel; the vertical stem overlaps the wide package so there is no gap.
- The golden T is a connected evergreen garland with hanging baubles and a large star medallion, shifted away from the moon decoration in the workshop background.
- The L stocking is drawn from one continuous L-shaped polygon; the former ivory toe block, dark overlap seam and separate heel patch were removed. Knitted chevrons run over the leg and foot.
- The S candy ribbon has a thicker dark edge, cream inner layer, red body, rounded elbows and clearer diagonal candy stripes.

These changes affect only the illustration pixels. The original four-cell footprints and all drag, rotation and placement logic remain unchanged.
