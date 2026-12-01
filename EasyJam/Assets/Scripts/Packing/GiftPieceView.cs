using System.Collections.Generic;
using UnityEngine;

namespace TheLastGift.Packing
{
    /// <summary>Runtime visuals and grid footprint state for one draggable gift.</summary>
    public sealed class GiftPieceView : MonoBehaviour
    {
        public GiftDefinition Definition { get; private set; }
        public Vector2Int GridPosition { get; private set; }
        public int RotationQuarterTurns { get; private set; }
        public bool IsPlaced { get; private set; }
        public bool IsDragging { get; set; }
        public Vector2 TrayPosition { get; private set; }

        private readonly List<SpriteRenderer> cellRenderers = new List<SpriteRenderer>();
        private readonly List<Sprite> generatedCellSprites = new List<Sprite>();
        private bool hasIllustration;
        private PackingBoardController board;
        private int sortingOrder;

        internal void Initialize(PackingBoardController owner, GiftDefinition definition, Vector2 trayPosition, float cellSize, Sprite cellSprite, int renderOrder)
        {
            board = owner;
            Definition = definition;
            TrayPosition = trayPosition;
            sortingOrder = renderOrder;
            transform.position = trayPosition;
            BuildVisuals(cellSprite, cellSize);
        }

        private void BuildVisuals(Sprite cellSprite, float cellSize)
        {
            var cells = Definition.Cells;
            if (cells == null || cells.Length == 0) cells = new[] { Vector2Int.zero };

            var minX = int.MaxValue;
            var minY = int.MaxValue;
            var maxX = int.MinValue;
            var maxY = int.MinValue;
            foreach (var cell in cells)
            {
                minX = Mathf.Min(minX, cell.x);
                minY = Mathf.Min(minY, cell.y);
                maxX = Mathf.Max(maxX, cell.x);
                maxY = Mathf.Max(maxY, cell.y);
            }

            int width = maxX - minX + 1;
            int height = maxY - minY + 1;

            // Shape-specific artwork wins for puzzle pieces; otherwise use an authored
            // GiftDefinition sprite, then preserve the existing procedural fallback.
            Sprite giftSprite = PackingPieceIllustrationFactory.CreateFor(Definition);
            if (giftSprite == null)
                giftSprite = Definition.Sprite != null
                    ? Definition.Sprite
                    : GiftIllustrationFactory.CreateFor(Definition);

            hasIllustration = giftSprite != null;
            Rect sourceRect = hasIllustration ? giftSprite.rect : new Rect();
            float sliceWidth = hasIllustration ? sourceRect.width / width : 0f;
            float sliceHeight = hasIllustration ? sourceRect.height / height : 0f;

            foreach (var cell in cells)
            {
                var child = new GameObject("GiftCell");
                child.transform.SetParent(transform, false);
                child.transform.localPosition = new Vector3(
                    (cell.x - minX - (width - 1) * 0.5f) * cellSize,
                    (cell.y - minY - (height - 1) * 0.5f) * cellSize,
                    0f);

                var renderer = child.AddComponent<SpriteRenderer>();
                renderer.sortingOrder = sortingOrder + (hasIllustration ? 1 : 0);
                renderer.drawMode = SpriteDrawMode.Simple;

                if (hasIllustration)
                {
                    // Every active cell displays its matching crop of the same source
                    // image. Missing cells have no renderer, so L-shaped art stays L-shaped.
                    int localX = cell.x - minX;
                    int localY = cell.y - minY;
                    var sliceRect = new Rect(
                        sourceRect.x + localX * sliceWidth,
                        sourceRect.y + localY * sliceHeight,
                        sliceWidth,
                        sliceHeight);
                    var slice = Sprite.Create(
                        giftSprite.texture,
                        sliceRect,
                        new Vector2(0.5f, 0.5f),
                        giftSprite.pixelsPerUnit,
                        0,
                        SpriteMeshType.FullRect);
                    slice.name = giftSprite.name + "_Cell_" + localX + "_" + localY;
                    generatedCellSprites.Add(slice);
                    renderer.sprite = slice;
                    renderer.color = Color.white;

                    Vector2 spriteSize = slice.bounds.size;
                    child.transform.localScale = new Vector3(
                        cellSize * 1.01f / Mathf.Max(0.01f, spriteSize.x),
                        cellSize * 1.01f / Mathf.Max(0.01f, spriteSize.y),
                        1f);
                }
                else
                {
                    renderer.sprite = cellSprite;
                    renderer.color = Definition.Tint;
                    child.transform.localScale = Vector3.one * (cellSize * 0.92f);
                }

                cellRenderers.Add(renderer);
            }
        }

