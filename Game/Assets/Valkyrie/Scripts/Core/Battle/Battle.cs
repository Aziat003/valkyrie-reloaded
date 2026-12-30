using System;
using System.Collections.Generic;
using Valkyrie.Core.Data;
using Valkyrie.Core.Hex;
using Valkyrie.Core.Util;

namespace Valkyrie.Core.Battle
{
    public enum BattleOutcome
    {
        InProgress,
        PlayerWon,
        PlayerLost,
        PlayerRetreated
    }

    public enum BattleEventType
    {
        RoundStart,
        TurnStart,
        Move,
        Attack,
        Shoot,
        Retaliate,
        Damage,
        Death,
        Spell,
        Heal,
        Wait,
        Defend,
        Panic,
        End,
        WindUp,
        Captives
    }

    /// <summary>Событие боя для отрисовки: View читает новые события и показывает их.</summary>
    public class BattleEvent
    {
        public BattleEventType Type;
        public int ActorId = -1;
        public int TargetId = -1;
        public int Amount;
        public int Killed;
        public List<HexCoord> Path;
        public string Text;
    }

    /// <summary>Вариант атаки ближнего боя: по кому бить и с какой клетки.</summary>
    public struct MeleeOption
    {
        public int TargetId;
        public HexCoord From;
    }

    /// <summary>
    /// Тактический бой на гексах: состояние и правила. Не знает ничего про Unity.
    /// Ходы вражеских отрядов делает BattleAI; Battle только проверяет и применяет действия.
    /// </summary>
    public partial class Battle
    {
        public readonly HexGrid Grid;
        public readonly List<BattleUnit> Units = new List<BattleUnit>();
        public readonly List<BattleEvent> Events = new List<BattleEvent>();
        public readonly List<string> Log = new List<string>();
        public readonly GameRandom Random;

        /// <summary>Холмы и заросли. Клетки, которых здесь нет, ровные.</summary>
        public readonly Dictionary<HexCoord, BattleTerrain> Terrain = new Dictionary<HexCoord, BattleTerrain>();

        public string EncounterId;
        public bool AllowRetreat = true;

        // Что дают постройки стойбища
        public bool FirstSpellFree;        // ещё не потраченное даровое заклинание
        public bool PlayerFirst;           // в первом раунде свои ходят раньше врагов
        public bool SafeRetreat;           // отступление без потерь
        public bool Fearless;              // страх не отнимает ход
        public bool LightningSpreads;      // молния героя вполсилы задевает врагов рядом с целью
        public int Round;
        public BattleOutcome Outcome = BattleOutcome.InProgress;

        // Герой (сам на поле не стоит, колдует раз в раунд)
        public int HeroLevel = 1;
        public int HeroMana;
        public List<SpellDef> HeroSpells = new List<SpellDef>();
        public bool HeroCastThisRound;
        public bool HeroIsDown;            // упал в личном бою перед битвой: не колдует
        public int SkirmishExperience;     // за врагов, сражённых героем до битвы

        // Мораль армии героя 0..100
        public int Morale = 50;

        private readonly List<int> _queue = new List<int>();
        private int _movedThisTurn; // сколько клеток прошёл активный отряд (для разбега всадников)

        public Battle(HexGrid grid, GameRandom random)
        {
            Grid = grid;
            Random = random;
        }

        // ------------------------------------------------------------------
        // Мораль
        // ------------------------------------------------------------------

        /// <summary>Прибавка к скорости армии героя: −2..+2 в зависимости от морали.</summary>
        public int MoraleSpeedBonus
        {
            get
            {
                if (Morale >= 85) return 2;
                if (Morale >= 65) return 1;
                if (Morale < 15) return -2;
                if (Morale < 35) return -1;
                return 0;
            }
        }

        public double CritChance { get { return Morale >= 75 ? 0.10 : (Morale >= 60 ? 0.05 : 0.0); } }
        public double PanicChance { get { return Fearless ? 0.0 : Morale < 15 ? 0.20 : (Morale < 30 ? 0.10 : 0.0); } }

        // ------------------------------------------------------------------
        // Запросы
        // ------------------------------------------------------------------

