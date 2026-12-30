using UnityEngine;

namespace Valkyrie.Game.World
{
    /// <summary>Модели врагов, которые появляются дальше берега: нечисть по землям и новые Регулы.</summary>
    public static class FoeModels
    {
        private static readonly Color Steel = new Color(0.68f, 0.70f, 0.74f);
        private static readonly Color Dark = new Color(0.31f, 0.32f, 0.37f);
        private static readonly Color Cloak = new Color(0.60f, 0.15f, 0.16f);
        private static readonly Color Wood = new Color(0.47f, 0.35f, 0.24f);

        /// <summary>Модель по id юнита или null, если такой здесь нет.</summary>
        public static Transform Create(string unitId, Transform parent, WorldMaterials mats, float rnd)
        {
            switch (unitId)
            {
                case "root_brute": return RootBrute(parent, mats, rnd);
                case "ember_imp": return EmberImp(parent, mats, rnd);
                case "ash_thrower": return AshThrower(parent, mats, rnd);
                case "drowned": return Drowned(parent, mats, rnd);
                case "mist_hound": return MistHound(parent, mats, rnd);
                case "regul_shield": return Regul("Латник Регулов", parent, mats, rnd, Gear.Shield);
                case "regul_warden": return Regul("Надзиратель", parent, mats, rnd, Gear.Warden);
                case "regul_medic": return Regul("Лекарь Регулов", parent, mats, rnd, Gear.Medic);
                case "stone_guard": return StoneGuard(parent, mats, rnd);
                case "spirit_master": return SpiritMaster(parent, mats);
                case "boss_manyhead": return Manyhead(parent, mats);
                case "regul_rider": return RegulRider(parent, mats, rnd);
                case "orc_blade": return Tusker(parent, mats, rnd);
                default: return null;
            }
        }

        private static Color Vary(Color c, float rnd, float amount)
        {
            float k = 1f + (rnd - 0.5f) * amount;
            return new Color(c.r * k, c.g * k, c.b * k);
        }

        private static Transform Root(string name, Transform parent)
        {
            Transform root = new GameObject(name).transform;
            root.SetParent(parent, false);
            return root;
        }

        private static Transform Finish(Transform root, LowPolyBuilder body, LowPolyBuilder glow, WorldMaterials mats)
        {
            body.Transform = Matrix4x4.identity;
            glow.Transform = Matrix4x4.identity;
            body.ToObject("Модель", root, mats.Lit);
            if (glow.VertexCount > 0) glow.ToObject("Глаза", root, mats.Glow, false);
            return root;
        }

        /// <summary>Конус от точки at в сторону, заданную углами: рука, корень, сук.</summary>
        private static void Limb(LowPolyBuilder b, Vector3 at, float pitch, float yaw, float r0, float r1, float length, Color c, int sides = 5)
        {
            Matrix4x4 old = b.Transform;
            b.Transform = old * Matrix4x4.TRS(at, Quaternion.Euler(pitch, yaw, 0f), Vector3.one);
            b.Cone(Vector3.zero, r0, r1, length, sides, c);
            b.Transform = old;
        }

        private static void Eyes(LowPolyBuilder glow, float x, float y, float z, float size, Color c)
        {
            glow.Ball(new Vector3(-x, y, z), new Vector3(size, size * 0.8f, size * 0.8f), c, 4, 2);
            glow.Ball(new Vector3(x, y, z), new Vector3(size, size * 0.8f, size * 0.8f), c, 4, 2);
        }

        /// <summary>Корневик: живой пень на корнях, вдвое шире мракуна.</summary>
        /// <summary>Клыкач: сутулый, длиннорукий, серая кожа, войлочная безрукавка с ржавыми пластинами и тесак.</summary>
        private static Transform Tusker(Transform parent, WorldMaterials mats, float rnd)
        {
            Color skin = Vary(new Color(0.40f, 0.38f, 0.35f), rnd, 0.2f), felt = Vary(new Color(0.27f, 0.23f, 0.19f), rnd, 0.3f);
            var rust = new Color(0.38f, 0.24f, 0.17f);
            var bone = new Color(0.72f, 0.67f, 0.55f);
            LowPolyBuilder b = new LowPolyBuilder(), glow = new LowPolyBuilder();
            for (int side = -1; side <= 1; side += 2)
            {
                b.Cone(new Vector3(side * 0.17f, 0f, 0f), 0.11f, 0.15f, 0.85f, 6, felt);
                b.Box(new Vector3(side * 0.17f, 0.05f, 0.07f), new Vector3(0.18f, 0.10f, 0.32f), Dark);
                b.Ball(new Vector3(side * 0.38f, 1.42f, 0.04f), new Vector3(0.18f, 0.17f, 0.18f), skin, 6, 4);
                Limb(b, new Vector3(side * 0.42f, 1.42f, 0.06f), 152f, side * -6f, 0.11f, 0.08f, 0.82f, skin, 6); // руки почти до колен
                b.Cone(new Vector3(side * 0.05f, 1.56f, 0.33f), 0.022f, 0.006f, 0.09f, 4, bone);
            }
            b.Cone(new Vector3(0f, 0.70f, 0f), 0.30f, 0.38f, 0.75f, 8, felt);
            b.Box(new Vector3(0f, 1.18f, 0.32f), new Vector3(0.46f, 0.30f, 0.05f), rust);
            b.Ball(new Vector3(0f, 1.42f, -0.10f), new Vector3(0.38f, 0.20f, 0.26f), felt, 7, 4);
            b.Ball(new Vector3(0f, 1.66f, 0.18f), new Vector3(0.17f, 0.19f, 0.19f), skin, 7, 5);
            Limb(b, new Vector3(0.44f, 0.72f, 0.44f), 40f, 0f, 0.03f, 0.03f, 0.20f, Wood);
            b.Box(new Vector3(0.44f, 1.02f, 0.80f), new Vector3(0.03f, 0.52f, 0.16f), rust);
            Eyes(glow, 0.065f, 1.70f, 0.35f, 0.018f, new Color(0.85f, 0.62f, 0.25f));
            return Finish(Root("Клыкач", parent), b, glow, mats);
        }

