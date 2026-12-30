using System.Collections.Generic;
using UnityEngine;
using Valkyrie.Core.Crafting;
using Valkyrie.Core.Skirmish;

namespace Valkyrie.Game.World
{
    /// <summary>
    /// Герой: скелет из отдельных частей и анимация кодом. Одежда и доспехи сюда не входят,
    /// их надевает HeroOutfit на те же кости. Смотрит вдоль +Z, ступни на высоте 0.
    /// Чтобы добавить движение (удар, блок), поворачивайте кости после вызова Animate.
    /// </summary>
    public class HeroFigure : MonoBehaviour
    {
        public Transform Hips;
        public Transform Torso;
        public Transform Head;
        public Transform Braid;
        // 0 — левая сторона, 1 — правая
        public readonly Transform[] UpperArm = new Transform[2];
        public readonly Transform[] Forearm = new Transform[2];
        public readonly Transform[] Hand = new Transform[2];
        public readonly Transform[] Thigh = new Transform[2];
        public readonly Transform[] Shin = new Transform[2];
        public Transform Cape;         // может отсутствовать
        public Transform Skirt;        // может отсутствовать; на бегу раскрывается, чтобы колени не проходили насквозь
        public Transform Weapon;       // за спиной или в руке
        [System.NonSerialized] public WeaponKind WeaponKind;

        /// <summary>Сидит в седле: начало координат фигуры — точка седла.</summary>
        [System.NonSerialized] public bool Seated;
        /// <summary>Рубит дерево или камень: руки двигает вызывающий.</summary>
        [System.NonSerialized] public bool Working;
        /// <summary>0..1: наклон к земле, когда собирает траву.</summary>
        [System.NonSerialized] public float Crouch;

        private const float HipHeight = 0.93f;
        private float _phase;
        private float _speed;
        private float _air;

        private static readonly Color Skin = new Color(0.83f, 0.62f, 0.48f);
        private static readonly Color NeckShade = new Color(0.70f, 0.51f, 0.39f); // темнее лица, чтобы читался подбородок
        private static readonly Color Linen = new Color(0.60f, 0.55f, 0.46f); // поддёвка под любой одеждой

        // ------------------------------------------------------------------
        // Тело
        // ------------------------------------------------------------------