        private void OnDestroy()
        {
            for (int i = 0; i < generatedCellSprites.Count; i++)
                if (generatedCellSprites[i] != null)
                    Destroy(generatedCellSprites[i]);
            generatedCellSprites.Clear();
        }

        internal void SetPlacement(Vector2Int anchor, int quarterTurns, bool placed, Vector3 worldCenter)
        {
            GridPosition = anchor;
            RotationQuarterTurns = quarterTurns;
            IsPlaced = placed;
            transform.position = worldCenter;
            transform.rotation = Quaternion.Euler(0f, 0f, -90f * quarterTurns);
        }

        internal void SetTint(Color color)
        {
            foreach (var renderer in cellRenderers) renderer.color = color;
        }

        internal void SetSortingOrder(int order)
        {
            foreach (var renderer in cellRenderers)
                renderer.sortingOrder = order + (hasIllustration ? 1 : 0);
        }

        public Vector2Int[] GetRotatedCells()
        {
            var source = Definition.Cells;
            if (source == null || source.Length == 0) return new[] { Vector2Int.zero };
            var rotated = new Vector2Int[source.Length];
            for (var i = 0; i < source.Length; i++)
            {
                var cell = source[i];
                for (var turn = 0; turn < RotationQuarterTurns; turn++)
                    cell = new Vector2Int(cell.y, -cell.x);
                rotated[i] = cell;
            }
            // Normalize to a bottom-left footprint after rotation.
            var minX = int.MaxValue; var minY = int.MaxValue;
            foreach (var cell in rotated) { minX = Mathf.Min(minX, cell.x); minY = Mathf.Min(minY, cell.y); }
            for (var i = 0; i < rotated.Length; i++) rotated[i] -= new Vector2Int(minX, minY);
            return rotated;
        }

        public Vector2Int GetFootprintSize()
        {
            var cells = GetRotatedCells();
            var maxX = 0; var maxY = 0;
            foreach (var cell in cells) { maxX = Mathf.Max(maxX, cell.x); maxY = Mathf.Max(maxY, cell.y); }
            return new Vector2Int(maxX + 1, maxY + 1);
        }

        /// <summary>Returns true only when the pointer is over a visible cell of this piece.</summary>
        public bool ContainsWorldPoint(Vector2 point)
        {
            foreach (var renderer in cellRenderers)
            {
                if (renderer == null) continue;
                var bounds = renderer.bounds;
                if (point.x >= bounds.min.x && point.x <= bounds.max.x &&
                    point.y >= bounds.min.y && point.y <= bounds.max.y)
                    return true;
            }

            return false;
        }

        internal void RestoreToTray()
        {
            IsPlaced = false;
            GridPosition = new Vector2Int(-1, -1);
            transform.rotation = Quaternion.identity;
            transform.position = TrayPosition;
        }

        internal void SetPreview(bool valid)
        {
            SetTint(valid
                ? new Color32(48, 96, 65, 255)
                : new Color32(159, 52, 48, 255));
        }

        internal void SetDefaultTint() => SetTint(hasIllustration ? Color.white : Definition.Tint);
    }
}