        private static Transform RootBrute(Transform parent, WorldMaterials mats, float rnd)
        {
            var b = new LowPolyBuilder();
            var glow = new LowPolyBuilder();
            Color bark = Vary(new Color(0.35f, 0.26f, 0.18f), rnd, 0.3f);
            var moss = new Color(0.34f, 0.44f, 0.20f);
            var cut = new Color(0.72f, 0.57f, 0.36f);
            for (int i = 0; i < 6; i++) Limb(b, new Vector3(0, 0.62f, 0), 125f, i * 60f + 20f * rnd, 0.20f, 0.05f, 1.05f, Vary(bark, i % 2, 0.25f));
            b.Cone(new Vector3(0, 0.4f, 0), 0.62f, 0.50f, 1.25f, 8, bark);
            b.Cone(new Vector3(0, 1.62f, 0), 0.44f, 0.42f, 0.05f, 8, cut);
            for (int i = 0; i < 4; i++) Limb(b, new Vector3(0, 1.5f, 0), 32f, 45f + i * 90f, 0.09f, 0.01f, 0.65f, bark, 4);
            b.Ball(new Vector3(-0.32f, 1.52f, -0.2f), new Vector3(0.34f, 0.17f, 0.32f), moss, 6, 3, 0.15f, 2);
            b.Ball(new Vector3(0.45f, 0.95f, -0.2f), new Vector3(0.20f, 0.28f, 0.22f), moss, 6, 3, 0.15f, 4);
            for (int side = -1; side <= 1; side += 2)
            {
                Limb(b, new Vector3(side * 0.48f, 1.35f, 0.05f), 150f, side * 38f, 0.19f, 0.15f, 0.95f, bark);
                b.Ball(new Vector3(side * 0.78f, 0.50f, 0.42f), new Vector3(0.25f, 0.27f, 0.25f), Vary(bark, 0f, 0.3f), 6, 4, 0.15f, 3);
                for (int k = 0; k < 3; k++) Limb(b, new Vector3(side * 0.78f, 0.45f, 0.5f), 130f, side * 20f + (k - 1) * 35f, 0.05f, 0f, 0.38f, bark, 4);
            }
            b.Box(new Vector3(0, 1.02f, 0.55f), new Vector3(0.42f, 0.10f, 0.08f), new Color(0.09f, 0.07f, 0.06f));
            Eyes(glow, 0.17f, 1.26f, 0.53f, 0.07f, new Color(0.75f, 0.95f, 0.35f));
            return Finish(Root("Корневик", parent), b, glow, mats);
        }

        /// <summary>Угольник: горящая головня на коротких ножках.</summary>
        private static Transform EmberImp(Transform parent, WorldMaterials mats, float rnd)
        {
            var b = new LowPolyBuilder();
            var glow = new LowPolyBuilder();
            Color coal = Vary(new Color(0.15f, 0.13f, 0.13f), rnd, 0.4f);
            var hot = new Color(1f, 0.42f, 0.10f);
            b.Cone(new Vector3(0, 0.28f, 0), 0.24f, 0.31f, 0.72f, 6, coal);
            b.Cone(new Vector3(0, 0.98f, 0), 0.31f, 0.14f, 0.18f, 6, Vary(coal, 1f, 0.5f));
            for (int side = -1; side <= 1; side += 2)
            {
                b.Cone(new Vector3(side * 0.14f, 0f, 0f), 0.10f, 0.07f, 0.34f, 5, coal);
                Limb(b, new Vector3(side * 0.27f, 0.78f, 0.05f), 118f, side * 50f, 0.06f, 0.04f, 0.42f, coal, 4);
                glow.Box(new Vector3(side * 0.24f, 0.55f, 0.13f), new Vector3(0.05f, 0.34f, 0.10f), hot);
            }
            glow.Box(new Vector3(0, 0.5f, -0.27f), new Vector3(0.07f, 0.40f, 0.05f), hot);
            glow.Box(new Vector3(0, 0.60f, 0.28f), new Vector3(0.24f, 0.05f, 0.05f), new Color(1f, 0.72f, 0.22f));
            Eyes(glow, 0.11f, 0.82f, 0.28f, 0.055f, new Color(1f, 0.85f, 0.40f));
            glow.Cone(new Vector3(0, 1.08f, 0), 0.20f, 0f, 0.60f + 0.2f * rnd, 5, hot);
            glow.Cone(new Vector3(0.05f, 1.08f, 0.04f), 0.11f, 0f, 0.38f, 5, new Color(1f, 0.80f, 0.32f));
            return Finish(Root("Угольник", parent), b, glow, mats);
        }