        public BattleUnit Get(int id)
        {
            foreach (BattleUnit u in Units) if (u.Id == id) return u;
            return null;
        }

        public BattleUnit UnitAt(HexCoord h)
        {
            foreach (BattleUnit u in Units) if (u.IsAlive && u.Position == h) return u;
            return null;
        }

        public bool IsOccupied(HexCoord h) { return UnitAt(h) != null; }

        public IEnumerable<BattleUnit> Alive(BattleSide side)
        {
            foreach (BattleUnit u in Units) if (u.IsAlive && u.Side == side) yield return u;
        }

        public int CountAlive(BattleSide side)
        {
            int n = 0;
            foreach (BattleUnit u in Units) if (u.IsAlive && u.Side == side) n++;
            return n;
        }

        public BattleUnit Active
        {
            get { return _queue.Count > 0 ? Get(_queue[0]) : null; }
        }

        public bool IsPlayerTurn { get { return Outcome == BattleOutcome.InProgress && Active != null && Active.Side == BattleSide.Player; } }
        public bool IsEnemyTurn { get { return Outcome == BattleOutcome.InProgress && Active != null && Active.Side == BattleSide.Enemy; } }

        /// <summary>Порядок ходов в текущем раунде (первый — активный).</summary>
        public List<BattleUnit> TurnOrder()
        {
            var list = new List<BattleUnit>();
            foreach (int id in _queue)
            {
                BattleUnit u = Get(id);
                if (u != null && u.IsAlive) list.Add(u);
            }
            return list;
        }

        public int EffectiveSpeed(BattleUnit u)
        {
            return u.Speed + (u.Side == BattleSide.Player ? MoraleSpeedBonus : 0);
        }

        public bool HasAdjacentEnemy(BattleUnit u)
        {
            foreach (HexCoord n in u.Position.Neighbors())
            {
                BattleUnit other = UnitAt(n);
                if (other != null && other.Side != u.Side) return true;
            }
            return false;
        }

        /// <summary>Дальше этой дистанции (в клетках) выстрел наносит половину урона.</summary>
        public const int LongRange = 5;
        public const double LongRangeMultiplier = 0.5;

        /// <summary>Выстрел на дальнюю дистанцию: цель дальше LongRange клеток.</summary>
        public static bool IsLongShot(BattleUnit shooter, BattleUnit target)
        {
            return HexCoord.Distance(shooter.Position, target.Position) > LongRange;
        }

        public bool CanShoot(BattleUnit u)
        {
            return u.IsRanged && u.BlindRounds <= 0 && !HasAdjacentEnemy(u);
        }

        public const int FirstMoveCells = 1;

        /// <summary>Сколько клеток отряд пройдёт за ход. Кто застал врага врасплох, в первом раунде идёт дальше.</summary>
        public int MoveOf(BattleUnit u) { return u.Def.Move + (PlayerFirst && Round == 1 && u.Side == BattleSide.Player ? FirstMoveCells : 0); }

        /// <summary>Клетки, куда активный отряд может дойти (без текущей).</summary>
        public Dictionary<HexCoord, int> ReachableFor(BattleUnit u)
        {
            int move = u.RootedRounds > 0 ? 0 : MoveOf(u);
            if (!u.Def.Has(UnitTags.Phasing)) return Grid.Reachable(u.Position, move, h => h != u.Position && IsOccupied(h));
            Dictionary<HexCoord, int> through = Grid.Reachable(u.Position, move, null); // сквозь отряды, но встать можно только на свободную клетку
            foreach (BattleUnit other in Units) if (other != u && other.IsAlive) through.Remove(other.Position);
            return through;
        }

        /// <summary>Все варианты ближней атаки: цель + клетка, с которой бить (включая текущую).</summary>
        public List<MeleeOption> MeleeOptions(BattleUnit u)
        {
            var result = new List<MeleeOption>();
            Dictionary<HexCoord, int> reach = ReachableFor(u);
            foreach (BattleUnit target in Units)
            {
                if (!target.IsAlive || target.Side == u.Side) continue;
                foreach (HexCoord n in target.Position.Neighbors())
                {
                    if (reach.ContainsKey(n))
                        result.Add(new MeleeOption { TargetId = target.Id, From = n });
                }
            }
            return result;
        }