        public static HeroFigure Create(Transform parent, WorldMaterials mats, HeroLook look = null)
        {
            if (look == null) look = new HeroLook();
            var root = new GameObject(look.Name);
            root.transform.SetParent(parent, false);
            var f = root.AddComponent<HeroFigure>();

            f.Hips = Bone("Таз", root.transform, new Vector3(0f, HipHeight, 0f));
            f.Torso = Bone("Торс", f.Hips, new Vector3(0f, 0.08f, 0f));
            f.Head = Bone("Голова", f.Torso, new Vector3(0f, look.Female ? 0.50f : 0.485f, 0f));

            var b = new LowPolyBuilder();
            Flat(b, 0.72f);
            b.Cone(new Vector3(0, -0.12f, 0), 0.155f, 0.135f, 0.24f, 9, Linen);
            Attach(b, f.Hips, mats);

            b = new LowPolyBuilder();
            Flat(b, 0.68f);
            b.Cone(new Vector3(0, 0f, 0), 0.135f, 0.175f, 0.27f, 9, Linen);
            b.Cone(new Vector3(0, 0.27f, 0), 0.175f, 0.12f, 0.15f, 9, Linen);
            b.Transform = Matrix4x4.identity;
            if (look.Female) b.Cone(new Vector3(0, 0.38f, 0), 0.062f, 0.052f, 0.17f, 8, Skin);
            else b.Cone(new Vector3(0, 0.37f, -0.008f), 0.080f, 0.055f, 0.165f, 8, NeckShade);
            Attach(b, f.Torso, mats);

            BuildHead(f, mats, look.Hair, look.Female);
            f.Braid.gameObject.SetActive(look.Female);

            for (int side = 0; side < 2; side++)
            {
                float s = side == 0 ? -1f : 1f;
                f.UpperArm[side] = Bone("Плечо", f.Torso, new Vector3(s * 0.195f, 0.385f, 0f));
                f.Forearm[side] = Bone("Предплечье", f.UpperArm[side], new Vector3(0f, -0.27f, 0f));
                f.Hand[side] = Bone("Кисть", f.Forearm[side], new Vector3(0f, -0.24f, 0f));
                f.Thigh[side] = Bone("Бедро", f.Hips, new Vector3(s * 0.088f, -0.04f, 0f));
                f.Shin[side] = Bone("Голень", f.Thigh[side], new Vector3(0f, -0.42f, 0f));

                b = new LowPolyBuilder();
                b.Ball(Vector3.zero, new Vector3(0.062f, 0.062f, 0.062f), Skin, 7, 4);
                b.Cone(new Vector3(0, -0.27f, 0), 0.040f, 0.054f, 0.27f, 7, Skin);
                Attach(b, f.UpperArm[side], mats);
                b = new LowPolyBuilder();
                b.Ball(Vector3.zero, new Vector3(0.043f, 0.043f, 0.043f), Skin, 6, 4);
                b.Cone(new Vector3(0, -0.24f, 0), 0.028f, 0.042f, 0.24f, 7, Skin);
                Attach(b, f.Forearm[side], mats);
                b = new LowPolyBuilder();
                b.Ball(new Vector3(0, -0.055f, 0.005f), new Vector3(0.026f, 0.065f, 0.042f), Skin, 6, 4);
                Attach(b, f.Hand[side], mats);
                b = new LowPolyBuilder();
                b.Cone(new Vector3(0, -0.42f, 0), 0.056f, 0.082f, 0.44f, 8, Linen);
                Attach(b, f.Thigh[side], mats);
                b = new LowPolyBuilder();
                b.Ball(Vector3.zero, new Vector3(0.058f, 0.058f, 0.058f), Linen, 6, 4);
                b.Cone(new Vector3(0, -0.42f, 0), 0.040f, 0.056f, 0.42f, 7, Linen);
                b.Box(new Vector3(0, -0.445f, 0.05f), new Vector3(0.075f, 0.07f, 0.22f), Linen);
                Attach(b, f.Shin[side], mats);
            }
            return f;
        }

        private static void BuildHead(HeroFigure f, WorldMaterials mats, Color Hair, bool female)
        {
            var b = new LowPolyBuilder();
            b.Ball(new Vector3(0, 0.135f, 0.012f), new Vector3(0.088f, 0.122f, 0.10f), Skin, 9, 6);
            if (female) b.Ball(new Vector3(0, 0.055f, 0.045f), new Vector3(0.048f, 0.045f, 0.05f), Skin, 7, 4); // подбородок
            else
            {
                b.Box(new Vector3(0, 0.052f, 0.040f), new Vector3(0.122f, 0.060f, 0.095f), Skin); // широкая челюсть
                b.Box(new Vector3(0, 0.030f, 0.078f), new Vector3(0.062f, 0.036f, 0.036f), Skin);
            }
            b.Cone(new Vector3(0, 0.105f, 0.118f), 0.016f, 0.006f, 0.045f, 4, new Color(0.79f, 0.57f, 0.43f));
            b.Box(new Vector3(0, 0.072f, 0.102f), new Vector3(0.038f, 0.009f, 0.012f), new Color(0.66f, 0.36f, 0.31f));
            for (int side = -1; side <= 1; side += 2)
            {
                // У мужской головы глаза и брови повёрнуты по скуле, чтобы сбоку не торчали перед лицом
                float turn = female ? 0f : side * 24f;
                b.Transform = Matrix4x4.TRS(new Vector3(side * 0.036f, 0.148f, female ? 0.101f : 0.096f), Quaternion.Euler(0f, turn, 0f), Vector3.one);
                b.Box(Vector3.zero, new Vector3(0.026f, 0.014f, 0.012f), new Color(0.12f, 0.10f, 0.10f));
                b.Transform = Matrix4x4.TRS(new Vector3(side * 0.037f, 0.172f, female ? 0.100f : 0.093f), Quaternion.Euler(0f, turn, 0f), Vector3.one);
                b.Box(Vector3.zero, new Vector3(female ? 0.036f : 0.042f, female ? 0.008f : 0.013f, 0.014f), Hair);
            }
            b.Transform = Matrix4x4.identity;
            // Волосы: шапка сзади, пробор, пряди у лица
            b.Ball(new Vector3(0, 0.165f, -0.018f), new Vector3(0.102f, 0.118f, 0.108f), Hair, 9, 6);
            if (female)
            {
                b.Box(new Vector3(-0.092f, 0.11f, 0.03f), new Vector3(0.022f, 0.15f, 0.045f), Hair);
                b.Box(new Vector3(0.092f, 0.11f, 0.03f), new Vector3(0.022f, 0.15f, 0.045f), Hair);
            }
            else b.Ball(new Vector3(0, 0.215f, 0.005f), new Vector3(0.088f, 0.064f, 0.090f), Hair, 9, 6); // надо лбом
            Attach(b, f.Head, mats);

            f.Braid = Bone("Коса", f.Head, new Vector3(0f, 0.10f, -0.105f));
            b = new LowPolyBuilder();
            for (int i = 0; i < 6; i++)
                b.Ball(new Vector3((i % 2 == 0 ? 1 : -1) * 0.008f, -0.03f - i * 0.075f, 0f), new Vector3(0.036f - i * 0.002f, 0.048f, 0.034f - i * 0.002f), Hair, 6, 4);
            b.Cone(new Vector3(0, -0.47f, 0), 0.028f, 0.028f, 0.03f, 6, new Color(0.72f, 0.22f, 0.17f));
            b.Cone(new Vector3(0, -0.56f, 0), 0.006f, 0.024f, 0.09f, 6, Hair);
            Attach(b, f.Braid, mats);
        }

