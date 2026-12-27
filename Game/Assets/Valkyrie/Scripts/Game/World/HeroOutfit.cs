using System.Collections.Generic;
using UnityEngine;
using Valkyrie.Core.Crafting;

namespace Valkyrie.Game.World
{
    /// <summary>
    /// Одежда и доспехи героини. Каждый наряд — одна функция, которая навешивает детали на кости HeroFigure.
    /// Новый доспех: ещё одна такая функция, тело и управление менять не нужно.
    /// </summary>
    public static class HeroOutfit
    {
        private static readonly Color DarkLeather = new Color(0.27f, 0.18f, 0.13f);
        private static readonly Color Steel = new Color(0.66f, 0.69f, 0.73f);
        private static readonly Color Brass = new Color(0.84f, 0.65f, 0.28f);
        private static readonly Color Trousers = new Color(0.33f, 0.31f, 0.30f);
        private static readonly Color Wood = new Color(0.46f, 0.34f, 0.23f);

        private static readonly Dictionary<HeroFigure, List<GameObject>> Worn = new Dictionary<HeroFigure, List<GameObject>>();

        /// <summary>Снять наряд (перед тем как надеть другой). Под ним остаётся закрытая поддёвка.</summary>
        public static void Remove(HeroFigure f)
        {
            List<GameObject> parts;
            if (Worn.TryGetValue(f, out parts))
                foreach (GameObject p in parts) if (p != null) Object.Destroy(p);
            Worn.Remove(f);
            f.Cape = null;
            f.Skirt = null;
        }

