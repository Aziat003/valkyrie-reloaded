using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Valkyrie.Game.World
{
    /// <summary>
    /// Собирает модели из простых тел прямо в коде. Конусы и шары освещаются плавно, без граней,
    /// у коробок рёбра остаются острыми. Цвет хранится в вершинах, альфа цвета — качание на ветру.
    /// </summary>
    public class LowPolyBuilder
    {
        private readonly List<Vector3> _verts = new List<Vector3>();
        private readonly List<Vector3> _normals = new List<Vector3>();
        private readonly List<Color> _colors = new List<Color>();

        /// <summary>Положение следующих деталей.</summary>
        public Matrix4x4 Transform = Matrix4x4.identity;
        /// <summary>Насколько ветер качает вершины выше SwayFrom.</summary>
        public float Sway;
        public float SwayFrom;

        public int VertexCount { get { return _verts.Count; } }

        public void Triangle(Vector3 a, Vector3 b, Vector3 c, Color color)
        {
            Vector3 wa = Transform.MultiplyPoint3x4(a), wb = Transform.MultiplyPoint3x4(b), wc = Transform.MultiplyPoint3x4(c);
            Vector3 n = Vector3.Cross(wb - wa, wc - wa).normalized;
            Push(wa, n, color, a.y);
            Push(wb, n, color, b.y);
            Push(wc, n, color, c.y);
        }

        /// <summary>Треугольник с заданной нормалью (трава освещается как земля под ней).</summary>
        public void Blade(Vector3 a, Vector3 b, Vector3 tip, Color foot, Color top, float sway)
        {
            float old = Sway;
            Sway = 0f;
            Push(a, Vector3.up, foot, 0f);
            Push(b, Vector3.up, foot, 0f);
            Sway = sway;
            SwayFrom = -1f;
            Push(tip, Vector3.up, top, 0f);
            Sway = old;
            SwayFrom = 0f;
        }

        private void Push(Vector3 p, Vector3 n, Color color, float localY)
        {
            color.a = Sway > 0f && localY > SwayFrom ? Sway : 0f;
            _verts.Add(p);
            _normals.Add(n);
            _colors.Add(color);
        }

        // Треугольник выпуклого тела: сам разворачивается наружу от центра
        private void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 center, Color color)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (Vector3.Dot(n, (a + b + c) / 3f - center) < 0f) Triangle(a, c, b, color);
            else Triangle(a, b, c, color);
        }

        // То же, но с нормалью в каждой вершине: соседние грани сливаются в гладкую поверхность
        private void Smooth(Vector3 a, Vector3 b, Vector3 c, Vector3 na, Vector3 nb, Vector3 nc, Vector3 center, Color color)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (n.sqrMagnitude < 1e-12f) return;
            Vector3 wa = Transform.MultiplyPoint3x4(a), wb = Transform.MultiplyPoint3x4(b), wc = Transform.MultiplyPoint3x4(c);
            na = Transform.MultiplyVector(na).normalized; nb = Transform.MultiplyVector(nb).normalized; nc = Transform.MultiplyVector(nc).normalized;
            Push(wa, na, color, a.y);
            if (Vector3.Dot(n, (a + b + c) / 3f - center) < 0f) { Push(wc, nc, color, c.y); Push(wb, nb, color, b.y); }
            else { Push(wb, nb, color, b.y); Push(wc, nc, color, c.y); }
        }

        public void Box(Vector3 center, Vector3 size, Color color)
        {
            Vector3 h = size / 2f;
            var p = new Vector3[8];
            for (int i = 0; i < 8; i++)
                p[i] = center + new Vector3((i & 1) == 0 ? -h.x : h.x, (i & 2) == 0 ? -h.y : h.y, (i & 4) == 0 ? -h.z : h.z);
            int[] q = { 0, 1, 3, 2, 4, 5, 7, 6, 0, 1, 5, 4, 2, 3, 7, 6, 0, 2, 6, 4, 1, 3, 7, 5 };
            for (int i = 0; i < q.Length; i += 4)
            {
                Face(p[q[i]], p[q[i + 1]], p[q[i + 2]], center, color);
                Face(p[q[i]], p[q[i + 2]], p[q[i + 3]], center, color);
            }
        }

        /// <summary>Усечённый конус: столб, ствол, крона, стены юрты.</summary>
        public void Cone(Vector3 foot, float footRadius, float topRadius, float height, int sides, Color color, float turn = 0f)
        {
            Vector3 top = foot + Vector3.up * height;
            Vector3 center = foot + Vector3.up * height * 0.5f;
            Vector3 slope = Vector3.up * ((footRadius - topRadius) / Mathf.Max(0.001f, Mathf.Abs(height)));
            for (int i = 0; i < sides; i++)
            {
                float a = turn + 2f * Mathf.PI * i / sides, b = turn + 2f * Mathf.PI * (i + 1) / sides;
                var da = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var db = new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b));
                Vector3 na = (da + slope).normalized, nb = (db + slope).normalized;
                Smooth(foot + da * footRadius, foot + db * footRadius, top + da * topRadius, na, nb, topRadius > 0.001f ? na : (na + nb).normalized, center, color);
                if (topRadius > 0.001f)
                {
                    Smooth(foot + db * footRadius, top + db * topRadius, top + da * topRadius, nb, nb, na, center, color);
                    Face(top, top + da * topRadius, top + db * topRadius, center, color);
                }
                Face(foot, foot + da * footRadius, foot + db * footRadius, center, color);
            }
        }

        /// <summary>Шар или валун. rough — неровность.</summary>
        public void Ball(Vector3 center, Vector3 radius, Color color, int sides = 7, int rings = 4, float rough = 0f, int seed = 0)
        {
            var p = new Vector3[(rings + 1) * sides];
            for (int r = 0; r <= rings; r++)
            {
                float v = Mathf.PI * r / rings;
                for (int s = 0; s < sides; s++)
                {
                    float u = 2f * Mathf.PI * (s + (r % 2) * 0.5f) / sides;
                    float k = 1f;
                    if (rough > 0f)
                    {
                        int id = r == 0 || r == rings ? 0 : s; // полюс — одна точка
                        k += rough * (Mathf.Repeat(Mathf.Sin((r * 17 + id * 31 + seed * 7) * 12.9898f) * 43758.5f, 1f) - 0.5f) * 2f;
                    }
                    p[r * sides + s] = center + Vector3.Scale(radius, new Vector3(Mathf.Sin(v) * Mathf.Cos(u), Mathf.Cos(v), Mathf.Sin(v) * Mathf.Sin(u))) * k;
                }
            }
            var tris = new List<int>();
            for (int r = 0; r < rings; r++)
                for (int s = 0; s < sides; s++)
                {
                    int t = (s + 1) % sides;
                    int a = r * sides + s, b = r * sides + t, c = (r + 1) * sides + s, d = (r + 1) * sides + t;
                    // Соседние кольца сдвинуты на полшага, диагональ выбираем короткую
                    bool odd = r % 2 == 1;
                    if (r > 0) { tris.Add(a); tris.Add(b); tris.Add(odd ? d : c); }
                    if (r < rings - 1) { tris.Add(odd ? a : b); tris.Add(d); tris.Add(c); }
                }
            // Нормаль вершины — среднее по её граням; полюс считается одной точкой
            var normals = new Vector3[p.Length];
            for (int k = 0; k < tris.Count; k += 3)
            {
                Vector3 a = p[tris[k]], n = Vector3.Cross(p[tris[k + 1]] - a, p[tris[k + 2]] - a);
                if (Vector3.Dot(n, (a + p[tris[k + 1]] + p[tris[k + 2]]) / 3f - center) < 0f) n = -n;
                for (int m = 0; m < 3; m++) normals[Pole(tris[k + m], sides, rings)] += n;
            }
            for (int k = 0; k < tris.Count; k += 3)
                Smooth(p[tris[k]], p[tris[k + 1]], p[tris[k + 2]],
                       normals[Pole(tris[k], sides, rings)], normals[Pole(tris[k + 1], sides, rings)], normals[Pole(tris[k + 2], sides, rings)], center, color);
        }

        private static int Pole(int index, int sides, int rings)
        {
            return index < sides ? 0 : index >= rings * sides ? rings * sides : index;
        }

        public Mesh ToMesh(string name)
        {
            var mesh = new Mesh { name = name };
            if (_verts.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(_verts);
            mesh.SetNormals(_normals);
            mesh.SetColors(_colors);
            var tris = new int[_verts.Count];
            for (int i = 0; i < tris.Length; i++) tris[i] = i;
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        public GameObject ToObject(string name, Transform parent, Material material, bool castShadows = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = ToMesh(name);
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go;
        }
    }
}
