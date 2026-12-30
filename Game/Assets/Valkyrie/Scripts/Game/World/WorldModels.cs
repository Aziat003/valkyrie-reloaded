using System.Collections.Generic;
using UnityEngine;
using Valkyrie.Core.Content;
using Valkyrie.Core.Crafting;
using Valkyrie.Core.World;

namespace Valkyrie.Game.World
{
    /// <summary>Материалы открытого мира. Шейдеры лежат в Resources, чтобы попадать в сборку.</summary>
    public class WorldMaterials
    {
        public readonly Material Lit;
        public readonly Material Forest;  // деревья: не заслоняют героя от камеры
        public readonly Material Foliage; // двусторонний: плащи, флажки, трава битвы
        public readonly Material Grass;   // трава мира: у самой камеры не торчит клиньями
        public readonly Material Glow;    // светится: огонь, глаза, метки
        public readonly Material Water;
        public readonly Material Mist;
        public readonly Material Sky;

        public WorldMaterials()
        {
            Lit = Make("WorldLit");
            Forest = Make("WorldLit");
            Forest.SetFloat("_SeeThrough", 1f);
            Foliage = Make("WorldLit");
            Foliage.SetFloat("_Cull", 0f);
            Grass = Make("WorldLit");
            Grass.SetFloat("_Cull", 0f);
            Grass.SetFloat("_SeeThrough", 1f);
            Glow = Make("WorldLit");
            Glow.SetFloat("_Glow", 1f);
            Glow.SetFloat("_Cull", 0f);
            Water = Make("Water");
            Mist = Make("Mist");
            Sky = Make("Sky");
        }

        private static Material Make(string shaderName)
        {
            var shader = Resources.Load<Shader>("ValkyrieShaders/" + shaderName);
            if (shader == null)
            {
                Debug.LogError("[Valkyrie] Не найден шейдер " + shaderName);
                shader = Shader.Find("Sprites/Default");
            }
            return new Material(shader) { name = "Valkyrie " + shaderName };
        }
    }

    /// <summary>
    /// Модели-заглушки из простых тел: деревья, юрты, всадник, нечисть.
    /// Когда появятся настоящие модели, меняется только этот файл.
    /// </summary>
    public static class WorldModels
    {
        private static readonly Color Bark = new Color(0.36f, 0.27f, 0.20f);
        private static readonly Color BirchBark = new Color(0.86f, 0.85f, 0.80f);
        private static readonly Color LarchA = new Color(0.72f, 0.56f, 0.22f);
        private static readonly Color LarchB = new Color(0.45f, 0.52f, 0.24f);
        private static readonly Color BirchLeaf = new Color(0.84f, 0.66f, 0.24f);
        private static readonly Color Stone = new Color(0.52f, 0.51f, 0.50f);
        private static readonly Color Wood = new Color(0.47f, 0.35f, 0.24f);
        private static readonly Color Felt = new Color(0.88f, 0.84f, 0.75f);
        private static readonly Color Red = new Color(0.66f, 0.22f, 0.17f);
        private static readonly Color Blue = new Color(0.20f, 0.36f, 0.58f);
        private static readonly Color RegulRed = new Color(0.60f, 0.15f, 0.16f);
        private static readonly Color Skin = new Color(0.80f, 0.60f, 0.45f);

        private static Color Vary(Color c, float rnd, float amount)
        {
            float k = 1f + (rnd - 0.5f) * amount;
            return new Color(c.r * k, c.g * k, c.b * k);
        }

        // ------------------------------------------------------------------
        // Природа: добавляется в общий меш участка
        // ------------------------------------------------------------------

        private static readonly Color Snow = new Color(0.72f, 0.76f, 0.82f);
        private static readonly Color GloomLeaf = new Color(0.22f, 0.27f, 0.24f);

        private static readonly Dictionary<PropKind, GameObject[]> ReadyProps = new Dictionary<PropKind, GameObject[]>();

        /// <summary>Наклон по земле под постройкой, не круче 12 градусов.</summary>
        private static Quaternion LieOnGround(StructureDef s, WorldMap map)
        {
            float r = 2.8f * s.Scale, x = s.Position.X, z = s.Position.Z;
            var up = new Vector3(map.GroundHeight(x - r, z) - map.GroundHeight(x + r, z), 2f * r, map.GroundHeight(x, z - r) - map.GroundHeight(x, z + r)).normalized;
            return Quaternion.RotateTowards(Quaternion.identity, Quaternion.FromToRotation(Vector3.up, up), 12f);
        }

        /// <summary>Готовые модели Resources/Models/World/&lt;Kind&gt;_1, _2 и дальше. Пустой список: рисуем из кода.</summary>
        private static GameObject[] Variants(PropKind kind)
        {
            GameObject[] found;
            if (ReadyProps.TryGetValue(kind, out found) && (found.Length == 0 || found[0] != null)) return found;
            var list = new List<GameObject>();
            for (GameObject g; (g = Resources.Load<GameObject>("Models/World/" + kind + "_" + (list.Count + 1))) != null;) list.Add(g);
            for (int i = 0; i < list.Count; i++) list[i] = Thrifty(list[i]);
            return ReadyProps[kind] = list.ToArray();
        }

        /// <summary>
        /// Заготовка дерева для леса из сотен штук. Тень бросает не сама подробная сетка, а следующая, более простая:
        /// в карте теней разницы не видно, а рисовать приходится в разы меньше.
        /// </summary>
        private static GameObject Thrifty(GameObject prefab)
        {
            var store = new GameObject("Заготовка " + prefab.name);
            store.SetActive(false); // внутри выключенного объекта заготовка не рисуется
            Object.DontDestroyOnLoad(store);
            GameObject go = Object.Instantiate(prefab, store.transform, false);
            go.name = prefab.name;
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
            {
                r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            }
            var group = go.GetComponentInChildren<LODGroup>(true);
            if (group == null) return go;
            LOD[] lods = group.GetLODs();
            var next = new Renderer[lods.Length][];
            for (int i = 0; i < lods.Length; i++) next[i] = lods[i].renderers;
            Vector3 k = group.transform.lossyScale;
            float size = group.size * Mathf.Max(k.x, Mathf.Max(k.y, k.z));
            float[] far = size > 3f ? new[] { 25f, 70f } : new[] { 15f, 45f }; // до скольки метров видна подробная модель и до скольки средняя
            for (int i = 0; i + 1 < lods.Length; i++)
            {
                var all = new List<Renderer>();
                foreach (Renderer r in next[i])
                {
                    if (r == null) continue;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    all.Add(r);
                }
                foreach (Renderer r in next[i + 1])
                {
                    var mesh = r != null ? r.GetComponent<MeshFilter>() : null;
                    if (mesh == null) continue;
                    var shadow = new GameObject("Тень", typeof(MeshFilter), typeof(MeshRenderer));
                    shadow.transform.SetParent(r.transform.parent, false);
                    shadow.transform.localPosition = r.transform.localPosition;
                    shadow.transform.localRotation = r.transform.localRotation;
                    shadow.transform.localScale = r.transform.localScale;
                    shadow.GetComponent<MeshFilter>().sharedMesh = mesh.sharedMesh;
                    var caster = shadow.GetComponent<MeshRenderer>();
                    caster.sharedMaterials = r.sharedMaterials;
                    caster.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
                    caster.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                    caster.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                    all.Add(caster);
                }
                lods[i].renderers = all.ToArray();
                // Порог считаем от метров: доля экрана зависит от роста модели, угла камеры и множителя из настроек проекта
                float share = size * 0.5f / (Mathf.Tan(55f * 0.5f * Mathf.Deg2Rad) * far[Mathf.Min(i, far.Length - 1)]) * GameSettings.ProjectDetail;
                lods[i].screenRelativeTransitionHeight = Mathf.Clamp(share, lods[lods.Length - 1].screenRelativeTransitionHeight + 0.001f * (lods.Length - i), 0.95f - 0.01f * i);
            }
            // Дальняя модель сама бросает ту же тень, что бросала за среднюю: на границе тень не пропадает
            if (lods.Length > 1)
                foreach (Renderer r in next[lods.Length - 1])
                    if (r != null) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            group.SetLODs(lods);
            return go;
        }

        /// <summary>Поставить готовое дерево или валун. false, если такой модели нет.</summary>
        public static bool AddReadyProp(Prop p, float y, Transform parent, bool gloomy, float snow)
        {
            GameObject[] variants = Variants(p.Kind);
            if (variants.Length == 0) return false;
            float rnd = Mathf.Repeat(p.Rotation * 0.137f, 1f);
            GameObject prefab = variants[Mathf.Min((int)(rnd * variants.Length), variants.Length - 1)];
            var go = Object.Instantiate(prefab, new Vector3(p.Position.X, y, p.Position.Z), Quaternion.Euler(0f, p.Rotation, 0f), parent);
            go.transform.localScale = prefab.transform.localScale * p.Scale;
            go.AddComponent<ReadyModel>();
            // Осень ещё не дошла до всех: одни деревья зеленее, другие золотые
            bool leafy = p.Kind == PropKind.Larch || p.Kind == PropKind.Birch;
            Color tint = leafy ? Color.Lerp(new Color(0.94f, 1.07f, 0.96f), new Color(1.05f, 1.02f, 0.98f), Mathf.Repeat(rnd * 11f, 1f)) : Color.white;
            tint = Vary(gloomy ? tint * new Color(0.62f, 0.68f, 0.68f) : tint, Mathf.Repeat(rnd * 7f, 1f), 0.25f);
            var block = new MaterialPropertyBlock();
            block.SetColor("_Color", tint);
            block.SetFloat("_Snow", snow);
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>()) r.SetPropertyBlock(block);
            return true;
        }