        /// <summary>Пепельник: сутулая фигура из золы с горстью углей в поднятой руке.</summary>
        private static Transform AshThrower(Transform parent, WorldMaterials mats, float rnd)
        {
            var b = new LowPolyBuilder();
            var glow = new LowPolyBuilder();
            Color ash = Vary(new Color(0.50f, 0.47f, 0.45f), rnd, 0.25f);
            Color deep = Vary(ash, 0f, 0.7f);
            var hot = new Color(1f, 0.45f, 0.12f);
            b.Cone(Vector3.zero, 0.50f, 0.27f, 0.85f, 7, deep);
            b.Transform = Matrix4x4.TRS(new Vector3(0, 0.78f, -0.05f), Quaternion.Euler(24f, 0f, 0f), Vector3.one);
            b.Cone(Vector3.zero, 0.27f, 0.36f, 0.72f, 7, ash);
            b.Transform = Matrix4x4.identity;
            b.Ball(new Vector3(0, 1.45f, 0.18f), new Vector3(0.44f, 0.25f, 0.33f), ash, 7, 4, 0.12f, 3);
            b.Ball(new Vector3(0, 1.62f, 0.46f), new Vector3(0.20f, 0.23f, 0.22f), Vary(ash, 1f, 0.3f), 6, 4, 0.08f, 5);
            Limb(b, new Vector3(-0.38f, 1.42f, 0.2f), 160f, -20f, 0.11f, 0.07f, 0.85f, ash);
            Limb(b, new Vector3(0.38f, 1.45f, 0.15f), 48f, 105f, 0.11f, 0.08f, 0.48f, ash);
            Limb(b, new Vector3(0.72f, 1.75f, 0.06f), 12f, 0f, 0.08f, 0.07f, 0.42f, ash);
            for (int i = 0; i < 4; i++)
                glow.Ball(new Vector3(0.80f + 0.10f * Mathf.Sin(i * 1.6f), 2.24f + 0.06f * (i % 2), 0.15f + 0.10f * Mathf.Cos(i * 1.6f)), new Vector3(0.10f, 0.09f, 0.10f), hot, 5, 3, 0.1f, i);
            glow.Box(new Vector3(0, 1.12f, 0.36f), new Vector3(0.05f, 0.36f, 0.05f), hot);
            Eyes(glow, 0.08f, 1.65f, 0.65f, 0.04f, new Color(1f, 0.70f, 0.30f));
            return Finish(Root("Пепельник", parent), b, glow, mats);
        }

        /// <summary>Топляк: грузный, бледно-зелёный, весь в тине.</summary>
        private static Transform Drowned(Transform parent, WorldMaterials mats, float rnd)
        {
            var b = new LowPolyBuilder();
            var glow = new LowPolyBuilder();
            Color skin = Vary(new Color(0.46f, 0.57f, 0.52f), rnd, 0.25f);
            var weed = new Color(0.17f, 0.29f, 0.17f);
            var rag = new Color(0.29f, 0.27f, 0.23f);
            for (int side = -1; side <= 1; side += 2)
            {
                b.Cone(new Vector3(side * 0.20f, 0f, 0f), 0.17f, 0.20f, 0.62f, 6, rag);
                Limb(b, new Vector3(side * 0.50f, 1.38f, 0.05f), side > 0 ? 112f : 145f, side * 16f, 0.15f, 0.12f, 0.88f, skin, 6);
            }
            b.Ball(new Vector3(0, 0.95f, 0.05f), new Vector3(0.52f, 0.55f, 0.47f), skin, 8, 5, 0.06f, 3);
            b.Cone(new Vector3(0, 0.45f, 0.02f), 0.47f, 0.50f, 0.34f, 8, rag);
            b.Ball(new Vector3(0, 1.38f, 0f), new Vector3(0.52f, 0.24f, 0.34f), skin, 7, 4, 0.06f, 6);
            b.Ball(new Vector3(0, 1.70f, 0.10f), new Vector3(0.23f, 0.25f, 0.23f), Vary(skin, 1f, 0.2f), 7, 4);
            for (int i = 0; i < 9; i++) // тина свисает с головы и плеч
            {
                float a = 90f + i * 22.5f;
                float x = Mathf.Sin(a * Mathf.Deg2Rad), z = Mathf.Cos(a * Mathf.Deg2Rad);
                Limb(b, new Vector3(x * 0.17f, 1.88f, 0.08f + z * 0.17f), 168f, a, 0.07f, 0.02f, 0.75f + 0.3f * (i % 3), weed, 4);
            }
            b.Ball(new Vector3(0, 1.88f, 0.07f), new Vector3(0.24f, 0.11f, 0.23f), weed, 6, 3, 0.12f, 1);
            Limb(b, new Vector3(-0.42f, 1.5f, 0.28f), 152f, 62f, 0.06f, 0.04f, 1.05f, weed, 4);
            Eyes(glow, 0.09f, 1.72f, 0.31f, 0.04f, new Color(0.55f, 1f, 0.75f));
            return Finish(Root("Топляк", parent), b, glow, mats);
        }

