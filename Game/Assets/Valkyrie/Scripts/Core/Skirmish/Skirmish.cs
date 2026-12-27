using System;
using System.Collections.Generic;
using Valkyrie.Core.Data;
using Valkyrie.Core.Util;
using Valkyrie.Core.World;

namespace Valkyrie.Core.Skirmish
{
    /// <summary>Сдвинуть точку с учётом препятствий (в игре это WorldMap.Move).</summary>
    public delegate WorldPoint MoveRule(WorldPoint from, float dx, float dz);

    /// <summary>
    /// Вылазка: герой один дерётся с передовым отрядом врага в реальном времени.
    /// Не знает про Unity: слой игры передаёт ввод в Step и рисует то, что получилось.
    /// </summary>
    public class Skirmish
    {
        public const float WalkSpeed = 4.2f;
        public const float RunSpeed = 7f;
        public const float DodgeSpeed = 11f;
        public const float DodgeTime = 0.34f;
        public const float AttackReach = 2.7f;
        public const float AttackArc = 130f;      // полный угол, градусы
        public const float AttackTime = 0.44f;
        public const float AttackHitAt = 0.17f;
        public const float FinisherTime = 0.68f;
        public const float FinisherHitAt = 0.28f;
        public const float ComboWindow = 0.45f;
        public const float WaveTime = 0.7f;
        public const float WaveHitAt = 0.3f;
        public const float ParryWindow = 0.22f;
        public const float MaxStamina = 100f;
        private const float MaxSubstep = 1f / 60f;

        private const float ArrowSpeed = 30f, ArrowWidth = 0.9f;
        private const float DodgeStamina = 24f, BlockStamina = 16f, RunStaminaPerSecond = 7f;
        private const float StaminaPerSecond = 26f, StaminaDelay = 0.55f;

        public readonly SkirmishSettings Settings;
        public readonly GameRandom Random;
        public readonly WorldPoint Center;
        public readonly string EncounterId;

        public readonly List<SkirmishFoe> Foes = new List<SkirmishFoe>();      // уже на поле, включая павших
        public readonly Queue<SkirmishFoe> Reserve = new Queue<SkirmishFoe>(); // ждут своей очереди
        public readonly List<SkirmishEvent> Events = new List<SkirmishEvent>();
        public readonly int StackCount;
        public readonly int VanguardSize;

        // Герой
        public WorldPoint HeroPosition;
        public float HeroHeading;
        public float HeroHealth, HeroMaxHealth;
        public float HeroStamina = MaxStamina;
        public float HeroDamage;
        public float WaveDamage;
        public int Mana, MaxMana;
        public string ChampionId = "";    // за кого идёт бой; пусто — предводительница
        public WeaponStats Weapon = new WeaponStats();
        public float StaminaScale = 1f;
        public float FinisherScale = 1f;
        public int WaveCost;
        public readonly List<SkirmishArrow> Arrows = new List<SkirmishArrow>();
        public HeroAction Action = HeroAction.Free;
        public float ActionTime;
        public int ComboStep;             // 0, 1, 2 — третий удар самый сильный
        public bool Blocking;
        public float HeroSpeed;           // для анимации
        public float WaveReadyIn;

        public SkirmishOutcome Outcome = SkirmishOutcome.InProgress;
        public int Slain;
        public float Elapsed;

        private readonly MoveRule _move;
        private readonly int[] _slainByStack;
        private readonly float _foeSide;  // откуда подходят враги, радианы
        private float _blockTime;
        private float _staminaDelay;
        private float _comboTimer;
        private bool _hitDone;
        private SkirmishFoe _aimed;       // в кого целится лучник
        private bool _queuedAttack;
        private float _dodgeX, _dodgeZ;
        private float _reinforceTimer;

