using UnityEngine;
using Valkyrie.Core.Content;
using Valkyrie.Core.Skirmish;
using Valkyrie.Game.World;

namespace Valkyrie.Game.Skirmishes
{
    /// <summary>Модели-заглушки, которые нужны только в личном бою: каменный страж, следы ударов, край поля.</summary>
    public static class SkirmishModels
    {
        public static readonly Color Danger = new Color(1f, 0.30f, 0.16f);
        public static readonly Color Gold = new Color(1f, 0.82f, 0.40f);
        public static readonly Color Healing = new Color(0.55f, 0.90f, 0.55f);
        public static readonly Color Water = new Color(0.45f, 0.85f, 1f);

        public static Transform Foe(SkirmishFoe f, Transform parent, WorldMaterials mats)
        {
            float rnd = Mathf.Repeat(f.Id * 0.618f, 1f);
            Transform t = f.Def.Id == DefaultContent.StoneGuard ? StoneGuard(parent, mats)
                        : WorldModels.Foe(f.Def.Id, parent, mats, rnd);
            t.localScale = Vector3.one * (1f + 0.18f * rnd);
            return t;
        }

        private static Transform StoneGuard(Transform parent, WorldMaterials mats)
        {
            var root = new GameObject("Каменный страж").transform;
            root.SetParent(parent, false);
            var stone = new Color(0.50f, 0.50f, 0.52f);
            var dark = new Color(0.38f, 0.39f, 0.42f);
            var moss = new Color(0.36f, 0.42f, 0.26f);
            var b = new LowPolyBuilder();
            b.Ball(new Vector3(0, 1.55f, 0), new Vector3(0.75f, 0.70f, 0.55f), stone, 7, 4, 0.12f, 1);
            b.Ball(new Vector3(0, 2.02f, -0.1f), new Vector3(0.62f, 0.25f, 0.45f), moss, 7, 3, 0.1f, 4);
            b.Ball(new Vector3(0, 2.35f, 0.18f), new Vector3(0.32f, 0.30f, 0.32f), dark, 6, 4, 0.1f, 2);
            for (int side = -1; side <= 1; side += 2)
            {
                b.Ball(new Vector3(side * 0.88f, 1.75f, 0.05f), new Vector3(0.32f, 0.34f, 0.32f), dark, 6, 4, 0.12f, 3);
                b.Ball(new Vector3(side * 1.02f, 0.95f, 0.22f), new Vector3(0.30f, 0.55f, 0.30f), stone, 6, 4, 0.12f, 5 + side);
                b.Cone(new Vector3(side * 0.34f, 0f, 0), 0.36f, 0.30f, 1.05f, 6, dark);
            }
            b.ToObject("Модель", root, mats.Lit);
            var glow = new LowPolyBuilder();
            for (int side = -1; side <= 1; side += 2)
                glow.Ball(new Vector3(side * 0.12f, 2.4f, 0.47f), new Vector3(0.06f, 0.05f, 0.05f), Water, 4, 2);
            glow.ToObject("Глаза", root, mats.Glow, false);
            return root;
        }

        /// <summary>Плоское кольцо или его часть вокруг начала координат, середина дуги смотрит вдоль +Z.</summary>
        public static Transform Arc(string name, Transform parent, WorldMaterials mats, float inner, float outer, float degrees, Color color, float height = 0f)
        {
            var b = new LowPolyBuilder();
            int n = Mathf.Max(3, Mathf.CeilToInt(degrees / 12f));
            for (int i = 0; i < n; i++)
            {
                float u0 = i / (float)n, u1 = (i + 1) / (float)n;
                Vector3 d0 = Direction(degrees * (u0 - 0.5f)), d1 = Direction(degrees * (u1 - 0.5f));
                Vector3 up = Vector3.up * height;
                // Неполная дуга сужается к концам, как след клинка
                float w0 = degrees >= 359f ? 1f : Mathf.Sin(u0 * Mathf.PI), w1 = degrees >= 359f ? 1f : Mathf.Sin(u1 * Mathf.PI);
                Vector3 a = d0 * Mathf.Lerp(outer, inner, w0) + up, c = d1 * Mathf.Lerp(outer, inner, w1) + up;
                b.Triangle(a, d0 * outer + up, d1 * outer + up, color);
                b.Triangle(a, d1 * outer + up, c, color);
            }
            return b.ToObject(name, parent, mats.Glow, false).transform;
        }