        /// <summary>Мглистый пёс: низкий, четвероногий, сзади расплывается в туман.</summary>
        private static Transform MistHound(Transform parent, WorldMaterials mats, float rnd)
        {
            var b = new LowPolyBuilder();
            var glow = new LowPolyBuilder();
            Color fur = Vary(new Color(0.36f, 0.38f, 0.46f), rnd, 0.3f);
            Color mist = new Color(0.62f, 0.66f, 0.74f);
            b.Ball(new Vector3(0, 0.72f, 0.22f), new Vector3(0.27f, 0.31f, 0.42f), fur, 7, 5, 0.06f, 2);
            b.Ball(new Vector3(0, 0.68f, -0.32f), new Vector3(0.21f, 0.23f, 0.42f), Vary(fur, 1f, 0.3f), 7, 4, 0.06f, 4);
            Limb(b, new Vector3(0, 0.80f, 0.45f), 48f, 0f, 0.19f, 0.14f, 0.36f, fur, 6);
            b.Ball(new Vector3(0, 1.06f, 0.80f), new Vector3(0.16f, 0.16f, 0.20f), fur, 6, 4);
            Limb(b, new Vector3(0, 1.02f, 0.90f), 98f, 0f, 0.11f, 0.05f, 0.34f, Vary(fur, 0f, 0.3f), 5);
            for (int side = -1; side <= 1; side += 2)
            {
                b.Cone(new Vector3(side * 0.09f, 1.16f, 0.74f), 0.05f, 0f, 0.24f, 4, fur);
                Limb(b, new Vector3(side * 0.16f, 0.66f, 0.40f), 176f, 0f, 0.10f, 0.05f, 0.66f, fur);
                Limb(b, new Vector3(side * 0.15f, 0.64f, -0.50f), 192f, 0f, 0.11f, 0.05f, 0.65f, fur);
            }
            for (int i = 0; i < 5; i++) Limb(b, new Vector3(0, 0.92f - 0.03f * i, 0.42f - 0.24f * i), -48f, (i % 2 == 0 ? 14f : -14f), 0.09f, 0f, 0.42f, mist, 4);
            Limb(b, new Vector3(0, 0.76f, -0.68f), -68f, 0f, 0.10f, 0f, 0.80f, mist, 5);
            Limb(b, new Vector3(0, 0.72f, -0.66f), -92f, 16f, 0.08f, 0f, 0.55f, mist, 4);
            Eyes(glow, 0.08f, 1.10f, 0.97f, 0.035f, new Color(0.70f, 0.90f, 1f));
            return Finish(Root("Мглистый пёс", parent), b, glow, mats);
        }

        /// <summary>Каменный страж: валуны, сложенные в грузную фигуру, между ними синий свет.</summary>
        private static Transform StoneGuard(Transform parent, WorldMaterials mats, float rnd)
        {
            var b = new LowPolyBuilder();
            var glow = new LowPolyBuilder();
            Color stone = Vary(new Color(0.52f, 0.53f, 0.56f), rnd, 0.3f);
            Color moss = new Color(0.36f, 0.41f, 0.30f);
            var light = new Color(0.45f, 0.85f, 0.95f);
            for (int side = -1; side <= 1; side += 2)
            {
                b.Box(new Vector3(side * 0.40f, 0.40f, 0f), new Vector3(0.52f, 0.85f, 0.60f), stone);
                b.Ball(new Vector3(side * 0.95f, 1.75f, 0f), new Vector3(0.44f, 0.40f, 0.44f), Vary(stone, 0.8f, 0.2f), 6, 4, 0.12f, 3);
                Limb(b, new Vector3(side * 1.02f, 1.65f, 0.06f), 164f, side * 40f, 0.24f, 0.30f, 0.95f, stone, 6);
                b.Ball(new Vector3(side * 1.14f, 0.62f, 0.26f), new Vector3(0.40f, 0.36f, 0.40f), Vary(stone, 0.2f, 0.2f), 6, 4, 0.12f, 5);
            }
            b.Ball(new Vector3(0, 1.45f, 0f), new Vector3(0.88f, 0.80f, 0.66f), stone, 7, 5, 0.12f, 7);
            b.Ball(new Vector3(0, 2.02f, -0.12f), new Vector3(0.72f, 0.24f, 0.52f), moss, 7, 3, 0.10f, 2);
            b.Box(new Vector3(0, 2.32f, 0.10f), new Vector3(0.56f, 0.48f, 0.52f), Vary(stone, 0.6f, 0.2f));
            Eyes(glow, 0.13f, 2.36f, 0.37f, 0.06f, light);
            glow.Box(new Vector3(0, 1.45f, 0.65f), new Vector3(0.09f, 0.55f, 0.06f), light);
            return Finish(Root("Каменный страж", parent), b, glow, mats);
        }