        public Skirmish(string encounterId, SkirmishSettings settings, GameRandom random, WorldPoint center, float foeSide, MoveRule move, int stackCount, List<SkirmishFoe> vanguard)
        {
            EncounterId = encounterId;
            Settings = settings;
            WaveCost = settings.WaveManaCost;
            Random = random;
            Center = center;
            _foeSide = foeSide;
            _move = move ?? ((p, dx, dz) => new WorldPoint(p.X + dx, p.Z + dz));
            StackCount = stackCount;
            _slainByStack = new int[stackCount];
            VanguardSize = vanguard.Count;
            foreach (SkirmishFoe f in vanguard) Reserve.Enqueue(f);
            HeroPosition = Walk(center, -(float)Math.Sin(foeSide) * 7f, -(float)Math.Cos(foeSide) * 7f);
            HeroHeading = foeSide * Rad2Deg;
            while (Reserve.Count > 0 && Foes.Count < settings.MaxActive) Bring(6f);
        }

        /// <summary>Доля здоровья, оставшаяся у всего передового отряда, 0..1.</summary>
        public float FoesHealthLeft
        {
            get
            {
                float left = 0f, all = 0f;
                foreach (SkirmishFoe f in Foes) { left += f.Health; all += f.MaxHealth; }
                foreach (SkirmishFoe f in Reserve) { left += f.Health; all += f.MaxHealth; }
                return all > 0f ? left / all : 0f;
            }
        }

        /// <summary>Длительность текущего удара и миг, когда он достаёт врага.</summary>
        public float SwingTime { get { return (ComboStep == 2 ? FinisherTime : AttackTime) * Weapon.Time; } }
        public float SwingHitAt { get { return Weapon.IsRanged ? SwingTime * 0.6f : (ComboStep == 2 ? FinisherHitAt : AttackHitAt) * Weapon.Time; } }

        /// <summary>Сменить оружие. Посреди удара или уклонения нельзя.</summary>
        public bool TakeWeapon(WeaponStats weapon)
        {
            if (Action != HeroAction.Free || Outcome != SkirmishOutcome.InProgress) return false;
            Weapon = weapon;
            ComboStep = 0;
            return true;
        }

        public int FoesLeft { get { return VanguardSize - Slain; } }

        public bool Invulnerable { get { return Action == HeroAction.Dodge && ActionTime < DodgeTime * 0.85f || Action == HeroAction.Wave; } }

        /// <summary>0 в центре поля, 1 на краю: дальше герой отходит к армии.</summary>
        public float EdgeCloseness { get { return HeroPosition.DistanceTo(Center) / Settings.ArenaRadius; } }

        // ==================================================================
        // Ход времени
        // ==================================================================

        public void Step(float dt, SkirmishInput input)
        {
            while (dt > 0f && Outcome == SkirmishOutcome.InProgress)
            {
                float h = Math.Min(dt, MaxSubstep);
                dt -= h;
                Tick(h, input);
                // Нажатия срабатывают один раз, удержание остаётся
                input.Attack = input.Dodge = input.Wave = false;
            }
        }

        private void Tick(float dt, SkirmishInput input)
        {
            Elapsed += dt;
            TickHero(dt, input);
            foreach (SkirmishFoe f in Foes)
            {
                if (Outcome != SkirmishOutcome.InProgress) return;
                TickFoe(f, dt);
            }
            if (Outcome != SkirmishOutcome.InProgress) return;
            Separate();
            TickArrows(dt);

            if (Reserve.Count > 0 && ActiveFoes < Settings.MaxActive)
            {
                _reinforceTimer += dt;
                if (_reinforceTimer >= Settings.ReinforceDelay) { _reinforceTimer = 0f; Bring(15f); }
            }
            if (Slain >= VanguardSize) End(SkirmishOutcome.Cleared);
            else if (EdgeCloseness >= 1f) End(SkirmishOutcome.Withdrawn);
        }

        public int ActiveFoes
        {
            get { int n = 0; foreach (SkirmishFoe f in Foes) if (f.IsAlive) n++; return n; }
        }

