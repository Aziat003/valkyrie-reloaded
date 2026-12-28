using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Valkyrie.Game.World
{
    /// <summary>
    /// Склеивает фигуру из многих частей в одну сетку на костях. Кости остаются теми же объектами, поэтому анимация
    /// кодом работает по-прежнему, а рисуется фигура за один проход вместо тридцати. Нужно там, где фигур десятки.
    /// </summary>
    public static class FigureBaker
    {
        /// <summary>Деталь готовой модели, а не фигуры из кода, которую на неё посадили: сетки моделей общие, их не склеиваем и не удаляем.</summary>
        public static bool InReadyModel(Component part)
        {
            for (Transform t = part.transform; t != null; t = t.parent)
            {
                if (t.GetComponent<ReadyModel>() != null) return true;
                if (t.name == "Седло") return false;
            }
            return false;
        }

        /// <summary>Вызывать, когда фигура собрана и включена. Выключенные части в сетку не попадают.</summary>
        public static SkinnedMeshRenderer Bake(Transform root)
        {
            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var colors = new List<Color>();
            var weights = new List<BoneWeight>();
            var bones = new List<Transform>();
            var binds = new List<Matrix4x4>();
            var materials = new List<Material>();
            var triangles = new List<List<int>>();

            foreach (MeshFilter part in root.GetComponentsInChildren<MeshFilter>())
            {
                var renderer = part.GetComponent<MeshRenderer>();
                Mesh mesh = part.sharedMesh;
                if (renderer == null || mesh == null || InReadyModel(part)) continue;
                int slot = materials.IndexOf(renderer.sharedMaterial);
                if (slot < 0)
                {
                    slot = materials.Count;
                    materials.Add(renderer.sharedMaterial);
                    triangles.Add(new List<int>());
                }
                int first = verts.Count, bone = bones.Count;
                Matrix4x4 toRoot = root.worldToLocalMatrix * part.transform.localToWorldMatrix;
                Matrix4x4 normalToRoot = toRoot.inverse.transpose;
                foreach (Vector3 v in mesh.vertices) verts.Add(toRoot.MultiplyPoint3x4(v));
                foreach (Vector3 n in mesh.normals) normals.Add(normalToRoot.MultiplyVector(n).normalized);
                colors.AddRange(mesh.colors);
                for (int i = 0; i < mesh.vertexCount; i++) weights.Add(new BoneWeight { boneIndex0 = bone, weight0 = 1f });
                foreach (int t in mesh.triangles) triangles[slot].Add(first + t);
                bones.Add(part.transform);
                binds.Add(toRoot.inverse);
                Object.Destroy(renderer);
                Object.Destroy(part);
                Object.Destroy(mesh);
            }

            var baked = new Mesh { name = root.name };
            if (verts.Count > 65000) baked.indexFormat = IndexFormat.UInt32;
            baked.SetVertices(verts);
            baked.SetNormals(normals);
            baked.SetColors(colors);
            baked.boneWeights = weights.ToArray();
            baked.bindposes = binds.ToArray();
            baked.subMeshCount = triangles.Count;
            for (int i = 0; i < triangles.Count; i++) baked.SetTriangles(triangles[i], i);
            baked.RecalculateBounds();

            var skin = root.gameObject.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMesh = baked;
            skin.bones = bones.ToArray();
            skin.sharedMaterials = materials.ToArray();
            skin.quality = SkinQuality.Bone1;
            // Запас вокруг фигуры: замах и падение выходят за исходные границы
            Bounds b = baked.bounds;
            b.Expand(b.size.magnitude);
            skin.localBounds = b;
            return skin;
        }
    }
}
