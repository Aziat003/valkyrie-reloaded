using UnityEngine;
using Valkyrie.Core.Battle;
using Valkyrie.Core.Content;
using Valkyrie.Core.Crafting;
using Valkyrie.Core.Data;
using Valkyrie.Game.World;

namespace Valkyrie.Game.Views
{
    /// <summary>
    /// Одна фигура на поле боя и её движения: стойка, шаг, удар, выстрел, вздрагивание, падение.
    /// Create сначала ищет готовую модель Resources/Models/&lt;id юнита или героя&gt; (аниматор с параметрами Speed, Attack, Hit, Die),
    /// а если её нет, строит фигуру из кода. Новые модели подключаются только здесь.
    /// </summary>
    public class BattleFigure : MonoBehaviour
    {
        private const float AttackTime = 0.5f;
        /// <summary>Через сколько клинок достаёт врага у готовой модели; у фигур из кода удар короче.</summary>
        public const float ModelHitTime = 0.47f;
        /// <summary>Через сколько готовая модель спускает тетиву.</summary>
        public const float ModelShotTime = 0.57f;
        public bool IsModel { get { return _animator != null; } }
        /// <summary>Через сколько эта модель достаёт врага: у врагов удар короче, чем у героев.</summary>
        public float HitMoment { get; private set; }
        private const float FallTime = 0.45f;
        private const float LieTime = 1.6f;    // сколько павший лежит, прежде чем уйти в землю

        public bool Fallen { get; private set; }
        /// <summary>Место в строю отряда, от его середины.</summary>
        [System.NonSerialized] public Vector3 Slot;
        /// <summary>Высота земли поля: по ней ложится павший враг с готовой моделью.</summary>
        [System.NonSerialized] public System.Func<float, float, float> Ground;

        private Transform _body;               // наклоняется; сам объект стоит на месте в строю
        private HeroFigure _hero;
        private RiderFigure _horse;
        private Animator _animator;
        private bool _floats, _foe;
        private FoeBuild _build;
        private float _phase, _attack, _attackDelay, _hit, _fall;

        // ------------------------------------------------------------------
        // Постройка
        // ------------------------------------------------------------------

        public static BattleFigure Create(BattleUnit u, HeroLook champion, Transform parent, WorldMaterials mats, int index)
        {
            var go = new GameObject(u.DisplayName + " " + index);
            go.transform.SetParent(parent, false);
            var f = go.AddComponent<BattleFigure>();
            float rnd = Mathf.Repeat(u.Id * 0.37f + index * 0.618f, 1f);
            f._phase = rnd * 6f;
            GameObject prefab = Resources.Load<GameObject>("Models/" + u.Def.Id);
            if (prefab == null && u.ChampionId != null) prefab = Resources.Load<GameObject>("Models/" + u.ChampionId);
            if (prefab != null)
            {
                f._body = Instantiate(prefab, go.transform, false).transform;
                f._body.gameObject.AddComponent<ReadyModel>();
                f._body.localScale *= SizeOf(u);
                f._animator = f._body.GetComponentInChildren<Animator>();
                SkinLight.Apply(f._body);
                Blinker.Attach(f._body);
                f._foe = u.Side != BattleSide.Player;
                f._build = FoeBuild.For(u.Def.Id);
                f.HitMoment = f._foe && f._animator != null ? FoeModel.HitMoment(f._animator, f._build) : ModelHitTime;
                return f;
            }
            if (u.Side == BattleSide.Player) f.BuildHuman(champion ?? LookOf(u.Def.Id), u.Def.Has(UnitTags.Mounted), HasShield(u), mats);
            else
            {
                f._body = WorldModels.Foe(u.Def.Id, go.transform, mats, rnd);
                f._horse = f._body.GetComponentInChildren<RiderFigure>();
                f._floats = u.Def.Id == DefaultContent.Haunt;
            }
            Mute(FigureBaker.Bake(f._body), mats, u);
            f._body.localScale = Vector3.one * SizeOf(u) * (1f + 0.08f * (rnd - 0.5f));
            return f;
        }

