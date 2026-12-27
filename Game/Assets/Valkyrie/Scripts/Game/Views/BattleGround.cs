using UnityEngine;

namespace Valkyrie.Game.Views
{
    /// <summary>Земля и рельеф под гексами: пожухлая трава с пеплом, холмы, заросли, камни. Рисуется один раз при постройке поля.</summary>
    public static class BattleGround
    {
        private const int TextureSize = 512;
        private static Texture2D _texture;
        private static Material _material;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { _texture = null; _material = null; }

        private static Material Ground
        {
            get
            {
                if (_material != null) return _material;
                _material = new Material(MeshFactory.VertexColorMaterial) { name = "Valkyrie Battle Ground", mainTexture = Texture() };
                return _material;
            }
        }

        private static Texture2D Texture()
        {
            if (_texture != null) return _texture;
            _texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGB24, true) { name = "Battle ground", wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[TextureSize * TextureSize];
            Color grass = new Color(0.17f, 0.20f, 0.13f), dry = new Color(0.27f, 0.24f, 0.17f), ash = new Color(0.13f, 0.13f, 0.14f);
            for (int y = 0; y < TextureSize; y++)
                for (int x = 0; x < TextureSize; x++)
                {
                    float u = x / (float)TextureSize, v = y / (float)TextureSize;
                    float big = Mathf.PerlinNoise(u * 5f + 3f, v * 4f + 7f);
                    float mid = Mathf.PerlinNoise(u * 19f + 11f, v * 15f + 2f);
                    float fine = Mathf.PerlinNoise(u * 170f, v * 85f + 31f); // вытянуто: ложится, как трава под ветром
                    Color c = Color.Lerp(grass, dry, Mathf.SmoothStep(0.35f, 0.75f, big * 0.6f + mid * 0.4f));
                    c = Color.Lerp(c, ash, Mathf.SmoothStep(0.55f, 0.85f, 1f - big * 0.5f - mid * 0.5f) * 0.8f);
                    pixels[y * TextureSize + x] = c * (0.8f + 0.4f * fine);
                }
            _texture.SetPixels32(pixels);
            _texture.Apply(true, true);
            return _texture;
        }

        /// <summary>Земля под полем. К краям тает, чтобы поле не обрывалось прямоугольником.</summary>
        public static Mesh Build(Transform parent, Vector2 min, Vector2 max)
        {
            const float fade = 1.6f, inner = 0.15f;
            float[] xs = { min.x - fade, min.x - inner, max.x + inner, max.x + fade };
            float[] ys = { min.y - fade, min.y - inner, max.y + inner, max.y + fade };
            var verts = new Vector3[16];
            var uv = new Vector2[16];
            var colors = new Color[16];
            var tris = new int[54];
            int n = 0;
            for (int j = 0; j < 4; j++)
                for (int i = 0; i < 4; i++)
                {
                    int k = j * 4 + i;
                    verts[k] = new Vector3(xs[i], ys[j], 0.2f);
                    uv[k] = new Vector2(Mathf.InverseLerp(xs[0], xs[3], xs[i]), Mathf.InverseLerp(ys[0], ys[3], ys[j]));
                    colors[k] = new Color(1f, 1f, 1f, i % 3 == 0 || j % 3 == 0 ? 0f : 1f);
                    if (i == 3 || j == 3) continue;
                    tris[n++] = k; tris[n++] = k + 4; tris[n++] = k + 5;
                    tris[n++] = k; tris[n++] = k + 5; tris[n++] = k + 1;
                }
            var mesh = new Mesh { name = "Battle ground", vertices = verts, uv = uv, colors = colors, triangles = tris };
            mesh.RecalculateBounds();
            GameObject go = MeshFactory.CreateObject("Ground", mesh, parent, -2);
            go.GetComponent<MeshRenderer>().sharedMaterial = Ground;
            return mesh;
        }

        /// <summary>Холм: склоны ступенями, верхний левый край светлее.</summary>
        public static Mesh Hill(float size)
        {
            var b = new ShapeBuilder();
            for (int step = 0; step < 4; step++)
            {
                float r = size * (0.92f - step * 0.19f);
                Vector2 c = new Vector2(-0.03f, 0.05f) * (step * size);
                Color low = new Color(0.16f, 0.14f, 0.10f, 0.9f), high = new Color(0.44f, 0.39f, 0.27f, 0.95f);
                b.Blob(c, r, 14, step * 7 + 1, 0.05f, a => Color.Lerp(low, high, 0.12f * step + 0.45f * (0.5f + 0.5f * Mathf.Cos(a - 2.3f))));
            }
            return b.ToMesh("Hill");
        }