        private void End(SkirmishOutcome outcome)
        {
            Outcome = outcome;
            HeroSpeed = 0f;
            foreach (SkirmishFoe f in Foes) f.Moving = 0f;
            Emit(SkirmishEventType.End, -1, 0, HeroPosition);
        }

        // ==================================================================
        // Герой
        // ==================================================================

        private void TickHero(float dt, SkirmishInput input)
        {
            ActionTime += dt;
            WaveReadyIn = Math.Max(0f, WaveReadyIn - dt);
            _staminaDelay = Math.Max(0f, _staminaDelay - dt);
            if (_staminaDelay <= 0f) HeroStamina = Math.Min(MaxStamina, HeroStamina + StaminaPerSecond * StaminaScale * (Blocking ? 0.4f : 1f) * dt);
            if (Action == HeroAction.Free)
            {
                _comboTimer += dt;
                if (_comboTimer > ComboWindow) ComboStep = 0;
            }

            float len = (float)Math.Sqrt(input.MoveX * input.MoveX + input.MoveZ * input.MoveZ);
            float mx = len > 0.01f ? input.MoveX / len : 0f, mz = len > 0.01f ? input.MoveZ / len : 0f;
            bool moving = len > 0.01f;

            // Уклонение прерывает и удар, и замешательство в конце
            bool canDodge = Action == HeroAction.Free || Action == HeroAction.Attack;
            if (input.Dodge && canDodge && HeroStamina >= DodgeStamina)
            {
                Spend(DodgeStamina);
                Begin(HeroAction.Dodge);
                if (moving) { _dodgeX = mx; _dodgeZ = mz; }
                else { _dodgeX = -Sin(HeroHeading); _dodgeZ = -Cos(HeroHeading); } // без направления — шаг назад
                Emit(SkirmishEventType.Dodged, -1, 0, HeroPosition);
            }
            if (input.Wave && Action == HeroAction.Free && WaveReadyIn <= 0f && Mana >= WaveCost)
            {
                Mana -= WaveCost;
                WaveReadyIn = Settings.WaveCooldown;
                Begin(HeroAction.Wave);
            }
            if (input.Attack)
            {
                if (Action == HeroAction.Free) StartAttack(input, mx, mz, moving);
                else if (Action == HeroAction.Attack) _queuedAttack = true;
            }

            bool block = input.Block && Action == HeroAction.Free && HeroStamina > 0f;
            _blockTime = block ? (Blocking ? _blockTime + dt : 0f) : 0f;
            Blocking = block;

            HeroSpeed = 0f;
            switch (Action)
            {
                case HeroAction.Free:
                {
                    if (Blocking) TurnHero(HeadingOf(input.AimX, input.AimZ, HeroHeading), dt, 14f);
                    else if (moving) TurnHero(HeadingOf(mx, mz, HeroHeading), dt, 14f);
                    if (!moving) break;
                    bool run = input.Run && !Blocking && HeroStamina > 1f;
                    if (run) { HeroStamina -= RunStaminaPerSecond * dt; _staminaDelay = Math.Max(_staminaDelay, 0.15f); }
                    float speed = Blocking ? WalkSpeed * 0.5f : run ? RunSpeed : WalkSpeed;
                    HeroPosition = Walk(HeroPosition, mx * speed * dt, mz * speed * dt);
                    HeroSpeed = speed;
                    break;
                }
                case HeroAction.Attack:
                {
                    bool finisher = ComboStep == 2;
                    // Короткий выпад вперёд, чтобы удары доставали отступающих
                    if (Weapon.IsRanged)
                    {
                        if (!_hitDone && _aimed != null && _aimed.IsAlive) TurnHero(HeadingTo(HeroPosition, _aimed.Position), dt, 14f);
                    }
                    else if (ActionTime < SwingHitAt)
                        HeroPosition = Walk(HeroPosition, Sin(HeroHeading) * 4.5f * dt, Cos(HeroHeading) * 4.5f * dt);
                    if (!_hitDone && ActionTime >= SwingHitAt)
                    {
                        _hitDone = true;
                        if (Weapon.IsRanged) Shoot(finisher);
                        else Sweep(finisher);
                    }
                    if (ActionTime >= SwingTime)
                    {
                        bool again = _queuedAttack;
                        ComboStep = (ComboStep + 1) % 3;
                        Begin(HeroAction.Free);
                        if (again) StartAttack(input, mx, mz, moving);
                    }
                    break;
                }
                case HeroAction.Dodge:
                    HeroPosition = Walk(HeroPosition, _dodgeX * DodgeSpeed * dt, _dodgeZ * DodgeSpeed * dt);
                    HeroSpeed = DodgeSpeed;
                    if (ActionTime >= DodgeTime) Begin(HeroAction.Free);
                    break;
                case HeroAction.Wave:
                    if (!_hitDone && ActionTime >= WaveHitAt)
                    {
                        _hitDone = true;
                        Emit(SkirmishEventType.Wave, -1, 0, HeroPosition);
                        foreach (SkirmishFoe f in Foes)
                            if (f.IsAlive && f.Position.DistanceTo(HeroPosition) <= Settings.WaveRadius) HitFoe(f, WaveDamage, 1.1f, 3f);
                    }
                    if (ActionTime >= WaveTime) Begin(HeroAction.Free);
                    break;
                case HeroAction.Stagger:
                    if (ActionTime >= 0.32f) Begin(HeroAction.Free);
                    break;
            }
        }

