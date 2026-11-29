using UnityEngine;
using UnityEngine.UI;

namespace TheLastGift.UI
{
    /// <summary>
    /// Inspector-authored polygon for the editable prologue counter roof prefab.
    /// Vertex coordinates are normalized to the RectTransform rectangle.
    /// </summary>
    [AddComponentMenu("The Last Gift/Prologue Roof Graphic")]
    public sealed class LastGiftIntroRoofGraphic : MaskableGraphic
    {
        [SerializeField]
        private Vector2[] vertices =
        {
            new Vector2(-0.5f, -0.5f),
            new Vector2(-0.46f, -0.08f),
            new Vector2(-0.07f, 0.5f),
            new Vector2(0.07f, 0.5f),
            new Vector2(0.46f, -0.08f),
            new Vector2(0.5f, -0.5f)
        };

#if UNITY_EDITOR
        protected override void OnValidate()
        {
            base.OnValidate();
            SetVerticesDirty();
        }
#endif

        protected override void OnPopulateMesh(VertexHelper vertexHelper)
        {
            vertexHelper.Clear();
            if (vertices == null || vertices.Length < 3)
                return;

            Rect rect = GetPixelAdjustedRect();
            for (int i = 0; i < vertices.Length; i++)
            {
                UIVertex vertex = UIVertex.simpleVert;
                vertex.color = color;
                vertex.position = new Vector3(
                    rect.xMin + (vertices[i].x + 0.5f) * rect.width,
                    rect.yMin + (vertices[i].y + 0.5f) * rect.height,
                    0f);
                vertexHelper.AddVert(vertex);
            }

            for (int i = 1; i < vertices.Length - 1; i++)
                vertexHelper.AddTriangle(0, i, i + 1);
        }
    }
}