        /// <summary>Заросли: тёмные ели разного роста, дальние выше по экрану и рисуются первыми.</summary>
        public static Mesh Thicket(float size, int seed)
        {
            var b = new ShapeBuilder();
            b.Blob(Vector2.zero, size * 0.8f, 12, seed, 0.12f, a => new Color(0.07f, 0.10f, 0.07f, 0.85f));
            for (int i = 0; i < 9; i++)
            {
                float x = Noise(seed, i) * 0.62f, y = 0.5f - i * 0.115f, h = 0.42f + 0.14f * Noise(seed, i + 40);
                for (int tier = 0; tier < 3; tier++)
                {
                    float w = 0.19f - tier * 0.045f, at = y - 0.18f + tier * h * 0.26f, top = at + h * 0.5f;
                    Color dark = new Color(0.08f, 0.14f, 0.10f), lit = new Color(0.17f, 0.26f, 0.17f);
                    b.Triangle(new Vector2(x - w, at) * size, new Vector2(x, top) * size, new Vector2(x, at) * size, lit, lit, dark);
                    b.Triangle(new Vector2(x, at) * size, new Vector2(x, top) * size, new Vector2(x + w, at) * size, dark, dark, dark);
                }
            }
            return b.ToMesh("Thicket");
        }

        /// <summary>Камни: через них не пройти.</summary>
        public static Mesh Rocks(float size, int seed)
        {
            var b = new ShapeBuilder();
            b.Blob(new Vector2(0.03f, -0.08f) * size, size * 0.82f, 10, seed, 0.1f, a => new Color(0.04f, 0.04f, 0.05f, 0.7f));
            Vector2[] at = { new Vector2(-0.2f, 0.22f), new Vector2(0.3f, 0.08f), new Vector2(-0.05f, -0.25f) };
            float[] r = { 0.46f, 0.36f, 0.4f };
            for (int i = 0; i < 3; i++)
                b.Blob(at[i] * size, r[i] * size, 7, seed + i * 13, 0.22f,
                    a => Color.Lerp(new Color(0.17f, 0.17f, 0.19f), new Color(0.46f, 0.46f, 0.48f), 0.5f + 0.5f * Mathf.Cos(a - 2.2f)));
            return b.ToMesh("Rocks");
        }

        /// <summary>Постоянное для клетки «случайное» число −1..1.</summary>
        private static float Noise(int seed, int i)
        {
            float v = Mathf.Sin(seed * 12.9898f + i * 78.233f) * 43758.547f;
            return (v - Mathf.Floor(v)) * 2f - 1f;
        }

        /// <summary>Собирает фигуру из треугольников с цветом в вершинах.</summary>
        private class ShapeBuilder
        {
            private readonly System.Collections.Generic.List<Vector3> _verts = new System.Collections.Generic.List<Vector3>();
            private readonly System.Collections.Generic.List<Color> _colors = new System.Collections.Generic.List<Color>();
            private readonly System.Collections.Generic.List<int> _tris = new System.Collections.Generic.List<int>();

            public void Triangle(Vector2 a, Vector2 b, Vector2 c, Color ca, Color cb, Color cc)
            {
                int k = _verts.Count;
                _verts.Add(a); _verts.Add(b); _verts.Add(c);
                _colors.Add(ca); _colors.Add(cb); _colors.Add(cc);
                _tris.Add(k); _tris.Add(k + 1); _tris.Add(k + 2);
            }

            /// <summary>Неровный круг; цвет края зависит от угла, середина — средний.</summary>
            public void Blob(Vector2 center, float radius, int points, int seed, float rough, System.Func<float, Color> edge)
            {
                Color middle = Color.Lerp(edge(0f), edge(Mathf.PI), 0.5f);
                for (int i = 0; i < points; i++)
                {
                    float a = 2f * Mathf.PI * i / points, next = 2f * Mathf.PI * (i + 1) / points;
                    Triangle(center, Rim(center, radius, next, seed, (i + 1) % points, rough), Rim(center, radius, a, seed, i, rough), middle, edge(next), edge(a));
                }
            }

            private static Vector2 Rim(Vector2 c, float radius, float angle, int seed, int i, float rough)
            {
                float r = radius * (1f + rough * Noise(seed, i));
                return c + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * r;
            }

            public Mesh ToMesh(string name)
            {
                var mesh = new Mesh { name = name };
                mesh.SetVertices(_verts);
                mesh.SetColors(_colors);
                mesh.SetTriangles(_tris, 0);
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
