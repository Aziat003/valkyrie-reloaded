using System.Collections.Generic;
using Valkyrie.Core.Data;

namespace Valkyrie.Core.Content
{
    /// <summary>
    /// Содержимое среза MVP: один регион у священного озера, одно стойбище,
    /// 9 точек на карте, 3 наших типа юнитов, нечисть, дух-хозяин горы и босс.
    ///
    /// Позже это можно вынести в ScriptableObject или JSON. Пока код удобнее:
    /// его проверяет компилятор, а тест GameContent.Validate ловит битые ссылки.
    /// </summary>
    public static class DefaultContent
    {
        // id юнитов
        public const string Spearman = "spearman";
        public const string Archer = "archer";
        public const string Rider = "rider";
        public const string Darkling = "darkling";
        public const string Haunt = "haunt";
        public const string Boss = "boss_manyhead";
        public const string Regul = "regul";
        public const string RegulShooter = "regul_shooter";
        public const string StoneGuard = "stone_guard";
        public const string SpiritMaster = "spirit_master";
        public const string RootBrute = "root_brute";
        public const string OrcBlade = "orc_blade";
        public const string EmberImp = "ember_imp";
        public const string AshThrower = "ash_thrower";
        public const string Drowned = "drowned";
        public const string MistHound = "mist_hound";
        public const string RegulShield = "regul_shield";
        public const string RegulRider = "regul_rider";
        public const string RegulMedic = "regul_medic";
        public const string RegulWarden = "regul_warden";
        public const string Shieldman = "shieldman";
        public const string Axeman = "axeman";
        public const string Herbalist = "herbalist";

        // id заклинаний
        public const string SpellSkyWrath = "sky_wrath";
        public const string SpellAncestors = "ancestors";
        public const string SpellLivingWater = "living_water";
        public const string SpellRoots = "roots";
        public const string SpellThunder = "thunder";
        public const string SpellBlindMist = "blind_mist";
        public const string SpellStoneStance = "stone_stance";

        // флаги
        public const string FlagLairKnown = "lair_known";
        public const string FlagSmithHelped = "smith_helped";
        public const string FlagRefugeesTaken = "refugees_taken";

        public const string FlagEndingEast = "ending_east";
        public const string FlagEndingLake = "ending_lake";

        public static GameContent Create()
        {
            var c = new GameContent();
            AddUnits(c);
            AddLaterUnits(c);
            ChampionContent.AddTo(c);
            WeaponContent.AddTo(c);
            HeroContent.AddTo(c);
            AddSpells(c);
            AddEncounters(c);
            UntalWorld.AddEncounters(c);
            HollowWorld.AddEncounters(c);
            BurntWorld.AddEncounters(c);
            FordWorld.AddEncounters(c);
            RavineWorld.AddEncounters(c);
            LairWorld.AddEncounters(c);
            ShrineWorld.AddEncounters(c);
            WolfWorld.AddEncounters(c);
            AddMap(c);
            AddEvents(c);
            StoryContent.AddTo(c);
            ChampionStory.AddTo(c);

            CampaignSettings s = c.Settings;
            s.StartingArmy.Add(new StartingSquad(Spearman, 20));
            s.StartingArmy.Add(new StartingSquad(Archer, 12));
            s.StartingArmy.Add(new StartingSquad(Rider, 6));
            s.RecruitUnlocks.Add(new RecruitUnlock { UnitId = Shieldman, NodeId = "hollow", Available = 8, RegenPerRest = 3 });
            s.RecruitUnlocks.Add(new RecruitUnlock { UnitId = Axeman, NodeId = "burnt", Available = 8, RegenPerRest = 3 });
            s.RecruitUnlocks.Add(new RecruitUnlock { UnitId = Herbalist, NodeId = "ford", Available = 6, RegenPerRest = 2 });
            s.StartingSpells.Add(SpellSkyWrath);
            s.StartingSpells.Add(SpellAncestors);
            s.StartingSpells.Add(SpellLivingWater);
            return c;
        }