        /// <summary>Хозяин места: старик-гора в снежной накидке, рога из камня, борода инеем.</summary>
        private static Transform SpiritMaster(Transform parent, WorldMaterials mats)
        {
            var b = new LowPolyBuilder();
            var glow = new LowPolyBuilder();
            var stone = new Color(0.44f, 0.46f, 0.52f);
            var snow = new Color(0.88f, 0.91f, 0.95f);
            var light = new Color(0.50f, 0.88f, 1f);
            b.Cone(new Vector3(0, -0.2f, 0), 1.65f, 0.85f, 3.0f, 8, stone);
            b.Ball(new Vector3(0, 2.95f, 0), new Vector3(1.35f, 0.72f, 0.95f), snow, 8, 4, 0.10f, 6);
            b.Cone(new Vector3(0, 0.9f, -0.35f), 1.55f, 1.05f, 2.0f, 7, snow);
            for (int side = -1; side <= 1; side += 2)
            {
                Limb(b, new Vector3(side * 1.15f, 2.85f, 0.10f), 150f, side * 24f, 0.34f, 0.24f, 1.75f, stone, 6);
                b.Ball(new Vector3(side * 1.48f, 1.32f, 0.88f), new Vector3(0.34f, 0.30f, 0.34f), stone, 6, 4, 0.12f, 9);
                // Рога: ствол и два отростка
                Limb(b, new Vector3(side * 0.34f, 4.35f, 0f), 42f, side * 90f, 0.15f, 0.10f, 1.05f, stone, 5);
                Limb(b, new Vector3(side * 1.02f, 5.10f, 0f), 10f, side * 90f, 0.10f, 0.02f, 1.05f, stone, 5);
                Limb(b, new Vector3(side * 0.80f, 4.86f, 0f), 30f, side * 20f, 0.08f, 0.02f, 0.75f, stone, 4);
            }
            b.Ball(new Vector3(0, 3.95f, 0.15f), new Vector3(0.58f, 0.66f, 0.56f), stone, 7, 5, 0.06f, 3);
            Limb(b, new Vector3(0, 3.75f, 0.50f), 170f, 0f, 0.42f, 0.04f, 1.6f, snow, 6); // борода
            b.Box(new Vector3(0, 4.18f, 0.60f), new Vector3(0.82f, 0.13f, 0.20f), snow);
            Eyes(glow, 0.21f, 4.03f, 0.68f, 0.08f, light);
            return Finish(Root("Хозяин места", parent), b, glow, mats);
        }

        /// <summary>Старая волчица лежит, голова поднята.</summary>
        public static Transform SheWolf(Transform parent, WorldMaterials mats)
        {
            var b = new LowPolyBuilder();
            var glow = new LowPolyBuilder();
            var fur = new Color(0.56f, 0.56f, 0.58f);
            var pale = new Color(0.78f, 0.77f, 0.75f);
            b.Ball(new Vector3(0, 0.36f, -0.15f), new Vector3(0.34f, 0.34f, 0.78f), fur, 7, 5, 0.06f, 2);
            b.Ball(new Vector3(0, 0.48f, 0.42f), new Vector3(0.30f, 0.32f, 0.34f), pale, 7, 4, 0.06f, 4);
            Limb(b, new Vector3(0, 0.55f, 0.45f), 28f, 0f, 0.21f, 0.16f, 0.45f, fur, 6);
            b.Ball(new Vector3(0, 1.02f, 0.72f), new Vector3(0.19f, 0.17f, 0.22f), fur, 6, 4);
            Limb(b, new Vector3(0, 0.98f, 0.84f), 98f, 0f, 0.11f, 0.05f, 0.30f, pale, 5);
            for (int side = -1; side <= 1; side += 2)
            {
                Limb(b, new Vector3(side * 0.12f, 1.12f, 0.66f), -12f, 0f, 0.07f, 0f, side > 0 ? 0.24f : 0.13f, fur, 4); // одно ухо рваное
                Limb(b, new Vector3(side * 0.18f, 0.12f, 0.50f), 90f, 0f, 0.09f, 0.07f, 0.62f, pale, 5);
                b.Ball(new Vector3(side * 0.30f, 0.24f, -0.55f), new Vector3(0.18f, 0.24f, 0.30f), fur, 6, 4);
            }
            Limb(b, new Vector3(0, 0.22f, -0.85f), -98f, 30f, 0.13f, 0.03f, 0.75f, fur, 5);
            Eyes(glow, 0.08f, 1.06f, 0.91f, 0.025f, new Color(0.95f, 0.80f, 0.35f));
            return Finish(Root("Старая волчица", parent), b, glow, mats);
        }

