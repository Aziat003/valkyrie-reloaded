using System;
using System.Collections.Generic;
using Valkyrie.Core.Campaign;
using Valkyrie.Core.Content;
using Valkyrie.Core.Crafting;
using Valkyrie.Core.Data;

namespace Valkyrie.Core.World
{
    /// <summary>
    /// Правила открытого мира поверх кампании: кто ещё жив, что найдено и подобрано,
    /// насколько опасна стая. Unity-слой двигает фигурки и вызывает эти методы.
    /// </summary>
    public class WorldSession
    {
        public readonly GameSession Game;
        public readonly WorldMap Map;

        public WorldSession(GameSession game, WorldMap map)
        {
            Game = game;
            Map = map;
            // Сохранения, сделанные до бестиария: записываем уже побеждённых
            if (game.State.Bestiary.Count > 0) return;
            foreach (FoePackDef f in map.Def.Foes) if (IsDefeated(f)) game.RecordEncounter(f.EncounterId, true);
        }

        /// <summary>Места добычи дерева и камня.</summary>
        public List<DepositSpot> Deposits { get { return _deposits ?? (_deposits = DepositField.Place(Map)); } }
        private List<DepositSpot> _deposits;

        public WorldDef Def { get { return Map.Def; } }
        public WorldState State { get { return Game.State.World; } }

        /// <summary>Находится ли герой в этой локации (а не в другой точке региона).</summary>
        public bool HeroIsHere { get { return Def.NodeIds.Contains(Game.State.CurrentNodeId); } }

        /// <summary>Сохранённая позиция относится к этой локации, а не к другой.</summary>
        private bool StateIsHere { get { return SameWorld(State.WorldId); } }

        private bool SameWorld(string id) { return (string.IsNullOrEmpty(id) ? UntalWorld.Id : id) == Def.Id; }

        public WorldPoint HeroPosition
        {
            get
            {
                if (!State.Placed || !StateIsHere) PlaceHeroAt(Game.State.CurrentNodeId);
                return new WorldPoint(State.HeroX, State.HeroZ);
            }
            set
            {
                State.HeroX = value.X;
                State.HeroZ = value.Z;
                State.WorldId = Def.Id;
                State.Placed = true;
            }
        }

        public WorldPoint HorsePosition
        {
            get
            {
                WorldPoint hero = HeroPosition; // заодно переносит коня, если герой пришёл из другой земли
                if (!State.HorsePlaced) HorsePosition = Map.NearestStand(new WorldPoint(hero.X + 3.5f, hero.Z + 1.5f));
                return new WorldPoint(State.HorseX, State.HorseZ);
            }
            set
            {
                State.HorseX = value.X;
                State.HorseZ = value.Z;
                State.HorsePlaced = true;
            }
        }

        /// <summary>
        /// Поставить героя у точки карты региона (после перехода или отступления).
        /// Если известно, откуда он пришёл, — у той дороги. Возвращает, куда ему смотреть (градусы).
        /// </summary>
        public float PlaceHeroAt(string nodeId, string fromNodeId = null)
        {
            WorldPoint p = Def.Start;
            float heading = Def.HasLake ? 200f : 0f;
            foreach (FoePackDef f in Def.Foes)
                if (f.NodeId == nodeId && f.Approach != null) p = f.Approach.Value; // на подходе, а не вплотную
            PlaceDef road = fromNodeId == null ? null : Def.Exit(nodeId, fromNodeId);
            if (road != null)
            {
                // Чуть дальше от края, спиной к дороге, по которой пришли
                float dx = Def.Size / 2 - road.Position.X, dz = Def.Size / 2 - road.Position.Z;
                float length = (float)Math.Sqrt(dx * dx + dz * dz), step = road.Radius + 4f;
                p = new WorldPoint(road.Position.X + dx / length * step, road.Position.Z + dz / length * step);
                heading = (float)(Math.Atan2(dx, dz) * 180.0 / Math.PI);
            }
            HeroPosition = Map.NearestStand(p);
            WorldPoint horse = Map.NearestStand(new WorldPoint(State.HeroX + 3.5f, State.HeroZ + 1.5f));
            HorsePosition = horse;
            return heading;
        }

        // ------------------------------------------------------------------
        // Стаи
        // ------------------------------------------------------------------

        public bool IsDefeated(FoePackDef foe)
        {
            if (!string.IsNullOrEmpty(foe.NodeId)) return Game.NodeState(foe.NodeId).Cleared;
            return State.DefeatedFoes.Contains(foe.Id);
        }

        public int DefeatedCount
        {
            get { int n = 0; foreach (FoePackDef f in Def.Foes) if (IsDefeated(f)) n++; return n; }
        }