        /// <summary>
        /// Лёгкий походный доспех: нагрудник поверх рубахи, наплечник, наручи, пояс,
        /// короткая юбка поверх штанов, высокие сапоги, накидка. Цвета и оружие задаёт HeroLook.
        /// </summary>
        public static void LightArmor(HeroFigure f, WorldMaterials mats, HeroLook look = null)
        {
            if (look == null) look = new HeroLook();
            Color Leather = look.Armor, Cloth = look.Cloth, Red = look.Trim;
            Remove(f);
            foreach (HeroFigure old in new List<HeroFigure>(Worn.Keys)) if (old == null) Worn.Remove(old);
            var parts = new List<GameObject>();
            Worn[f] = parts;

            // Нагрудник, рубаха и ворот
            var b = new LowPolyBuilder();
            Oval(b, 0.72f);
            b.Cone(new Vector3(0, -0.01f, 0), 0.150f, 0.192f, 0.28f, 10, Leather);
            b.Cone(new Vector3(0, 0.27f, 0), 0.192f, 0.135f, 0.13f, 10, Leather);
            b.Cone(new Vector3(0, 0.385f, 0), 0.138f, 0.088f, 0.05f, 10, Cloth);
            b.Cone(new Vector3(0, 0.125f, 0), 0.177f, 0.183f, 0.035f, 10, DarkLeather);
            b.Transform = Matrix4x4.identity;
            for (int i = 0; i < 3; i++) // заклёпки
                b.Box(new Vector3(0, 0.05f + i * 0.09f, 0.128f + (i == 1 ? 0.006f : i == 2 ? 0.008f : -0.008f)), new Vector3(0.022f, 0.022f, 0.02f), Brass);
            b.Transform = Matrix4x4.TRS(new Vector3(0, 0.23f, 0), Quaternion.Euler(0, 0, 38f), Vector3.one); // перевязь
            b.Box(new Vector3(0, 0, 0.137f), new Vector3(0.40f, 0.036f, 0.014f), DarkLeather);
            b.Box(new Vector3(0, 0, -0.137f), new Vector3(0.40f, 0.036f, 0.014f), DarkLeather);
            Wear(b, "Нагрудник", f.Torso, mats.Lit, parts);

            // Пояс, юбка, поясная сумка
            b = new LowPolyBuilder();
            Oval(b, 0.78f);
            b.Cone(new Vector3(0, 0.05f, 0), 0.160f, 0.156f, 0.065f, 10, DarkLeather);
            b.Transform = Matrix4x4.identity;
            b.Box(new Vector3(0, 0.082f, 0.128f), new Vector3(0.065f, 0.055f, 0.02f), Brass);
            b.Box(new Vector3(-0.155f, 0.0f, 0.045f), new Vector3(0.06f, 0.10f, 0.10f), Leather);
            Wear(b, "Пояс", f.Hips, mats.Lit, parts);

            b = new LowPolyBuilder();
            const int folds = 14;
            for (int i = 0; i < folds; i++)
            {
                float a0 = i * Mathf.PI * 2f / folds, a1 = (i + 1) * Mathf.PI * 2f / folds;
                float r0 = i % 2 == 0 ? 0.235f : 0.262f, r1 = i % 2 == 0 ? 0.262f : 0.235f;
                Vector3 top0 = Ring(a0, 0.155f, 0.06f), top1 = Ring(a1, 0.155f, 0.06f);
                Vector3 low0 = Ring(a0, r0, -0.27f), low1 = Ring(a1, r1, -0.27f);
                Vector3 hem0 = Ring(a0, r0 + 0.006f, -0.305f), hem1 = Ring(a1, r1 + 0.006f, -0.305f);
                b.Triangle(top0, top1, low0, Cloth);
                b.Triangle(top1, low1, low0, Cloth);
                b.Triangle(low0, low1, hem0, Brass);
                b.Triangle(low1, hem1, hem0, Brass);
            }
            f.Skirt = HeroFigure.Bone("Юбка", f.Hips, Vector3.zero);
            f.Skirt.gameObject.SetActive(look.Female);
            parts.Add(f.Skirt.gameObject);
            b.ToObject("Ткань", f.Skirt, mats.Foliage);

            for (int side = 0; side < 2; side++)
            {
                // Штаны и высокие сапоги
                b = new LowPolyBuilder();
                b.Cone(new Vector3(0, -0.43f, 0), 0.064f, 0.092f, 0.45f, 8, Trousers);
                Wear(b, "Штанина", f.Thigh[side], mats.Lit, parts);
                b = new LowPolyBuilder();
                b.Ball(Vector3.zero, new Vector3(0.066f, 0.066f, 0.066f), Trousers, 7, 4);
                b.Cone(new Vector3(0, -0.42f, 0), 0.052f, 0.074f, 0.37f, 8, Leather);
                b.Cone(new Vector3(0, -0.08f, 0), 0.080f, 0.084f, 0.045f, 8, DarkLeather);
                b.Cone(new Vector3(0, -0.40f, 0), 0.058f, 0.058f, 0.03f, 8, DarkLeather);
                b.Box(new Vector3(0, -0.445f, 0.045f), new Vector3(0.09f, 0.075f, 0.24f), Leather);
                b.Box(new Vector3(0, -0.480f, 0.045f), new Vector3(0.098f, 0.02f, 0.25f), DarkLeather);
                b.Cone(new Vector3(0, -0.425f, 0.155f), 0.035f, 0.008f, 0.05f, 5, Leather); // загнутый нос
                Wear(b, "Сапог", f.Shin[side], mats.Lit, parts);
                // Наручи
                b = new LowPolyBuilder();
                b.Cone(new Vector3(0, -0.225f, 0), 0.040f, 0.052f, 0.165f, 8, Leather);
                b.Cone(new Vector3(0, -0.215f, 0), 0.044f, 0.045f, 0.02f, 8, Brass);
                b.Cone(new Vector3(0, -0.085f, 0), 0.054f, 0.055f, 0.02f, 8, Brass);
                Wear(b, "Наруч", f.Forearm[side], mats.Lit, parts);
            }

            // Рукава рубахи и стальной наплечник на левом плече
            b = new LowPolyBuilder();
            b.Cone(new Vector3(0, -0.10f, 0), 0.066f, 0.070f, 0.13f, 8, Cloth);
            Wear(b, "Рукав", f.UpperArm[1], mats.Lit, parts);
            b = new LowPolyBuilder();
            b.Cone(new Vector3(0, -0.10f, 0), 0.066f, 0.070f, 0.13f, 8, Cloth);
            b.Transform = Matrix4x4.Rotate(Quaternion.Euler(0, 0, -16f));
            b.Cone(new Vector3(-0.012f, -0.035f, 0), 0.108f, 0.060f, 0.10f, 8, Steel);
            b.Cone(new Vector3(-0.012f, -0.085f, 0), 0.104f, 0.092f, 0.055f, 8, new Color(0.56f, 0.59f, 0.63f));
            b.Cone(new Vector3(-0.012f, -0.095f, 0), 0.108f, 0.108f, 0.014f, 8, Brass);
            Wear(b, "Наплечник", f.UpperArm[0], mats.Lit, parts);

            // Налобная лента
            b = new LowPolyBuilder();
            Oval(b, 1.08f);
            b.Cone(new Vector3(0, 0.188f, 0), 0.106f, 0.104f, 0.022f, 10, Red);
            b.Transform = Matrix4x4.identity;
            b.Box(new Vector3(0, 0.199f, 0.112f), new Vector3(0.026f, 0.026f, 0.012f), Brass);
            Wear(b, "Лента", f.Head, mats.Lit, parts);

            // Короткая накидка
            f.Cape = HeroFigure.Bone("Накидка", f.Torso, new Vector3(0f, 0.38f, -0.115f));
            parts.Add(f.Cape.gameObject);
            b = new LowPolyBuilder();
            const int strips = 4;
            for (int i = 0; i < strips; i++)
            {
                float x0 = Mathf.Lerp(-0.15f, 0.15f, i / (float)strips), x1 = Mathf.Lerp(-0.15f, 0.15f, (i + 1) / (float)strips);
                float z0 = i % 2 == 0 ? 0f : -0.025f, z1 = i % 2 == 0 ? -0.025f : 0f;
                Vector3 a = new Vector3(x0, 0, z0), c = new Vector3(x1, 0, z1);
                Vector3 d = new Vector3(x0 * 1.55f, -0.62f, z0 * 2f - 0.05f), e = new Vector3(x1 * 1.55f, -0.62f, z1 * 2f - 0.05f);
                b.Triangle(a, d, c, Red);
                b.Triangle(c, d, e, Red);
            }
            b.ToObject("Ткань", f.Cape, mats.Foliage);
            if (look.Weapon != null) Arm(f, mats, look.Weapon);
        }