        /// <summary>Лучшая клетка для атаки цели: ближайшая к текущей позиции.</summary>
        public bool TryGetMeleeFrom(BattleUnit u, BattleUnit target, out HexCoord from)
        {
            from = u.Position;
            int best = int.MaxValue;
            bool found = false;
            Dictionary<HexCoord, int> reach = ReachableFor(u);
            foreach (HexCoord n in target.Position.Neighbors())
            {
                int d;
                if (reach.TryGetValue(n, out d) && d < best)
                {
                    best = d;
                    from = n;
                    found = true;
                }
            }
            return found;
        }

        /// <summary>Свободные клетки вокруг цели, куда отряд может дойти и ударить (с числом шагов, своя клетка — 0).</summary>
        public Dictionary<HexCoord, int> MeleeCells(BattleUnit u, BattleUnit target)
        {
            var cells = new Dictionary<HexCoord, int>();
            Dictionary<HexCoord, int> reach = ReachableFor(u);
            foreach (HexCoord n in target.Position.Neighbors())
            {
                int steps;
                if (n == u.Position) cells[n] = 0;
                else if (reach.TryGetValue(n, out steps)) cells[n] = steps;
            }
            return cells;
        }

        /// <summary>
        /// Клетка для удара с той стороны, куда указывает игрок: (dx, dy) — смещение курсора от центра цели
        /// в долях радиуса клетки, ось Y вверх. У самого центра и в недоступную сторону берётся ближайшая подходящая.
        /// </summary>
        public bool TryPickMeleeFrom(BattleUnit u, BattleUnit target, double dx, double dy, out HexCoord from)
        {
            if (!TryGetMeleeFrom(u, target, out from)) return false;
            double length = Math.Sqrt(dx * dx + dy * dy);
            if (length < CenterZone) return true;
            var layout = new HexLayout(1, 0, 0);
            double cx, cy, best = double.MinValue;
            layout.ToPoint(target.Position, out cx, out cy);
            foreach (KeyValuePair<HexCoord, int> cell in MeleeCells(u, target))
            {
                double x, y;
                layout.ToPoint(cell.Key, out x, out y);
                double along = ((x - cx) * dx + (y - cy) * dy) / length; // все соседи на одном расстоянии, поэтому это сравнение углов
                if (along > best) { best = along; from = cell.Key; }
            }
            return true;
        }

        private const double CenterZone = 0.25;

        /// <summary>Хватит ли пути до клетки from, чтобы всадники ударили с разбега.</summary>
        public bool HasRunUp(BattleUnit u, HexCoord from)
        {
            int steps;
            return u.Def.Has(UnitTags.Mounted) && from != u.Position && ReachableFor(u).TryGetValue(from, out steps) && steps >= RunUpCells;
        }

        public const int RunUpCells = 2;
        public const double RunUpMultiplier = 1.25;

        // ------------------------------------------------------------------
        // Ход боя
        // ------------------------------------------------------------------

        public void Start()
        {
            Log.Add("Бой начинается.");
            StartRound();
        }

        private void StartRound()
        {
            if (HeldOut()) return;
            Round++;
            LoseCaptives();
            HeroCastThisRound = false;
            foreach (BattleUnit u in Units)
            {
                u.HasRetaliated = false;
                u.HasWaited = false;
                u.IsDefending = false;
                u.HasActed = false;
                if (u.AttackBuffRounds > 0)
                {
                    u.AttackBuffRounds--;
                    if (u.AttackBuffRounds == 0) u.AttackBuff = 0;
                }
                if (u.DefenseBuffRounds > 0)
                {
                    u.DefenseBuffRounds--;
                    if (u.DefenseBuffRounds == 0) u.DefenseBuff = 0;
                }
                if (u.RootedRounds > 0) u.RootedRounds--;
                if (u.BlindRounds > 0) u.BlindRounds--;
            }
            _queue.Clear();
            var alive = new List<BattleUnit>();
            foreach (BattleUnit u in Units) if (u.IsAlive) alive.Add(u);
            alive.Sort((a, b) =>
            {
                if (PlayerFirst && Round == 1 && a.Side != b.Side) return a.Side == BattleSide.Player ? -1 : 1;
                int s = EffectiveSpeed(b).CompareTo(EffectiveSpeed(a));
                if (s != 0) return s;
                if (a.Side != b.Side) return a.Side == BattleSide.Player ? -1 : 1;
                return a.Id.CompareTo(b.Id);
            });
            foreach (BattleUnit u in alive) _queue.Add(u.Id);
            Emit(new BattleEvent { Type = BattleEventType.RoundStart, Amount = Round, Text = "Раунд " + Round });
            BeginTurn();
        }

