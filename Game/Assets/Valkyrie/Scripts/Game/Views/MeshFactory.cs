using UnityEngine;

namespace Valkyrie.Game.Views
{
    /// <summary>Простые меши-заглушки: гекс и круг. Цвет задаётся вершинами.</summary>
    public static class MeshFactory
    {
        private static Material _material;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { _material = null; }

        /// <summary>
        /// Неосвещённый материал с цветом вершин. Ищем шейдер, который есть в любом
        /// шаблоне проекта (встроенный конвейер или URP).
        /// </summary>
        public static Material VertexColorMaterial
        {
            get
            {
                if (_material != null) return _material;
                Shader shader = Shader.Find("Sprites/Default");
                if (shader == null) shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                if (shader == null) shader = Shader.Find("Unlit/Color");
                _material = new Material(shader) { name = "Valkyrie VertexColor" };
                return _material;
            }
        }

        /// <summary>Гекс «остриём вверх» радиуса size, с отдельной копией меша (чтобы красить каждую клетку).</summary>
        public static Mesh Hex(float size, Color color)
        {
            var mesh = new Mesh { name = "Hex" };
            var verts = new Vector3[7];
            var colors = new Color[7];
            verts[0] = Vector3.zero;
            for (int i = 0; i < 6; i++)
            {
                float a = Mathf.Deg2Rad * (60 * i - 30);
                verts[i + 1] = new Vector3(size * Mathf.Cos(a), size * Mathf.Sin(a), 0f);
            }
            for (int i = 0; i < 7; i++) colors[i] = color;
            var tris = new int[18];
            for (int i = 0; i < 6; i++)
            {
                tris[i * 3] = 0;
                tris[i * 3 + 1] = (i + 1) % 6 + 1;
                tris[i * 3 + 2] = i + 1;
            }
            mesh.vertices = verts;
            mesh.colors = colors;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh Circle(float radius, int segments, Color color)
        {
            var mesh = new Mesh { name = "Circle" };
            var verts = new Vector3[segments + 1];
            var colors = new Color[segments + 1];
            verts[0] = Vector3.zero;
            for (int i = 0; i < segments; i++)
            {
                float a = 2f * Mathf.PI * i / segments;
                verts[i + 1] = new Vector3(radius * Mathf.Cos(a), radius * Mathf.Sin(a), 0f);
            }
            for (int i = 0; i <= segments; i++) colors[i] = color;
            var tris = new int[segments * 3];
            for (int i = 0; i < segments; i++)
            {
                tris[i * 3] = 0;
                tris[i * 3 + 1] = (i + 1) % segments + 1;
                tris[i * 3 + 2] = i + 1;
            }
            mesh.vertices = verts;
            mesh.colors = colors;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }

        public static void SetColor(Mesh mesh, Color color)
        {
            var colors = new Color[mesh.vertexCount];
            for (int i = 0; i < colors.Length; i++) colors[i] = color;
            mesh.colors = colors;
        }

        public static GameObject CreateObject(string name, Mesh mesh, Transform parent, int sortingOrder)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = VertexColorMaterial;
            mr.sortingOrder = sortingOrder;
            return go;
        }
    }
}