        /// <summary>Многоглав: дух озера, пять шей из грузного тела, в боках железо, которым его ломали.</summary>
        private static Transform Manyhead(Transform parent, WorldMaterials mats)
        {
            var b = new LowPolyBuilder();
            var glow = new LowPolyBuilder();
            var hide = new Color(0.16f, 0.29f, 0.34f);
            var belly = new Color(0.36f, 0.50f, 0.50f);
            var iron = new Color(0.30f, 0.30f, 0.33f);
            var light = new Color(0.55f, 0.95f, 1f);
            b.Ball(new Vector3(0, 1.0f, -0.4f), new Vector3(1.45f, 1.15f, 1.75f), hide, 9, 6, 0.06f, 3);
            b.Ball(new Vector3(0, 0.75f, 0.55f), new Vector3(1.10f, 0.80f, 0.95f), belly, 8, 5, 0.05f, 5);
            for (int side = -1; side <= 1; side += 2)
            {
                Limb(b, new Vector3(side * 1.0f, 0.75f, 0.55f), 140f, side * 40f, 0.38f, 0.24f, 1.05f, hide, 6);
                Limb(b, new Vector3(side * 1.05f, 0.75f, -1.1f), 140f, side * 130f, 0.40f, 0.24f, 1.05f, hide, 6);
                b.Transform = Matrix4x4.TRS(new Vector3(side * 1.28f, 1.35f, -0.4f), Quaternion.Euler(0f, 0f, side * -28f), Vector3.one);
                b.Box(Vector3.zero, new Vector3(0.10f, 0.9f, 0.14f), iron);
                b.Transform = Matrix4x4.identity;
            }
            Limb(b, new Vector3(0, 0.8f, -1.8f), -104f, 0f, 0.55f, 0.05f, 2.6f, hide, 6);
            for (int i = 0; i < 5; i++) b.Cone(new Vector3(0, 1.95f - 0.12f * i, -0.2f - 0.42f * i), 0.20f, 0f, 0.6f, 4, belly);
            float[] yaw = { -64f, -32f, 0f, 32f, 64f };
            float[] rise = { 2.0f, 2.6f, 3.1f, 2.7f, 2.1f };
            for (int i = 0; i < 5; i++)
            {
                Vector3 dir = Quaternion.Euler(0f, yaw[i], 0f) * Vector3.forward;
                Vector3 root = new Vector3(0, 1.45f, 0.2f) + dir * 0.55f;
                Limb(b, root, 34f, yaw[i], 0.36f, 0.27f, rise[i] * 0.52f, hide, 6);
                Vector3 bend = root + (dir * Mathf.Sin(34f * Mathf.Deg2Rad) + Vector3.up * Mathf.Cos(34f * Mathf.Deg2Rad)) * rise[i] * 0.50f;
                Limb(b, bend, 6f, yaw[i], 0.28f, 0.20f, rise[i] * 0.45f, hide, 6);
                Vector3 head = bend + Vector3.up * rise[i] * 0.45f + dir * 0.12f;
                Matrix4x4 at = Matrix4x4.TRS(head, Quaternion.Euler(14f, yaw[i], 0f), Vector3.one);
                b.Transform = at;
                b.Ball(new Vector3(0, 0.05f, 0.1f), new Vector3(0.30f, 0.26f, 0.38f), hide, 7, 4);
                Limb(b, new Vector3(0, 0.08f, 0.32f), 90f, 0f, 0.22f, 0.12f, 0.55f, hide, 6);
                Limb(b, new Vector3(0, -0.10f, 0.30f), 106f, 0f, 0.17f, 0.08f, 0.48f, belly, 5);
                for (int side = -1; side <= 1; side += 2) Limb(b, new Vector3(side * 0.15f, 0.24f, -0.08f), -40f, side * -20f, 0.07f, 0f, 0.48f, belly, 4);
                if (i != 2) b.Cone(new Vector3(0, -0.52f, 0.0f), 0.31f, 0.31f, 0.13f, 7, iron); // обрывок ошейника
                b.Transform = Matrix4x4.identity;
                glow.Transform = at;
                Eyes(glow, 0.20f, 0.15f, 0.36f, 0.06f, light);
                glow.Transform = Matrix4x4.identity;
            }
            return Finish(Root("Многоглав", parent), b, glow, mats);
        }

        /// <summary>Охотник Унари: меховая шапка, накидка из шкуры, лук за спиной.</summary>
        public static Transform Hunter(Transform parent, WorldMaterials mats)
        {
            var b = new LowPolyBuilder();
            var coat = new Color(0.36f, 0.30f, 0.20f);
            var fur = new Color(0.58f, 0.46f, 0.32f);
            var wood = new Color(0.42f, 0.27f, 0.15f);
            b.Cone(Vector3.zero, 0.36f, 0.25f, 1.0f, 7, coat);
            b.Cone(new Vector3(0, 0.95f, 0), 0.25f, 0.31f, 0.5f, 7, coat);
            b.Cone(new Vector3(0, 1.22f, 0), 0.42f, 0.17f, 0.32f, 8, fur);
            b.Ball(new Vector3(0, 1.66f, 0.03f), new Vector3(0.16f, 0.19f, 0.17f), new Color(0.80f, 0.60f, 0.45f), 7, 4);
            b.Cone(new Vector3(0, 1.72f, 0), 0.23f, 0.21f, 0.12f, 8, fur);
            b.Cone(new Vector3(0, 1.82f, 0), 0.20f, 0.04f, 0.22f, 7, new Color(0.24f, 0.34f, 0.42f));
            for (int side = -1; side <= 1; side += 2)
            {
                Limb(b, new Vector3(side * 0.30f, 1.38f, 0), 160f, side * 60f, 0.085f, 0.06f, 0.62f, coat);
                Limb(b, new Vector3(0, 1.15f, -0.34f), side > 0 ? 24f : 156f, 90f, 0.035f, 0.025f, 0.55f, wood, 4); // лук за спиной
                Limb(b, new Vector3(0.22f, 1.15f + side * 0.50f, -0.34f), side > 0 ? -14f : 194f, 90f, 0.025f, 0.012f, 0.38f, wood, 4);
            }
            return Finish(Root("Охотник", parent), b, new LowPolyBuilder(), mats);
        }

