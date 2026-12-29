using System;
using System.Collections.Generic;
using Valkyrie.Core.Crafting;
using Valkyrie.Core.Data;
using Valkyrie.Core.Skirmish;

namespace Valkyrie.Core.Content
{
    /// <summary>
    /// Справочник всего неизменяемого содержимого игры: юниты, заклинания, карта,
    /// встречи, события. Состояние партии (GameState) ссылается на него только по id.
    /// </summary>
    public class GameContent
    {
        public readonly Dictionary<string, UnitDef> Units = new Dictionary<string, UnitDef>();
        public readonly Dictionary<string, SpellDef> Spells = new Dictionary<string, SpellDef>();
        public readonly Dictionary<string, EncounterDef> Encounters = new Dictionary<string, EncounterDef>();
        public readonly Dictionary<string, MapNodeDef> Nodes = new Dictionary<string, MapNodeDef>();
        public readonly List<MapNodeDef> NodeList = new List<MapNodeDef>();
        public readonly List<MapEdgeDef> Edges = new List<MapEdgeDef>();
        public readonly List<StoryEventDef> Events = new List<StoryEventDef>();

        public readonly List<ChampionDef> Champions = new List<ChampionDef>();
        public readonly Dictionary<string, ChampionRankDef> Ranks = new Dictionary<string, ChampionRankDef>();

        public readonly Dictionary<string, WeaponDef> Weapons = new Dictionary<string, WeaponDef>();
        public readonly List<ExpeditionDef> Expeditions = new List<ExpeditionDef>();
        public readonly List<GearDef> Gear = new List<GearDef>();
        public readonly List<PerkBranchDef> PerkBranches = new List<PerkBranchDef>();
        public readonly List<PerkDef> Perks = new List<PerkDef>();
        public readonly List<ChampionSkillDef> ChampionSkills = new List<ChampionSkillDef>();

        public readonly List<ItemDef> Items = new List<ItemDef>();
        public readonly List<RecipeDef> Recipes = new List<RecipeDef>();

        public CampaignSettings Settings = new CampaignSettings();

        public UnitDef Unit(string id)
        {
            UnitDef def;
            if (!Units.TryGetValue(id, out def)) throw new KeyNotFoundException("Нет юнита с id '" + id + "'");
            return def;
        }

        public SpellDef Spell(string id)
        {
            SpellDef def;
            if (!Spells.TryGetValue(id, out def)) throw new KeyNotFoundException("Нет заклинания с id '" + id + "'");
            return def;
        }

        public EncounterDef Encounter(string id)
        {
            EncounterDef def;
            if (!Encounters.TryGetValue(id, out def)) throw new KeyNotFoundException("Нет встречи с id '" + id + "'");
            return def;
        }

        public MapNodeDef Node(string id)
        {
            MapNodeDef def;
            if (!Nodes.TryGetValue(id, out def)) throw new KeyNotFoundException("Нет точки карты с id '" + id + "'");
            return def;
        }

        public ChampionDef Champion(string id)
        {
            foreach (ChampionDef d in Champions) if (d.Id == id) return d;
            throw new KeyNotFoundException("Нет героя с id '" + id + "'");
        }

        public ChampionRankDef Rank(string id)
        {
            ChampionRankDef def;
            if (!Ranks.TryGetValue(id, out def)) throw new KeyNotFoundException("Нет звания с id '" + id + "'");
            return def;
        }

        public WeaponDef Weapon(string id)
        {
            WeaponDef def;
            if (!Weapons.TryGetValue(id, out def)) throw new KeyNotFoundException("Нет оружия с id '" + id + "'");
            return def;
        }

        public GearDef GearItem(string id)
        {
            foreach (GearDef g in Gear) if (g.Id == id) return g;
            throw new KeyNotFoundException("Нет вещи с id '" + id + "'");
        }

        public PerkDef Perk(string id)
        {
            foreach (PerkDef p in Perks) if (p.Id == id) return p;
            throw new KeyNotFoundException("Нет умения с id '" + id + "'");
        }

        public ItemDef Item(string id)
        {
            foreach (ItemDef i in Items) if (i.Id == id) return i;
            throw new KeyNotFoundException("Нет предмета с id '" + id + "'");
        }

        public RecipeDef Recipe(string id)
        {
            foreach (RecipeDef r in Recipes) if (r.Id == id) return r;
            throw new KeyNotFoundException("Нет рецепта с id '" + id + "'");
        }

        public StoryEventDef Event(string id)
        {
            foreach (StoryEventDef e in Events) if (e.Id == id) return e;
            throw new KeyNotFoundException("Нет события с id '" + id + "'");
        }

