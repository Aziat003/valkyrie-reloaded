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

        public const float CampRadius = 24f; // от костров до последней юрты

        public WorldSession(GameSession game, WorldMap map)
        {
            Game = game;
            Map = map;
            // На карте региона берег и стойбище — одна точка, поэтому близость к юртам знает только мир
            game.CampIsNear = () => !HeroIsHere || Def.Id != UntalWorld.Id || Def.Place(UntalWorld.PlaceCamp).Position.DistanceTo(HeroPosition) < CampRadius;
            // Сохранения, сделанные до бестиария: записываем уже побеждённых
            if (game.State.Bestiary.Count > 0) return;
            foreach (FoePackDef f in map.Def.Foes) if (IsDefeated(f)) game.RecordEncounter(f.EncounterId, true);
        }

        /// <summary>Поставить на карту постройки стойбища, которых на ней ещё нет.</summary>
        public void RaiseCamp()
        {
            if (Def.Sites.Count == 0) return;
            foreach (string id in Game.State.Settlement.Buildings)
            {
                CampBuildingDef b = CampBuildings.Find(id);
                if (b == null || Map.Raised.Contains(id)) continue;
                Map.Raised.Add(id);
                foreach (StructureDef s in CampStructures(b)) if (s.BlockRadius > 0f) Map.AddBlocker(s.Position.X, s.Position.Z, s.BlockRadius);
            }
        }

        /// <summary>Из чего состоит постройка, уже в координатах локации.</summary>
        public IEnumerable<StructureDef> CampStructures(CampBuildingDef b)
        {
            WorldPoint at = Def.Sites[b.Site].Position;
            foreach (StructureDef s in b.Look)
                yield return new StructureDef { Kind = s.Kind, Position = new WorldPoint(at.X + s.Position.X, at.Z + s.Position.Z), Rotation = s.Rotation, BlockRadius = s.BlockRadius, Scale = s.Scale };
        }

        /// <summary>Всё, из чего состоят уже поставленные постройки стойбища. Список пересобирается, только когда построек стало больше.</summary>
        public List<StructureDef> RaisedStructures
        {
            get
            {
                if (_raisedStructures != null && _raisedCount == Map.Raised.Count) return _raisedStructures;
                _raisedStructures = new List<StructureDef>();
                foreach (string id in Map.Raised) _raisedStructures.AddRange(CampStructures(CampBuildings.Find(id)));
                _raisedCount = Map.Raised.Count;
                return _raisedStructures;
            }
        }
        private List<StructureDef> _raisedStructures;
        private int _raisedCount;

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

        private const float CallDistance = 32f; // дальше этого зова не ждём: конь появляется поблизости

        /// <summary>
        /// Позвать коня. Возвращает его путь к герою или null, если подойти негде.
        /// Если конь далеко или отрезан, он выбегает из-за спины: lookHeading — куда смотрит камера.
        /// </summary>
        public List<WorldPoint> CallHorse(WorldPoint hero, float lookHeading)
        {
            List<WorldPoint> path = Map.FindPath(HorsePosition, hero);
            if (path != null && PathLength(HorsePosition, path) <= CallDistance * 1.5f) return path;
            for (float distance = CallDistance; distance >= 8f; distance -= 6f)
                foreach (float turn in CallTurns)
                {
                    double a = (lookHeading + 180f + turn) * Math.PI / 180.0;
                    var from = new WorldPoint(hero.X + distance * (float)Math.Sin(a), hero.Z + distance * (float)Math.Cos(a));
                    if (!Map.CanStand(from.X, from.Z)) continue;
                    List<WorldPoint> near = Map.FindPath(from, hero);
                    if (near == null || PathLength(from, near) > distance * 1.5f) continue;
                    HorsePosition = from;
                    return near;
                }
            return path;
        }

        private static readonly float[] CallTurns = { 0f, 30f, -30f, 60f, -60f, 100f, -100f, 140f, -140f, 180f };

        private static float PathLength(WorldPoint from, List<WorldPoint> path)
        {
            float length = 0f;
            foreach (WorldPoint p in path)
            {
                length += from.DistanceTo(p);
                from = p;
            }
            return length;
        }

        /// <summary>
        /// Поставить героя у точки карты региона (после перехода или отступления).
        /// Если известно, откуда он пришёл, — у той дороги. Возвращает, куда ему смотреть (градусы).
        /// </summary>
        public float PlaceHeroAt(string nodeId, string fromNodeId = null)
        {
            WorldPoint p = Def.Start;
            // К озеру лицом, а в других землях — вглубь
            float heading = Def.HasLake ? 200f : (float)(Math.Atan2(Def.Size / 2 - p.X, Def.Size / 2 - p.Z) * 180.0 / Math.PI);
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

        public const int FoeReturnDays = 4;

        /// <summary>
        /// Пуст ли сейчас стан стаи. В отбитую землю со временем забредают новые: через 4 дня после разгрома первая,
        /// остальные ещё позже, чтобы земля не заполнялась разом. Земля от этого остаётся отбитой.
        /// </summary>
        public bool IsGone(FoePackDef foe)
        {
            if (!IsDefeated(foe)) return false;
            if (!string.IsNullOrEmpty(foe.NodeId)) return true;
            int order = 0;
            foreach (FoePackDef f in Def.Foes)
            {
                if (!string.IsNullOrEmpty(f.NodeId)) { if (!IsDefeated(f)) return true; }
                else if (f == foe) break;
                else order++;
            }
            FoeRest rest = State.FoeRests.Find(r => r.Id == foe.Id); // в старых сохранениях записи нет: разбили давно
            return Game.State.Day - (rest != null ? rest.Day : 0) < FoeReturnDays + order * 2;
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
            Game.RepeatFight = string.IsNullOrEmpty(foe.NodeId) && IsDefeated(foe);
            return foe.EncounterId;
        }

        /// <summary>Вызвать после победы.</summary>
        public void MarkDefeated(FoePackDef foe)
        {
            if (!string.IsNullOrEmpty(foe.NodeId)) return;
            if (!State.DefeatedFoes.Contains(foe.Id)) State.DefeatedFoes.Add(foe.Id);
            State.FoeRests.RemoveAll(r => r.Id == foe.Id);
            State.FoeRests.Add(new FoeRest { Id = foe.Id, Day = Game.State.Day });
        }

        /// <summary>Сила врага относительно армии героя: 1 — равны.</summary>
        public double Threat(FoePackDef foe) { return Threat(foe.EncounterId); }

        private double Threat(string encounterId)
        {
            double enemy = 0, mine = 0;
            foreach (EnemyStackDef e in Game.Content.Encounter(encounterId).Enemies) enemy += Power(e.UnitId, e.Count, Game.Difficulty.EnemyAttack + Game.Difficulty.EnemyDefense);
            foreach (Squad s in Game.State.Army) if (s.IsReady) mine += Power(s.UnitId, s.Count);
            foreach (ChampionState ch in Game.State.MarchingChampions()) if (!ch.IsDown) mine += Power(ch.RankId, 1);
            return mine <= 0 ? 99 : enemy / mine;
        }

        /// <summary>
        /// Границы подписей силы. Проверены на прогонах PlaythroughTests: до 1,1 бот не проигрывал битву у стаи,
        /// а от 1,6 проигрывает их всё чаще.
        /// </summary>
        public const double EvenThreat = 1.1, DeadlyThreat = 1.6;

        public static string ThreatLabel(double threat)
        {
            if (threat < 0.35) return "слабее вас";
            if (threat < 0.7) return "дадут отпор";
            if (threat < EvenThreat) return "равны вам";
            if (threat < DeadlyThreat) return "сильнее вас";
            return "намного сильнее вас";
        }

        private double Power(string unitId, int count, int extra = 0)
        {
            UnitDef u = Game.Content.Unit(unitId);
            double damage = (u.DamageMin + u.DamageMax) / 2.0;
            return count * Math.Sqrt(u.Health * damage) * (1 + 0.04 * (u.Attack + u.Defense + extra));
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

        /// <summary>
        /// Подобрать находку. В сундуке с золотом можно раздать его войску (share).
        /// Возвращает сообщение или null, если она уже взята.
        /// </summary>
        public string Collect(LootDef l, bool share = false)
        {
            if (IsCollected(l)) return null;
            State.Collected.Add(l.Id);
            if (l.Kind == LootKind.Gold) return Game.OpenChest(l.Amount, share);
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

        public static string HerbItem(HerbKind kind)
        {
            return kind == HerbKind.Skyleaf ? ItemContent.Skyleaf : kind == HerbKind.Redroot ? ItemContent.Redroot : ItemContent.Honeycup;
        }

        public static string HerbUse(HerbKind kind)
        {
            return kind == HerbKind.Skyleaf ? "для настоя маны" : kind == HerbKind.Redroot ? "для мази и отвара" : "для еды и отвара";
        }

        public bool IsGrown(int index)
        {
            foreach (HerbPick p in State.Herbs)
                if (p.Index == index && SameWorld(p.World)) return Game.State.Day - p.Day >= HerbRegrowDays;
            return true;
        }

        /// <summary>Сорвать траву в рюкзак. false — на этом месте ещё не выросло.</summary>
        public bool Gather(int index, out string message)
        {
            if (!IsGrown(index)) { message = "Здесь уже всё собрано."; return false; }
            string item = HerbItem(Map.Herbs[index].Kind);
            Game.AddItem(item, 1);
            message = Game.Content.Item(item).Name + " +1, в рюкзаке " + Game.ItemCount(item);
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
            if (p.Event == null || Game.EventSeen(p.Event.Id) || !Game.Meets(p.Event.Requirement)) return null;
            return p.Event;
        }

        /// <summary>Что сказать, когда разговора сейчас нет.</summary>
        public string TalkLine(PlaceDef p)
        {
            bool early = p.EarlyLine != null && p.Event != null && !Game.EventSeen(p.Event.Id);
            return early ? p.EarlyLine : p.RepeatLine;
        }

        /// <summary>Поставить героя туда, где начинается новая партия. Возвращает, куда ему смотреть (градусы).</summary>
        public float PlaceHeroAtOpening()
        {
            if (Def.Opening == null) return PlaceHeroAt(Game.State.CurrentNodeId);
            HeroPosition = Map.NearestStand(Def.Opening.Value);
            HorsePosition = Map.NearestStand(new WorldPoint(State.HeroX + 5f, State.HeroZ + 4f));
            WorldPoint ahead = Def.Place(UntalWorld.PlaceGrave).Position;
            return (float)(Math.Atan2(ahead.X - State.HeroX, ahead.Z - State.HeroZ) * 180.0 / Math.PI);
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

        /// <summary>
        /// Главная цель с меткой в этой земле. Если сюжетный враг сильнее войска, сначала ведёт к стае полегче,
        /// а когда таких не осталось — в стойбище за людьми. null — сюжет пройден.
        /// </summary>
        public StoryGoal MainGoal()
        {
            StoryGoal goal = StoryGoal.Current(Game);
            if (goal == null) return null;
            goal.Locate(Game, Def);
            if (!Game.CanFight) return ToCamp(goal.Text + ". Сражаться некому: дайте войску отдых в стойбище");
            string encounter = goal.PlaceId == null ? Game.Content.Node(goal.NodeId).EncounterId : null;
            if (string.IsNullOrEmpty(encounter) || Threat(encounter) < EvenThreat) return goal;

            // Стаи считаем только в земле самого врага: иначе метка водила бы по всем землям
            FoePackDef easiest = null;
            if (Def.NodeIds.Contains(goal.NodeId)) foreach (FoePackDef f in Def.Foes)
                if (string.IsNullOrEmpty(f.NodeId) && !IsDefeated(f) && (easiest == null || Threat(f) < Threat(easiest))) easiest = f;
            if (easiest != null && Threat(easiest) < DeadlyThreat)
                return new StoryGoal { Text = goal.Text + ". Враг пока сильнее вас: сначала разбейте стаи вокруг", NodeId = goal.NodeId, Target = easiest.Home };
            if (CanReinforce) return ToCamp(goal.Text + ". Враг пока сильнее вас: наберите людей в стойбище");
            if (easiest != null && Threat(easiest) < Threat(encounter))
                return new StoryGoal { Text = goal.Text + ". Враг пока сильнее вас: сначала разбейте стаи вокруг", NodeId = goal.NodeId, Target = easiest.Home };
            return goal;
        }

        private StoryGoal ToCamp(string text) { return new StoryGoal { Text = text, NodeId = Game.Settings.SettlementNodeId }.Locate(Game, Def); }

        private const int WorthTheTrip = 5; // ради одного-двух человек через земли не ходят

        /// <summary>В стойбище есть кого вылечить или нанять, и на это хватает золота, лидерства и мест.</summary>
        private bool CanReinforce
        {
            get
            {
                // Почти выбитому войску помогут и без золота: за день отдыха приходят добровольцы
                CampaignSettings set = Game.Settings;
                if (Game.TotalUnits < set.VolunteersBelow && Game.LeadershipFree >= Game.Content.Unit(DefaultContent.Spearman).LeadershipCost * set.VolunteersPerRest) return true;
                bool room = Game.State.Army.Count < Game.Settings.MaxSquads;
                foreach (Squad q in Game.State.Army) if (!q.IsAway && q.Wounded >= WorthTheTrip && Game.State.Gold >= Game.HealCost(q)) return true;
                foreach (RecruitSlot r in Game.State.Settlement.Recruits)
                    if (Game.MaxRecruitable(r.UnitId) >= WorthTheTrip && (room || Game.State.Army.Exists(q => q.UnitId == r.UnitId && !q.IsVeteran && !q.IsAway))) return true;
                return false;
            }
        }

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