        /// <summary>Подготовка хода активного отряда: пропуск мёртвых, проверка паники.</summary>
        private void BeginTurn()
        {
            while (true)
            {
                if (CheckEnd()) return;
                while (_queue.Count > 0 && (Get(_queue[0]) == null || !Get(_queue[0]).IsAlive)) _queue.RemoveAt(0);
                if (_queue.Count == 0)
                {
                    StartRound();
                    return;
                }
                BattleUnit active = Get(_queue[0]);
                _movedThisTurn = 0;
                UpdateAuras();
                if (active.Side == BattleSide.Player && !active.HasWaited && Random.Chance(PanicChance))
                {
                    Log.Add(active.DisplayName + (active.Def.IsSingle ? " не решается и пропускает" : " дрогнули и пропускают") + " ход (низкая мораль).");
                    Emit(new BattleEvent { Type = BattleEventType.Panic, ActorId = active.Id });
                    active.HasActed = true;
                    _queue.RemoveAt(0);
                    continue;
                }
                if (!active.HasWaited) StartOfTurnHealing(active);
                Emit(new BattleEvent { Type = BattleEventType.TurnStart, ActorId = active.Id });
                return;
            }
        }

        /// <summary>Пересчитать ауры: действуют на союзников на соседних клетках, одинаковые не складываются.</summary>
        private void UpdateAuras()
        {
            foreach (BattleUnit u in Units)
            {
                u.AuraAttack = 0;
                u.AuraDefense = 0;
                if (!u.IsAlive) continue;
                foreach (BattleUnit source in Units)
                {
                    if (source == u || !source.IsAlive || source.Side != u.Side || !source.Position.IsAdjacent(u.Position)) continue;
                    u.AuraAttack = Math.Max(u.AuraAttack, source.Def.AuraAttack);
                    u.AuraDefense = Math.Max(u.AuraDefense, source.Def.AuraDefense);
                }
            }
        }

        /// <summary>Лечение в начале хода: себя (Regeneration) и самого пострадавшего союзника (Mending).</summary>
        private void StartOfTurnHealing(BattleUnit healer)
        {
            if (healer.Def.Regeneration > 0) HealUnit(healer, healer, healer.Def.HealingPower(healer.Def.Regeneration, healer.Count));
            if (healer.Def.Mending <= 0 || healer.MendingUsed >= UnitDef.MendingPerBattle) return;
            BattleUnit worst = null;
            foreach (BattleUnit u in Alive(healer.Side))
                if (worst == null || MissingHealth(u) > MissingHealth(worst)) worst = u;
            if (worst == null || MissingHealth(worst) <= 0) return;
            healer.MendingUsed++;
            HealUnit(healer, worst, healer.Def.HealingPower(healer.Def.Mending, healer.Count));
        }

        private static int MissingHealth(BattleUnit u) { return u.StartCount * u.MaxHealth - u.TotalHealth; }

        private void HealUnit(BattleUnit healer, BattleUnit target, int power)
        {
            int amount = Math.Min(power, MissingHealth(target));
            if (amount <= 0) return;
            int raised = target.Heal(amount);
            target.Resurrected += raised;
            Log.Add(healer.DisplayName + (healer.Def.IsSingle ? " лечит: " : " лечат: ") + target.DisplayName + " +" + amount + " здоровья" + (raised > 0 ? ", поднято " + raised : "") + ".");
            Emit(new BattleEvent { Type = BattleEventType.Heal, ActorId = healer.Id, TargetId = target.Id, Amount = amount, Killed = -raised, Text = "Лечение" });
        }