        public static Transform Bone(string name, Transform parent, Vector3 pivot)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = pivot;
            return t;
        }

        // Тело в плане — овал, а не круг
        private static void Flat(LowPolyBuilder b, float depth)
        {
            b.Transform = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(1f, 1f, depth));
        }

        private static void Attach(LowPolyBuilder b, Transform bone, WorldMaterials mats) { b.ToObject("Тело", bone, mats.Lit); }

        // ------------------------------------------------------------------
        // Движение
        // ------------------------------------------------------------------

        /// <summary>speed — метры в секунду по земле, airborne — в прыжке или падении.</summary>
        public void Animate(float speed, bool airborne, float dt)
        {
            if (_model != null) MoveModel(speed);
            if (_feet != null) _feet.Planted = !Seated && !airborne;
            if (_knows.Contains("Airborne")) _animator.SetBool("Airborne", airborne && !Seated);
            _speed = Mathf.Lerp(_speed, speed, 1f - Mathf.Exp(-12f * dt));
            _air = Mathf.MoveTowards(_air, airborne && !Seated ? 1f : 0f, dt * 7f);
            if (Seated) { Sit(); return; }

            float run = Mathf.Clamp01(_speed / 6f);
            float sprint = Mathf.Clamp01((_speed - 6f) / 3.2f);
            _phase = Mathf.Repeat(_phase + dt * (_speed > 0.15f ? 3.5f + _speed * 1.25f : 0f), Mathf.PI * 2f);
            float breath = Mathf.Sin(Time.time * 1.8f);

            for (int side = 0; side < 2; side++)
            {
                float p = _phase + side * Mathf.PI;
                float swing = Mathf.Sin(p);
                float recover = Mathf.Max(0f, Mathf.Cos(p)); // нога летит вперёд согнутой
                float thigh = -swing * Mathf.Lerp(34f, 48f, sprint) * run - 8f * run;
                float shin = (recover * Mathf.Lerp(62f, 88f, sprint) + 12f) * run;
                // В прыжке одна нога поджата, другая тянется вниз
                thigh = Mathf.Lerp(thigh, side == 0 ? -52f : -8f, _air);
                shin = Mathf.Lerp(shin, side == 0 ? 72f : 26f, _air);
                thigh = Mathf.Lerp(thigh, side == 0 ? -96f : -28f, Crouch);
                shin = Mathf.Lerp(shin, side == 0 ? 104f : 112f, Crouch);
                Thigh[side].localRotation = Quaternion.Euler(thigh, 0f, 0f);
                Shin[side].localRotation = Quaternion.Euler(shin, 0f, 0f);

                float s = side == 0 ? -1f : 1f;
                float arm = swing * Mathf.Lerp(34f, 46f, sprint) * run + 6f * run;
                float elbow = -14f - 62f * run;
                float spread = s * (7f + breath * 0.8f);
                arm = Mathf.Lerp(arm, side == 0 ? -38f : 24f, _air);
                spread = Mathf.Lerp(spread, s * 38f, _air);
                arm = Mathf.Lerp(arm, side == 1 ? -62f : -20f, Crouch);
                elbow = Mathf.Lerp(elbow, -12f, Crouch);
                UpperArm[side].localRotation = Quaternion.Euler(arm, 0f, spread);
                Forearm[side].localRotation = Quaternion.Euler(elbow, 0f, 0f);
            }

            float bob = Mathf.Abs(Mathf.Cos(_phase)) * 0.055f * run - 0.03f * run;
            Hips.localPosition = new Vector3(0f, HipHeight + bob * (1f - _air) - 0.42f * Crouch, 0f);
            Hips.localRotation = Quaternion.Euler(0f, Mathf.Sin(_phase) * -6f * run, 0f);
            Torso.localRotation = Quaternion.Euler(6f * run + 8f * sprint + 48f * Crouch + breath * 0.6f, Mathf.Sin(_phase) * 11f * run, 0f);
            Head.localRotation = Quaternion.Euler(-4f * run - 6f * sprint - 14f * Crouch, Mathf.Sin(_phase) * -5f * run, 0f);
            Braid.localRotation = Quaternion.Euler(8f + 34f * run + 14f * sprint + Mathf.Sin(_phase * 2f) * 6f * run + breath, Mathf.Sin(_phase) * 10f * run, 0f);
            Drape(run, sprint);
        }

        // ------------------------------------------------------------------
        // Готовая модель
        // ------------------------------------------------------------------

        private const float ModelTopSpeed = 9.2f; // до спринта у моделей свои циклы шага и бега, быстрее ускоряем спринт
        private Transform _model;
        private Animator _animator;
        private Renderer[] _plain;   // части фигуры из кода, которые модель собой заменяет
        private bool _plainShown = true, _veiled;
        private bool _canRide, _canChop, _canGather, _chopping, _gathering;
        private Transform _sword, _ownAxe;
        private FootPlant _feet;
        private Blinker _eyes;

        /// <summary>Правая кисть модели: начало координат в хвате, +Z вдоль рукояти, −Y вниз по ходу удара. Пусто, если рубить модель не умеет.</summary>
        public Transform ToolHand { get; private set; }
        private Transform _leftHand;
        /// <summary>Кисть, в которой повод. Пусто, если всадника не видно или в левой руке лук.</summary>
        public Transform ReinHand { get { return Seated && !_plainShown && !(_drawn && WeaponKind == WeaponKind.Bow) ? _leftHand : null; } }
        private readonly Transform[] _tread = new Transform[2];
        /// <summary>Подушечка стопы верхом, 0 левая: сюда приходит стремя. Пусто, если у модели такой точки нет.</summary>
        public Transform Tread(int side) { return Seated && !_plainShown ? _tread[side] : null; }
        /// <summary>У модели свой топор, рисовать его из кода не нужно.</summary>
        public bool HasOwnAxe { get { return _ownAxe != null; } }
        /// <summary>Как повернуть инструмент из кода в этой кисти: у некоторых моделей рукоять смотрит в обратную сторону, судим по их собственному топору.</summary>
        public Quaternion ToolTurn { get; private set; } = Quaternion.identity;
        /// <summary>В руках кирка, а не топор.</summary>
        [System.NonSerialized] public bool WithPick;

        /// <summary>
        /// Показать вместо фигуры из кода модель Resources/Models/&lt;id&gt;, если она есть. Вызывать, когда герой уже одет.
        /// Умеет ли модель сидеть в седле и рубить, видно по параметрам аниматора Riding и Chop; без них там видна прежняя фигура.
        /// </summary>
        public void UseModel(string id, System.Func<float, float, float> ground = null)
        {
            GameObject prefab = string.IsNullOrEmpty(id) ? null : Resources.Load<GameObject>("Models/" + id);
            if (prefab == null) return;
            _plain = PlainParts();
            _model = Instantiate(prefab, transform, false).transform;
            _model.gameObject.AddComponent<ReadyModel>();
            _eyes = Blinker.Attach(_model);
            SkinLight.Apply(_model);
            _animator = _model.GetComponentInChildren<Animator>();
            if (_animator != null)
            {
                _animator.applyRootMotion = false;
                foreach (AnimatorControllerParameter p in _animator.parameters)
                {
                    _knows.Add(p.name);
                    if (p.name == "Riding") _canRide = true;
                    if (p.name == "Chop") _canChop = true;
                    if (p.name == "Gather") _canGather = true;
                }
            }
            foreach (Transform t in _model.GetComponentsInChildren<Transform>(true))
                if (t.name == "ReinHand" || t.name == "LeftHand" && _leftHand == null) _leftHand = t; // своя точка хвата точнее запястья
                else if (t.name == "TreadL") _tread[0] = t;
                else if (t.name == "TreadR") _tread[1] = t;
            if (_canChop)
                foreach (Transform t in _model.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name == "RightHand") ToolHand = t;
                    if (t.name == "Sword") _sword = t;
                    if (t.name == "ToolAxe" || t.name == "Axe" && _ownAxe == null) _ownAxe = t;
                }
            if (_ownAxe != null)
            {
                var axe = _ownAxe.GetComponentInChildren<MeshFilter>(true);
                if (ToolHand != null && axe != null && ToolHand.InverseTransformPoint(axe.transform.TransformPoint(axe.sharedMesh.bounds.center)).z < 0f)
                    ToolTurn = Quaternion.Euler(0f, 180f, 0f);
                _ownAxe.gameObject.SetActive(false);
            }
            foreach (Transform t in _model.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "ArmorPlate") _plate = t;
                if (t.name == "ArmorLeather") _leather = t;
                if (t.name == "Scabbard") _scabbard = t;
                foreach (WeaponKind kind in System.Enum.GetValues(typeof(WeaponKind)))
                    if (_knows.Contains("Weapon") && (t.name == kind.ToString() || t.name == kind + "Back")) _arms[t.name] = t;
            }
            if (_arms.Count > 0) _sword = null; // оружие показывает ShowArms
            ShowArms();
            if (_animator != null && ground != null)
            {
                // На самом объекте героя: его высота и есть высота земли под ним
                _feet = gameObject.AddComponent<FootPlant>();
                if (_feet.Bind(_animator)) _feet.Ground = ground;
            }
            MoveModel(0f);
        }

        private void MoveModel(float speed)
        {
            bool plain = Seated && !_canRide || Working && ToolHand == null;
            if (_plainShown != plain)
            {
                _plainShown = plain;
                foreach (Renderer r in _plain) if (r != null) r.enabled = plain;
                _model.gameObject.SetActive(!plain);
            }
            if (plain) return;
            if (_animator != null)
            {
                _animator.SetFloat("Speed", speed);
                _animator.speed = Seated || Working ? 1f : Mathf.Clamp(speed / ModelTopSpeed, 1f, 1.5f);
            }
            if (_canRide && _animator.GetBool("Riding") != Seated)
            {
                _animator.SetBool("Riding", Seated);
                _animator.Update(0f); // начать переход, а потом промотать его
                _animator.Update(0.4f); // переход не показываем: иначе герой миг стоит на седле
            }
            if (ToolHand != null && _chopping != Working)
            {
                _chopping = Working;
                if (Working) _animator.SetTrigger("Chop");
                else _animator.Rebind(); // работу могли прервать на замахе
                if (_ownAxe != null) _ownAxe.gameObject.SetActive(Working && !WithPick);
            }
            bool gather = Crouch > 0f;
            if (_canGather && gather && !_gathering) _animator.SetTrigger("Gather");
            _gathering = gather;
            bool free = !Working && !(_canGather && gather);
            if (_handsFree != free) { _handsFree = free; ShowArms(); }
            bool sword = free && (!Seated || _drawn); // в дороге верхом меч убран, в битве он в руке
            if (_sword != null && _sword.gameObject.activeSelf != sword) _sword.gameObject.SetActive(sword);
            _model.localRotation = Quaternion.Euler(_canGather ? 0f : 28f * Crouch, 0f, 0f); // не умеет приседать, тогда просто клонится
        }

        /// <summary>Готовая модель на экране вместо фигуры из кода.</summary>
        public bool HasModel { get { return _model != null; } }
        /// <summary>Есть ли у модели такое движение.</summary>
        public bool Knows(string parameter) { return _knows.Contains(parameter); }

        /// <summary>Откуда вылетает снаряд: своя точка модели, иначе левая рука: в ней и лук, и волшебство. У фигуры из кода — конец оружия.</summary>
        public Vector3 ShotFrom(bool bow)
        {
            if (_model != null)
            {
                Transform hand = null;
                foreach (Transform t in _model.GetComponentsInChildren<Transform>()) // только видимые части: точка есть у каждого лука и посоха
                {
                    if (t.name == "Muzzle") return t.position;
                    if (t.name == "LeftHand") hand = t;
                }
                if (hand != null) return hand.position;
            }
            return Weapon != null ? Weapon.TransformPoint(0f, bow ? 0f : 0.85f, 0f) : transform.position + Vector3.up * 1.2f;
        }

        /// <summary>Пауза в личном бою: модель замирает вместе со временем.</summary>
        public void Hold(bool on)
        {
            if (_animator != null) _animator.enabled = !on;
            if (_feet != null) _feet.Held = on;
        }

        private readonly HashSet<string> _knows = new HashSet<string>(); // параметры аниматора модели
        private readonly Dictionary<string, Transform> _arms = new Dictionary<string, Transform>();
        private Transform _plate, _leather, _scabbard;
        private int _tier;
        private bool _drawn, _isPlate, _armed, _handsFree = true;

        /// <summary>Что надето и взято. Модель покажет это, если такие части у неё есть.</summary>
        public void Dress(WeaponDef weapon, bool plate)
        {
            _armed = weapon != null;
            if (_armed) { _tier = weapon.Tier; WeaponKind = weapon.Kind; }
            _isPlate = plate;
            ShowArms();
        }

        private void ShowArms()
        {
            if (_model == null) return;
            if (_eyes != null) _eyes.Squint = _drawn ? 35f : 0f; // в бою взгляд жёстче
            if (_plate != null) _plate.gameObject.SetActive(_isPlate);
            if (_leather != null) _leather.gameObject.SetActive(!_isPlate || _plate == null); // лат у модели может не быть, тогда остаётся своя одежда
            foreach (KeyValuePair<string, Transform> arm in _arms)
            {
                bool on = _armed && arm.Key == WeaponKind + (_drawn && _handsFree ? "" : "Back"); // за работой оружие за спиной
                arm.Value.gameObject.SetActive(on);
                if (on) foreach (Transform t in arm.Value) if (t.name.StartsWith("Tier")) t.gameObject.SetActive(t.name == "Tier" + _tier);
            }
            if (_scabbard != null) _scabbard.gameObject.SetActive(_armed && WeaponKind == WeaponKind.Sword); // ножны нужны только мечу
            if (_knows.Contains("Weapon")) _animator.SetInteger("Weapon", _armed ? (int)WeaponKind : -1);
            if (_knows.Contains("Combat")) _animator.SetBool("Combat", _drawn);
        }

        // --- Личный бой ---

        private HeroAction _shownAction = HeroAction.Free;
        private float _shownTime;

        /// <summary>
        /// Показать действие личного боя готовой моделью. Чего её аниматор не умеет, то пропускается.
        /// modelHit — на какой секунде достаёт удар в собственном клипе простых моделей.
        /// </summary>
        public void Fight(Skirmish k, float modelHit)
        {
            if (_model == null || _animator == null) return;
            bool full = _knows.Contains("Combo"); // боевые клипы по длине ударов
            bool began = k.Action != _shownAction || k.ActionTime < _shownTime;
            _shownAction = k.Action;
            _shownTime = k.ActionTime;
            _animator.speed = 1f;
            if (_knows.Contains("Block"))
            {
                // Защита включается сразу, и поза не должна ждать, пока доиграет пропущенный удар
                bool raise = k.Blocking && !_animator.GetBool("Block");
                _animator.SetBool("Block", k.Blocking);
                if (raise)
                {
                    int own = Animator.StringToHash("Block_" + WeaponKind.ToString().ToLowerInvariant()); // у некоторых моделей стойка своя для каждого оружия
                    int state = _animator.HasState(0, BlockState) ? BlockState : own;
                    if (_animator.HasState(0, state))
                    {
                        FreeHands();
                        _animator.CrossFadeInFixedTime(state, 0.06f, 0);
                    }
                }
            }
            if (k.Action == HeroAction.Attack && !full) // свой клип длиннее: до попадания и после играем с разной скоростью
                _animator.speed = k.ActionTime < k.SwingHitAt ? modelHit / k.SwingHitAt : modelHit / Mathf.Max(0.05f, k.SwingTime - k.SwingHitAt);
            if (!began) return;
            switch (k.Action)
            {
                case HeroAction.Attack:
                    if (full) _animator.SetInteger("Combo", k.ComboStep);
                    if (_knows.Contains("AttackSpeed")) _animator.SetFloat("AttackSpeed", 1f);
                    if (!full && _animator.HasState(0, AttackState)) _animator.Play(AttackState, 0, 0f); // серия: каждый удар с начала
                    else Trigger("Attack");
                    break;
                case HeroAction.Dodge:
                    FreeHands();
                    if (_animator.HasState(0, DodgeState)) _animator.CrossFadeInFixedTime(DodgeState, 0.05f, 0); // сразу, даже посреди пропущенного удара
                    else Trigger("Dodge");
                    break;
                case HeroAction.Wave: Trigger("Wave"); break;
                case HeroAction.Drink: Trigger("Drink"); break;
                case HeroAction.Stagger: FreeHands(); Trigger("Hit"); break;
                case HeroAction.Down:
                    if (_knows.Contains("Down")) _animator.SetBool("Down", true);
                    else Trigger("Die");
                    break;
            }
        }

        private static readonly int AttackState = Animator.StringToHash("Attack"), BlockState = Animator.StringToHash("Block"), DodgeState = Animator.StringToHash("Dodge"), NoneState = Animator.StringToHash("None");

        /// <summary>Прервать удар: забыть нажатие и снять выстрел, который идёт отдельным слоем рук поверх шага.</summary>
        private void FreeHands()
        {
            if (_knows.Contains("Attack")) _animator.ResetTrigger("Attack");
            for (int layer = 1; layer < _animator.layerCount; layer++)
                if (_animator.HasState(layer, NoneState)) _animator.CrossFadeInFixedTime(NoneState, 0.05f, layer);
        }

        private void Trigger(string name) { if (_knows.Contains(name)) _animator.SetTrigger(name); }

        /// <summary>Скорость в осях героя: вправо и вперёд, м/с.</summary>
        public void Drift(float right, float forward)
        {
            if (_knows.Contains("MoveX")) _animator.SetFloat("MoveX", right);
            if (_knows.Contains("MoveZ")) _animator.SetFloat("MoveZ", forward);
        }

        private Renderer[] PlainParts() { return GetComponentsInChildren<Renderer>(true); }

        /// <summary>Детали фигуры из кода сменились (новое оружие): под готовой моделью их тоже не видно.</summary>
        public void HidePlain()
        {
            if (_model == null) return;
            var parts = new List<Renderer>();
            foreach (Renderer r in PlainParts()) if (!r.transform.IsChildOf(_model)) parts.Add(r);
            _plain = parts.ToArray();
            foreach (Renderer r in _plain) r.enabled = _plainShown;
        }

        public bool Veiled { get { return _veiled; } }

        /// <summary>Фигура заслоняет ведущего от камеры: остаётся только тень.</summary>
        public void Veil(bool on)
        {
            if (_veiled == on) return;
            _veiled = on;
            if (on) _shadow.Hide(transform);
            else _shadow.Show();
        }

        private readonly ShadowVeil _shadow = new ShadowVeil();

        private void Sit()
        {
            float pace = Mathf.Clamp01(_speed / 15f);
            float t = Time.time;
            Hips.localPosition = new Vector3(0f, 0.12f, 0f);
            Hips.localRotation = Quaternion.identity;
            Torso.localRotation = Quaternion.Euler(4f + 20f * pace + Mathf.Sin(t * 1.8f), 0f, 0f);
            Head.localRotation = Quaternion.Euler(-14f * pace, 0f, 0f);
            Braid.localRotation = Quaternion.Euler(8f + 40f * pace + Mathf.Sin(t * 7f) * 5f * pace, 0f, 0f);
            for (int side = 0; side < 2; side++)
            {
                float s = side == 0 ? -1f : 1f;
                Thigh[side].localRotation = Quaternion.Euler(-37f, 0f, s * 15f); // стопа приходится в стремя готового коня
                Shin[side].localRotation = Quaternion.Euler(66f, 0f, s * 12f);
                UpperArm[side].localRotation = Quaternion.Euler(-34f - 8f * pace, 0f, s * 8f);
                Forearm[side].localRotation = Quaternion.Euler(-46f, s * -14f, 0f);
            }
            Drape(pace, pace);
        }

        private void Drape(float run, float sprint)
        {
            float open = Mathf.Max(Seated ? 0.65f : 0.28f * run + 0.14f * sprint, Mathf.Max(0.5f * _air, 0.7f * Crouch));
            if (Skirt != null) Skirt.localScale = new Vector3(1f + open * 0.25f, 1f, 1f + open);
            if (Cape == null) return;
            float flutter = Mathf.Sin(Time.time * (3f + 6f * run)) * (2f + 5f * run);
            Cape.localRotation = Quaternion.Euler(6f + 24f * run + 12f * sprint + 20f * _air + flutter, 0f, 0f);
        }

        // ------------------------------------------------------------------
        // Оружие
        // ------------------------------------------------------------------

        /// <summary>true — оружие в руке, false — за спиной.</summary>
        public void DrawWeapon(bool drawn)
        {
            _drawn = drawn;
            ShowArms();
            if (Weapon == null) return;
            if (WeaponKind == WeaponKind.Bow)
            {
                // Лук держат в левой руке стоймя, правая тянет тетиву
                Weapon.SetParent(drawn ? Hand[0] : Torso, false);
                Weapon.localPosition = drawn ? new Vector3(0f, -0.05f, 0.02f) : new Vector3(0f, 0.20f, -0.20f);
                Weapon.localRotation = drawn ? Quaternion.identity : Quaternion.Euler(0f, 180f, 35f);
                return;
            }
            // Меч и топор за спиной висят рукоятью вверх, древки торчат над плечом
            bool hilt = WeaponKind == WeaponKind.Sword || WeaponKind == WeaponKind.Axe;
            Weapon.SetParent(drawn ? Hand[1] : Torso, false);
            Weapon.localPosition = drawn ? new Vector3(0f, -0.06f, 0f) : hilt ? new Vector3(0.21f, 0.50f, -0.21f) : new Vector3(0.06f, 0.22f, -0.21f);
            Weapon.localRotation = drawn ? Quaternion.Euler(90f, 0f, 0f) : Quaternion.Euler(hilt ? 10f : 0f, 0f, hilt ? 152f : 28f); // клинок лежит поверх накидки
            if (!drawn && WeaponKind == WeaponKind.Axe) Weapon.localRotation *= Quaternion.Euler(0f, 90f, 0f); // лезвие плашмя к спине
        }
    }
}