        // ------------------------------------------------------------------
        // Оружие. Рукоять в начале координат, остриё или навершие вдоль +Y.
        // Лук — исключение: плечи вдоль Y, тетива сзади (−Z).
        // ------------------------------------------------------------------

        /// <summary>Дать оружие; прежнее исчезает. После этого вызовите DrawWeapon, если его нужно держать в руке.</summary>
        public static void Arm(HeroFigure f, WorldMaterials mats, WeaponDef weapon)
        {
            if (f.Weapon != null) Object.Destroy(f.Weapon.gameObject);
            f.Weapon = HeroFigure.Bone(weapon.Name, f.Torso, Vector3.zero);
            f.WeaponKind = weapon.Kind;
            var b = new LowPolyBuilder();
            var glow = new LowPolyBuilder();
            if (weapon.Kind == WeaponKind.Sword) Sword(b, glow, weapon.Tier);
            else if (weapon.Kind == WeaponKind.Staff) Staff(b, glow, weapon.Tier);
            else if (weapon.Kind == WeaponKind.Axe) Axe(b, glow, weapon.Tier);
            else if (weapon.Kind == WeaponKind.Bow) Bow(b, glow, weapon.Tier);
            else Spear(b, glow, weapon.Tier);
            b.ToObject("Модель", f.Weapon, mats.Lit);
            if (glow.VertexCount > 0) glow.ToObject("Свет", f.Weapon, mats.Glow, false);
            f.DrawWeapon(false);
        }

        private static readonly Color Bluestone = new Color(0.42f, 0.50f, 0.58f);
        private static readonly Color Dawn = new Color(1f, 0.80f, 0.45f);
        private static readonly Color Ice = new Color(0.50f, 0.86f, 1f);