        /// <summary>Краски мира на тёмном поле слишком яркие, особенно белые блазни и рыжие кони. Глаза и огонь не трогаем.</summary>
        private static void Mute(SkinnedMeshRenderer skin, WorldMaterials mats, BattleUnit u)
        {
            int slot = System.Array.IndexOf(skin.sharedMaterials, mats.Lit);
            if (slot < 0) return;
            Color tint = u.Def.Id == DefaultContent.RegulMedic ? new Color(0.70f, 0.72f, 0.74f) : u.Def.Id == DefaultContent.Haunt ? new Color(0.56f, 0.62f, 0.72f)
                       : u.Def.Has(UnitTags.Mounted) ? new Color(0.72f, 0.74f, 0.80f) : new Color(0.90f, 0.90f, 0.94f);
            var block = new MaterialPropertyBlock();
            block.SetColor("_Color", tint);
            skin.SetPropertyBlock(block, slot);
        }

        private void BuildHuman(HeroLook look, bool mounted, bool shield, WorldMaterials mats)
        {
            _body = new GameObject("Тело").transform;
            _body.SetParent(transform, false);
            Transform seat = _body;
            if (mounted)
            {
                _horse = WorldModels.Horse(_body, mats);
                seat = _horse.Saddle;
            }
            _hero = HeroFigure.Create(seat, mats, look);
            _hero.Seated = mounted;
            HeroOutfit.LightArmor(_hero, mats, look);
            _hero.DrawWeapon(true);
            // Издали тонкое древко и лук не видны, поэтому на поле они толще
            if (_hero.Weapon != null) _hero.Weapon.localScale = _hero.WeaponKind == WeaponKind.Bow ? new Vector3(2.4f, 1.25f, 1.6f) : new Vector3(2f, 1.15f, 2f);
            if (shield) AddShield(_hero.Forearm[0], look, mats);
        }

        private static void AddShield(Transform arm, HeroLook look, WorldMaterials mats)
        {
            var b = new LowPolyBuilder { Transform = Matrix4x4.TRS(new Vector3(-0.07f, -0.14f, 0.02f), Quaternion.Euler(0f, 0f, 90f), Vector3.one) };
            b.Cone(Vector3.zero, 0.36f, 0.34f, 0.04f, 14, new Color(0.30f, 0.21f, 0.14f));
            b.Cone(new Vector3(0f, 0.04f, 0f), 0.27f, 0.25f, 0.015f, 14, look.Cloth);
            b.Cone(new Vector3(0f, 0.05f, 0f), 0.09f, 0.04f, 0.06f, 8, new Color(0.55f, 0.56f, 0.58f));
            b.ToObject("Щит", arm, mats.Lit);
        }

        private static bool HasShield(BattleUnit u)
        {
            return u.Def.Id == DefaultContent.Shieldman || u.Def.Id == ChampionContent.Shieldbearer || u.Def.Id == ChampionContent.LivingWall;
        }

        /// <summary>Одежда отрядов приглушённая: ярче неё на поле только герои.</summary>
        private static HeroLook LookOf(string id)
        {
            var look = new HeroLook
            {
                Name = "Воин", Cloth = new Color(0.20f, 0.31f, 0.47f), Trim = new Color(0.42f, 0.36f, 0.26f), Armor = new Color(0.27f, 0.20f, 0.15f),
                Weapon = new WeaponDef { Name = "Копьё", Kind = WeaponKind.Spear }
            };
            switch (id)
            {
                case DefaultContent.Archer:
                    look.Cloth = new Color(0.28f, 0.40f, 0.20f);
                    look.Trim = look.Cloth;
                    look.Weapon = new WeaponDef { Name = "Лук", Kind = WeaponKind.Bow };
                    break;
                case DefaultContent.Shieldman:
                    look.Armor = new Color(0.40f, 0.41f, 0.43f);
                    look.Weapon = new WeaponDef { Name = "Меч", Kind = WeaponKind.Sword };
                    break;
                case DefaultContent.Axeman:
                    look.Cloth = new Color(0.36f, 0.18f, 0.15f);
                    look.Weapon = new WeaponDef { Name = "Топор", Kind = WeaponKind.Axe };
                    break;
                case DefaultContent.Herbalist:
                    look.Female = true;
                    look.Cloth = new Color(0.34f, 0.38f, 0.32f);
                    look.Weapon = new WeaponDef { Name = "Посох", Kind = WeaponKind.Staff };
                    break;
            }
            return look;
        }