        private static void AddUnits(GameContent c)
        {
            c.Add(new UnitDef
            {
                Id = Spearman, Name = Names.Spearman, NamePlural = Names.SpearmanPl, ShortName = "Коп",
                Faction = Faction.Player, Tags = UnitTags.ShieldWall, Level = 1,
                Health = 12, Attack = 4, Defense = 6, DamageMin = 1, DamageMax = 3,
                Speed = 4, Move = 3, LeadershipCost = 4, RecruitCost = 15, ExperienceValue = 4
            });
            c.Add(new UnitDef
            {
                Id = Archer, Name = Names.Archer, NamePlural = Names.ArcherPl, ShortName = "Луч",
                Faction = Faction.Player, Tags = UnitTags.Ranged, Level = 1,
                Health = 8, Attack = 5, Defense = 2, DamageMin = 2, DamageMax = 3,
                Speed = 5, Move = 3, LeadershipCost = 5, RecruitCost = 20, ExperienceValue = 5
            });
            c.Add(new UnitDef
            {
                Id = Rider, Name = Names.Rider, NamePlural = Names.RiderPl, ShortName = "Всд",
                Faction = Faction.Player, Tags = UnitTags.Mounted, Level = 2,
                Health = 22, Attack = 7, Defense = 4, DamageMin = 3, DamageMax = 6,
                Speed = 7, Move = 5, LeadershipCost = 10, RecruitCost = 45, ExperienceValue = 12
            });

            c.Add(new UnitDef
            {
                Id = Darkling, Name = Names.Darkling, NamePlural = Names.DarklingPl, ShortName = "Мрк",
                Faction = Faction.Dark, Tags = UnitTags.Spirit, Level = 1,
                Health = 8, Attack = 3, Defense = 2, DamageMin = 1, DamageMax = 3,
                Speed = 5, Move = 4, ExperienceValue = 4
            });
            c.Add(new UnitDef
            {
                Id = Haunt, Name = Names.Haunt, NamePlural = Names.HauntPl, ShortName = "Блз",
                Faction = Faction.Dark, Tags = UnitTags.Spirit | UnitTags.NoRetaliation | UnitTags.Phasing, Level = 2,
                Health = 12, Attack = 5, Defense = 3, DamageMin = 2, DamageMax = 4,
                Speed = 6, Move = 4, ExperienceValue = 8
            });
            c.Add(new UnitDef
            {
                Id = Boss, Name = Names.Boss, NamePlural = Names.BossPl, ShortName = "БОС",
                Faction = Faction.Dark, Tags = UnitTags.Spirit | UnitTags.Boss, Level = 5,
                Health = 450, Attack = 11, Defense = 8, DamageMin = 18, DamageMax = 28,
                Speed = 5, Move = 3, ExperienceValue = 250, WindUp = 150
            });
            c.Add(new UnitDef
            {
                Id = Regul, Name = Names.Regul, NamePlural = Names.RegulPl, ShortName = "Рег",
                Faction = Faction.Regul, Level = 2,
                Health = 13, Attack = 4, Defense = 6, DamageMin = 2, DamageMax = 3,
                Speed = 4, Move = 3, ExperienceValue = 8
            });
            c.Add(new UnitDef
            {
                Id = RegulShooter, Name = Names.RegulShooter, NamePlural = Names.RegulShooterPl, ShortName = "РСт",
                Faction = Faction.Regul, Tags = UnitTags.Ranged, Level = 2,
                Health = 8, Attack = 4, Defense = 2, DamageMin = 2, DamageMax = 3,
                Speed = 5, Move = 3, ExperienceValue = 7
            });
            c.Add(new UnitDef
            {
                Id = StoneGuard, Name = Names.StoneGuard, NamePlural = Names.StoneGuardPl, ShortName = "Стр",
                Faction = Faction.Spirit, Tags = UnitTags.Spirit, Level = 3,
                Health = 40, Attack = 8, Defense = 10, DamageMin = 5, DamageMax = 8,
                Speed = 3, Move = 2, ExperienceValue = 30, WindUp = 200
            });
            c.Add(new UnitDef
            {
                Id = SpiritMaster, Name = Names.SpiritMaster, NamePlural = Names.SpiritMaster, ShortName = "ДУХ",
                Faction = Faction.Spirit, Tags = UnitTags.Spirit | UnitTags.Boss, Level = 6,
                Health = 300, Attack = 12, Defense = 12, DamageMin = 20, DamageMax = 30,
                Speed = 4, Move = 3, ExperienceValue = 300, WindUp = 200
            });
        }