        private void Begin(HeroAction action)
        {
            Action = action;
            ActionTime = 0f;
            _hitDone = false;
            _queuedAttack = false;
            _comboTimer = 0f;
            if (action != HeroAction.Free) Blocking = false;
            if (action != HeroAction.Free && action != HeroAction.Attack) ComboStep = 0;
        }

        private void Spend(float stamina)
        {
            HeroStamina = Math.Max(0f, HeroStamina - stamina);
            _staminaDelay = StaminaDelay;
        }

        private void StartAttack(SkirmishInput input, float mx, float mz, bool moving)
        {
            if (HeroStamina < Weapon.Stamina) return;
            Spend(Weapon.Stamina);
            Begin(HeroAction.Attack);
            // Бьём туда, куда жмёт игрок, а без направления — куда смотрит камера; доводим на ближнего врага
            bool ranged = Weapon.IsRanged; // лучник всегда целит туда, куда смотрит камера
            float want = moving && !ranged ? HeadingOf(mx, mz, HeroHeading) : HeadingOf(input.AimX, input.AimZ, HeroHeading);
            SkirmishFoe best = null;
            float bestScore = float.MaxValue;
            foreach (SkirmishFoe f in Foes)
            {
                if (!f.IsAlive) continue;
                float d = f.Position.DistanceTo(HeroPosition);
                float off = Math.Abs(DeltaAngle(want, HeadingTo(HeroPosition, f.Position)));
                if (d > Weapon.Reach + (ranged ? 0f : 1.6f) || off > (ranged && d > 4f ? 30f : 80f)) continue;
                float score = ranged ? off + d * 0.8f : d + off / 40f;
                if (score < bestScore) { bestScore = score; best = f; }
            }
            _aimed = best;
            HeroHeading = best != null ? HeadingTo(HeroPosition, best.Position) : want;
            Emit(SkirmishEventType.HeroSwing, -1, ComboStep, HeroPosition);
        }

        private void Sweep(bool finisher)
        {
            float damage = HeroDamage * Weapon.Damage * (finisher ? 1.6f * FinisherScale : 1f);
            float stagger = finisher ? 0.7f : Weapon.Stagger;
            foreach (SkirmishFoe f in Foes)
            {
                if (!f.IsAlive) continue;
                float d = f.Position.DistanceTo(HeroPosition);
                if (d > Weapon.Reach + (finisher ? 0.3f : 0f)) continue;
                if (d > 0.8f && Math.Abs(DeltaAngle(HeroHeading, HeadingTo(HeroPosition, f.Position))) > Weapon.Arc / 2f) continue;
                HitFoe(f, damage * (0.9f + 0.2f * (float)Random.NextDouble()), f.Steady && stagger < 0.5f ? 0f : stagger, finisher ? 1.4f : 0.5f);
            }
        }