        public static void AddProp(LowPolyBuilder b, Prop p, float y, bool gloomy = false, float snow = 0f)
        {
            float rnd = Mathf.Repeat(p.Rotation * 0.137f, 1f);
            b.Transform = Matrix4x4.TRS(new Vector3(p.Position.X, y, p.Position.Z), Quaternion.Euler(0f, p.Rotation, 0f), Vector3.one * p.Scale);
            switch (p.Kind)
            {
                case PropKind.Larch:
                {
                    Color c = Vary(Color.Lerp(LarchB, LarchA, rnd), Mathf.Repeat(rnd * 7f, 1f), 0.25f);
                    if (gloomy) c = Color.Lerp(c, GloomLeaf, 0.65f);
                    c = Color.Lerp(c, Snow, 0.75f * snow);
                    b.Cone(new Vector3(0, -0.4f, 0), 0.26f, 0.12f, 3.4f, 7, Bark);
                    b.Sway = 0.35f;
                    b.SwayFrom = 1f;
                    for (int i = 0; i < 5; i++) // ярусы хвои: нижние темнее, в глубине кроны мало света
                    {
                        if (i == 3) b.Sway = 0.7f;
                        float wide = (1.7f - 0.3f * i) * (0.88f + 0.24f * Mathf.Repeat(rnd * 13f + i * 0.618f, 1f));
                        b.Cone(new Vector3(0, 1.5f + 1.1f * i, 0), wide, i == 4 ? 0f : wide * 0.18f, i == 4 ? 2.0f : 1.7f, 8, c * (0.68f + 0.09f * i), i * 0.7f);
                    }
                    break;
                }
                case PropKind.Birch:
                {
                    Color c = Vary(BirchLeaf, rnd, 0.35f);
                    if (gloomy) c = Color.Lerp(c, GloomLeaf, 0.45f);
                    c = Color.Lerp(c, Snow, 0.6f * snow);
                    b.Cone(new Vector3(0, -0.4f, 0), 0.17f, 0.09f, 4.6f, 7, BirchBark);
                    b.Box(new Vector3(0.02f, 1.1f, 0.12f), new Vector3(0.16f, 0.07f, 0.1f), Bark);
                    b.Box(new Vector3(-0.03f, 2.0f, 0.1f), new Vector3(0.14f, 0.06f, 0.1f), Bark);
                    b.Sway = 0.5f;
                    b.SwayFrom = 1f;
                    for (int i = 0; i < 6; i++) // крона из шести прядей, нижние темнее
                    {
                        float a = rnd * 6f + i * 2.1f, up = i * 0.42f, off = i == 5 ? 0.1f : 0.62f - 0.05f * i;
                        b.Ball(new Vector3(Mathf.Cos(a) * off, 3.1f + up, Mathf.Sin(a) * off), new Vector3(0.82f - 0.05f * i, 0.95f, 0.82f - 0.05f * i), c * (0.72f + 0.07f * i), 9, 6, 0.10f, i + (int)p.Rotation);
                    }
                    break;
                }
                case PropKind.DeadTree:
                    b.Cone(new Vector3(0, -0.4f, 0), 0.24f, 0.05f, 4.2f, 5, new Color(0.30f, 0.27f, 0.26f));
                    break;
                case PropKind.CharredTree:
                {
                    var coal = Vary(new Color(0.13f, 0.12f, 0.12f), rnd, 0.5f);
                    float height = 2.6f + 3.4f * rnd;
                    b.Cone(new Vector3(0, -0.4f, 0), 0.27f, 0.07f, height, 5, coal);
                    Matrix4x4 trunk = b.Transform;
                    for (int i = 0; i < 3; i++) // обгоревшие сучья
                    {
                        b.Transform = trunk * Matrix4x4.TRS(new Vector3(0, height * (0.38f + 0.17f * i), 0), Quaternion.Euler(52f, i * 130f + 40f * rnd, 0f), Vector3.one);
                        b.Cone(Vector3.zero, 0.07f, 0.02f, 1.15f - 0.25f * i, 4, coal);
                    }
                    break;
                }
                case PropKind.Bush:
                    b.Sway = 0.12f;
                    b.SwayFrom = 0.3f;
                    b.Ball(new Vector3(0, 0.35f, 0), new Vector3(0.9f, 0.7f, 0.8f), Color.Lerp(Vary(new Color(0.50f, 0.40f, 0.20f), rnd, 0.5f), Snow, 0.7f * snow), 8, 5, 0.2f, (int)p.Rotation);
                    break;
                case PropKind.Rock:
                    b.Ball(new Vector3(0, 0.25f, 0), new Vector3(1.05f, 0.85f, 0.9f), Vary(Stone, rnd, 0.3f), 9, 6, 0.14f, (int)p.Rotation);
                    break;
            }
            b.Sway = 0f;
            b.SwayFrom = 0f;
            b.Transform = Matrix4x4.identity;
        }

        // ------------------------------------------------------------------
        // Постройки
        // ------------------------------------------------------------------

        /// <summary>Убрать из памяти сетки, построенные кодом. Сами они не уходят, а сетки готовых моделей трогать нельзя.</summary>
        public static void FreeMeshes(Transform root)
        {
            foreach (MeshFilter m in root.GetComponentsInChildren<MeshFilter>(true))
                if (m.sharedMesh != null && !FigureBaker.InReadyModel(m)) Object.Destroy(m.sharedMesh);
        }