        public void Add(UnitDef def) { Units[def.Id] = def; }
        public void Add(SpellDef def) { Spells[def.Id] = def; }
        public void Add(EncounterDef def) { Encounters[def.Id] = def; }
        public void Add(MapNodeDef def) { Nodes[def.Id] = def; NodeList.Add(def); }
        public void Add(ChampionDef def) { Champions.Add(def); }
        public void Add(ChampionRankDef def) { Ranks[def.Id] = def; }
        public void Add(GearDef def) { Gear.Add(def); }
        public void Add(PerkBranchDef def) { PerkBranches.Add(def); }
        public void Add(PerkDef def) { Perks.Add(def); }
        public void Add(ItemDef def) { Items.Add(def); }
        public void Add(RecipeDef def) { Recipes.Add(def); }
        public void Add(StoryEventDef def) { Events.Add(def); }
        public void Connect(string a, string b, int days) { Edges.Add(new MapEdgeDef(a, b, days)); }

        public IEnumerable<MapEdgeDef> EdgesOf(string nodeId)
        {
            foreach (MapEdgeDef e in Edges)
                if (e.A == nodeId || e.B == nodeId) yield return e;
        }

        public MapEdgeDef EdgeBetween(string a, string b)
        {
            foreach (MapEdgeDef e in Edges)
                if ((e.A == a && e.B == b) || (e.A == b && e.B == a)) return e;
            return null;
        }

        /// <summary>Проверка целостности: все ссылки по id существуют. Возвращает список ошибок.</summary>
        public List<string> Validate()
        {
            var errors = new List<string>();
            foreach (EncounterDef enc in Encounters.Values)
                foreach (EnemyStackDef s in enc.Enemies)
                    if (!Units.ContainsKey(s.UnitId)) errors.Add("Встреча " + enc.Id + ": нет юнита " + s.UnitId);
            foreach (MapNodeDef n in NodeList)
                if (!string.IsNullOrEmpty(n.EncounterId) && !Encounters.ContainsKey(n.EncounterId))
                    errors.Add("Точка " + n.Id + ": нет встречи " + n.EncounterId);
            foreach (MapEdgeDef e in Edges)
            {
                if (!Nodes.ContainsKey(e.A)) errors.Add("Дорога: нет точки " + e.A);
                if (!Nodes.ContainsKey(e.B)) errors.Add("Дорога: нет точки " + e.B);
            }
            if (!Nodes.ContainsKey(Settings.StartNodeId)) errors.Add("Нет стартовой точки " + Settings.StartNodeId);
            foreach (StoryEventDef ev in Events)
            {
                if ((ev.Trigger == EventTrigger.EnterNode || ev.Trigger == EventTrigger.VisitSettlement) && !Nodes.ContainsKey(ev.NodeId ?? ""))
                    errors.Add("Событие " + ev.Id + ": нет точки " + ev.NodeId);
                if (!string.IsNullOrEmpty(ev.Requirement.EventSeen) && !Events.Exists(x => x.Id == ev.Requirement.EventSeen) && !StoryContent.PlaceEvents.Contains(ev.Requirement.EventSeen))
                    errors.Add("Событие " + ev.Id + ": нет события " + ev.Requirement.EventSeen);
                foreach (EventChoice c in ev.Choices)
                    foreach (Effect fx in c.Effects) CheckEffect(fx, "Событие " + ev.Id, errors);
            }
            foreach (EncounterDef enc in Encounters.Values)
                foreach (Effect fx in enc.OnVictory) CheckEffect(fx, "Встреча " + enc.Id, errors);
            foreach (StartingSquad s in Settings.StartingArmy)
                if (!Units.ContainsKey(s.UnitId)) errors.Add("Стартовая армия: нет юнита " + s.UnitId);
            foreach (string sp in Settings.StartingSpells)
                if (!Spells.ContainsKey(sp)) errors.Add("Стартовые заклинания: нет " + sp);
            foreach (PerkDef p in Perks)
                if (!string.IsNullOrEmpty(p.SpellId) && !Spells.ContainsKey(p.SpellId)) errors.Add("Умение " + p.Id + ": нет заклинания " + p.SpellId);
            foreach (ChampionDef ch in Champions)
                if (!Ranks.ContainsKey(ch.RootRankId ?? "")) errors.Add("Герой " + ch.Id + ": нет звания " + ch.RootRankId);
            foreach (ChampionRankDef rank in Ranks.Values)
            {
                if (!Units.ContainsKey(rank.Id)) errors.Add("Звание " + rank.Id + ": нет юнита с тем же id");
                foreach (string next in rank.Next)
                    if (!Ranks.ContainsKey(next)) errors.Add("Звание " + rank.Id + ": нет следующего звания " + next);
            }
            foreach (RecipeDef r in Recipes)
            {
                foreach (ItemAmount a in r.Cost) if (!Items.Exists(i => i.Id == a.Id)) errors.Add("Рецепт " + r.Id + ": нет предмета " + a.Id);
                if (r.Kind == RecipeKind.Item && r.Provisions <= 0 && !Items.Exists(i => i.Id == r.ItemId)) errors.Add("Рецепт " + r.Id + ": нет предмета " + r.ItemId);
            }
            return errors;
        }

