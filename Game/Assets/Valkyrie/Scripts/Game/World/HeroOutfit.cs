using System.Collections.Generic;
using UnityEngine;
using Valkyrie.Core.Data;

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
            f.Weapon = null;
        }

        /// <summary>
        /// Лёгкий походный доспех: нагрудник поверх рубахи, наплечник, наручи, пояс,
        /// короткая юбка поверх штанов, высокие сапоги, накидка и оружие. Цвета задаёт HeroLook.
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

            SetWeapon(f, mats, look.Weapon);
        }

        /// <summary>Сменить оружие, не трогая одежду. Остаётся за спиной, пока не вызван DrawWeapon(true).</summary>
        public static void SetWeapon(HeroFigure f, WorldMaterials mats, WeaponKind kind)
        {
            if (f.Weapon != null) Object.Destroy(f.Weapon.gameObject);
            f.WeaponKind = kind;
            f.Weapon = HeroFigure.Bone("Оружие", f.Torso, Vector3.zero);
            List<GameObject> parts;
            if (Worn.TryGetValue(f, out parts)) parts.Add(f.Weapon.gameObject);
            var b = new LowPolyBuilder();
            switch (kind)
            {
                case WeaponKind.Sword: BuildSword(b); break;
                case WeaponKind.Axe: BuildAxe(b); break;
                case WeaponKind.Bow: BuildBow(b); break;
                case WeaponKind.Staff: BuildStaff(b); break;
                default: BuildSpear(b); break;
            }
            b.ToObject("Модель", f.Weapon, mats.Lit);
            f.DrawWeapon(false);
        }

        // Оружие строится вдоль +Y, место хвата в нуле. Лук — исключение: плечи вдоль Y, тетива сзади (−Z)
        private static void BuildSword(LowPolyBuilder b)
        {
            b.Cone(new Vector3(0, -0.09f, 0), 0.016f, 0.016f, 0.18f, 6, DarkLeather);
            b.Ball(new Vector3(0, -0.105f, 0), new Vector3(0.026f, 0.026f, 0.026f), Brass, 6, 4);
            b.Box(new Vector3(0, 0.10f, 0), new Vector3(0.035f, 0.025f, 0.17f), Brass);
            b.Transform = Matrix4x4.TRS(new Vector3(0, 0.11f, 0), Quaternion.identity, new Vector3(0.3f, 1f, 1f));
            b.Cone(Vector3.zero, 0.036f, 0.030f, 0.62f, 4, Steel);
            b.Cone(new Vector3(0, 0.62f, 0), 0.030f, 0f, 0.13f, 4, Steel);
            b.Transform = Matrix4x4.identity;
        }

        private static void BuildAxe(LowPolyBuilder b)
        {
            b.Cone(new Vector3(0, -0.28f, 0), 0.018f, 0.016f, 1.05f, 6, Wood);
            b.Cone(new Vector3(0, -0.10f, 0), 0.021f, 0.021f, 0.20f, 6, DarkLeather);
            b.Box(new Vector3(0, 0.66f, 0), new Vector3(0.045f, 0.12f, 0.07f), Steel);
            // Лезвие расширяется к кромке, она смотрит вниз по ходу удара
            Vector3 a = new Vector3(0, 0.71f, 0.03f), c = new Vector3(0, 0.61f, 0.03f), d = new Vector3(0, 0.80f, 0.23f), e = new Vector3(0, 0.50f, 0.23f);
            Vector3 thick = new Vector3(0.012f, 0, 0);
            b.Triangle(a + thick, d, c + thick, Steel); b.Triangle(c + thick, d, e, Steel);
            b.Triangle(a - thick, c - thick, d, Steel); b.Triangle(c - thick, e, d, Steel);
        }

        private static void BuildBow(LowPolyBuilder b)
        {
            const int n = 10;
            Vector3 before = Vector3.zero;
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n * 2f - 1f;
                var p = new Vector3(0, t * 0.60f, 0.05f - 0.24f * t * t + (Mathf.Abs(t) > 0.85f ? 0.05f : 0f)); // концы загнуты вперёд
                if (i > 0) Rod(b, before, p, 0.017f - 0.007f * Mathf.Abs(t), Mathf.Abs(t) < 0.15f ? DarkLeather : Wood);
                before = p;
            }
            Rod(b, new Vector3(0, -0.60f, -0.14f), new Vector3(0, 0.60f, -0.14f), 0.003f, new Color(0.88f, 0.86f, 0.78f));
        }

        private static void BuildStaff(LowPolyBuilder b)
        {
            b.Cone(new Vector3(0, -0.80f, 0), 0.017f, 0.019f, 1.55f, 6, Wood);
            b.Cone(new Vector3(0, 0.70f, 0), 0.026f, 0.034f, 0.07f, 6, Brass);
            b.Ball(new Vector3(0, 0.83f, 0), new Vector3(0.055f, 0.075f, 0.055f), new Color(0.40f, 0.78f, 0.92f), 7, 5);
        }

        /// <summary>Тонкий стержень между двумя точками.</summary>
        private static void Rod(LowPolyBuilder b, Vector3 from, Vector3 to, float radius, Color color)
        {
            b.Transform = Matrix4x4.TRS(from, Quaternion.FromToRotation(Vector3.up, to - from), Vector3.one);
            b.Cone(Vector3.zero, radius, radius, (to - from).magnitude, 5, color);
            b.Transform = Matrix4x4.identity;
        }

        private static void BuildSpear(LowPolyBuilder b)
        {
            b.Cone(new Vector3(0, -0.85f, 0), 0.015f, 0.014f, 1.7f, 6, Wood);
            b.Cone(new Vector3(0, 0.80f, 0), 0.022f, 0.022f, 0.08f, 6, Brass);
            b.Transform = Matrix4x4.TRS(new Vector3(0, 0.87f, 0), Quaternion.identity, new Vector3(1f, 1f, 0.35f));
            b.Cone(Vector3.zero, 0.024f, 0.046f, 0.07f, 4, Steel);
            b.Cone(new Vector3(0, 0.07f, 0), 0.046f, 0f, 0.20f, 4, Steel);
            b.Transform = Matrix4x4.identity;
            b.Cone(new Vector3(0, 0.70f, 0), 0.040f, 0.018f, 0.10f, 6, new Color(0.68f, 0.22f, 0.17f));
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