        private void Shoot(bool heavy)
        {
            Arrows.Add(new SkirmishArrow
            {
                Position = HeroPosition, Heading = HeroHeading, Left = Weapon.Reach, Heavy = heavy,
                Damage = HeroDamage * Weapon.Damage * (heavy ? 1.6f * FinisherScale : 1f)
            });
            Emit(SkirmishEventType.HeroShot, -1, ComboStep, HeroPosition);
        }

        private void TickArrows(float dt)
        {
            for (int i = Arrows.Count - 1; i >= 0; i--)
            {
                SkirmishArrow a = Arrows[i];
                float step = Math.Min(ArrowSpeed * dt, a.Left);
                var next = new WorldPoint(a.Position.X + Sin(a.Heading) * step, a.Position.Z + Cos(a.Heading) * step);
                bool stuck = _move(a.Position, next.X - a.Position.X, next.Z - a.Position.Z).DistanceTo(next) > 0.1f; // дерево или камень
                a.Position = next;
                a.Left -= step;
                SkirmishFoe hit = null;
                foreach (SkirmishFoe f in Foes)
                    if (f.IsAlive && f.Position.DistanceTo(a.Position) <= ArrowWidth) { hit = f; break; }
                if (hit != null)
                {
                    float stagger = a.Heavy ? 0.6f : Weapon.Stagger;
                    HitFoe(hit, a.Damage * (0.9f + 0.2f * (float)Random.NextDouble()), hit.Steady && !a.Heavy ? 0f : stagger, 0.3f);
                }
                if (hit != null || stuck || a.Left <= 0.001f) Arrows.RemoveAt(i);
            }
        }

        private void HitFoe(SkirmishFoe f, float damage, float stagger, float push)
        {
            f.Health -= damage;
            float away = HeadingTo(HeroPosition, f.Position);
            if (!f.Steady || stagger > 0.5f) f.Position = Walk(f.Position, Sin(away) * push, Cos(away) * push);
            if (f.Health <= 0f)
            {
                f.Health = 0f;
                f.Action = FoeAction.Dead;
                f.ActionTime = 0f;
                f.Moving = 0f;
                Slain++;
                _slainByStack[f.StackIndex]++;
                Emit(SkirmishEventType.FoeKilled, f.Id, (int)Math.Round(damage), f.Position);
                return;
            }
            // Начатый замах обычным ударом не сбить: только третьим ударом, волной или отбивом
            bool committed = f.Action == FoeAction.Windup && f.ActionTime > f.WindupTime * 0.35f && stagger < 0.5f;
            if (stagger > 0f && !committed)
            {
                f.Action = FoeAction.Stagger;
                f.ActionTime = 0f;
                f.StaggerTime = stagger;
            }
            Emit(SkirmishEventType.FoeHit, f.Id, (int)Math.Round(damage), f.Position);
        }

        // ==================================================================
        // Враги
        // ==================================================================

        private void Bring(float distance)
        {
            SkirmishFoe f = Reserve.Dequeue();
            float a = _foeSide + ((float)Random.NextDouble() - 0.5f) * 1.7f;
            float d = distance + 3f * (float)Random.NextDouble();
            f.Position = Walk(Center, Sin(a * Rad2Deg) * d, Cos(a * Rad2Deg) * d);
            f.Heading = HeadingTo(f.Position, HeroPosition);
            f.Patience = 0.6f + 1.2f * (float)Random.NextDouble();
            Foes.Add(f);
            Emit(SkirmishEventType.FoeArrived, f.Id, 0, f.Position);
        }