        /// <summary>Пленный: простая одежда, голова опущена, руки связаны впереди.</summary>
        public static Transform Captive(Transform parent, WorldMaterials mats, float rnd)
        {
            var b = new LowPolyBuilder();
            Color cloth = Color.Lerp(new Color(0.46f, 0.38f, 0.28f), new Color(0.34f, 0.40f, 0.46f), rnd);
            var skin = new Color(0.80f, 0.60f, 0.45f);
            b.Cone(Vector3.zero, 0.34f, 0.22f, 0.95f, 7, cloth);
            b.Cone(new Vector3(0, 0.88f, 0), 0.22f, 0.29f, 0.48f, 7, Vary(cloth, 1f, 0.25f));
            b.Ball(new Vector3(0, 1.50f, 0.08f), new Vector3(0.15f, 0.18f, 0.16f), skin, 7, 4);
            b.Ball(new Vector3(0, 1.57f, 0.03f), new Vector3(0.17f, 0.15f, 0.18f), Color.Lerp(new Color(0.12f, 0.09f, 0.08f), new Color(0.62f, 0.60f, 0.58f), rnd > 0.8f ? 1f : 0f), 6, 4);
            for (int side = -1; side <= 1; side += 2) Limb(b, new Vector3(side * 0.27f, 1.30f, 0.02f), 142f, side * -34f, 0.07f, 0.05f, 0.52f, cloth);
            b.Box(new Vector3(0, 0.90f, 0.36f), new Vector3(0.20f, 0.10f, 0.12f), new Color(0.74f, 0.64f, 0.42f));
            return Finish(Root("Пленный", parent), b, new LowPolyBuilder(), mats);
        }

        private enum Gear { Shield, Medic, Rider, Warden }