        /// <summary>Враги, которые появляются за берегом, и отряды, которые приходят в стойбище после побед.</summary>
        private static void AddLaterUnits(GameContent c)
        {
            c.Add(new UnitDef
            {
                Id = RootBrute, Name = Names.RootBrute, NamePlural = Names.RootBrutePl, ShortName = "Крн",
                Faction = Faction.Dark, Tags = UnitTags.Spirit | UnitTags.AlwaysRetaliates, Level = 3,
                Health = 30, Attack = 6, Defense = 8, DamageMin = 3, DamageMax = 5,
                Speed = 2, Move = 2, ExperienceValue = 18, WindUp = 200
            });
            c.Add(new UnitDef
            {
                Id = EmberImp, Name = Names.EmberImp, NamePlural = Names.EmberImpPl, ShortName = "Угл",
                Faction = Faction.Dark, Tags = UnitTags.Spirit | UnitTags.Cleave, Level = 2,
                Health = 10, Attack = 7, Defense = 2, DamageMin = 2, DamageMax = 5,
                Speed = 7, Move = 4, ExperienceValue = 9
            });
            c.Add(new UnitDef
            {
                Id = AshThrower, Name = Names.AshThrower, NamePlural = Names.AshThrowerPl, ShortName = "Ппл",
                Faction = Faction.Dark, Tags = UnitTags.Spirit | UnitTags.Ranged | UnitTags.Splash, Level = 2,
                Health = 10, Attack = 5, Defense = 3, DamageMin = 2, DamageMax = 4,
                Speed = 5, Move = 3, ExperienceValue = 10
            });
            c.Add(new UnitDef
            {
                Id = Drowned, Name = Names.Drowned, NamePlural = Names.DrownedPl, ShortName = "Тпл",
                Faction = Faction.Dark, Tags = UnitTags.Spirit, Level = 3,
                Health = 26, Attack = 6, Defense = 5, DamageMin = 3, DamageMax = 6,
                Speed = 3, Move = 3, Regeneration = 3, ExperienceValue = 16
            });
            c.Add(new UnitDef
            {
                Id = MistHound, Name = Names.MistHound, NamePlural = Names.MistHoundPl, ShortName = "Пёс",
                Faction = Faction.Dark, Tags = UnitTags.Spirit | UnitTags.Mounted | UnitTags.HuntsRanged, Level = 2,
                Health = 14, Attack = 8, Defense = 3, DamageMin = 3, DamageMax = 5,
                Speed = 9, Move = 6, ExperienceValue = 11
            });
            c.Add(new UnitDef
            {
                Id = OrcBlade, Name = Names.OrcBlade, NamePlural = Names.OrcBladePl, ShortName = "Клк",
                Faction = Faction.Tuskers, Tags = UnitTags.Fury, Level = 3,
                Health = 24, Attack = 8, Defense = 4, DamageMin = 3, DamageMax = 5,
                Speed = 5, Move = 4, ExperienceValue = 15
            });
            c.Add(new UnitDef
            {
                Id = RegulShield, Name = Names.RegulShield, NamePlural = Names.RegulShieldPl, ShortName = "РЛт",
                Faction = Faction.Regul, Tags = UnitTags.ShieldWall, Level = 3,
                Health = 22, Attack = 5, Defense = 11, DamageMin = 2, DamageMax = 4,
                Speed = 3, Move = 3, AuraDefense = 3, ExperienceValue = 14
            });
            c.Add(new UnitDef
            {
                Id = RegulRider, Name = Names.RegulRider, NamePlural = Names.RegulRiderPl, ShortName = "РКн",
                Faction = Faction.Regul, Tags = UnitTags.Mounted | UnitTags.HuntsRanged, Level = 3,
                Health = 26, Attack = 8, Defense = 7, DamageMin = 4, DamageMax = 7,
                Speed = 7, Move = 5, ExperienceValue = 18
            });
            c.Add(new UnitDef
            {
                Id = RegulMedic, Name = Names.RegulMedic, NamePlural = Names.RegulMedicPl, ShortName = "РЛк",
                Faction = Faction.Regul, Tags = UnitTags.Ranged, Level = 3,
                Health = 12, Attack = 3, Defense = 3, DamageMin = 1, DamageMax = 2,
                Speed = 6, Move = 3, Mending = 5, ExperienceValue = 12
            });
            c.Add(new UnitDef
            {
                Id = RegulWarden, Name = Names.RegulWarden, NamePlural = Names.RegulWardenPl, ShortName = "РНд",
                Faction = Faction.Regul, Tags = UnitTags.Cleave, Level = 3,
                Health = 18, Attack = 7, Defense = 6, DamageMin = 2, DamageMax = 5,
                Speed = 5, Move = 4, AuraAttack = 4, ExperienceValue = 15
            });
            c.Add(new UnitDef
            {
                Id = Shieldman, Name = Names.Shieldman, NamePlural = Names.ShieldmanPl, ShortName = "Щит",
                Faction = Faction.Player, Level = 2,
                Health = 18, Attack = 4, Defense = 9, DamageMin = 1, DamageMax = 3,
                Speed = 3, Move = 3, AuraDefense = 2, LeadershipCost = 7, RecruitCost = 30, ExperienceValue = 8
            });
            c.Add(new UnitDef
            {
                Id = Axeman, Name = Names.Axeman, NamePlural = Names.AxemanPl, ShortName = "Топ",
                Faction = Faction.Player, Tags = UnitTags.Cleave, Level = 2,
                Health = 14, Attack = 7, Defense = 3, DamageMin = 2, DamageMax = 4,
                Speed = 5, Move = 3, LeadershipCost = 7, RecruitCost = 32, ExperienceValue = 9
            });
            c.Add(new UnitDef
            {
                Id = Herbalist, Name = Names.Herbalist, NamePlural = Names.HerbalistPl, ShortName = "Трв",
                Faction = Faction.Player, Tags = UnitTags.Ranged, Level = 2,
                Health = 9, Attack = 2, Defense = 3, DamageMin = 1, DamageMax = 2,
                Speed = 6, Move = 3, Mending = 3, LeadershipCost = 8, RecruitCost = 40, ExperienceValue = 8
            });
        }

