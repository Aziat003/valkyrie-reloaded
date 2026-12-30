using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Valkyrie.Core.Hex;

namespace Valkyrie.Game.Views
{
    /// <summary>Подсветка всех клеток одной сеткой, уложенной по рельефу: заливка или ободок. Цвет у каждой клетки свой.</summary>
    public class CellLayer
    {
        private const float Lift = 0.06f; // над землёй, чтобы не мерцало

        private readonly Dictionary<HexCoord, int> _index = new Dictionary<HexCoord, int>();
        private readonly Mesh _mesh;
        private readonly Color[] _colors;
        private readonly int _perCell;
        private bool _dirty;

        /// <summary>inner и outer — в долях радиуса клетки; inner 0 значит сплошную заливку.</summary>
        public CellLayer(string name, Transform parent, List<HexCoord> cells, System.Func<HexCoord, Vector3> place, System.Func<float, float, float> height, float size, float inner, float outer, int order)
        {
            var verts = new List<Vector3>();
            foreach (HexCoord h in cells)
            {
                _index[h] = _index.Count;
                Vector3 c = place(h);
                for (int side = 0; side < 6; side++)
                {
                    Vector3 a = Corner(side), b = Corner(side + 1);
                    const int parts = 3; // дробим, чтобы сетка легла на склон холма
                    for (int i = 0; i < parts; i++)
                    {
                        Vector3 p = Vector3.Lerp(a, b, i / (float)parts), q = Vector3.Lerp(a, b, (i + 1) / (float)parts);
                        int rings = inner > 0f ? 1 : parts;
                        for (int r = 0; r < rings; r++)
                        {
                            float near = Mathf.Lerp(inner, outer, r / (float)rings) * size, far = Mathf.Lerp(inner, outer, (r + 1) / (float)rings) * size;
                            Vector3 p0 = On(c + p * near, height), q0 = On(c + q * near, height), p1 = On(c + p * far, height), q1 = On(c + q * far, height);
                            verts.Add(p0); verts.Add(p1); verts.Add(q1);
                            verts.Add(p0); verts.Add(q1); verts.Add(q0);
                        }
                    }
                }
            }
            _perCell = cells.Count > 0 ? verts.Count / cells.Count : 0;
            _colors = new Color[verts.Count];
            var tris = new int[verts.Count];
            for (int i = 0; i < tris.Length; i++) tris[i] = i;
            _mesh = new Mesh { name = name };
            if (verts.Count > 65000) _mesh.indexFormat = IndexFormat.UInt32;
            _mesh.SetVertices(verts);
            _mesh.colors = _colors;
            _mesh.triangles = tris;
            _mesh.RecalculateBounds();
            MeshRenderer renderer = MeshFactory.CreateObject(name, _mesh, parent, order).GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private static Vector3 Corner(int i)
        {
            float a = Mathf.Deg2Rad * (60 * i - 30);
            return new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
        }

        private static Vector3 On(Vector3 p, System.Func<float, float, float> height) { return new Vector3(p.x, height(p.x, p.z) + Lift, p.z); }

        public void Set(HexCoord h, Color c)
        {
            int at = _index[h] * _perCell;
            if (_colors[at] == c) return;
            for (int i = 0; i < _perCell; i++) _colors[at + i] = c;
            _dirty = true;
        }

        public void Apply()
        {
            if (!_dirty) return;
            _mesh.colors = _colors;
            _dirty = false;
        }
    }
}