        /// <summary>Постройка. Сначала ищет готовую модель Resources/Models/World/&lt;Kind&gt;, например Yurt, иначе строит из кода.</summary>
        public static Transform AddStructure(StructureDef s, WorldMap map, Transform parent, WorldMaterials mats)
        {
            var root = new GameObject(s.Kind.ToString()).transform;
            root.SetParent(parent, false);
            float ground = map.GroundHeight(s.Position.X, s.Position.Z);
            if (s.Kind == StructureKind.LogHouse) // сруб садится по самому низкому углу
                for (int i = 0; i < 4; i++)
                    ground = Mathf.Min(ground, map.GroundHeight(s.Position.X + ((i & 1) == 0 ? -2.4f : 2.4f), s.Position.Z + ((i & 2) == 0 ? -2.4f : 2.4f)) + 0.15f);
            float lean = 0f, stretch = 1f;
            if (s.Kind == StructureKind.Fence) // звено идёт по склону: его концы сходятся с концами соседних
            {
                float half = 1.5f * s.Scale, turn = s.Rotation * Mathf.Deg2Rad, ex = Mathf.Cos(turn) * half, ez = -Mathf.Sin(turn) * half;
                float left = map.GroundHeight(s.Position.X - ex, s.Position.Z - ez), right = map.GroundHeight(s.Position.X + ex, s.Position.Z + ez);
                ground = (left + right) * 0.5f - 0.05f;
                lean = Mathf.Atan2(right - left, 2f * half) * Mathf.Rad2Deg;
                stretch = 1f / Mathf.Cos(lean * Mathf.Deg2Rad);
            }
            root.localPosition = new Vector3(s.Position.X, ground, s.Position.Z);
            root.localRotation = Quaternion.Euler(0f, s.Rotation, 0f) * Quaternion.Euler(0f, 0f, lean);
            root.localScale = new Vector3(s.Scale * stretch, s.Scale, s.Scale);
            GameObject ready = Resources.Load<GameObject>("Models/World/" + s.Kind);
            if (ready != null)
            {
                if (s.Kind == StructureKind.BurntYurt) root.localRotation = LieOnGround(s, map) * root.localRotation; // широкое пепелище лежит по склону
                Object.Instantiate(ready, root, false).AddComponent<ReadyModel>();
                if (s.Kind == StructureKind.Campfire) // в готовом очаге огня нет: низкое пламя под котлом рисуем сами
                {
                    var fire = new LowPolyBuilder();
                    for (int i = 0; i < 7; i++) // узкие языки вразнобой, в середине светлее
                    {
                        float a = i * 2.4f, off = i == 0 ? 0f : 0.10f + 0.03f * i;
                        fire.Cone(new Vector3(Mathf.Cos(a) * off, 0.15f, Mathf.Sin(a) * off), 0.09f, 0f, 0.25f - 0.02f * i, 6, Color.Lerp(new Color(1f, 0.80f, 0.35f), new Color(0.95f, 0.36f, 0.08f), i / 5f));
                    }
                    fire.ToObject("Свет", root, mats.Glow, false).AddComponent<FlameFlicker>();
                }
                return root;
            }
            var b = new LowPolyBuilder();
            var cloth = new LowPolyBuilder();
            var glow = new LowPolyBuilder();
            switch (s.Kind)
            {
                case StructureKind.Yurt:
                    b.Cone(new Vector3(0, -0.4f, 0), 3.1f, 3.1f, 2.3f, 14, Felt);
                    b.Cone(new Vector3(0, 1.25f, 0), 3.17f, 3.17f, 0.32f, 14, Red);
                    b.Cone(new Vector3(0, 1.9f, 0), 3.4f, 0.75f, 1.35f, 14, Vary(Felt, 0f, 0.14f));
                    b.Cone(new Vector3(0, 3.2f, 0), 0.8f, 0.6f, 0.25f, 10, Wood);
                    b.Box(new Vector3(0, 0.75f, 3.05f), new Vector3(1.4f, 1.75f, 0.25f), Wood);
                    b.Box(new Vector3(0, 0.72f, 3.16f), new Vector3(1.05f, 1.45f, 0.14f), Blue);
                    b.Box(new Vector3(0, 0.72f, 3.24f), new Vector3(0.1f, 1.45f, 0.04f), new Color(0.85f, 0.65f, 0.25f));
                    break;
                case StructureKind.BurntYurt:
                {
                    // Осевшая стена, голые жерди и угли
                    var soot = new Color(0.13f, 0.11f, 0.10f);
                    b.Cone(new Vector3(0, -0.1f, 0), 3.5f, 3.2f, 0.18f, 14, new Color(0.20f, 0.18f, 0.17f));
                    for (int i = 0; i < 12; i++)
                    {
                        float a = i * 30f;
                        float height = 0.7f + 1.3f * Mathf.Repeat(i * 0.37f + s.Rotation * 0.01f, 1f);
                        b.Transform = Matrix4x4.Rotate(Quaternion.Euler(0f, a, 0f));
                        if (i % 4 != 0) b.Box(new Vector3(0, height * 0.5f - 0.2f, 3f), new Vector3(1.5f, height, 0.12f), Vary(soot, Mathf.Repeat(i * 0.6f, 1f), 0.3f));
                        if (i % 2 == 0)
                        {
                            b.Transform = b.Transform * Matrix4x4.TRS(new Vector3(0, 0f, 2.9f), Quaternion.Euler(-28f - i * 2f, 0f, 0f), Vector3.one);
                            b.Cone(Vector3.zero, 0.09f, 0.05f, 2.2f + 0.25f * (i % 3), 5, soot);
                        }
                    }
                    b.Transform = Matrix4x4.identity;
                    b.Ball(new Vector3(0.4f, 0f, -0.3f), new Vector3(1.4f, 0.4f, 1.2f), soot, 7, 4, 0.2f, 3);
                    for (int i = 0; i < 5; i++)
                        glow.Box(new Vector3(Mathf.Sin(i * 2.3f) * 1.3f, 0.2f, Mathf.Cos(i * 2.3f) * 1.2f), new Vector3(0.28f, 0.10f, 0.20f), new Color(0.95f, 0.36f, 0.10f));
                    break;
                }
                case StructureKind.Grave:
                    for (int i = 0; i < 14; i++)
                    {
                        float a = i * 2.4f, r = 0.25f + 0.075f * i;
                        b.Ball(new Vector3(Mathf.Sin(a) * r * 0.7f, 0.62f - r * 0.42f, Mathf.Cos(a) * r * 1.2f), new Vector3(0.38f, 0.28f, 0.34f), Vary(Stone, Mathf.Repeat(i * 0.31f, 1f), 0.3f), 6, 4, 0.18f, i);
                    }
                    b.Cone(new Vector3(0, -0.2f, 1.45f), 0.34f, 0.20f, 1.9f, 5, Stone);
                    b.Cone(new Vector3(0, 1.05f, 1.45f), 0.30f, 0.28f, 0.14f, 5, Blue);
                    break;
                case StructureKind.Campfire:
                    for (int i = 0; i < 7; i++)
                    {
                        float a = i * Mathf.PI * 2f / 7f;
                        b.Ball(new Vector3(Mathf.Cos(a) * 0.85f, 0.08f, Mathf.Sin(a) * 0.85f), new Vector3(0.24f, 0.2f, 0.24f), Stone, 5, 3, 0.15f, i);
                    }
                    for (int i = 0; i < 3; i++)
                    {
                        b.Transform = Matrix4x4.Rotate(Quaternion.Euler(0f, i * 60f, 0f));
                        b.Box(new Vector3(0, 0.14f, 0), new Vector3(1.2f, 0.16f, 0.16f), Bark);
                    }
                    b.Transform = Matrix4x4.identity;
                    glow.Cone(new Vector3(0, 0.15f, 0), 0.42f, 0f, 1.25f, 5, new Color(1f, 0.48f, 0.12f));
                    glow.Cone(new Vector3(0.12f, 0.15f, 0.1f), 0.24f, 0f, 0.8f, 5, new Color(1f, 0.82f, 0.35f));
                    break;
                case StructureKind.Banner:
                    b.Cone(new Vector3(0, -0.3f, 0), 0.09f, 0.06f, 5.4f, 5, Wood);
                    b.Ball(new Vector3(0, 5.2f, 0), new Vector3(0.16f, 0.2f, 0.16f), new Color(0.85f, 0.65f, 0.25f), 5, 3);
                    cloth.Sway = 1.2f;
                    cloth.SwayFrom = -10f;
                    cloth.Triangle(new Vector3(0.05f, 4.9f, 0), new Vector3(0.05f, 3.2f, 0), new Vector3(1.9f, 4.3f, 0), Blue);
                    cloth.Triangle(new Vector3(0.05f, 3.1f, 0), new Vector3(0.05f, 2.4f, 0), new Vector3(1.0f, 2.8f, 0), Felt);
                    break;
                case StructureKind.RegulBanner:
                    b.Cone(new Vector3(0, -0.3f, 0), 0.08f, 0.07f, 5f, 5, Bark);
                    b.Box(new Vector3(0, 4.5f, 0), new Vector3(1.5f, 0.09f, 0.09f), Bark);
                    cloth.Sway = 0.4f;
                    cloth.SwayFrom = -10f;
                    cloth.Triangle(new Vector3(-0.65f, 4.45f, 0), new Vector3(-0.65f, 2.4f, 0), new Vector3(0.65f, 4.45f, 0), RegulRed);
                    cloth.Triangle(new Vector3(0.65f, 4.45f, 0), new Vector3(-0.65f, 2.4f, 0), new Vector3(0.65f, 2.4f, 0), RegulRed);
                    cloth.Triangle(new Vector3(-0.65f, 2.4f, 0), new Vector3(0f, 1.7f, 0), new Vector3(0.65f, 2.4f, 0), RegulRed);
                    b.Box(new Vector3(0, 3.4f, 0), new Vector3(0.12f, 1.5f, 0.05f), new Color(0.70f, 0.72f, 0.76f));
                    break;
                case StructureKind.Palisade:
                    for (int i = 0; i < 9; i++)
                        b.Cone(new Vector3(-1.8f + i * 0.45f, -0.6f, 0), 0.24f, 0.20f, 2.9f + 0.25f * Mathf.Repeat(i * 0.61f, 1f), 6, Vary(Wood, Mathf.Repeat(i * 0.37f, 1f), 0.35f));
                    for (int i = 0; i < 9; i++)
                        b.Cone(new Vector3(-1.8f + i * 0.45f, 2.3f + 0.25f * Mathf.Repeat(i * 0.61f, 1f), 0), 0.20f, 0f, 0.45f, 6, new Color(0.62f, 0.49f, 0.34f));
                    b.Box(new Vector3(0, 1.6f, -0.24f), new Vector3(4f, 0.16f, 0.12f), Bark);
                    break;
                case StructureKind.Fence: // звено 3 м вдоль X
                    for (int side = -1; side <= 1; side += 2)
                        b.Cone(new Vector3(side * 1.45f, -0.4f, 0), 0.10f, 0.07f, 1.55f, 7, Vary(Wood, side > 0 ? 0.2f : 0.7f, 0.4f));
                    for (int i = 0; i < 3; i++) // жерди лежат неровно
                    {
                        b.Transform = Matrix4x4.TRS(new Vector3(-1.6f, 0.35f + i * 0.33f, i == 1 ? 0.09f : -0.08f), Quaternion.Euler(0f, 0f, -90f + (i - 1) * 2f), Vector3.one);
                        b.Cone(Vector3.zero, 0.06f, 0.045f, 3.2f, 6, Vary(Wood, i * 0.4f, 0.4f));
                    }
                    b.Transform = Matrix4x4.identity;
                    break;
                case StructureKind.HitchingPost:
                    for (int side = -1; side <= 1; side += 2)
                    {
                        b.Cone(new Vector3(side * 1.1f, -0.5f, 0), 0.14f, 0.11f, 2.1f, 8, Bark);
                        b.Cone(new Vector3(side * 1.1f, 1.05f, 0), 0.16f, 0.16f, 0.14f, 8, new Color(0.55f, 0.47f, 0.33f)); // верёвка
                    }
                    b.Transform = Matrix4x4.TRS(new Vector3(-1.4f, 1.25f, 0), Quaternion.Euler(0f, 0f, -90f), Vector3.one);
                    b.Cone(Vector3.zero, 0.09f, 0.08f, 2.8f, 7, Wood);
                    b.Transform = Matrix4x4.identity;
                    break;
                case StructureKind.LogHouse:
                {
                    var log = new Color(0.27f, 0.21f, 0.16f);
                    var sod = new Color(0.25f, 0.27f, 0.15f);
                    b.Box(new Vector3(0, 1.0f, 0), new Vector3(4.6f, 2.8f, 3.8f), new Color(0.12f, 0.10f, 0.09f));
                    for (int row = 0; row < 8; row++)
                    {
                        float at = -0.25f + row * 0.32f;
                        for (int side = -1; side <= 1; side += 2)
                        {
                            Color c = Vary(log, Mathf.Repeat(row * 0.37f + side * 0.21f, 1f), 0.4f);
                            b.Transform = Matrix4x4.TRS(new Vector3(-2.7f, at, side * 1.95f), Quaternion.Euler(0f, 0f, -90f), Vector3.one);
                            b.Cone(Vector3.zero, 0.18f, 0.17f, 5.4f, 7, c);
                            b.Transform = Matrix4x4.TRS(new Vector3(side * 2.35f, at + 0.16f, -2.3f), Quaternion.Euler(90f, 0f, 0f), Vector3.one);
                            b.Cone(Vector3.zero, 0.18f, 0.17f, 4.6f, 7, c);
                        }
                    }
                    for (int side = -1; side <= 1; side += 2) // дерновая крыша, конёк вдоль X
                    {
                        b.Transform = Matrix4x4.TRS(new Vector3(0f, 3.15f, side * 1.25f), Quaternion.Euler(side * 36f, 0f, 0f), Vector3.one);
                        b.Box(Vector3.zero, new Vector3(5.8f, 0.28f, 3.3f), Vary(sod, side > 0 ? 1f : 0f, 0.3f));
                    }
                    for (int side = -1; side <= 1; side += 2) // фронтоны
                    {
                        b.Transform = Matrix4x4.identity;
                        for (int i = 0; i < 4; i++) b.Box(new Vector3(side * 2.3f, 2.5f + i * 0.33f, 0f), new Vector3(0.2f, 0.34f, 3.3f - i * 0.9f), Vary(log, i * 0.3f, 0.4f));
                    }
                    b.Transform = Matrix4x4.identity;
                    b.Box(new Vector3(-0.7f, 0.85f, 2.14f), new Vector3(1.05f, 1.8f, 0.12f), Wood);
                    b.Box(new Vector3(1.2f, 1.25f, 2.14f), new Vector3(0.7f, 0.6f, 0.1f), Bark);
                    b.Box(new Vector3(1.5f, 3.9f, -0.7f), new Vector3(0.7f, 1.8f, 0.7f), new Color(0.30f, 0.29f, 0.28f));
                    break;
                }
                case StructureKind.Watchtower:
                {
                    for (int i = 0; i < 4; i++)
                    {
                        float x = (i & 1) == 0 ? -1.3f : 1.3f, z = (i & 2) == 0 ? -1.3f : 1.3f;
                        b.Cone(new Vector3(x, -0.6f, z), 0.17f, 0.13f, 7.2f, 7, Vary(Bark, i * 0.3f, 0.3f));
                        // Раскосы: на каждой стороне по одному
                        b.Transform = Matrix4x4.Rotate(Quaternion.Euler(0f, i * 90f, 0f)) * Matrix4x4.TRS(new Vector3(-1.3f, 0.6f, 1.32f), Quaternion.Euler(0f, 0f, -40f), Vector3.one);
                        b.Cone(Vector3.zero, 0.08f, 0.07f, 4.0f, 6, Wood);
                        b.Transform = Matrix4x4.Rotate(Quaternion.Euler(0f, i * 90f, 0f));
                        b.Box(new Vector3(0f, 5.0f, 1.5f), new Vector3(3.2f, 0.75f, 0.1f), Vary(Wood, i * 0.25f, 0.35f)); // перила
                        b.Transform = Matrix4x4.identity;
                    }
                    b.Box(new Vector3(0f, 4.3f, 0f), new Vector3(3.3f, 0.2f, 3.3f), Wood);
                    b.Transform = Matrix4x4.Rotate(Quaternion.Euler(0f, 45f, 0f));
                    b.Cone(new Vector3(0f, 6.4f, 0f), 2.7f, 0.15f, 1.3f, 4, new Color(0.34f, 0.28f, 0.22f), 0f);
                    b.Transform = Matrix4x4.identity;
                    for (int side = -1; side <= 1; side += 2) b.Box(new Vector3(side * 0.3f, 2.1f, 1.75f), new Vector3(0.08f, 4.8f, 0.08f), Bark);
                    for (int i = 0; i < 9; i++) b.Box(new Vector3(0f, 0.3f + i * 0.48f, 1.75f), new Vector3(0.62f, 0.07f, 0.07f), Wood);
                    break;
                }
                case StructureKind.Tent:
                {
                    var canvas = new Color(0.58f, 0.56f, 0.52f);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        b.Transform = Matrix4x4.TRS(new Vector3(side * 0.85f, 1.05f, 0), Quaternion.Euler(0, 0, side * 38f), Vector3.one);
                        b.Box(Vector3.zero, new Vector3(0.08f, 2.75f, 3.8f), Vary(canvas, side > 0 ? 1f : 0f, 0.15f));
                    }
                    b.Transform = Matrix4x4.identity;
                    b.Box(new Vector3(0, 2.12f, 0), new Vector3(0.14f, 0.14f, 4.1f), Bark);
                    b.Box(new Vector3(0, 0.95f, -1.8f), new Vector3(1.1f, 1.9f, 0.06f), Vary(canvas, 0f, 0.4f));
                    b.Box(new Vector3(0, 0.12f, 0.2f), new Vector3(1.5f, 0.16f, 2.6f), RegulRed);
                    break;
                }
                case StructureKind.CagedCart:
                {
                    var iron = new Color(0.24f, 0.24f, 0.27f);
                    b.Box(new Vector3(0, 0.80f, 0), new Vector3(1.7f, 0.16f, 3f), Wood);
                    b.Box(new Vector3(0, 0.92f, 0), new Vector3(1.4f, 0.10f, 2.7f), new Color(0.72f, 0.61f, 0.34f)); // солома
                    b.Box(new Vector3(0, 2.35f, 0), new Vector3(1.8f, 0.12f, 3.1f), Vary(Wood, 0f, 0.3f));
                    for (int side = -1; side <= 1; side += 2)
                    {
                        for (int i = 0; i < 8; i++) b.Box(new Vector3(side * 0.78f, 1.6f, -1.4f + i * 0.4f), new Vector3(0.06f, 1.45f, 0.06f), iron);
                        for (int i = 0; i < 4; i++) b.Box(new Vector3(-0.6f + i * 0.4f, 1.6f, side * 1.42f), new Vector3(0.06f, 1.45f, 0.06f), iron);
                        for (int end = -1; end <= 1; end += 2)
                        {
                            b.Transform = Matrix4x4.TRS(new Vector3(side * 0.94f, 0.55f, end * 0.95f), Quaternion.Euler(0, 0, 90f), Vector3.one);
                            b.Cone(new Vector3(0, -0.06f, 0), 0.55f, 0.55f, 0.13f, 9, Bark);
                        }
                        b.Transform = Matrix4x4.identity;
                    }
                    b.Box(new Vector3(0, 0.75f, 2.4f), new Vector3(0.10f, 0.10f, 1.9f), Bark);
                    break;
                }
                case StructureKind.Cage:
                {
                    // Открыта вперёд (+Z): створки распахнуты, цепи лежат на земле
                    var iron = new Color(0.26f, 0.27f, 0.31f);
                    for (int i = 0; i < 9; i++)
                    {
                        float t = -4.4f + i * 1.1f;
                        b.Cone(new Vector3(t, -0.3f, -4.5f), 0.14f, 0.12f, 5.6f, 6, iron);
                        if (i > 7) continue;
                        for (int side = -1; side <= 1; side += 2) b.Cone(new Vector3(side * 4.4f, -0.3f, -4.4f + i * 1.1f), 0.14f, 0.12f, 5.6f, 6, iron);
                    }
                    for (int side = -1; side <= 1; side += 2)
                    {
                        b.Box(new Vector3(side * 4.4f, 5.2f, -0.6f), new Vector3(0.34f, 0.34f, 8f), iron);
                        b.Box(new Vector3(side * 4.4f, 2.6f, -0.6f), new Vector3(0.22f, 0.22f, 8f), iron);
                        b.Transform = Matrix4x4.TRS(new Vector3(side * 4.4f, 0, 3.4f), Quaternion.Euler(0f, side * -62f, 0f), Vector3.one);
                        for (int i = 0; i < 4; i++) b.Cone(new Vector3(side * -(0.4f + i * 1.05f), 0f, 0f), 0.12f, 0.10f, 4.9f, 6, iron);
                        b.Box(new Vector3(side * -2f, 4.6f, 0f), new Vector3(3.8f, 0.2f, 0.2f), iron);
                        b.Transform = Matrix4x4.identity;
                    }
                    for (int i = 0; i < 5; i++) b.Box(new Vector3(0, 5.3f, -4.4f + i * 1.9f), new Vector3(9f, 0.24f, 0.24f), iron);
                    for (int i = 0; i < 14; i++)
                    {
                        b.Transform = Matrix4x4.TRS(new Vector3(Mathf.Sin(i * 1.9f) * 2.6f, 0.10f, -1.2f + Mathf.Cos(i * 1.3f) * 2.4f), Quaternion.Euler(0f, i * 67f, 0f), Vector3.one);
                        b.Box(Vector3.zero, new Vector3(0.5f, 0.14f, 0.24f), Vary(iron, Mathf.Repeat(i * 0.4f, 1f), 0.5f));
                    }
                    b.Transform = Matrix4x4.identity;
                    glow.Cone(new Vector3(0, 0.03f, -1.2f), 2.7f, 2.4f, 0.03f, 10, new Color(0.18f, 0.42f, 0.46f)); // лужа озёрной воды
                    break;
                }
                case StructureKind.Cairn: // груда камней с лентами
                    for (int i = 0; i < 15; i++)
                    {
                        float ring = i < 8 ? 1.9f : i < 13 ? 1.05f : 0.25f, a = i * 0.87f, size = 0.95f - 0.018f * i;
                        b.Ball(new Vector3(Mathf.Cos(a) * ring, i < 8 ? 0.35f : i < 13 ? 1.25f : 2.0f + 0.5f * (i - 13), Mathf.Sin(a) * ring), new Vector3(size, size * 0.75f, size), Vary(Stone, Mathf.Repeat(i * 0.37f, 1f), 0.35f), 6, 4, 0.16f, i);
                    }
                    b.Cone(new Vector3(0, 1.8f, 0), 0.10f, 0.05f, 3.4f, 5, Wood);
                    cloth.Sway = 0.7f;
                    cloth.SwayFrom = -10f;
                    for (int i = 0; i < 7; i++)
                    {
                        float a = i * 0.9f;
                        var from = new Vector3(0, 4.9f - 0.12f * i, 0);
                        var to = new Vector3(Mathf.Cos(a) * 2.2f, 1.7f, Mathf.Sin(a) * 2.2f);
                        cloth.Triangle(from, to, to + new Vector3(0.10f, 0.35f, 0.10f), i % 3 == 0 ? Blue : i % 3 == 1 ? Felt : new Color(0.72f, 0.58f, 0.30f));
                    }
                    break;
                case StructureKind.Boulder:
                    b.Ball(new Vector3(0, 0.25f, 0), new Vector3(1.05f, 0.95f, 0.9f), Vary(Stone, Mathf.Repeat(s.Rotation * 0.13f, 1f), 0.3f), 7, 5, 0.2f, (int)s.Rotation);
                    break;
                case StructureKind.StoneWolf: // сидящий волк, морда поднята
                {
                    var grey = Vary(Stone, 0.3f, 0.2f);
                    b.Box(new Vector3(0, 0.15f, 0), new Vector3(3.4f, 0.9f, 4.2f), Vary(Stone, 0.8f, 0.3f));
                    b.Ball(new Vector3(0, 1.45f, -0.7f), new Vector3(1.15f, 1.15f, 1.25f), grey, 7, 5, 0.07f, 2);
                    b.Transform = Matrix4x4.TRS(new Vector3(0, 1.2f, -0.2f), Quaternion.Euler(14f, 0f, 0f), Vector3.one);
                    b.Cone(Vector3.zero, 0.95f, 0.62f, 2.7f, 7, grey);
                    b.Transform = Matrix4x4.identity;
                    for (int side = -1; side <= 1; side += 2)
                    {
                        b.Cone(new Vector3(side * 0.48f, 0.5f, 1.0f), 0.26f, 0.30f, 2.1f, 6, grey);
                        b.Box(new Vector3(side * 0.48f, 0.72f, 1.25f), new Vector3(0.44f, 0.3f, 0.8f), grey);
                        b.Transform = Matrix4x4.TRS(new Vector3(side * 0.34f, 4.55f, 0.45f), Quaternion.Euler(-18f, 0f, side * -10f), Vector3.one);
                        b.Cone(Vector3.zero, 0.24f, 0f, 0.75f, 4, grey);
                        b.Transform = Matrix4x4.identity;
                        glow.Box(new Vector3(side * 0.33f, 4.42f, 1.22f), new Vector3(0.13f, 0.09f, 0.10f), new Color(0.45f, 0.85f, 0.95f));
                    }
                    b.Ball(new Vector3(0, 4.25f, 0.65f), new Vector3(0.70f, 0.62f, 0.78f), grey, 7, 5, 0.05f, 4);
                    b.Transform = Matrix4x4.TRS(new Vector3(0, 4.2f, 1.15f), Quaternion.Euler(68f, 0f, 0f), Vector3.one);
                    b.Cone(Vector3.zero, 0.42f, 0.22f, 1.15f, 6, grey);
                    b.Transform = Matrix4x4.identity;
                    break;
                }
                case StructureKind.WhiteStone:
                    b.Ball(new Vector3(0, 0.25f, 0), new Vector3(1.0f, 1.05f, 0.85f), Vary(new Color(0.90f, 0.90f, 0.87f), Mathf.Repeat(s.Rotation * 0.13f, 1f), 0.12f), 7, 5, 0.14f, (int)s.Rotation);
                    break;
                case StructureKind.EmberLog:
                {
                    var coal = new Color(0.12f, 0.11f, 0.11f);
                    b.Transform = Matrix4x4.TRS(new Vector3(0, 0.2f, -1.9f), Quaternion.Euler(88f, 0f, 0f), Vector3.one);
                    b.Cone(Vector3.zero, 0.30f, 0.17f, 3.8f, 6, coal);
                    b.Transform = Matrix4x4.TRS(new Vector3(0.1f, 0.3f, -0.3f), Quaternion.Euler(50f, 70f, 0f), Vector3.one);
                    b.Cone(Vector3.zero, 0.09f, 0.03f, 1.1f, 4, coal);
                    b.Transform = Matrix4x4.identity;
                    b.Cone(new Vector3(0, -0.05f, 0), 1.3f, 1.0f, 0.08f, 9, new Color(0.24f, 0.22f, 0.21f));
                    for (int i = 0; i < 6; i++)
                        glow.Box(new Vector3((i % 2 == 0 ? 0.24f : -0.25f), 0.16f + 0.05f * (i % 3), -1.3f + i * 0.5f), new Vector3(0.09f, 0.07f, 0.26f), new Color(0.95f, 0.34f + 0.05f * (i % 3), 0.10f));
                    break;
                }
                case StructureKind.StandingStone:
                    b.Transform = Matrix4x4.Rotate(Quaternion.Euler(4f, 0f, -5f));
                    b.Cone(new Vector3(0, -0.5f, 0), 0.75f, 0.42f, 3.6f, 5, Vary(Stone, Mathf.Repeat(s.Rotation * 0.07f, 1f), 0.25f));
                    b.Cone(new Vector3(0, 1.6f, 0), 0.62f, 0.6f, 0.13f, 5, Blue);
                    b.Transform = Matrix4x4.identity;
                    glow.Box(new Vector3(0, 1.1f, 0.60f), new Vector3(0.1f, 0.7f, 0.08f), new Color(0.45f, 0.85f, 0.95f));
                    break;
                case StructureKind.Mound:
                    b.Ball(new Vector3(0, -0.6f, 0), new Vector3(6.4f, 3.6f, 6.4f), new Color(0.42f, 0.40f, 0.24f), 12, 6, 0.05f, 4);
                    b.Box(new Vector3(-4.9f, 0.9f, -2.6f), new Vector3(0.5f, 2f, 0.5f), Stone);
                    b.Box(new Vector3(-3.7f, 0.9f, -4.1f), new Vector3(0.5f, 2f, 0.5f), Stone);
                    b.Transform = Matrix4x4.TRS(new Vector3(-4.3f, 2f, -3.35f), Quaternion.Euler(0f, 51f, 0f), Vector3.one);
                    b.Box(Vector3.zero, new Vector3(2.7f, 0.4f, 0.7f), Vary(Stone, 0f, 0.3f));
                    b.Transform = Matrix4x4.identity;
                    break;
                case StructureKind.Pier:
                {
                    // Настил на своей высоте над водой, от берега в озеро
                    root.localPosition = new Vector3(s.Position.X, 0f, s.Position.Z);
                    for (int i = 0; i < 12; i++)
                        b.Box(new Vector3(0, 0.62f, -2.4f + i * 0.95f), new Vector3(2.1f, 0.12f, 0.85f), Vary(Wood, Mathf.Repeat(i * 0.37f, 1f), 0.35f));
                    for (int i = 0; i < 4; i++)
                    {
                        b.Cone(new Vector3(-0.95f, -2.5f, -1.5f + i * 3f), 0.12f, 0.1f, 3.5f, 5, Bark);
                        b.Cone(new Vector3(0.95f, -2.5f, -1.5f + i * 3f), 0.12f, 0.1f, 3.5f, 5, Bark);
                    }
                    break;
                }
                case StructureKind.Boat:
                    root.localPosition = new Vector3(s.Position.X, Mathf.Max(0.02f, ground), s.Position.Z);
                    b.Box(new Vector3(0, 0.12f, 0), new Vector3(0.9f, 0.12f, 3f), Wood);
                    b.Transform = Matrix4x4.TRS(new Vector3(0.55f, 0.35f, 0), Quaternion.Euler(0, 0, -20f), Vector3.one);
                    b.Box(Vector3.zero, new Vector3(0.1f, 0.55f, 3.1f), Vary(Wood, 1f, 0.3f));
                    b.Transform = Matrix4x4.TRS(new Vector3(-0.55f, 0.35f, 0), Quaternion.Euler(0, 0, 20f), Vector3.one);
                    b.Box(Vector3.zero, new Vector3(0.1f, 0.55f, 3.1f), Vary(Wood, 1f, 0.3f));
                    b.Transform = Matrix4x4.TRS(new Vector3(0, 0.38f, 1.65f), Quaternion.Euler(-25f, 45f, 0), Vector3.one);
                    b.Box(Vector3.zero, new Vector3(0.75f, 0.55f, 0.75f), Vary(Wood, 0f, 0.3f));
                    b.Transform = Matrix4x4.identity;
                    b.Box(new Vector3(0, 0.42f, -0.4f), new Vector3(1.1f, 0.07f, 0.35f), Bark);
                    break;
                case StructureKind.Cart:
                    b.Transform = Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, 14f));
                    b.Box(new Vector3(0, 0.75f, 0), new Vector3(1.6f, 0.15f, 2.6f), new Color(0.25f, 0.20f, 0.17f));
                    b.Box(new Vector3(0.8f, 1.05f, 0), new Vector3(0.1f, 0.5f, 2.6f), new Color(0.22f, 0.18f, 0.16f));
                    for (int side = -1; side <= 1; side += 2)
                    {
                        b.Transform = Matrix4x4.TRS(new Vector3(side * 0.95f, 0.55f, side * 0.3f), Quaternion.Euler(0, 0, 90f + side * 8f), Vector3.one);
                        b.Cone(Vector3.zero, 0.65f, 0.65f, 0.14f, 9, Bark);
                    }
                    b.Transform = Matrix4x4.identity;
                    break;
                case StructureKind.Monolith:
                    b.Cone(new Vector3(0, -1f, 0), 2.3f, 1.1f, 15f, 5, new Color(0.22f, 0.21f, 0.26f));
                    b.Ball(new Vector3(3.4f, 0.2f, 1.5f), new Vector3(1.8f, 1.3f, 1.5f), Stone, 6, 4, 0.2f, 2);
                    b.Ball(new Vector3(-3.6f, 0.1f, -1f), new Vector3(1.4f, 1.1f, 1.6f), Stone, 6, 4, 0.2f, 5);
                    glow.Cone(new Vector3(0, 11f, 0), 1.46f, 1.42f, 0.35f, 5, new Color(0.55f, 0.80f, 1f));
                    glow.Cone(new Vector3(0, 8.4f, 0), 1.68f, 1.64f, 0.22f, 5, new Color(0.40f, 0.62f, 0.95f));
                    break;
            }
            b.ToObject("Модель", root, s.Kind == StructureKind.Yurt || s.Kind == StructureKind.BurntYurt ? mats.Forest : mats.Lit); // юрта не заслоняет героя от камеры
            if (cloth.VertexCount > 0) cloth.ToObject("Ткань", root, mats.Foliage);
            if (glow.VertexCount > 0)
            {
                GameObject g = glow.ToObject("Свет", root, mats.Glow, false);
                if (s.Kind == StructureKind.Campfire) g.AddComponent<FlameFlicker>();
            }
            return root;
        }

        public static void AddBridge(WorldMap map, Transform parent, WorldMaterials mats)
        {
            var b = new LowPolyBuilder();
            const int planks = 22;
            float half = WorldMap.BridgeHalfLength;
            WorldPoint c = map.Def.Bridge;
            for (int i = 0; i < planks; i++)
            {
                float u = (i + 0.5f) / planks;
                float x = c.X - half + u * half * 2f;
                b.Box(new Vector3(x, map.BridgeHeight(u) - 0.08f, c.Z), new Vector3(half * 2f / planks * 0.93f, 0.16f, 4.4f), Vary(Wood, Mathf.Repeat(i * 0.37f, 1f), 0.3f));
                if (i % 4 != 1) continue;
                for (int side = -1; side <= 1; side += 2)
                    b.Cone(new Vector3(x, map.BridgeHeight(u) - 3f, c.Z + side * 2.2f), 0.13f, 0.11f, 4f, 5, Bark);
            }
            for (int side = -1; side <= 1; side += 2)
                for (int i = 0; i < 10; i++)
                {
                    float u = (i + 0.5f) / 10f, x = c.X - half + u * half * 2f;
                    float slope = (map.BridgeHeight(u + 0.05f) - map.BridgeHeight(u - 0.05f)) / (half * 0.2f);
                    b.Transform = Matrix4x4.TRS(new Vector3(x, map.BridgeHeight(u) + 0.9f, c.Z + side * 2.2f), Quaternion.Euler(0, 0, Mathf.Atan(slope) * Mathf.Rad2Deg), Vector3.one);
                    b.Box(Vector3.zero, new Vector3(half * 0.2f + 0.08f, 0.12f, 0.12f), Wood);
                }
            b.Transform = Matrix4x4.identity;
            b.ToObject("Мост", parent, mats.Lit);
        }

        public static Transform Loot(LootDef l, Transform parent, WorldMaterials mats)
        {
            var root = new GameObject("Находка " + l.Id).transform;
            root.SetParent(parent, false);
            var b = new LowPolyBuilder();
            var glow = new LowPolyBuilder();
            GameObject sack = l.Kind == LootKind.Provisions ? Resources.Load<GameObject>("Models/World/Sack") : null;
            if (sack != null) Object.Instantiate(sack, root, false).AddComponent<ReadyModel>();
            else if (l.Kind == LootKind.Gold)
            {
                b.Box(new Vector3(0, 0.35f, 0), new Vector3(1.1f, 0.6f, 0.75f), Wood);
                b.Box(new Vector3(0, 0.72f, 0), new Vector3(1.16f, 0.2f, 0.8f), Vary(Wood, 0f, 0.4f));
                glow.Box(new Vector3(0, 0.58f, 0.41f), new Vector3(0.22f, 0.26f, 0.06f), new Color(1f, 0.80f, 0.30f));
            }
            else
            {
                b.Ball(new Vector3(0, 0.38f, 0), new Vector3(0.45f, 0.5f, 0.45f), new Color(0.70f, 0.58f, 0.38f), 7, 4, 0.08f, 2);
                b.Ball(new Vector3(0.55f, 0.28f, 0.2f), new Vector3(0.35f, 0.36f, 0.35f), new Color(0.62f, 0.50f, 0.32f), 7, 4, 0.08f, 5);
                b.Cone(new Vector3(0, 0.78f, 0), 0.12f, 0.2f, 0.2f, 6, Red);
            }
            // Огонёк над находкой, чтобы её было видно издалека
            glow.Ball(new Vector3(0, 2.1f, 0), new Vector3(0.14f, 0.24f, 0.14f), new Color(1f, 0.86f, 0.45f), 4, 2);
            if (sack == null) b.ToObject("Модель", root, mats.Lit);
            glow.ToObject("Свет", root, mats.Glow, false);
            return root;
        }

        // ------------------------------------------------------------------
        // Фигуры
        // ------------------------------------------------------------------

        private static Transform Part(string name, Transform parent, Vector3 pivot, LowPolyBuilder b, Material m)
        {
            Transform t = b.ToObject(name, parent, m).transform;
            t.localPosition = pivot;
            return t;
        }

        /// <summary>Осёдланный конь. Смотрит вдоль +Z. Героя сажают в Saddle.</summary>
        public static RiderFigure Horse(Transform parent, WorldMaterials mats)
        {
            var root = new GameObject("Конь").transform;
            root.SetParent(parent, false);
            var fig = root.gameObject.AddComponent<RiderFigure>();
            GameObject ready = Resources.Load<GameObject>("Models/World/Horse");
            if (ready != null)
            {
                Transform model = Object.Instantiate(ready, root, false).transform;
                model.gameObject.AddComponent<ReadyModel>();
                fig.UseModel(model);
                return fig;
            }
            var coat = new Color(0.52f, 0.33f, 0.20f);
            var mane = new Color(0.16f, 0.12f, 0.10f);
            var body = new GameObject("Корпус").transform;
            body.SetParent(root, false);
            fig.Body = body;

            var b = new LowPolyBuilder();
            b.Ball(new Vector3(0, 1.32f, 0), new Vector3(0.31f, 0.46f, 0.95f), coat, 8, 6);
            b.Ball(new Vector3(0, 1.38f, -0.6f), new Vector3(0.31f, 0.44f, 0.45f), coat, 7, 4);
            b.Ball(new Vector3(0, 1.36f, 0.62f), new Vector3(0.29f, 0.46f, 0.42f), coat, 9, 6); // грудь закрывает низ шеи
            b.Box(new Vector3(0, 1.72f, -0.05f), new Vector3(0.44f, 0.14f, 0.8f), Red);
            b.Box(new Vector3(0, 1.45f, -0.05f), new Vector3(0.64f, 0.55f, 0.6f), new Color(0.72f, 0.56f, 0.28f));
            Part("Конь", body, Vector3.zero, b, mats.Lit);
            fig.Saddle = new GameObject("Седло").transform;
            fig.Saddle.SetParent(body, false);
            fig.Saddle.localPosition = new Vector3(0f, 1.80f, -0.05f);

            // Шея и голова коня
            var head = new LowPolyBuilder();
            head.Transform = Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(38f, 0, 0), Vector3.one);
            head.Cone(new Vector3(0, -0.15f, 0), 0.25f, 0.16f, 1.05f, 7, coat);
            head.Box(new Vector3(0, 0.45f, -0.22f), new Vector3(0.09f, 1.0f, 0.2f), mane);
            head.Transform = Matrix4x4.TRS(new Vector3(0, 0.72f, 0.72f), Quaternion.Euler(112f, 0, 0), Vector3.one);
            head.Cone(new Vector3(0, -0.22f, 0), 0.21f, 0.12f, 0.75f, 6, coat);
            head.Transform = Matrix4x4.identity;
            head.Cone(new Vector3(-0.1f, 0.84f, 0.55f), 0.06f, 0f, 0.24f, 4, coat);
            head.Cone(new Vector3(0.1f, 0.84f, 0.55f), 0.06f, 0f, 0.24f, 4, coat);
            fig.Head = Part("Голова", body, new Vector3(0, 1.52f, 0.72f), head, mats.Lit);

            var tail = new LowPolyBuilder();
            tail.Transform = Matrix4x4.Rotate(Quaternion.Euler(200f, 0, 0));
            tail.Cone(Vector3.zero, 0.08f, 0.14f, 0.55f, 5, mane);
            tail.Cone(new Vector3(0, 0.55f, 0), 0.14f, 0.02f, 0.5f, 5, mane);
            fig.Tail = Part("Хвост", body, new Vector3(0, 1.55f, -1.0f), tail, mats.Lit);

            for (int i = 0; i < 4; i++)
            {
                var leg = new LowPolyBuilder();
                leg.Cone(new Vector3(0, -0.62f, 0), 0.09f, 0.16f, 0.72f, 5, coat);
                leg.Cone(new Vector3(0, -1.12f, 0), 0.07f, 0.09f, 0.54f, 5, Vary(coat, 0f, 0.4f));
                leg.Cone(new Vector3(0, -1.2f, 0.02f), 0.11f, 0.08f, 0.13f, 5, mane);
                fig.Legs[i] = Part("Нога " + i, body, new Vector3(i % 2 == 0 ? -0.17f : 0.17f, 1.2f, i < 2 ? 0.62f : -0.68f), leg, mats.Lit);
            }
            return fig;
        }

        /// <summary>Трава, которую можно собрать: кустик листьев и яркий цветок.</summary>
        public static Transform Herb(HerbKind kind, Transform parent, WorldMaterials mats)
        {
            var root = new GameObject("Трава " + kind).transform;
            root.SetParent(parent, false);
            Color flower = kind == HerbKind.Skyleaf ? new Color(0.50f, 0.78f, 1f) : kind == HerbKind.Redroot ? new Color(1f, 0.42f, 0.34f) : new Color(1f, 0.84f, 0.38f);
            var leaves = new LowPolyBuilder();
            for (int i = 0; i < 9; i++)
            {
                float a = i * 0.7f;
                var side = new Vector3(Mathf.Cos(a + 1.57f), 0f, Mathf.Sin(a + 1.57f)) * 0.07f;
                var tip = new Vector3(Mathf.Cos(a) * 0.42f, 0.38f + 0.1f * (i % 3), Mathf.Sin(a) * 0.42f);
                leaves.Blade(-side, side, tip, new Color(0.22f, 0.36f, 0.20f), new Color(0.42f, 0.62f, 0.32f), 0.4f);
            }
            var glow = new LowPolyBuilder();
            for (int i = 0; i < 3; i++)
            {
                float a = i * 2.1f;
                var top = new Vector3(Mathf.Cos(a) * 0.15f, 0.55f + 0.13f * i, Mathf.Sin(a) * 0.15f);
                leaves.Blade(new Vector3(-0.02f, 0, 0), new Vector3(0.02f, 0, 0), top, new Color(0.25f, 0.40f, 0.22f), new Color(0.35f, 0.52f, 0.28f), 0f);
                glow.Cone(top - Vector3.up * 0.05f, 0.03f, 0.10f, 0.12f, 6, flower);
            }
            leaves.ToObject("Листья", root, mats.Foliage, false);
            glow.ToObject("Свет", root, mats.Glow, false);
            return root;
        }

        /// <summary>Место добычи: поваленные стволы с пнём или россыпь камня с жилами.</summary>
        public static Transform Deposit(MaterialKind kind, Transform parent, WorldMaterials mats)
        {
            GameObject ready = kind == MaterialKind.Stone ? Resources.Load<GameObject>("Models/World/StoneDeposit") : null;
            if (ready != null)
            {
                Transform place = new GameObject("Годный камень").transform;
                place.SetParent(parent, false);
                Object.Instantiate(ready, place, false).AddComponent<ReadyModel>();
                return place;
            }
            var b = new LowPolyBuilder();
            if (kind == MaterialKind.Wood)
            {
                var bark = new Color(0.40f, 0.29f, 0.20f);
                var cut = new Color(0.86f, 0.68f, 0.42f);
                Vector3[] at = { new Vector3(-0.34f, 0.19f, 0f), new Vector3(0.10f, 0.19f, 0.08f), new Vector3(0.52f, 0.17f, -0.05f), new Vector3(-0.11f, 0.52f, 0.02f), new Vector3(0.30f, 0.50f, -0.04f) };
                for (int i = 0; i < at.Length; i++)
                {
                    float r = 0.19f - 0.012f * i, length = 1.9f - 0.13f * i;
                    b.Transform = Matrix4x4.TRS(at[i], Quaternion.Euler(90f, (i % 2 == 0 ? 3f : -4f), 0f), Vector3.one);
                    b.Cone(new Vector3(0, -length / 2f, 0), r, r * 0.92f, length, 7, bark);
                    b.Cone(new Vector3(0, -length / 2f - 0.012f, 0), r * 0.82f, r * 0.82f, 0.02f, 7, cut);
                    b.Cone(new Vector3(0, length / 2f - 0.008f, 0), r * 0.76f, r * 0.76f, 0.02f, 7, cut);
                }
                b.Transform = Matrix4x4.identity;
                b.Cone(new Vector3(-1.05f, -0.1f, 0.3f), 0.30f, 0.24f, 0.55f, 8, bark);
                b.Cone(new Vector3(-1.05f, 0.44f, 0.3f), 0.21f, 0.21f, 0.03f, 8, cut);
            }
            else
            {
                var stone = new Color(0.53f, 0.56f, 0.60f);
                var dark = new Color(0.40f, 0.43f, 0.48f);
                var vein = new Color(0.52f, 0.72f, 0.84f);
                b.Ball(new Vector3(0f, 0.38f, 0f), new Vector3(0.62f, 0.55f, 0.52f), stone, 7, 4, 0.18f, 3);
                b.Ball(new Vector3(0.68f, 0.22f, 0.22f), new Vector3(0.38f, 0.32f, 0.36f), dark, 6, 4, 0.18f, 5);
                b.Ball(new Vector3(-0.58f, 0.18f, 0.34f), new Vector3(0.34f, 0.26f, 0.30f), dark, 6, 4, 0.18f, 8);
                b.Ball(new Vector3(0.18f, 0.12f, 0.72f), new Vector3(0.22f, 0.17f, 0.20f), stone, 6, 3, 0.18f, 9);
                for (int i = 0; i < 4; i++) // светлые жилы: по ним видно, что камень годный
                {
                    b.Transform = Matrix4x4.TRS(new Vector3(-0.28f + 0.2f * i, 0.72f - 0.05f * Mathf.Abs(i - 1.5f), 0.18f - 0.1f * (i % 2)), Quaternion.Euler(20f * i - 25f, 40f * i, 24f - 18f * i), Vector3.one);
                    b.Cone(Vector3.zero, 0.07f, 0f, 0.26f + 0.05f * (i % 2), 4, vein);
                }
                b.Transform = Matrix4x4.identity;
            }
            Transform t = b.ToObject(kind == MaterialKind.Wood ? "Поваленные стволы" : "Годный камень", parent, mats.Lit).transform;
            return t;
        }

        /// <summary>Топор или кирка в руке, древко вдоль +Z.</summary>
        public static Transform Tool(MaterialKind kind, Transform hand, WorldMaterials mats)
        {
            var steel = new Color(0.62f, 0.65f, 0.69f);
            var b = new LowPolyBuilder { Transform = Matrix4x4.TRS(new Vector3(0f, -0.06f, 0f), Quaternion.Euler(90f, 0f, 0f), Vector3.one) };
            b.Cone(new Vector3(0, -0.12f, 0), 0.018f, 0.016f, 0.72f, 6, new Color(0.46f, 0.34f, 0.23f));
            // После поворота древко смотрит вперёд, а лезвие вниз, по ходу удара
            if (kind == MaterialKind.Wood) b.Box(new Vector3(0, 0.54f, 0.07f), new Vector3(0.03f, 0.13f, 0.18f), steel);
            else
            {
                b.Box(new Vector3(0, 0.55f, 0.10f), new Vector3(0.035f, 0.05f, 0.24f), steel);
                b.Box(new Vector3(0, 0.55f, -0.09f), new Vector3(0.035f, 0.04f, 0.16f), steel);
            }
            Transform t = b.ToObject("Инструмент", hand, mats.Lit).transform;
            t.gameObject.SetActive(false);
            return t;
        }

        /// <summary>Человек на ногах (рыбак).</summary>
        public static Transform Person(Transform parent, WorldMaterials mats)
        {
            var b = new LowPolyBuilder();
            b.Cone(Vector3.zero, 0.42f, 0.26f, 1.25f, 7, new Color(0.42f, 0.44f, 0.36f));
            b.Cone(new Vector3(0, 0.62f, 0), 0.38f, 0.37f, 0.1f, 7, Red);
            b.Ball(new Vector3(0, 1.25f, 0), new Vector3(0.36f, 0.16f, 0.25f), new Color(0.38f, 0.40f, 0.33f), 7, 3);
            b.Ball(new Vector3(0, 1.56f, 0.02f), new Vector3(0.18f, 0.22f, 0.19f), Skin, 7, 4);
            b.Cone(new Vector3(0, 1.32f, 0.14f), 0.02f, 0.11f, 0.2f, 5, new Color(0.85f, 0.85f, 0.83f));
            b.Cone(new Vector3(0, 1.64f, 0), 0.45f, 0.06f, 0.28f, 8, new Color(0.74f, 0.62f, 0.38f));
            b.Transform = Matrix4x4.TRS(new Vector3(0.42f, 0.7f, 0.2f), Quaternion.Euler(35f, 0, 0), Vector3.one);
            b.Cone(Vector3.zero, 0.03f, 0.015f, 3.2f, 4, Wood);
            b.Transform = Matrix4x4.identity;
            return b.ToObject("Рыбак", parent, mats.Lit).transform;
        }

        /// <summary>Модель врага по id юнита. Кого не знаем, тот выглядит мракуном.</summary>
        public static Transform Foe(string unitId, Transform parent, WorldMaterials mats, float rnd)
        {
            Transform ready = FoeModel.Create(unitId, parent, rnd);
            if (ready != null) return ready;
            switch (unitId)
            {
                case DefaultContent.Haunt: return Haunt(parent, mats, rnd);
                case DefaultContent.Regul: return Regul(parent, mats, rnd, false);
                case DefaultContent.RegulShooter: return Regul(parent, mats, rnd, true);
                default: return FoeModels.Create(unitId, parent, mats, rnd) ?? Darkling(parent, mats, rnd);
            }
        }

        /// <summary>Регул: глухой шлем, серая сталь, тёмный плащ. Пехотинец с копьём и щитом, стрелок с самострелом.</summary>
        private static Transform Regul(Transform parent, WorldMaterials mats, float rnd, bool shooter)
        {
            var root = new GameObject(shooter ? "Стрелок Регулов" : "Регул").transform;
            root.SetParent(parent, false);
            Color steel = Vary(new Color(0.68f, 0.70f, 0.74f), rnd, 0.2f);
            var dark = new Color(0.31f, 0.32f, 0.37f);
            // Щитники в красном, стрелки в бурой коже с капюшоном: издали их не спутать
            var red = new Color(0.60f, 0.15f, 0.16f);
            Color cloak = shooter ? new Color(0.40f, 0.31f, 0.19f) : red;
            if (shooter) steel = new Color(0.36f, 0.30f, 0.24f);
            var b = new LowPolyBuilder();
            for (int side = -1; side <= 1; side += 2)
            {
                b.Cone(new Vector3(side * 0.13f, 0f, 0f), 0.09f, 0.12f, 0.85f, 6, dark);
                b.Box(new Vector3(side * 0.13f, 0.05f, 0.06f), new Vector3(0.14f, 0.10f, 0.30f), dark);
                b.Ball(new Vector3(side * 0.31f, 1.42f, 0f), new Vector3(0.14f, 0.12f, 0.15f), steel, 6, 4);
                b.Transform = Matrix4x4.TRS(new Vector3(side * 0.34f, 1.40f, 0.02f), Quaternion.Euler(140f, 0f, side * 8f), Vector3.one);
                b.Cone(Vector3.zero, 0.08f, 0.06f, 0.58f, 6, dark);
                b.Transform = Matrix4x4.identity;
            }
            b.Cone(new Vector3(0, 0.62f, 0), 0.30f, 0.20f, 0.32f, 8, dark);
            b.Cone(new Vector3(0, 0.88f, 0), 0.20f, 0.29f, 0.58f, 8, steel);
            b.Cone(new Vector3(0, 0.90f, -0.16f), 0.30f, 0.20f, 0.58f, 7, cloak);
            b.Cone(new Vector3(0, 0.30f, -0.22f), 0.36f, 0.30f, 0.62f, 7, cloak);
            b.Cone(new Vector3(0, 1.48f, 0), 0.15f, 0.17f, 0.26f, 8, steel);
            b.Cone(new Vector3(0, 1.74f, 0), 0.17f, 0.03f, 0.16f, 8, steel);
            if (shooter)
            {
                b.Cone(new Vector3(0, 1.50f, -0.04f), 0.27f, 0.06f, 0.52f, 9, cloak); // капюшон
                b.Box(new Vector3(0, 1.36f, 0.24f), new Vector3(0.44f, 0.09f, 0.05f), red);
                b.Cone(new Vector3(-0.22f, 0.95f, -0.36f), 0.09f, 0.10f, 0.62f, 7, Bark); // колчан
                b.Box(new Vector3(0.10f, 1.08f, 0.48f), new Vector3(0.07f, 0.07f, 0.62f), Wood);
                b.Box(new Vector3(0.10f, 1.10f, 0.72f), new Vector3(0.90f, 0.06f, 0.07f), dark);
            }
            else
            {
                b.Box(new Vector3(-0.32f, 0.98f, 0.40f), new Vector3(0.46f, 0.86f, 0.06f), cloak);
                b.Box(new Vector3(-0.32f, 0.98f, 0.44f), new Vector3(0.10f, 0.70f, 0.04f), steel);
                b.Transform = Matrix4x4.TRS(new Vector3(0.40f, 0.30f, 0.36f), Quaternion.Euler(12f, 0f, 0f), Vector3.one);
                b.Cone(Vector3.zero, 0.025f, 0.022f, 1.85f, 5, Wood);
                b.Cone(new Vector3(0, 1.85f, 0), 0.06f, 0f, 0.26f, 4, steel);
                b.Transform = Matrix4x4.identity;
            }
            b.ToObject("Модель", root, mats.Lit);
            var glow = new LowPolyBuilder(); // щель шлема
            glow.Box(new Vector3(0, 1.63f, 0.165f), new Vector3(0.17f, 0.025f, 0.02f), new Color(0.85f, 0.88f, 0.95f));
            glow.ToObject("Глаза", root, mats.Glow, false);
            return root;
        }

        /// <summary>Мракун: сгорбленный, когтистый, с горящими глазами.</summary>
        public static Transform Darkling(Transform parent, WorldMaterials mats, float rnd)
        {
            var root = new GameObject("Мракун").transform;
            root.SetParent(parent, false);
            Color hide = Vary(new Color(0.17f, 0.15f, 0.21f), rnd, 0.5f);
            var b = new LowPolyBuilder();
            b.Transform = Matrix4x4.TRS(new Vector3(0, 0.55f, -0.1f), Quaternion.Euler(28f, 0, 0), Vector3.one);
            b.Cone(new Vector3(0, -0.2f, 0), 0.34f, 0.48f, 0.95f, 6, hide);
            b.Transform = Matrix4x4.identity;
            b.Ball(new Vector3(0, 1.38f, 0.3f), new Vector3(0.56f, 0.33f, 0.4f), hide, 7, 4, 0.1f, 3);
            b.Ball(new Vector3(0, 1.45f, 0.72f), new Vector3(0.24f, 0.23f, 0.28f), Vary(hide, 1f, 0.4f), 6, 4);
            for (int i = 0; i < 4; i++)
                b.Cone(new Vector3(0, 1.62f - i * 0.17f, 0.12f - i * 0.16f), 0.1f, 0f, 0.34f, 4, new Color(0.42f, 0.36f, 0.40f));
            for (int side = -1; side <= 1; side += 2)
            {
                b.Cone(new Vector3(side * 0.13f, 1.6f, 0.66f), 0.06f, 0f, 0.36f, 4, new Color(0.42f, 0.36f, 0.40f));
                b.Transform = Matrix4x4.TRS(new Vector3(side * 0.56f, 1.3f, 0.35f), Quaternion.Euler(162f, 0, side * 10f), Vector3.one);
                b.Cone(Vector3.zero, 0.13f, 0.09f, 0.95f, 5, hide);
                b.Cone(new Vector3(0, 0.93f, 0), 0.12f, 0f, 0.32f, 4, new Color(0.62f, 0.56f, 0.50f));
                b.Transform = Matrix4x4.identity;
                b.Cone(new Vector3(side * 0.2f, 0, -0.05f), 0.11f, 0.15f, 0.6f, 5, hide);
            }
            b.ToObject("Модель", root, mats.Lit);
            var glow = new LowPolyBuilder();
            glow.Ball(new Vector3(-0.1f, 1.5f, 0.97f), new Vector3(0.05f, 0.04f, 0.04f), new Color(1f, 0.45f, 0.15f), 4, 2);
            glow.Ball(new Vector3(0.1f, 1.5f, 0.97f), new Vector3(0.05f, 0.04f, 0.04f), new Color(1f, 0.45f, 0.15f), 4, 2);
            glow.ToObject("Глаза", root, mats.Glow, false);
            return root;
        }

        /// <summary>Блазень: высокий, бледный, плывёт над землёй.</summary>
        public static Transform Haunt(Transform parent, WorldMaterials mats, float rnd)
        {
            var root = new GameObject("Блазень").transform;
            root.SetParent(parent, false);
            Color veil = Vary(new Color(0.56f, 0.63f, 0.70f), rnd, 0.3f);
            var b = new LowPolyBuilder();
            b.Cone(new Vector3(0, 0.5f, 0), 0.12f, 0.42f, 0.7f, 6, Vary(veil, 0f, 0.4f));
            b.Cone(new Vector3(0, 1.2f, 0), 0.42f, 0.3f, 0.8f, 6, veil);
            b.Cone(new Vector3(0, 1.95f, -0.03f), 0.31f, 0.05f, 0.6f, 6, Vary(veil, 1f, 0.2f));
            b.Ball(new Vector3(0, 2.1f, 0.13f), new Vector3(0.17f, 0.21f, 0.16f), new Color(0.07f, 0.08f, 0.12f), 6, 4);
            for (int side = -1; side <= 1; side += 2)
            {
                b.Transform = Matrix4x4.TRS(new Vector3(side * 0.35f, 1.85f, 0.05f), Quaternion.Euler(125f, side * 15f, 0), Vector3.one);
                b.Cone(Vector3.zero, 0.09f, 0.17f, 0.8f, 5, veil);
            }
            b.Transform = Matrix4x4.identity;
            b.ToObject("Модель", root, mats.Lit);
            var glow = new LowPolyBuilder();
            glow.Ball(new Vector3(-0.07f, 2.13f, 0.28f), new Vector3(0.035f, 0.05f, 0.03f), new Color(0.55f, 0.95f, 1f), 4, 2);
            glow.Ball(new Vector3(0.07f, 2.13f, 0.28f), new Vector3(0.035f, 0.05f, 0.03f), new Color(0.55f, 0.95f, 1f), 4, 2);
            glow.ToObject("Глаза", root, mats.Glow, false);
            return root;
        }
    }

    /// <summary>Дрожание пламени.</summary>
    public class FlameFlicker : MonoBehaviour
    {
        private void Update()
        {
            float t = Time.time * 9f + transform.position.x * 3f;
            float s = 1f + 0.14f * Mathf.Sin(t) + 0.09f * Mathf.Sin(t * 2.3f);
            transform.localScale = new Vector3(1f, s, 1f);
            transform.localRotation = Quaternion.Euler(0f, t * 6f, 0f);
        }
    }
}