        private static void AddSpells(GameContent c)
        {
            c.Add(new SpellDef
            {
                Id = SpellSkyWrath, Name = Names.SpellSkyWrath,
                Description = "Молния бьёт по одному вражескому отряду: {power} урона, защита не помогает. Сила растёт с уровнем героя.",
                Target = SpellTarget.Enemy, Effect = SpellEffect.Damage,
                ManaCost = 8, Power = 30, PowerPerLevel = 8
            });
            c.Add(new SpellDef
            {
                Id = SpellAncestors, Name = Names.SpellAncestors,
                Description = "Союзный отряд получает +{power} к атаке на этот и два следующих раунда.",
                Target = SpellTarget.Ally, Effect = SpellEffect.BuffAttack,
                ManaCost = 5, Power = 3, PowerPerLevel = 0, Duration = 2
            });
            c.Add(new SpellDef
            {
                Id = SpellLivingWater, Name = Names.SpellLivingWater,
                Description = "Союзный отряд восстанавливает {power} здоровья. Может поднять воинов, павших в этом бою, но не больше, чем было в начале. Сила растёт с уровнем героя.",
                Target = SpellTarget.Ally, Effect = SpellEffect.Heal,
                ManaCost = 6, Power = 40, PowerPerLevel = 10
            });

            // Эти заклинания открывают умения Пути дара и хозяин места силы
            c.Add(new SpellDef
            {
                Id = SpellRoots, Name = Names.SpellRoots,
                Description = "Отряд врага не сойдёт с места в этом и следующем раунде. Бить соседей и стрелять он может. Вожаков корни не держат.",
                Target = SpellTarget.Enemy, Effect = SpellEffect.Root,
                ManaCost = 7, Power = 0, PowerPerLevel = 0, Duration = 1
            });
            c.Add(new SpellDef
            {
                Id = SpellThunder, Name = Names.SpellThunder,
                Description = "Гром бьёт отряд врага на {power} урона и вполсилы всех врагов рядом с ним. Защита не помогает. Сила растёт с уровнем героя.",
                Target = SpellTarget.Enemy, Effect = SpellEffect.Burst,
                ManaCost = 12, Power = 24, PowerPerLevel = 6
            });
            c.Add(new SpellDef
            {
                Id = SpellBlindMist, Name = Names.SpellBlindMist,
                Description = "Стрелки врага не видят цели и не стреляют в этом и двух следующих раундах.",
                Target = SpellTarget.Enemy, Effect = SpellEffect.Blind,
                ManaCost = 8, Power = 0, PowerPerLevel = 0, Duration = 2
            });
            c.Add(new SpellDef
            {
                Id = SpellStoneStance, Name = Names.SpellStoneStance,
                Description = "Союзный отряд получает +{power} к защите на этот и два следующих раунда.",
                Target = SpellTarget.Ally, Effect = SpellEffect.BuffDefense,
                ManaCost = 6, Power = 6, PowerPerLevel = 0, Duration = 2
            });
        }

        private static EncounterDef Enc(string id, string name, int gold, int provisions, int obstacles, params EnemyStackDef[] enemies)
        {
            var e = new EncounterDef { Id = id, Name = name, RewardGold = gold, RewardProvisions = provisions, Obstacles = obstacles };
            e.Enemies.AddRange(enemies);
            return e;
        }

        public const int CaptivesRounds = 4;