        private void EndTurn()
        {
            if (_queue.Count > 0)
            {
                BattleUnit a = Get(_queue[0]);
                if (a != null) a.HasActed = true;
                FreeCaptives(a);
                _queue.RemoveAt(0);
            }
            BeginTurn();
        }

        private bool CheckEnd()
        {
            if (Outcome != BattleOutcome.InProgress) return true;
            if (CountAlive(BattleSide.Enemy) == 0 || LeaderSlain()) Finish(BattleOutcome.PlayerWon);
            else if (CountAlive(BattleSide.Player) == 0) Finish(BattleOutcome.PlayerLost);
            return Outcome != BattleOutcome.InProgress;
        }

        private void Finish(BattleOutcome outcome)
        {
            Outcome = outcome;
            _queue.Clear();
            string text = outcome == BattleOutcome.PlayerWon ? "Победа!" :
                          outcome == BattleOutcome.PlayerLost ? "Поражение." : "Армия отступила.";
            Log.Add(text);
            Emit(new BattleEvent { Type = BattleEventType.End, Text = text });
        }

        private void Emit(BattleEvent e) { Events.Add(e); }

        // ------------------------------------------------------------------
        // Действия активного отряда. Каждое возвращает false, если действие невозможно.
        // ------------------------------------------------------------------

        public bool MoveTo(HexCoord target)
        {
            BattleUnit u = Active;
            if (u == null || Outcome != BattleOutcome.InProgress) return false;
            if (!DoMove(u, target)) return false;
            EndTurn();
            return true;
        }

        private bool DoMove(BattleUnit u, HexCoord target)
        {
            if (target == u.Position) { _movedThisTurn = 0; return true; }
            Dictionary<HexCoord, int> reach = ReachableFor(u);
            int steps;
            if (!reach.TryGetValue(target, out steps)) return false;
            List<HexCoord> path = Grid.FindPath(u.Position, target, h => !u.Def.Has(UnitTags.Phasing) && IsOccupied(h));
            u.Position = target;
            _movedThisTurn = steps;
            UpdateAuras();
            Emit(new BattleEvent { Type = BattleEventType.Move, ActorId = u.Id, Path = path });
            return true;
        }

        /// <summary>Подойти на клетку from (может совпадать с текущей) и ударить цель.</summary>
        public bool MeleeAttack(int targetId, HexCoord from)
        {
            BattleUnit u = Active;
            BattleUnit target = Get(targetId);
            if (u == null || target == null || !target.IsAlive || target.Side == u.Side) return false;
            if (!from.IsAdjacent(target.Position)) return false;
            if (from != u.Position && IsOccupied(from)) return false;
            if (!DoMove(u, from)) return false;

            Strike(u, target, BattleEventType.Attack);
            if (u.Def.Has(UnitTags.Cleave)) StrikeAround(u, u.Position, target, BattleEventType.Attack);
            if (target.IsAlive && (!target.HasRetaliated || target.Def.Has(UnitTags.AlwaysRetaliates)) && !u.Def.Has(UnitTags.NoRetaliation) && u.IsAlive)
            {
                target.HasRetaliated = true;
                Strike(target, u, BattleEventType.Retaliate);
            }
            EndTurn();
            return true;
        }

        public bool Shoot(int targetId)
        {
            BattleUnit u = Active;
            BattleUnit target = Get(targetId);
            if (u == null || target == null || !target.IsAlive || target.Side == u.Side) return false;
            if (!CanShoot(u)) return false;
            Strike(u, target, BattleEventType.Shoot);
            if (u.Def.Has(UnitTags.Splash)) StrikeAround(u, target.Position, target, BattleEventType.Shoot);
            if (u.Def.Has(UnitTags.DoubleShot) && target.IsAlive) Strike(u, target, BattleEventType.Shoot);
            EndTurn();
            return true;
        }

        public bool Defend()
        {
            BattleUnit u = Active;
            if (u == null) return false;
            u.IsDefending = true;
            Log.Add(u.DisplayName + (u.Def.IsSingle ? " встаёт" : " встают") + " в оборону.");
            Emit(new BattleEvent { Type = BattleEventType.Defend, ActorId = u.Id });
            EndTurn();
            return true;
        }