        private void CheckEffect(Effect fx, string where, List<string> errors)
        {
            switch (fx.Type)
            {
                case EffectType.AddSquad:
                case EffectType.RecruitPool:
                    if (!Units.ContainsKey(fx.StringArg ?? "")) errors.Add(where + ": нет юнита " + fx.StringArg);
                    break;
                case EffectType.StartEncounter:
                    if (!Encounters.ContainsKey(fx.StringArg ?? "")) errors.Add(where + ": нет встречи " + fx.StringArg);
                    break;
                case EffectType.RevealNode:
                    if (!Nodes.ContainsKey(fx.StringArg ?? "")) errors.Add(where + ": нет точки " + fx.StringArg);
                    break;
                case EffectType.LearnSpell:
                    if (!Spells.ContainsKey(fx.StringArg ?? "")) errors.Add(where + ": нет заклинания " + fx.StringArg);
                    break;
            }
        }
    }

    [Serializable]
    public class StartingSquad
    {
        public string UnitId;
        public int Count;
        public StartingSquad() { }
        public StartingSquad(string unitId, int count) { UnitId = unitId; Count = count; }
    }

    /// <summary>Воины, которые приходят в стойбище наниматься после победы в точке карты.</summary>
    [Serializable]
    public class RecruitUnlock
    {
        public string UnitId;
        public string NodeId;
        public int Available;
        public int RegenPerRest;
    }

    /// <summary>Числа баланса кампании, собраны в одном месте.</summary>
    [Serializable]
    public class CampaignSettings
    {
        public string StartNodeId = "camp";
        public string SettlementNodeId = "camp";
        public string VictoryFlag = "boss_defeated";

        public int StartGold = 300;
        public int StartProvisions = 30;
        public int StartMorale = 60;
        public int StartLeadership = 240;
        public int StartMana = 20;
        public int MaxSquads = 7;
        public int MaxChampions = 3;            // героев в походе; управляющий стойбищем места не занимает
        public List<StartingSquad> StartingArmy = new List<StartingSquad>();
        public List<string> StartingSpells = new List<string>();
        public List<RecruitUnlock> RecruitUnlocks = new List<RecruitUnlock>();

        // Провизия: за каждый день пути армия съедает 1 + (число воинов / UnitsPerProvision)
        public int UnitsPerProvision = 20;
        public int ProvisionPrice = 3;          // золота за единицу в стойбище

        // Мораль 0..100
        public int MoraleVictory = 8;
        public int MoraleDefeat = -15;
        public int MoraleRest = 15;
        public int MoraleHunger = -12;
        public int MoraleSquadLost = -5;
        public int MoraleVeteranLost = -15;
        public int MoraleOffering = 10;

        // Ветераны
        public int BattlesToVeteran = 3;
        public int VeteranAttackBonus = 2;
        public int VeteranDefenseBonus = 2;
        public int VeteranHealthBonusPercent = 20;
        public int MentorTrainedAttackBonus = 1; // новобранцы стойбища, где живёт наставник

        // Раненые: доля павших, которых можно вылечить в стойбище
        public int WoundedPercent = 30;
        public int WoundedPercentShamanBonus = 5; // за каждый пункт шаманского пути
        public int HealCostPercent = 50;          // от цены найма

        // Добровольцы: если войско почти выбито, а нанять не на что, за день отдыха приходят копейщики без платы
        public int VolunteersBelow = 30;
        public int VolunteersPerRest = 4;

        // Герои отряда: лечение павшего стоит столько золота за каждую ступень звания
        public int ChampionHealCostPerRank = 25;

        // Поселение
        public int MilitaryDiscountPerPoint = 6;  // % скидки на найм за пункт военного пути
        public int MaxMilitaryDiscount = 30;
        public int ShamanManaPerPoint = 3;        // + к макс. мане героя, пока путь растёт

        // Дух-хозяин
        public int OfferingProvisions = 12;
        public int BlessingDefense = 2;
        public string BlessingFlag = "spirit_blessing";
        public string SpiritAngryFlag = "spirit_angry";

        // Герой
        public int LeadershipPerLevel = 30;
        public int ManaPerLevel = 4;
        public int BaseXpToLevel = 100;
        public int SlowLevelsFrom = 8;            // отсюда уровни даются труднее: кто обошёл побочные земли, не должен перерасти финал
        public double SlowLevelsFactor = 1.4;
        public int ChampionXpPerLevel = 150; // уровень героя отряда L стоит всего 150 × (L − 1)²

        // Личный бой героя перед битвой
        public SkirmishSettings Skirmish = new SkirmishSettings();

        // Добыча и мастерская
        public CraftingSettings Crafting = new CraftingSettings();
    }
}