        // Цели битв, где мало просто перебить всех
        public static void Captives(EncounterDef e, int people) { e.Goal = BattleGoal.Captives; e.Captives = people; e.GoalRounds = CaptivesRounds; }
        public static void Leader(EncounterDef e, string unitId) { e.Goal = BattleGoal.SlayLeader; e.LeaderId = unitId; }
        public static void HoldOut(EncounterDef e, int rounds) { e.Goal = BattleGoal.Hold; e.GoalRounds = rounds; }

        private static EnemyStackDef E(string unit, int count) { return new EnemyStackDef(unit, count); }

        private static void AddEncounters(GameContent c)
        {
            c.Add(Enc("e_shore", "Мракуны на берегу", 60, 4, 3, E(Darkling, 10), E(Darkling, 6)));
            c.Add(Enc("e_hollow", "Засада в пади", 150, 4, 5, E(Darkling, 18), E(RootBrute, 4), E(Haunt, 9), E(Darkling, 14)));
            c.Add(Enc("e_burnt", "Ночные блазни", 200, 0, 6, E(Haunt, 15), E(EmberImp, 14), E(AshThrower, 10), E(Haunt, 13)));
            c.Add(Enc("e_ford", "Застава Регулов у брода", 260, 6, 4, E(Regul, 21), E(RegulShield, 12), E(RegulShooter, 16), E(Regul, 18), E(RegulMedic, 4)));
            c.Add(Enc("e_wolf", "Урочище нечисти", 270, 6, 5, E(MistHound, 17), E(Haunt, 20), E(RootBrute, 8), E(MistHound, 15), E(AshThrower, 12)));
            c.Add(Enc("e_ravine", "Колонна Регулов с пленными", 310, 8, 5, E(RegulWarden, 13), E(Regul, 26), E(RegulShooter, 21), E(RegulShield, 16), E(RegulRider, 13), E(RegulMedic, 6)));

            EncounterDef spirit = Enc("e_spirit", "Вызов " + Names.SpiritMasterGenitive, 0, 0, 3,
                E(SpiritMaster, 1), E(StoneGuard, 3), E(StoneGuard, 3));
            spirit.IsSpiritChallenge = true;
            spirit.OnVictory.Add(new Effect(EffectType.Leadership, 60));
            spirit.OnVictory.Add(new Effect(EffectType.MaxMana, 10));
            spirit.OnVictory.Add(new Effect(EffectType.LearnSpell, 0, SpellStoneStance));
            spirit.OnVictory.Add(new Effect(EffectType.SetFlag, 0, "spirit_gift"));
            c.Add(spirit);

            EncounterDef boss = Enc("e_boss", Names.Boss, 300, 0, 4, E(Boss, 1), E(Regul, 29), E(RegulShield, 17), E(RegulShooter, 23), E(RegulWarden, 13), E(RegulMedic, 6));
            boss.AllowRetreat = false;
            boss.OnVictory.Add(new Effect(EffectType.SetFlag, 0, "boss_defeated"));
            c.Add(boss);
        }

        private static void AddMap(GameContent c)
        {
            c.Add(new MapNodeDef { Id = "camp", Name = Names.Camp, Type = NodeType.Settlement, X = 0.12f, Y = 0.55f,
                Description = "Три костра, которые не погасли в ночь набега. Здесь собирают воинов, лечат раненых и покупают провизию." });
            c.Add(new MapNodeDef { Id = "shore", Name = Names.NodeShore, Type = NodeType.Battle, EncounterId = "e_shore", X = 0.28f, Y = 0.72f,
                Description = "Мракуны выходят из тумана над озером." });
            c.Add(new MapNodeDef { Id = "hollow", Name = Names.NodeHollow, Type = NodeType.Battle, EncounterId = "e_hollow", X = 0.36f, Y = 0.40f,
                Description = "Узкая падь, удобная для засад." });
            c.Add(new MapNodeDef { Id = "burnt", Name = Names.NodeBurnt, Type = NodeType.Battle, EncounterId = "e_burnt", X = 0.47f, Y = 0.80f,
                Description = "Выгоревший лес. Ночью здесь бродят блазни." });
            c.Add(new MapNodeDef { Id = "ford", Name = Names.NodeFord, Type = NodeType.Battle, EncounterId = "e_ford", X = 0.56f, Y = 0.55f, InSpiritLands = true,
                Description = "Регулы перекрыли брод: ждут колонну с пленными и никого не пускают к хребту." });
            c.Add(new MapNodeDef { Id = "shrine", Name = Names.NodeShrine, Type = NodeType.SpiritPlace, X = 0.55f, Y = 0.18f, InSpiritLands = true,
                Description = "Груда камней с лентами. Место силы " + Names.SpiritMasterGenitive + "." });
            c.Add(new MapNodeDef { Id = "wolf", Name = Names.NodeWolf, Type = NodeType.Battle, EncounterId = "e_wolf", X = 0.72f, Y = 0.30f, InSpiritLands = true,
                Description = "Урочище, откуда ушли волки. Теперь там нечисть." });
            c.Add(new MapNodeDef { Id = "ravine", Name = Names.NodeRavine, Type = NodeType.Battle, EncounterId = "e_ravine", X = 0.75f, Y = 0.70f,
                Description = "Тёмное ущелье. По нему Регулы ведут пленных на восток, к кораблям." });
            c.Add(new MapNodeDef { Id = "lair", Name = Names.NodeLair, Type = NodeType.BossLair, EncounterId = "e_boss", X = 0.90f, Y = 0.50f,
                StartsRevealed = false,
                Requirement = new Requirement { FlagSet = FlagLairKnown },
                LockedHint = "Где стоит лагерь Регулов, пока неизвестно. Расспросите в стойбище после нескольких побед.",
                Description = "Частокол, ровные ряды палаток и клетка, накрытая цепями. Оттуда тянет туманом." });

            c.Connect("camp", "shore", 1);
            c.Connect("camp", "hollow", 1);
            c.Connect("shore", "burnt", 1);
            c.Connect("shore", "hollow", 1);
            c.Connect("hollow", "ford", 1);
            c.Connect("hollow", "shrine", 2);
            c.Connect("burnt", "ford", 1);
            c.Connect("burnt", "ravine", 2);
            c.Connect("ford", "wolf", 1);
            c.Connect("ford", "ravine", 1);
            c.Connect("shrine", "wolf", 1);
            c.Connect("wolf", "lair", 1);
            c.Connect("ravine", "lair", 1);
        }