        /// <summary>Отложить ход в конец очереди (один раз за раунд).</summary>
        public bool Wait()
        {
            BattleUnit u = Active;
            if (u == null || u.HasWaited) return false;
            u.HasWaited = true;
            _queue.RemoveAt(0);
            _queue.Add(u.Id);
            Log.Add(u.DisplayName + (u.Def.IsSingle ? " ждёт." : " ждут."));
            Emit(new BattleEvent { Type = BattleEventType.Wait, ActorId = u.Id });
            BeginTurn();
            return true;
        }

        /// <summary>Сила заклинания с учётом уровня героя.</summary>
        public int SpellPower(SpellDef spell)
        {
            return spell.Power + spell.PowerPerLevel * (HeroLevel - 1);
        }

        /// <summary>Описание заклинания с подставленной силой.</summary>
        public string SpellDescription(SpellDef spell)
        {
            return (spell.Description ?? "").Replace("{power}", SpellPower(spell).ToString());
        }

        /// <summary>Сколько маны возьмёт заклинание сейчас.</summary>
        public int SpellCost(SpellDef spell) { return FirstSpellFree ? 0 : spell.ManaCost; }

        public bool CanCast(SpellDef spell)
        {
            return IsPlayerTurn && !HeroIsDown && !HeroCastThisRound && spell != null && HeroMana >= SpellCost(spell);
        }

        /// <summary>Заклинание героя. Не тратит ход отряда, но только одно за раунд.</summary>
        public bool CastSpell(string spellId, int targetId)
        {
            SpellDef spell = HeroSpells.Find(s => s.Id == spellId);
            BattleUnit target = Get(targetId);
            if (!CanCast(spell) || target == null || !target.IsAlive) return false;
            bool targetIsEnemy = target.Side == BattleSide.Enemy;
            if (spell.Target == SpellTarget.Enemy && !targetIsEnemy) return false;
            if (spell.Target == SpellTarget.Ally && targetIsEnemy) return false;
            if (!SpellWorksOn(spell, target)) return false;

            HeroMana -= SpellCost(spell);
            FirstSpellFree = false;
            HeroCastThisRound = true;
            int power = SpellPower(spell);
            switch (spell.Effect)
            {
                case SpellEffect.Damage:
                case SpellEffect.Burst:
                    SpellDamage(spell, target, power);
                    if (spell.Effect == SpellEffect.Damage && !LightningSpreads) break;
                    foreach (HexCoord n in target.Position.Neighbors())
                    {
                        BattleUnit near = UnitAt(n);
                        if (near != null && near.Side == target.Side) SpellDamage(spell, near, power / 2);
                    }
                    break;
                case SpellEffect.BuffDefense:
                    target.DefenseBuff = power;
                    target.DefenseBuffRounds = spell.Duration + 1;
                    SpellMark(spell, target, " +" + power + " к защите.");
                    break;
                case SpellEffect.Root:
                    target.RootedRounds = spell.Duration + 1;
                    SpellMark(spell, target, target.Def.IsSingle ? " не может сойти с места." : " не могут сойти с места.");
                    break;
                case SpellEffect.Blind:
                    target.BlindRounds = spell.Duration + 1;
                    SpellMark(spell, target, target.Def.IsSingle ? " не может стрелять." : " не могут стрелять.");
                    break;
                case SpellEffect.BuffAttack:
                    target.AttackBuff = power;
                    target.AttackBuffRounds = spell.Duration + 1; // текущий раунд + Duration
                    Log.Add(spell.Name + ": " + target.DisplayName + " +" + power + " к атаке.");
                    Emit(new BattleEvent { Type = BattleEventType.Spell, TargetId = target.Id, Amount = power, Text = spell.Name });
                    break;
                case SpellEffect.Heal:
                {
                    int raised = target.Heal(power);
                    target.Resurrected += raised;
                    Log.Add(spell.Name + ": " + target.DisplayName + " исцелены" + (raised > 0 ? ", поднято " + raised : "") + ".");
                    Emit(new BattleEvent { Type = BattleEventType.Heal, TargetId = target.Id, Amount = power, Killed = -raised, Text = spell.Name });
                    break;
                }
            }
            CheckEnd();
            return true;
        }