        /// <summary>Снаряд посоха: ледяной осколок с хвостом, летит вдоль +Z.</summary>
        public static Transform Bolt(bool big, Transform parent, WorldMaterials mats)
        {
            float k = big ? 1.8f : 1f;
            var b = new LowPolyBuilder { Transform = Matrix4x4.Rotate(Quaternion.Euler(90f, 0f, 0f)) };
            b.Cone(Vector3.zero, 0.11f * k, 0f, 0.26f * k, 5, Color.white);
            b.Transform = Matrix4x4.Rotate(Quaternion.Euler(-90f, 0f, 0f));
            b.Cone(Vector3.zero, 0.11f * k, 0f, 0.85f * k, 5, big ? Gold : Water);
            return b.ToObject("Снаряд", parent, mats.Glow, false).transform;
        }

        private static Vector3 Direction(float degrees)
        {
            return new Vector3(Mathf.Sin(degrees * Mathf.Deg2Rad), 0f, Mathf.Cos(degrees * Mathf.Deg2Rad));
        }

        /// <summary>Стрела летит вдоль +Z.</summary>
        public static Transform Arrow(Transform parent, WorldMaterials mats, bool heavy)
        {
            var root = new GameObject("Стрела").transform;
            root.SetParent(parent, false);
            var b = new LowPolyBuilder { Transform = Matrix4x4.Rotate(Quaternion.Euler(90f, 0f, 0f)) };
            b.Cone(new Vector3(0, -0.40f, 0), 0.014f, 0.014f, 0.80f, 5, new Color(0.62f, 0.48f, 0.32f));
            b.Cone(new Vector3(0, 0.40f, 0), 0.032f, 0f, 0.12f, 4, heavy ? Gold : new Color(0.75f, 0.78f, 0.82f));
            b.Cone(new Vector3(0, -0.42f, 0), 0.045f, 0.014f, 0.16f, 4, new Color(0.90f, 0.88f, 0.82f));
            b.ToObject("Модель", root, mats.Lit);
            return root;
        }

        /// <summary>Фляжка с отваром.</summary>
        public static Transform Flask(Transform parent, WorldMaterials mats)
        {
            var b = new LowPolyBuilder();
            b.Ball(Vector3.zero, new Vector3(0.06f, 0.07f, 0.045f), new Color(0.80f, 0.52f, 0.20f), 7, 4);
            b.Cone(new Vector3(0, 0.06f, 0), 0.022f, 0.018f, 0.06f, 6, new Color(0.40f, 0.28f, 0.18f));
            Transform t = b.ToObject("Фляжка", parent, mats.Lit).transform;
            t.localScale = Vector3.one * 1.7f; // иначе с камеры её не разглядеть
            return t;
        }

        /// <summary>Вешка с лентой: по кругу из них видно край поля.</summary>
        public static Transform Stake(Transform parent, WorldMaterials mats)
        {
            var root = new GameObject("Вешка").transform;
            root.SetParent(parent, false);
            var b = new LowPolyBuilder();
            b.Cone(Vector3.zero, 0.07f, 0.05f, 1.9f, 5, new Color(0.47f, 0.35f, 0.24f));
            b.ToObject("Модель", root, mats.Lit);
            var ribbon = new LowPolyBuilder { Sway = 0.8f, SwayFrom = -10f };
            var red = new Color(0.70f, 0.20f, 0.16f);
            ribbon.Triangle(new Vector3(0, 1.85f, 0), new Vector3(0, 1.6f, 0), new Vector3(0.75f, 1.62f, 0), red);
            ribbon.ToObject("Лента", root, mats.Foliage);
            return root;
        }
    }
}