        private static void Axe(LowPolyBuilder b, LowPolyBuilder glow, int tier)
        {
            Color blade = tier == 1 ? Bluestone : Steel;
            float k = 1f + 0.14f * tier;
            b.Cone(new Vector3(0, -0.28f, 0), 0.018f, 0.016f, 1.05f, 6, Wood);
            b.Cone(new Vector3(0, -0.10f, 0), 0.021f, 0.021f, 0.20f, 6, DarkLeather);
            b.Box(new Vector3(0, 0.66f, 0), new Vector3(0.045f, 0.12f * k, 0.07f), blade);
            // Лезвие расширяется к кромке, она смотрит вниз по ходу удара
            Vector3 a = new Vector3(0, 0.71f, 0.03f), c = new Vector3(0, 0.61f, 0.03f), d = new Vector3(0, 0.66f + 0.14f * k, 0.23f * k), e = new Vector3(0, 0.66f - 0.16f * k, 0.23f * k);
            Vector3 thick = new Vector3(0.012f, 0, 0);
            b.Triangle(a + thick, d, c + thick, blade); b.Triangle(c + thick, d, e, blade);
            b.Triangle(a - thick, c - thick, d, blade); b.Triangle(c - thick, e, d, blade);
            if (tier < 2) return;
            for (int side = -1; side <= 1; side += 2)
                glow.Box(new Vector3(side * 0.012f, 0.66f, 0.15f), new Vector3(0.006f, 0.16f, 0.016f), Dawn);
        }

        private static void Bow(LowPolyBuilder b, LowPolyBuilder glow, int tier)
        {
            float k = 1f + 0.08f * tier;
            Color limb = tier == 0 ? Wood : tier == 1 ? new Color(0.62f, 0.40f, 0.22f) : new Color(0.30f, 0.27f, 0.27f);
            const int n = 10;
            Vector3 before = Vector3.zero;
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n * 2f - 1f;
                var p = new Vector3(0, t * 0.60f * k, 0.05f - 0.24f * t * t + (Mathf.Abs(t) > 0.85f ? 0.05f : 0f)); // концы загнуты вперёд
                if (i > 0) Rod(b, before, p, 0.017f - 0.007f * Mathf.Abs(t), Mathf.Abs(t) < 0.15f ? DarkLeather : limb);
                before = p;
            }
            Rod(b, new Vector3(0, -0.60f * k, -0.14f), new Vector3(0, 0.60f * k, -0.14f), 0.003f, new Color(0.88f, 0.86f, 0.78f));
            if (tier < 2) return;
            for (int side = -1; side <= 1; side += 2) glow.Ball(new Vector3(0, side * 0.60f * k, -0.14f), new Vector3(0.02f, 0.035f, 0.02f), Ice, 5, 3);
        }

        /// <summary>Тонкий стержень между двумя точками.</summary>
        private static void Rod(LowPolyBuilder b, Vector3 from, Vector3 to, float radius, Color color)
        {
            b.Transform = Matrix4x4.TRS(from, Quaternion.FromToRotation(Vector3.up, to - from), Vector3.one);
            b.Cone(Vector3.zero, radius, radius, (to - from).magnitude, 5, color);
            b.Transform = Matrix4x4.identity;
        }

        private static void Spear(LowPolyBuilder b, LowPolyBuilder glow, int tier)
        {
            Color head = tier == 1 ? Bluestone : Steel;
            float k = 1f + 0.22f * tier;
            b.Cone(new Vector3(0, -0.85f, 0), 0.015f, 0.014f, 1.7f, 6, tier == 0 ? Wood : DarkLeather);
            b.Cone(new Vector3(0, 0.80f, 0), 0.022f, 0.022f, 0.08f, 6, Brass);
            b.Transform = Matrix4x4.TRS(new Vector3(0, 0.87f, 0), Quaternion.identity, new Vector3(k, k, 0.35f));
            b.Cone(Vector3.zero, 0.024f, 0.046f, 0.07f, 4, head);
            b.Cone(new Vector3(0, 0.07f, 0), 0.046f, 0f, 0.20f, 4, head);
            b.Transform = Matrix4x4.identity;
            b.Cone(new Vector3(0, 0.70f, 0), 0.040f, 0.018f, 0.10f, 6, new Color(0.68f, 0.22f, 0.17f));
            if (tier < 2) return;
            // Светлая жила по обе стороны острия
            for (int side = -1; side <= 1; side += 2)
                glow.Box(new Vector3(0, 0.99f, side * 0.017f), new Vector3(0.014f, 0.17f, 0.006f), Dawn);
        }