        private int Attackers
        {
            get { int n = 0; foreach (SkirmishFoe f in Foes) if (f.Action == FoeAction.Windup) n++; return n; }
        }

        private void TickFoe(SkirmishFoe f, float dt)
        {
            f.ActionTime += dt;
            f.Moving = 0f;
            float toHero = f.Position.DistanceTo(HeroPosition);
            switch (f.Action)
            {
                case FoeAction.Dead:
                    return;
                case FoeAction.Stagger:
                    if (f.ActionTime >= f.StaggerTime) SetFoe(f, FoeAction.Approach);
                    return;
                case FoeAction.Recover:
                    if (f.ActionTime >= f.RecoverTime)
                    {
                        SetFoe(f, FoeAction.Approach);
                        f.Patience = 0.4f + 1.1f * (float)Random.NextDouble();
                    }
                    return;
                case FoeAction.Windup:
                    // Первую половину замаха враг ещё доворачивает, потом направление уже не меняет
                    if (f.ActionTime < f.WindupTime * 0.5f) TurnFoe(f, HeadingTo(f.Position, HeroPosition), dt, 7f);
                    if (f.ActionTime < f.WindupTime) return;
                    SetFoe(f, FoeAction.Recover);
                    if (toHero <= f.Reach + 0.5f && Math.Abs(DeltaAngle(f.Heading, HeadingTo(f.Position, HeroPosition))) < 55f) HitHero(f);
                    return;
            }

            f.Patience = Math.Max(0f, f.Patience - dt);
            float direct = HeadingTo(f.Position, HeroPosition);
            bool mayAttack = f.Patience <= 0f && Attackers < Settings.MaxAttackers;
            bool behind = Math.Abs(DeltaAngle(HeroHeading, HeadingTo(HeroPosition, f.Position))) > 95f;
            if (mayAttack && toHero <= f.Reach && (!f.Flanks || behind || f.ActionTime > 3.5f))
            {
                f.Heading = direct;
                SetFoe(f, FoeAction.Windup);
                return;
            }

            // Кому не досталось места для удара, кружат в стороне и не толпятся вплотную
            float keep = mayAttack ? f.Reach * 0.85f : 4.2f;
            float side = f.Id % 2 == 0 ? 1f : -1f;
            float course;
            float speed = f.Speed;
            if (toHero > (mayAttack ? keep : keep + 0.6f)) course = f.Flanks && toHero < 7f && !behind ? direct + side * 55f : direct;
            else if (toHero < keep - 0.8f) { course = direct + 180f; speed *= 0.6f; }
            else { course = direct + side * 90f; speed *= f.Flanks ? 0.9f : 0.4f; }
            WorldPoint next = Walk(f.Position, Sin(course) * speed * dt, Cos(course) * speed * dt);
            f.Moving = next.DistanceTo(f.Position) / Math.Max(dt, 0.0001f);
            f.Position = next;
            TurnFoe(f, direct, dt, 8f);
        }

        private static void SetFoe(SkirmishFoe f, FoeAction action)
        {
            f.Action = action;
            f.ActionTime = 0f;
        }

        private void HitHero(SkirmishFoe f)
        {
            if (Invulnerable) return;
            float damage = f.Damage * (0.85f + 0.3f * (float)Random.NextDouble());
            bool facing = Math.Abs(DeltaAngle(HeroHeading, HeadingTo(HeroPosition, f.Position))) < 80f;
            if (Blocking && facing)
            {
                if (_blockTime <= ParryWindow)
                {
                    // Удар отбит в последний миг: враг открыт
                    f.Action = FoeAction.Stagger;
                    f.ActionTime = 0f;
                    f.StaggerTime = 1.3f;
                    Emit(SkirmishEventType.Parried, f.Id, 0, HeroPosition);
                    return;
                }
                bool holds = HeroStamina >= BlockStamina * 0.5f;
                Spend(BlockStamina);
                if (holds)
                {
                    Hurt(damage * Weapon.BlockLeak);
                    Emit(SkirmishEventType.Blocked, f.Id, (int)Math.Round(damage * Weapon.BlockLeak), HeroPosition);
                    return;
                }
            }
            Hurt(damage);
            Emit(SkirmishEventType.HeroHit, f.Id, (int)Math.Round(damage), HeroPosition);
            if (Outcome == SkirmishOutcome.InProgress && Action != HeroAction.Wave) Begin(HeroAction.Stagger);
        }