        /// <summary>Сколько тумана осталось: 1 — всё захвачено, 0 — берег чист.</summary>
        public float FogLeft { get { return 1f - DefeatedCount / (float)Def.Foes.Count; } }

        /// <summary>Герой принимает бой. Возвращает id встречи.</summary>
        public string BeginFight(FoePackDef foe)
        {
            // Стая на точке карты: бой должен засчитаться этой точке
            if (!string.IsNullOrEmpty(foe.NodeId))
            {
                Game.State.CurrentNodeId = foe.NodeId;
                Game.NodeState(foe.NodeId).Visited = true;
            }
            return foe.EncounterId;
        }

        /// <summary>Вызвать после победы.</summary>
        public void MarkDefeated(FoePackDef foe)
        {
            if (string.IsNullOrEmpty(foe.NodeId) && !State.DefeatedFoes.Contains(foe.Id)) State.DefeatedFoes.Add(foe.Id);
        }

        /// <summary>Сила врага относительно армии героя: 1 — равны.</summary>
        public double Threat(FoePackDef foe)
        {
            double enemy = 0, mine = 0;
            foreach (EnemyStackDef e in Game.Content.Encounter(foe.EncounterId).Enemies) enemy += Power(e.UnitId, e.Count);
            foreach (Squad s in Game.State.Army) if (s.IsReady) mine += Power(s.UnitId, s.Count);
            foreach (ChampionState ch in Game.State.Champions) if (!ch.IsDown) mine += Power(ch.RankId, 1);
            return mine <= 0 ? 99 : enemy / mine;
        }

        public static string ThreatLabel(double threat)
        {
            if (threat < 0.35) return "слабее вас";
            if (threat < 0.7) return "дадут отпор";
            if (threat < 1.1) return "равны вам";
            return "сильнее вас";
        }

        private double Power(string unitId, int count)
        {
            UnitDef u = Game.Content.Unit(unitId);
            double damage = (u.DamageMin + u.DamageMax) / 2.0;
            return count * Math.Sqrt(u.Health * damage) * (1 + 0.04 * (u.Attack + u.Defense));
        }

        // ------------------------------------------------------------------
        // Места и находки
        // ------------------------------------------------------------------

        public bool IsFound(PlaceDef p) { return State.Found.Contains(p.Id); }

        /// <summary>Отметить место найденным. true — если оно найдено только что.</summary>
        public bool Discover(PlaceDef p)
        {
            if (IsFound(p)) return false;
            State.Found.Add(p.Id);
            Game.Log("Найдено место: " + p.Name + ".");
            return true;
        }

        public bool IsCollected(LootDef l) { return State.Collected.Contains(l.Id); }

        /// <summary>Подобрать находку. Возвращает сообщение или null, если она уже взята.</summary>
        public string Collect(LootDef l)
        {
            if (IsCollected(l)) return null;
            State.Collected.Add(l.Id);
            if (l.Kind == LootKind.Gold)
            {
                Game.State.Gold += l.Amount;
                return "Найдено золото: +" + l.Amount;
            }
            Game.State.Provisions += l.Amount;
            return "Найдена провизия: +" + l.Amount;
        }

        // ------------------------------------------------------------------
        // Травы
        // ------------------------------------------------------------------

        public bool DepositIsFull(int index)
        {
            DepositPick p = Game.Crafting.Deposits.Find(x => x.Index == index && x.World == Def.Id);
            return p == null || Game.State.Day - p.Day >= Game.Settings.Crafting.DepositRegrowDays;
        }

        /// <summary>Забрать всё с места добычи одним действием. null — здесь уже пусто.</summary>
        public string Mine(int index)
        {
            if (!DepositIsFull(index)) return null;
            MaterialKind kind = Deposits[index].Material;
            int amount = Game.Settings.Crafting.DepositYield;
            Game.AddMaterial(kind, amount);
            Game.Crafting.Deposits.RemoveAll(x => x.Index == index && x.World == Def.Id);
            Game.Crafting.Deposits.Add(new DepositPick { World = Def.Id, Index = index, Day = Game.State.Day });
            return GameSession.MaterialName(kind) + " +" + amount + ". Здесь снова будет что взять через " + Game.Settings.Crafting.DepositRegrowDays + " дн.";
        }

        public const int HerbRegrowDays = 3;

        public static string HerbName(HerbKind kind)
        {
            return kind == HerbKind.Skyleaf ? Names.HerbSkyleaf : kind == HerbKind.Redroot ? Names.HerbRedroot : Names.HerbHoneycup;
        }

        public static string HerbUse(HerbKind kind)
        {
            return kind == HerbKind.Skyleaf ? "возвращает 4 маны" : kind == HerbKind.Redroot ? "ставит на ноги одного раненого" : "даёт 1 провизии";
        }