        private static EventChoice Choice(string text, string result, params Effect[] effects)
        {
            var ch = new EventChoice { Text = text, ResultText = result };
            ch.Effects.AddRange(effects);
            return ch;
        }

        private static void AddEvents(GameContent c)
        {
            // 1. Вступление
            var intro = new StoryEventDef { Id = "intro", Title = Names.NodeShore, Trigger = EventTrigger.NewGame, Priority = 100 };
            intro.Lines.Add(new EventLine(null, "Темнота и вода. Кто-то зовёт из глубины, и голос этот знаком с детства, из сна о горящей стоянке."));
            intro.Lines.Add(new EventLine(null, Names.Hero + " открывает глаза на берегу " + Names.LakeGenitive + ". Рёбра болят, руки пусты. Чужаки сбросили его с обрыва и сочли мёртвым. За спиной чернеют сгоревшие юрты, а над водой стоит чёрный туман."));
            intro.Lines.Add(new EventLine(null, "Он помнит немного: крик отца, чужие щиты и обрыв. Выше по берегу кто-то сложил груду камней, и в ней торчит копьё. Дальше, у трёх уцелевших костров, двигаются люди."));
            c.Add(intro);

            // 2. Просьба кузнеца (военный путь)
            var smith = new StoryEventDef { Id = "req_smith", Title = "Просьба кузнеца", Trigger = EventTrigger.VisitSettlement, NodeId = "camp", Priority = 10,
                Requirement = new Requirement { MinClearedBattles = 1 } };
            smith.Lines.Add(new EventLine(Names.Smith, "Горн остывает, железа нет. Дай золота на руду, и я накую наконечников. Против Регулов с голыми древками не ходят."));
            var smithYes = Choice("Дать 80 золота", "Кузнец раздувает горн. Стойбище всё больше похоже на военный лагерь.",
                new Effect(EffectType.Gold, -80), new Effect(EffectType.MilitaryPath, 1),
                new Effect(EffectType.RecruitPool, 10, Spearman), new Effect(EffectType.SetFlag, 0, FlagSmithHelped));
            smithYes.Requirement = new Requirement { MinGold = 80 };
            smith.Choices.Add(smithYes);
            smith.Choices.Add(Choice("Отказать: золото нужно на провизию", "Кузнец молча кивает и уходит."));
            c.Add(smith);

            // 3. Шаманка у очага (шаманский путь)
            var shaman = new StoryEventDef { Id = "req_shaman", Title = "Огонь очага", Trigger = EventTrigger.VisitSettlement, NodeId = "camp", Priority = 9,
                Requirement = new Requirement { MinClearedBattles = 2 } };
            shaman.Lines.Add(new EventLine(Names.ShamanWoman, "Очаг стойбища голоден. Накормим его, и духи будут слышать нас лучше. Раненые станут вставать быстрее."));
            var shamanYes = Choice("Отдать 10 провизии огню", "Пламя взлетает до дымохода. Люди говорят, что слышали смех в треске углей.",
                new Effect(EffectType.Provisions, -10), new Effect(EffectType.ShamanPath, 1), new Effect(EffectType.Morale, 6));
            shamanYes.Requirement = new Requirement { MinProvisions = 10 };
            shaman.Choices.Add(shamanYes);
            shaman.Choices.Add(Choice("Провизия нужнее живым", "Шаманка пожимает плечами: «Духи помнят и это»."));
            c.Add(shaman);

            // Уход Аваи: почему часть рода спаслась
            var avaya = new StoryEventDef { Id = "avaya_left", Title = "Кого увела " + Names.Grandmother, Trigger = EventTrigger.VisitSettlement, NodeId = "camp", Priority = 11,
                Requirement = new Requirement { MinClearedBattles = 2 } };
            avaya.Lines.Add(new EventLine(Names.ShamanWoman, "Твоя бабушка увела детей за три ночи до набега. Сестру твою, братьев, несколько женщин. Сказала, что по делам рода."));
            avaya.Lines.Add(new EventLine(Names.Hero, "Она знала. И мне не сказала."));
            avaya.Lines.Add(new EventLine(Names.ShamanWoman, "Ты рассказал ей свой сон ещё мальчишкой. С того дня она готовилась. И выбрала, кого оставить."));
            avaya.Choices.Add(Choice("Она спасла детей", "Люди слышат это и поднимают головы: значит, род не пропал.",
                new Effect(EffectType.Morale, 5)));
            avaya.Choices.Add(Choice("Она бросила нас с отцом", "Злость не проходит, но рука с копьём становится твёрже.",
                new Effect(EffectType.HeroExperience, 40)));
            c.Add(avaya);

            // 4. Беженцы (развилка между путями)
            var refugees = new StoryEventDef { Id = "req_refugees", Title = "Беженцы с Распада", Trigger = EventTrigger.VisitSettlement, NodeId = "camp", Priority = 8,
                Requirement = new Requirement { MinClearedBattles = 3 } };
            refugees.Lines.Add(new EventLine(null, "К кострам вышли люди соседнего племени Унари. Их стоянку Регулы сожгли на день раньше. Многие ранены, но молодые просятся в войско."));
            refugees.Lines.Add(new EventLine(Names.Elder, "Принять всех нам тяжело. Решай, " + Names.Hero + "."));
            refugees.Choices.Add(Choice("Взять молодых в войско", "Восемь парней получают копья. Стойбище становится строже.",
                new Effect(EffectType.AddSquad, 8, Spearman), new Effect(EffectType.MilitaryPath, 1), new Effect(EffectType.SetFlag, 0, FlagRefugeesTaken)));
            refugees.Choices.Add(Choice("Отдать их на попечение шаманки", "Шаманка выхаживает раненых. Беженцы приносят старые песни и обереги.",
                new Effect(EffectType.ShamanPath, 1), new Effect(EffectType.Morale, 8), new Effect(EffectType.Provisions, -5)));
            refugees.Choices.Add(Choice("Отправить дальше, к соседям", "Беженцы уходят. Кто-то в стойбище отводит глаза.",
                new Effect(EffectType.Morale, -6), new Effect(EffectType.Gold, 40)));
            c.Add(refugees);

            // 5. Лагерь Регулов найден
            var lair = new StoryEventDef { Id = "lair_reveal", Title = "Лагерь за Распадом", Trigger = EventTrigger.VisitSettlement, NodeId = "camp", Priority = 20,
                Requirement = new Requirement { MinClearedBattles = 4, FlagNotSet = FlagLairKnown } };
            lair.Lines.Add(new EventLine(Names.Elder, "Охотники нашли их лагерь. Командует сотник " + Names.Captain + ". А в клетке посреди лагеря сидит что-то огромное, и голова у него не одна."));
            lair.Lines.Add(new EventLine(Names.Elder, "Стоит за Распадом. Иди, когда соберёшься с силами. Назад оттуда не отступают."));
            lair.Choices.Add(Choice("Я приду за ними", "На карте открылся лагерь Регулов.",
                new Effect(EffectType.SetFlag, 0, FlagLairKnown), new Effect(EffectType.RevealNode, 0, "lair")));
            c.Add(lair);

            // Колонна отбита: пленные и Балтия
            var freed = new StoryEventDef { Id = "column_freed", Title = "Пленные", Trigger = EventTrigger.AfterBattle, EncounterId = "e_ravine", Priority = 50 };
            freed.Lines.Add(new EventLine(null, "Верёвки падают на землю. Люди обнимаются и не верят. Одна женщина стоит в стороне: светлые волосы, чужое лицо, а кандалы на ней тяжелее, чем на всех."));
            freed.Lines.Add(new EventLine(Names.Hero, "Ты не из Унари. За что тебя держали?"));
            freed.Lines.Add(new EventLine(Names.Mentor, "За то, что помню. Меня зовут " + Names.Mentor + ". Взрослых из этой колонны ждала " + Names.Forge + ": туда входят люди, а выходят Регулы."));
            freed.Lines.Add(new EventLine(Names.Mentor, "Часть ваших увели раньше, их уже не догнать отсюда. Но отряд ещё здесь, и озеро ещё не сказало им своей тайны."));
            freed.Choices.Add(Choice("Поставить освобождённых в строй", "Десять человек поднимают брошенные копья.",
                new Effect(EffectType.AddSquad, 10, Spearman)));
            freed.Choices.Add(Choice("Отправить их к кострам", "В стойбище впервые после набега поют.",
                new Effect(EffectType.Morale, 12), new Effect(EffectType.RecruitPool, 10, Spearman)));
            c.Add(freed);

            // Наставница. Условие по точке карты, чтобы встреча случилась и в старых сохранениях
            var mentor = new StoryEventDef { Id = "mentor_lesson", Title = "Урок у костра", Trigger = EventTrigger.VisitSettlement, NodeId = "camp", Priority = 15,
                Requirement = new Requirement { ClearedNode = "ravine" } };
            mentor.Lines.Add(new EventLine(Names.Mentor, "Зверь в их клетке раньше был духом озера. Регулы ломали его, как ломают людей. Вышел " + Names.Boss + "."));
            mentor.Lines.Add(new EventLine(Names.Hero, "Откуда пленнице знать, как ломают Регулов?"));
            mentor.Lines.Add(new EventLine(Names.Mentor, "Когда-нибудь расскажу. " + Names.Captain + " знает меня в лицо, и этого пока довольно. Ум — это остриё клинка, " + Names.Hero + ". Чему тебя учить?"));
            mentor.Choices.Add(Choice("Вести людей", Names.Mentor + " чертит на золе строй за строем, пока костёр не гаснет.",
                new Effect(EffectType.Leadership, 20), new Effect(EffectType.HeroExperience, 40)));
            mentor.Choices.Add(Choice("Слышать озеро", "Она велит закрыть глаза и молчать. К рассвету голос из глубины становится ближе.",
                new Effect(EffectType.MaxMana, 8), new Effect(EffectType.HeroExperience, 40)));
            c.Add(mentor);

            // 6. Странник на гари — в BurntWorld: он ждёт у костра в открытом мире

            // 7. Перед боссом
            var bossTalk = new StoryEventDef { Id = "boss_intro", Title = Names.NodeLair, Trigger = EventTrigger.EnterNode, NodeId = "lair", Priority = 5 };
            bossTalk.Lines.Add(new EventLine("Сотник " + Names.Captain, "Мальчишка с обрыва. Тебя сочли мёртвым, и это была ошибка моих людей. Откройте клетку."));
            bossTalk.Lines.Add(new EventLine(Names.Hero, "Я пришёл за своими."));
            c.Add(bossTalk);

            // 8. Финал
            var outro = new StoryEventDef { Id = "outro", Title = "Туман уходит", Trigger = EventTrigger.AfterBattle, EncounterId = "e_boss", Priority = 100 };
            outro.Lines.Add(new EventLine(null, "Цепи лопаются, и зверь уходит в воду. На миг у него снова одна голова и спокойные глаза. К утру туман над " + Names.LakeInstrumental + " рассеивается."));
            outro.Lines.Add(new EventLine(Names.Elder, "Ты вернул нам озеро. Твой отец сказал бы то же."));
            outro.Lines.Add(new EventLine(Names.Mentor, "Это был только первый отряд. Когда он не вернётся, " + Names.Empire + " пришлёт больше. А тех, кого увели раньше, уже ведут к кораблям."));
            outro.Choices.Add(Choice("Идти на восток, за своими", "Наутро войско уходит по следу колонны. Впереди море, а за ним " + Names.Forge + ".",
                new Effect(EffectType.SetFlag, 0, FlagEndingEast)));
            outro.Choices.Add(Choice("Остаться и собрать племена", "Гонцы уходят вдоль берега. Впервые за много лет все Унари садятся к одному костру.",
                new Effect(EffectType.SetFlag, 0, FlagEndingLake)));
            c.Add(outro);
        }
    }
}