        private static void Sword(LowPolyBuilder b, LowPolyBuilder glow, int tier)
        {
            Color blade = tier == 1 ? Bluestone : Steel;
            float width = 0.052f + 0.012f * tier, length = 0.62f + 0.05f * tier;
            b.Cone(new Vector3(0, -0.10f, 0), 0.017f, 0.015f, 0.18f, 6, DarkLeather);
            b.Ball(new Vector3(0, -0.12f, 0), new Vector3(0.026f, 0.024f, 0.022f), Brass, 6, 4);
            b.Box(new Vector3(0, 0.09f, 0), new Vector3(0.17f + 0.02f * tier, 0.026f, 0.034f), Brass);
            // Клинок: сплющенный четырёхгранник с остриём
            b.Transform = Matrix4x4.TRS(new Vector3(0, 0.10f, 0), Quaternion.identity, new Vector3(1f, 1f, 0.24f));
            b.Cone(Vector3.zero, width * 0.92f, width, length, 4, blade);
            b.Cone(new Vector3(0, length, 0), width, 0f, 0.13f, 4, blade);
            b.Transform = Matrix4x4.identity;
            if (tier < 2) return;
            for (int side = -1; side <= 1; side += 2)
                glow.Box(new Vector3(0, 0.12f + length * 0.45f, side * 0.0175f), new Vector3(0.012f, length * 0.8f, 0.006f), Ice);
        }

        private static void Staff(LowPolyBuilder b, LowPolyBuilder glow, int tier)
        {
            b.Cone(new Vector3(0, -0.80f, 0), 0.016f, 0.021f, 1.5f, 6, tier == 2 ? new Color(0.30f, 0.27f, 0.27f) : Wood);
            b.Cone(new Vector3(0, 0.56f, 0), 0.028f, 0.030f, 0.10f, 6, Brass);
            int claws = 3 + tier;
            for (int i = 0; i < claws; i++) // ветви вокруг камня
            {
                b.Transform = Matrix4x4.TRS(new Vector3(0, 0.68f, 0), Quaternion.Euler(0, i * 360f / claws, 0) * Quaternion.Euler(24f, 0, 0), Vector3.one);
                b.Cone(Vector3.zero, 0.015f, 0.011f, 0.11f, 5, Wood);
                b.Transform *= Matrix4x4.TRS(new Vector3(0, 0.11f, 0), Quaternion.Euler(-48f, 0, 0), Vector3.one);
                b.Cone(Vector3.zero, 0.011f, 0.003f, 0.13f, 5, Wood);
            }
            b.Transform = Matrix4x4.identity;
            float r = 0.042f + 0.010f * tier;
            glow.Cone(new Vector3(0, 0.80f, 0), r, 0f, 0.13f, 5, Ice);
            glow.Transform = Matrix4x4.TRS(new Vector3(0, 0.80f, 0), Quaternion.Euler(180f, 0, 0), Vector3.one);
            glow.Cone(Vector3.zero, r, 0f, 0.08f, 5, Ice);
        }

        private static Vector3 Ring(float angle, float radius, float y)
        {
            return new Vector3(Mathf.Cos(angle) * radius, y, Mathf.Sin(angle) * radius * 0.82f);
        }

        private static void Oval(LowPolyBuilder b, float depth)
        {
            b.Transform = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(1f, 1f, depth));
        }

        private static void Wear(LowPolyBuilder b, string name, Transform bone, Material material, List<GameObject> parts)
        {
            parts.Add(b.ToObject(name, bone, material));
        }
    }
}