        public bool IsGrown(int index)
        {
            foreach (HerbPick p in State.Herbs)
                if (p.Index == index && SameWorld(p.World)) return Game.State.Day - p.Day >= HerbRegrowDays;
            return true;
        }

        /// <summary>Сорвать траву. false — сейчас она ни к чему, растение остаётся на месте.</summary>
        public bool Gather(int index, out string message)
        {
            HerbKind kind = Map.Herbs[index].Kind;
            if (!IsGrown(index)) { message = "Здесь уже всё собрано."; return false; }
            if (kind == HerbKind.Skyleaf)
            {
                HeroState h = Game.State.Hero;
                if (h.Mana >= h.MaxMana) { message = "Мана и так полна. Пусть " + Names.HerbSkyleaf + " растёт."; return false; }
                int gain = Math.Min(4, h.MaxMana - h.Mana);
                h.Mana += gain;
                message = Names.HerbSkyleaf + ": мана +" + gain;
            }
            else if (kind == HerbKind.Redroot)
            {
                Squad hurt = Game.State.Army.Find(s => s.Wounded > 0 && !s.IsAway);
                if (hurt == null) { message = "Раненых нет. " + Names.HerbRedroot + " пригодится после боя."; return false; }
                hurt.Wounded--;
                hurt.Count++;
                message = Names.HerbRedroot + ": " + Game.SquadName(hurt) + ", один раненый вернулся в строй";
            }
            else
            {
                Game.State.Provisions++;
                message = Names.HerbHoneycup + ": провизия +1";
            }
            State.Herbs.RemoveAll(p => p.Index == index && SameWorld(p.World));
            State.Herbs.Add(new HerbPick { World = Def.Id, Index = index, Day = Game.State.Day });
            return true;
        }

        /// <summary>Камни силы: один раз за партию полностью возвращают ману и поднимают мораль.</summary>
        public string TouchStones()
        {
            if (State.StonesUsed) return "Камни молчат. Они уже отдали тебе свою силу.";
            State.StonesUsed = true;
            Game.Log("Камни силы отозвались: мана и мораль выросли.");
            Game.State.Hero.Mana = Game.State.Hero.MaxMana;
            Game.ChangeMorale(10);
            return "Камни отзываются гулом. Мана восстановлена, мораль +10.";
        }

        public const int SpringDays = 3, SpringHeals = 6;

        /// <summary>Целебный ключ: ставит на ноги нескольких раненых, потом несколько дней набирает силу.</summary>
        public string UseSpring()
        {
            int wait = State.SpringReadyDay - Game.State.Day;
            if (wait > 0) return "Ключ набирает силу. Приходите через " + wait + " дн.";
            int healed = 0;
            foreach (Squad s in Game.State.Army)
                while (!s.IsAway && s.Wounded > 0 && healed < SpringHeals) { s.Wounded--; s.Count++; healed++; }
            if (healed == 0) return "Вода тёплая и чистая. Раненых нет, ключ подождёт.";
            State.SpringReadyDay = Game.State.Day + SpringDays;
            return "Тёплая вода затягивает раны. Вернулись в строй: " + healed + ".";
        }

        /// <summary>Разговор: событие, если оно ещё не случилось, иначе null.</summary>
        public StoryEventDef TalkEvent(PlaceDef p)
        {
            if (p.Event == null || Game.State.FiredEvents.Contains(p.Event.Id)) return null;
            return p.Event;
        }

        /// <summary>Герой вошёл в стойбище.</summary>
        public void EnterCamp(PlaceDef camp) { Game.State.CurrentNodeId = camp.NodeId; }

        /// <summary>Подготовить уход в соседние земли: дальше обычный переход GameSession.Travel.</summary>
        public void PrepareExit(PlaceDef exit) { Game.State.CurrentNodeId = exit.ExitFromNodeId; }

        public int ExitProvisions(PlaceDef exit)
        {
            MapEdgeDef edge = Game.Content.EdgeBetween(exit.ExitFromNodeId, exit.NodeId);
            return edge.Days * Game.ProvisionsPerDay;
        }

        // ------------------------------------------------------------------
        // Подсказка, чем заняться
        // ------------------------------------------------------------------

        public List<string> Goals()
        {
            var list = new List<string>();
            list.Add(Def.FoesGoal + ": " + DefeatedCount + " из " + Def.Foes.Count);
            int found = 0, places = 0;
            foreach (PlaceDef p in Def.Places)
            {
                places++;
                if (IsFound(p)) found++;
            }
            list.Add("Найти места: " + found + " из " + places);
            int collected = 0;
            foreach (LootDef l in Def.Loot) if (IsCollected(l)) collected++;
            list.Add("Собрать находки: " + collected + " из " + Def.Loot.Count);
            return list;
        }
    }
}