        /// <summary>Подействует ли заклинание на этот отряд: вожака не удержать, ослепить можно только стрелков.</summary>
        public static bool SpellWorksOn(SpellDef spell, BattleUnit target)
        {
            if (spell.Effect == SpellEffect.Root) return !target.ResistsHexes;
            if (spell.Effect == SpellEffect.Blind) return !target.ResistsHexes && target.IsRanged;
            return true;
        }

        private void SpellDamage(SpellDef spell, BattleUnit target, int power)
        {
            int killed = target.TakeDamage(power);
            Log.Add(spell.Name + ". " + target.DisplayName + ": " + power + " урона" + (target.Def.IsSingle ? "." : ", погибло " + killed + "."));
            Emit(new BattleEvent { Type = BattleEventType.Spell, TargetId = target.Id, Amount = power, Killed = killed, Text = spell.Name });
            if (!target.IsAlive) Emit(new BattleEvent { Type = BattleEventType.Death, TargetId = target.Id });
        }

        private void SpellMark(SpellDef spell, BattleUnit target, string what)
        {
            Log.Add(spell.Name + ". " + target.DisplayName + what);
            Emit(new BattleEvent { Type = BattleEventType.Spell, TargetId = target.Id, Text = spell.Name });
        }

        /// <summary>Отступление: арьергард теряет пятую часть каждого отряда.</summary>
        public bool Retreat()
        {
            if (!AllowRetreat || Outcome != BattleOutcome.InProgress) return false;
            if (!SafeRetreat) foreach (BattleUnit u in Alive(BattleSide.Player))
            {
                if (u.Def.IsChampion) continue; // герой прикрывает отход и уходит живым
                int lost = Math.Max(1, u.Count / 5);
                u.Count = Math.Max(0, u.Count - lost);
                if (u.Count > 0) u.TopHealth = u.MaxHealth;
            }
            Finish(BattleOutcome.PlayerRetreated);
            return true;
        }

        // ------------------------------------------------------------------
        // Урон
        // ------------------------------------------------------------------

        /// <summary>Множитель от разницы атаки и защиты: +5% за пункт атаки сверх защиты, иначе ослабление.</summary>
        public static double AttackDefenseMultiplier(int attack, int defense)
        {
            int diff = attack - defense;
            if (diff >= 0) return Math.Min(3.0, 1.0 + 0.05 * diff);
            return Math.Max(0.3, 1.0 / (1.0 + 0.05 * -diff));
        }

        /// <summary>На сколько процентов сильнее бьёт озверевший отряд.</summary>
        public const int FuryPercent = 40;

        /// <summary>Отряд озверел: от него осталась половина или меньше.</summary>
        public static bool IsFurious(BattleUnit u) { return u.Def.Has(UnitTags.Fury) && u.Count > 0 && u.Count * 2 <= u.StartCount; }

        private static double FuryMultiplier(BattleUnit u) { return IsFurious(u) ? 1.0 + FuryPercent / 100.0 : 1.0; }

        /// <summary>Ожидаемый (средний) урон без случайности — для ИИ и подсказок в интерфейсе.</summary>
        public int EstimateDamage(BattleUnit attacker, BattleUnit defender, bool ranged)
        {
            return EstimateDamage(attacker, defender, ranged, attacker.Position);
        }

        /// <summary>То же для удара с клетки from, на которую отряд ещё только собирается встать.</summary>
        public int EstimateDamage(BattleUnit attacker, BattleUnit defender, bool ranged, HexCoord from)
        {
            double avg = (attacker.Def.DamageMin + attacker.Def.DamageMax) / 2.0 * attacker.Count;
            double mult = FuryMultiplier(attacker) * AttackDefenseMultiplier(attacker.EffectiveAttack, defender.EffectiveDefense) * TerrainMultiplier(from, defender.Position, ranged) * CoverMultiplier(defender, ranged);
            if (attacker.IsRanged && !ranged) mult *= 0.5;
            if (ranged && IsLongShot(attacker, defender)) mult *= LongRangeMultiplier;
            if (ranged && attacker.Def.Has(UnitTags.DoubleShot)) mult *= 2;
            return Math.Max(1, (int)Math.Round(avg * mult));
        }