        private void Hurt(float damage)
        {
            HeroHealth -= damage;
            if (HeroHealth > 0f) return;
            HeroHealth = 0f;
            Begin(HeroAction.Down);
            End(SkirmishOutcome.Fallen);
        }

        /// <summary>Фигуры не стоят друг в друге.</summary>
        private void Separate()
        {
            for (int i = 0; i < Foes.Count; i++)
            {
                SkirmishFoe a = Foes[i];
                if (!a.IsAlive) continue;
                a.Position = PushFrom(a.Position, HeroPosition, 1.35f);
                for (int j = i + 1; j < Foes.Count; j++)
                    if (Foes[j].IsAlive) Foes[j].Position = PushFrom(Foes[j].Position, a.Position, 1.5f);
            }
        }

        private WorldPoint PushFrom(WorldPoint p, WorldPoint other, float min)
        {
            float d = p.DistanceTo(other);
            if (d >= min) return p;
            float a = d > 0.01f ? HeadingTo(other, p) : 360f * (float)Random.NextDouble();
            return Walk(p, Sin(a) * (min - d) * 0.5f, Cos(a) * (min - d) * 0.5f);
        }

        // ==================================================================
        // Итог
        // ==================================================================

        public int[] SlainByStack() { return (int[])_slainByStack.Clone(); }

        // ==================================================================
        // Мелочи
        // ==================================================================

        private WorldPoint Walk(WorldPoint from, float dx, float dz)
        {
            // Длинный сдвиг идёт короткими шагами, чтобы не проскочить дерево
            float len = (float)Math.Sqrt(dx * dx + dz * dz);
            int steps = Math.Max(1, (int)Math.Ceiling(len / 0.4f));
            for (int i = 0; i < steps; i++) from = _move(from, dx / steps, dz / steps);
            return from;
        }

        private void Emit(SkirmishEventType type, int foe, int amount, WorldPoint at)
        {
            Events.Add(new SkirmishEvent { Type = type, FoeId = foe, Amount = amount, Position = at });
        }

        private const float Rad2Deg = 180f / (float)Math.PI;
        private static float Sin(float degrees) { return (float)Math.Sin(degrees / Rad2Deg); }
        private static float Cos(float degrees) { return (float)Math.Cos(degrees / Rad2Deg); }

        public static float HeadingTo(WorldPoint from, WorldPoint to) { return HeadingOf(to.X - from.X, to.Z - from.Z, 0f); }

        private static float HeadingOf(float x, float z, float fallback)
        {
            if (Math.Abs(x) < 0.0001f && Math.Abs(z) < 0.0001f) return fallback;
            return (float)Math.Atan2(x, z) * Rad2Deg;
        }

        /// <summary>Кратчайший поворот от a к b, −180..180.</summary>
        public static float DeltaAngle(float a, float b)
        {
            float d = (b - a) % 360f;
            if (d > 180f) d -= 360f;
            if (d < -180f) d += 360f;
            return d;
        }

        private void TurnHero(float to, float dt, float rate) { HeroHeading += DeltaAngle(HeroHeading, to) * (1f - (float)Math.Exp(-rate * dt)); }

        private static void TurnFoe(SkirmishFoe f, float to, float dt, float rate) { f.Heading += DeltaAngle(f.Heading, to) * (1f - (float)Math.Exp(-rate * dt)); }
    }
}