        private static float SizeOf(BattleUnit u)
        {
            if (u.Def.Id == DefaultContent.SpiritMaster) return 0.62f;
            if (u.Def.Has(UnitTags.Boss)) return 0.8f;
            if (u.Def.Id == DefaultContent.StoneGuard || u.Def.Id == DefaultContent.RootBrute) return 0.75f;
            if (u.Def.Id == DefaultContent.Drowned) return 0.92f;
            if (u.Def.Id == DefaultContent.MistHound) return 1.2f;
            if (u.Def.Has(UnitTags.Mounted)) return 0.86f;
            return u.Def.IsChampion ? 1.4f : 1.14f;
        }

        /// <summary>Сколько фигур стоит за полный отряд.</summary>
        public static int FullStand(BattleUnit u)
        {
            if (u.Def.IsSingle) return 1;
            bool big = u.Def.Has(UnitTags.Mounted) && u.Def.Id != DefaultContent.MistHound || u.Def.Id == DefaultContent.StoneGuard
                       || u.Def.Id == DefaultContent.RootBrute || u.Def.Id == DefaultContent.Drowned;
            return Mathf.Clamp(u.StartCount, 1, big ? 3 : 5);
        }

        /// <summary>Сетки, созданные кодом, сами из памяти не уходят. Готовые модели общие, их не трогаем.</summary>
        public void FreeMeshes()
        {
            if (_animator != null) return;
            foreach (SkinnedMeshRenderer s in GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (!FigureBaker.InReadyModel(s)) Destroy(s.sharedMesh);
        }

        // ------------------------------------------------------------------
        // Движения
        // ------------------------------------------------------------------

        /// <summary>Откуда уходит снаряд: у готовой модели из левой руки, в ней и лук, и волшебство, у фигуры из кода с высоты груди.</summary>
        public Vector3 Muzzle()
        {
            if (_animator != null)
                foreach (Transform t in _body.GetComponentsInChildren<Transform>())
                    if (t.name == "LeftHand") return t.position;
            return transform.position + Vector3.up * 1.3f;
        }

        public void Attack(float delay)
        {
            _attack = 0.0001f;
            _attackDelay = delay;
        }

        public void Hit()
        {
            _hit = 1f;
            if (_animator != null && !Fallen) _animator.SetTrigger("Hit");
        }

        public void Fall()
        {
            if (Fallen) return;
            Fallen = true;
            _fall = 0f;
            _attack = 0f;
            if (_animator == null) return;
            // Отложенный удар не должен поднять павшего
            _animator.ResetTrigger("Attack");
            _animator.ResetTrigger("Hit");
            _animator.SetTrigger("Die");
        }

        /// <summary>Поднялся после лечения.</summary>
        public void Rise()
        {
            Fallen = false;
            _fall = 0f;
            gameObject.SetActive(true);
            if (_animator == null) return;
            _animator.Rebind();
            if (_foe) _body.localRotation = Quaternion.identity;
        }

        /// <summary>speed — метры в секунду; dt уже умножен на скорость битвы.</summary>
        public void Tick(float speed, float dt)
        {
            _hit = Mathf.MoveTowards(_hit, 0f, dt * 4f);
            float u = AdvanceAttack(dt);
            if (Fallen)
            {
                _fall += dt;
                if (_fall > LieTime + 1.2f) { gameObject.SetActive(false); return; }
            }
            if (_animator != null)
            {
                _animator.speed = Time.deltaTime > 0f ? dt / Time.deltaTime : 1f;
                if (_foe)
                {
                    float pace;
                    speed = FoeModel.Gait(_build, speed, _body.lossyScale.y, out pace);
                    _animator.speed *= pace;
                }
                _animator.SetFloat("Speed", speed);
                _body.localPosition = Vector3.down * Sunk;
                if (_foe && Fallen && Ground != null) // павший уже лежит прямо в сцене, не в строю
                {
                    Quaternion lying = FoeModel.LieOn(_build, transform.localPosition, transform.localRotation, Ground, _fall, _body.localScale.y);
                    _body.localRotation = Quaternion.Inverse(transform.localRotation) * lying;
                    _body.localPosition += Vector3.up * FoeModel.Settle(_build, transform.localPosition, lying, Ground, _fall, _body.localScale.y);
                }
                return;
            }
            float pitch = -14f * _hit, forward = 0f, up = 0f;
            _phase += dt * (speed > 0.3f ? 9f : 1.6f);
            if (_horse != null && !Fallen) _horse.Animate(speed, dt);
            if (_hero != null) PoseHuman(speed, u, dt);
            else if (!Fallen)
            {
                // У врагов тело цельное: замах — откинуться назад, удар — бросок вперёд
                float swing = Swing(u);
                pitch += swing < 0f ? 20f * swing : 30f * swing;
                forward = (swing < 0f ? 0.2f : 0.55f) * swing;
                up = _floats ? 0.22f + 0.10f * Mathf.Sin(_phase) : speed > 0.3f ? Mathf.Abs(Mathf.Sin(_phase)) * 0.12f : 0f;
            }
            float fall = Fallen ? Mathf.SmoothStep(0f, 1f, _fall / FallTime) : 0f;
            _body.localRotation = _horse != null
                ? Quaternion.Euler(pitch * (1f - fall), 0f, 82f * fall) // конь валится на бок
                : Quaternion.Euler(Mathf.Lerp(pitch, -86f, fall), 0f, _hero != null ? 0f : Mathf.Sin(_phase) * 2f * (1f - fall));
            _body.localPosition = new Vector3(0f, up + (_horse != null ? 0.38f : 0.18f) * fall - Sunk, forward);
        }

        private float Sunk { get { return Fallen ? Mathf.Max(0f, _fall - LieTime) * 1.5f : 0f; } }

        private float AdvanceAttack(float dt)
        {
            if (_attack <= 0f) return 0f;
            if (_attackDelay > 0f) { _attackDelay -= dt; return 0f; }
            if (_animator != null && _attack < 0.001f) _animator.SetTrigger("Attack");
            _attack += dt / AttackTime;
            if (_attack >= 1f) _attack = 0f;
            return _attack;
        }

        /// <summary>Замах до −1, удар до +1, возврат к нулю.</summary>
        private static float Swing(float u)
        {
            if (u <= 0f) return 0f;
            return u < 0.25f ? Mathf.Lerp(0f, -1f, u / 0.25f) : u < 0.5f ? Mathf.Lerp(-1f, 1f, (u - 0.25f) / 0.25f) : Mathf.Lerp(1f, 0f, (u - 0.5f) / 0.5f);
        }

        private void PoseHuman(float speed, float u, float dt)
        {
            _hero.Animate(speed, false, Fallen ? 0f : dt);
            float swing = Swing(u);
            WeaponKind kind = _hero.WeaponKind;
            if (kind == WeaponKind.Bow)
            {
                if (u > 0f)
                {
                    float raise = Mathf.Clamp01(Mathf.Sin(Mathf.Clamp01(u * 1.15f) * Mathf.PI) * 2f);
                    float pull = u < 0.5f ? Mathf.SmoothStep(0f, 1f, u / 0.5f) : Mathf.Lerp(0.6f, 0f, (u - 0.5f) / 0.5f);
                    Arm(0, -86f * raise, -4f, 0f);
                    Arm(1, -80f * raise, -20f - 95f * pull, 4f + 22f * pull);
                    _hero.Torso.localRotation = Quaternion.Euler(4f, 14f * pull, 0f);
                }
                _hero.Hand[0].rotation = _body.rotation;
                return;
            }
            // Оружие держим остриём вперёд и вверх, что бы ни делали руки
            float weapon = kind == WeaponKind.Staff ? -78f : kind == WeaponKind.Spear ? -34f : -42f;
            if (u > 0f)
            {
                if (kind == WeaponKind.Spear)
                {
                    Arm(1, -58f - 22f * swing, -34f + 30f * Mathf.Max(0f, swing), 0f); // укол
                    weapon = Mathf.Lerp(weapon, 2f, Mathf.Abs(swing));
                }
                else
                {
                    Arm(1, -105f + swing * 55f, -20f, 0f);                             // рубка сверху
                    weapon = -40f + swing * 60f;
                }
                _hero.Torso.localRotation = Quaternion.Euler(6f + 14f * swing, 12f * swing, 0f);
            }
            _hero.Hand[1].rotation = _body.rotation * Quaternion.Euler(weapon, 0f, 0f);
        }

        private void Arm(int side, float shoulder, float elbow, float spread)
        {
            _hero.UpperArm[side].localRotation = Quaternion.Euler(shoulder, 0f, spread);
            _hero.Forearm[side].localRotation = Quaternion.Euler(elbow, 0f, 0f);
        }
    }
}