        private int RollDamage(BattleUnit attacker, BattleUnit defender, BattleEventType kind, out bool crit)
        {
            int samples = Math.Min(attacker.Count, 10);
            int sum = 0;
            for (int i = 0; i < samples; i++) sum += Random.Range(attacker.Def.DamageMin, attacker.Def.DamageMax);
            double dmg = samples > 0 ? (double)sum * attacker.Count / samples : 0;

            dmg *= AttackDefenseMultiplier(attacker.EffectiveAttack, defender.EffectiveDefense) * FuryMultiplier(attacker);
            if (attacker.IsRanged && kind != BattleEventType.Shoot) dmg *= 0.5;         // лучники в рукопашной слабы
            if (kind == BattleEventType.Shoot && IsLongShot(attacker, defender)) dmg *= LongRangeMultiplier; // дальний выстрел
            if (attacker.Def.Has(UnitTags.Mounted) && kind == BattleEventType.Attack && _movedThisTurn >= RunUpCells) dmg *= RunUpMultiplier; // разбег

            dmg *= TerrainMultiplier(attacker.Position, defender.Position, kind == BattleEventType.Shoot) * CoverMultiplier(defender, kind == BattleEventType.Shoot);

            crit = attacker.Side == BattleSide.Player && Random.Chance(CritChance);
            if (crit) dmg *= 1.5;
            return Math.Max(1, (int)Math.Round(dmg));
        }

        /// <summary>Половинный удар по всем врагам рядом с клеткой center, кроме основной цели.</summary>
        private void StrikeAround(BattleUnit attacker, HexCoord center, BattleUnit except, BattleEventType kind)
        {
            foreach (HexCoord n in center.Neighbors())
            {
                BattleUnit other = UnitAt(n);
                if (other != null && other != except && other.Side != attacker.Side) Strike(attacker, other, kind, 0.5);
            }
        }

        private static string StrikeVerb(BattleUnit attacker, BattleEventType kind)
        {
            bool one = attacker.Def.IsSingle;
            if (kind == BattleEventType.Shoot) return one ? "стреляет" : "стреляют";
            if (kind == BattleEventType.Retaliate) return one ? "отвечает" : "отвечают";
            return one ? "бьёт" : "бьют";
        }

        private void Strike(BattleUnit attacker, BattleUnit defender, BattleEventType kind, double damageShare = 1.0)
        {
            bool crit;
            int dmg = RollDamage(attacker, defender, kind, out crit);
            if (damageShare != 1.0) dmg = Math.Max(1, (int)Math.Round(dmg * damageShare));
            int killed = defender.TakeDamage(dmg);
            attacker.Kills += killed;
            string notes = (crit ? " (крит!)" : "") + (kind == BattleEventType.Shoot && IsLongShot(attacker, defender) ? " (далеко, урон вдвое меньше)" : "");
            string result = defender.Def.IsSingle ? ", осталось " + defender.TotalHealth + " здоровья." : ", погибло " + killed + ".";
            Log.Add(attacker.DisplayName + " " + StrikeVerb(attacker, kind) + ". " + defender.DisplayName + ": " + dmg + " урона" + notes + result);
            Emit(new BattleEvent { Type = kind, ActorId = attacker.Id, TargetId = defender.Id });
            Emit(new BattleEvent { Type = BattleEventType.Damage, ActorId = attacker.Id, TargetId = defender.Id, Amount = dmg, Killed = killed });
            if (IsFurious(defender) && (defender.Count + killed) * 2 > defender.StartCount) Log.Add(defender.DisplayName + " звереют: теперь бьют сильнее.");
            if (!defender.IsAlive)
            {
                Log.Add(defender.DisplayName + (defender.Def.IsChampion ? " падает без сил." : defender.Def.Has(UnitTags.Boss) ? " повержен." : " уничтожены."));
                UpdateAuras();
                Emit(new BattleEvent { Type = BattleEventType.Death, TargetId = defender.Id });
            }
        }
    }
}