        private static Transform Regul(string name, Transform parent, WorldMaterials mats, float rnd, Gear gear)
        {
            var b = new LowPolyBuilder();
            var glow = new LowPolyBuilder();
            Color steel = Vary(Steel, rnd, 0.2f);
            Color cloth = gear == Gear.Medic ? new Color(0.82f, 0.79f, 0.72f)
                        : gear == Gear.Shield ? new Color(0.20f, 0.22f, 0.28f) : gear == Gear.Warden ? new Color(0.11f, 0.10f, 0.11f) : Cloak;
            if (gear == Gear.Shield) steel = Vary(new Color(0.40f, 0.44f, 0.52f), rnd, 0.15f); // латники в воронёной стали
            float wide = gear == Gear.Shield ? 1.22f : 1f;
            for (int side = -1; side <= 1; side += 2)
            {
                if (gear == Gear.Rider) // ноги вдоль боков коня, стопы в стременах
                {
                    Limb(b, new Vector3(side * 0.16f, 0.66f, 0.02f), 139f, side * 26f, 0.12f, 0.10f, 0.42f, Dark, 6);
                    Limb(b, new Vector3(side * 0.28f, 0.36f, 0.27f), 150f, side * 165f, 0.10f, 0.08f, 0.39f, Dark, 6);
                    b.Box(new Vector3(side * 0.338f, -0.03f, 0.20f), new Vector3(0.13f, 0.10f, 0.28f), Dark);
                }
                else
                {
                    b.Cone(new Vector3(side * 0.13f * wide, 0f, 0f), 0.09f * wide, 0.12f * wide, 0.85f, 6, gear == Gear.Shield ? steel : Dark);
                    b.Box(new Vector3(side * 0.13f * wide, 0.05f, 0.06f), new Vector3(0.15f, 0.10f, 0.30f), Dark);
                }
                b.Ball(new Vector3(side * 0.31f * wide, 1.42f, 0f), new Vector3(0.15f, 0.13f, 0.16f) * wide, steel, 6, 4);
                Limb(b, new Vector3(side * 0.34f * wide, 1.40f, 0.02f), gear == Gear.Medic ? 155f : 135f, side * -8f, 0.08f * wide, 0.06f * wide, 0.58f, Dark, 6);
            }
            b.Cone(new Vector3(0, 0.62f, 0), 0.30f * wide, 0.20f * wide, 0.32f, 8, gear == Gear.Medic ? cloth : Dark);
            b.Cone(new Vector3(0, 0.88f, 0), 0.20f * wide, 0.29f * wide, 0.58f, 8, gear == Gear.Medic ? cloth : steel);
            b.Cone(new Vector3(0, 0.90f, -0.16f), 0.30f * wide, 0.20f, 0.58f, 7, cloth);
            if (gear != Gear.Rider) b.Cone(new Vector3(0, 0.30f, -0.22f), 0.36f * wide, 0.30f * wide, 0.62f, 7, cloth);
            b.Cone(new Vector3(0, 1.48f, 0), 0.15f, 0.17f, 0.26f, 8, steel);
            b.Cone(new Vector3(0, 1.74f, 0), 0.17f, 0.03f, 0.16f, 8, steel);
            glow.Box(new Vector3(0, 1.63f, 0.165f), new Vector3(0.17f, 0.025f, 0.02f), new Color(0.85f, 0.88f, 0.95f));

            switch (gear)
            {
                case Gear.Shield: // щит от земли до подбородка
                    b.Box(new Vector3(-0.12f, 0.80f, 0.50f), new Vector3(0.86f, 1.40f, 0.09f), new Color(0.24f, 0.27f, 0.34f));
                    b.Box(new Vector3(-0.12f, 0.80f, 0.56f), new Vector3(0.20f, 1.40f, 0.05f), Cloak);
                    b.Box(new Vector3(-0.12f, 1.48f, 0.53f), new Vector3(0.92f, 0.09f, 0.11f), steel);
                    b.Box(new Vector3(-0.12f, 0.12f, 0.53f), new Vector3(0.92f, 0.09f, 0.11f), steel);
                    b.Ball(new Vector3(-0.12f, 0.86f, 0.58f), new Vector3(0.17f, 0.17f, 0.09f), steel, 7, 4);
                    Limb(b, new Vector3(0.46f, 0.98f, 0.30f), 62f, 0f, 0.05f, 0.03f, 0.75f, steel, 4);
                    break;
                case Gear.Medic: // сумка на ремне и склянка в руке
                    b.Box(new Vector3(0.34f, 0.78f, 0.06f), new Vector3(0.20f, 0.30f, 0.36f), new Color(0.42f, 0.29f, 0.18f));
                    b.Box(new Vector3(0.45f, 0.84f, 0.06f), new Vector3(0.03f, 0.10f, 0.12f), Cloak);
                    b.Transform = Matrix4x4.TRS(new Vector3(0, 1.17f, 0.24f), Quaternion.Euler(0f, 0f, 42f), Vector3.one);
                    b.Box(Vector3.zero, new Vector3(0.07f, 0.80f, 0.04f), new Color(0.42f, 0.29f, 0.18f));
                    b.Transform = Matrix4x4.identity;
                    glow.Cone(new Vector3(-0.36f, 0.88f, 0.32f), 0.07f, 0.04f, 0.18f, 6, new Color(0.55f, 0.95f, 0.70f));
                    break;
                case Gear.Warden: // кнут в руке, фонарь на поясе, перо на шлеме
                    Limb(b, new Vector3(0.40f, 0.98f, 0.36f), 40f, 0f, 0.04f, 0.035f, 0.42f, Wood, 5);
                    Limb(b, new Vector3(0.40f, 1.29f, 0.62f), 108f, 12f, 0.030f, 0.022f, 0.75f, Dark, 4);
                    Limb(b, new Vector3(0.55f, 1.07f, 1.30f), 150f, 30f, 0.022f, 0.008f, 0.95f, Dark, 4);
                    for (int i = 0; i < 3; i++) Limb(b, new Vector3(0, 1.84f, 0.04f - 0.05f * i), -18f - 26f * i, 0f, 0.08f, 0.01f, 0.72f, Cloak, 6); // высокий красный гребень
                    b.Box(new Vector3(-0.34f, 0.80f, 0.12f), new Vector3(0.18f, 0.05f, 0.18f), Dark);
                    glow.Box(new Vector3(-0.34f, 0.68f, 0.12f), new Vector3(0.13f, 0.18f, 0.13f), new Color(1f, 0.72f, 0.30f));
                    break;
                case Gear.Rider:
                    Limb(b, new Vector3(0.42f, 0.72f, -0.55f), 66f, 0f, 0.03f, 0.025f, 2.9f, Wood);
                    Limb(b, new Vector3(0.42f, 1.90f, 2.10f), 66f, 0f, 0.07f, 0f, 0.34f, steel, 4);
                    b.Ball(new Vector3(-0.42f, 1.02f, 0.26f), new Vector3(0.26f, 0.28f, 0.07f), Cloak, 8, 4);
                    break;
            }
            return Finish(Root(name, parent), b, glow, mats);
        }

        /// <summary>Конник Регулов: тот же конь, что у героев, и всадник с длинным копьём.</summary>
        private static Transform RegulRider(Transform parent, WorldMaterials mats, float rnd)
        {
            Transform root = Root("Конник Регулов", parent);
            RiderFigure horse = WorldModels.Horse(root, mats);
            Transform rider = Regul("Всадник", horse.Saddle, mats, rnd, Gear.Rider);
            rider.localPosition = new Vector3(0f, -0.60f, 0f);
            return root;
        }
    }
}
