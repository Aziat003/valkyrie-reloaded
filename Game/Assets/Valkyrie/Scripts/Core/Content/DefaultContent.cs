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
        public const string StoneGuard = "stone_guard";
        public const string SpiritMaster = "spirit_master";

        // id заклинаний
        public const string SpellSkyWrath = "sky_wrath";
        public const string SpellAncestors = "ancestors";
        public const string SpellLivingWater = "living_water";

        // флаги
        public const string FlagLairKnown = "lair_known";
        public const string FlagSmithHelped = "smith_helped";
        public const string FlagRefugeesTaken = "refugees_taken";

        public static GameContent Create()
        {
            var c = new GameContent();
            AddUnits(c);
            ChampionContent.AddTo(c);
            WeaponContent.AddTo(c);
            HeroContent.AddTo(c);
            AddSpells(c);
            AddEncounters(c);
            UntalWorld.AddEncounters(c);
            HollowWorld.AddEncounters(c);
            AddMap(c);
            AddEvents(c);

            CampaignSettings s = c.Settings;
            s.StartingArmy.Add(new StartingSquad(Spearman, 20));
            s.StartingArmy.Add(new StartingSquad(Archer, 12));
            s.StartingArmy.Add(new StartingSquad(Rider, 6));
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
                Faction = Faction.Player, Level = 1,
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
                Faction = Faction.Dark, Tags = UnitTags.Spirit | UnitTags.NoRetaliation, Level = 2,
                Health = 12, Attack = 5, Defense = 3, DamageMin = 2, DamageMax = 4,
                Speed = 6, Move = 4, ExperienceValue = 8
            });
            c.Add(new UnitDef
            {
                Id = Boss, Name = Names.Boss, NamePlural = Names.BossPl, ShortName = "БОС",
                Faction = Faction.Dark, Tags = UnitTags.Spirit | UnitTags.Boss, Level = 5,
                Health = 450, Attack = 11, Defense = 8, DamageMin = 18, DamageMax = 28,
                Speed = 5, Move = 3, ExperienceValue = 250
            });
            c.Add(new UnitDef
            {
                Id = StoneGuard, Name = Names.StoneGuard, NamePlural = Names.StoneGuardPl, ShortName = "Стр",
                Faction = Faction.Spirit, Tags = UnitTags.Spirit, Level = 3,
                Health = 40, Attack = 8, Defense = 10, DamageMin = 5, DamageMax = 8,
                Speed = 3, Move = 2, ExperienceValue = 30
            });
            c.Add(new UnitDef
            {
                Id = SpiritMaster, Name = Names.SpiritMaster, NamePlural = Names.SpiritMaster, ShortName = "ДУХ",
                Faction = Faction.Spirit, Tags = UnitTags.Spirit | UnitTags.Boss, Level = 6,
                Health = 300, Attack = 12, Defense = 12, DamageMin = 20, DamageMax = 30,
                Speed = 4, Move = 3, ExperienceValue = 300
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
        }

        private static EncounterDef Enc(string id, string name, int gold, int provisions, int obstacles, params EnemyStackDef[] enemies)
        {
            var e = new EncounterDef { Id = id, Name = name, RewardGold = gold, RewardProvisions = provisions, Obstacles = obstacles };
            e.Enemies.AddRange(enemies);
            return e;
        }

        private static EnemyStackDef E(string unit, int count) { return new EnemyStackDef(unit, count); }

        private static void AddEncounters(GameContent c)
        {
            c.Add(Enc("e_shore", "Мракуны на берегу", 60, 4, 3, E(Darkling, 10), E(Darkling, 6)));
            c.Add(Enc("e_hollow", "Засада в пади", 80, 4, 5, E(Darkling, 12), E(Darkling, 8), E(Haunt, 4)));
            c.Add(Enc("e_burnt", "Ночные блазни", 90, 0, 6, E(Haunt, 7), E(Haunt, 6)));
            c.Add(Enc("e_ford", "Стая у брода", 100, 6, 4, E(Darkling, 16), E(Haunt, 7), E(Darkling, 12)));
            c.Add(Enc("e_wolf", "Урочище нечисти", 110, 6, 5, E(Darkling, 18), E(Haunt, 8), E(Darkling, 14)));
            c.Add(Enc("e_ravine", "Передовой отряд Многоглава", 140, 8, 5, E(Darkling, 20), E(Haunt, 9), E(Haunt, 7), E(Darkling, 16)));

            EncounterDef spirit = Enc("e_spirit", "Вызов " + Names.SpiritMasterGenitive, 0, 0, 3,
                E(SpiritMaster, 1), E(StoneGuard, 3), E(StoneGuard, 3));
            spirit.IsSpiritChallenge = true;
            spirit.OnVictory.Add(new Effect(EffectType.Leadership, 60));
            spirit.OnVictory.Add(new Effect(EffectType.MaxMana, 10));
            spirit.OnVictory.Add(new Effect(EffectType.SetFlag, 0, "spirit_gift"));
            c.Add(spirit);

            EncounterDef boss = Enc("e_boss", Names.Boss, 300, 0, 4,
                E(Boss, 1), E(Darkling, 18), E(Haunt, 9), E(Darkling, 14));
            boss.AllowRetreat = false;
            boss.OnVictory.Add(new Effect(EffectType.SetFlag, 0, "boss_defeated"));
            c.Add(boss);
        }

        private static void AddMap(GameContent c)
        {
            c.Add(new MapNodeDef { Id = "camp", Name = Names.Camp, Type = NodeType.Settlement, X = 0.12f, Y = 0.55f,
                Description = "Юрты у воды. Здесь нанимают воинов, лечат раненых и покупают провизию." });
            c.Add(new MapNodeDef { Id = "shore", Name = Names.NodeShore, Type = NodeType.Battle, EncounterId = "e_shore", X = 0.28f, Y = 0.72f,
                Description = "Мракуны выходят из тумана над озером." });
            c.Add(new MapNodeDef { Id = "hollow", Name = Names.NodeHollow, Type = NodeType.Battle, EncounterId = "e_hollow", X = 0.36f, Y = 0.40f,
                Description = "Узкая падь, удобная для засад." });
            c.Add(new MapNodeDef { Id = "burnt", Name = Names.NodeBurnt, Type = NodeType.Battle, EncounterId = "e_burnt", X = 0.47f, Y = 0.80f,
                Description = "Выгоревший лес. Ночью здесь бродят блазни." });
            c.Add(new MapNodeDef { Id = "ford", Name = Names.NodeFord, Type = NodeType.Battle, EncounterId = "e_ford", X = 0.56f, Y = 0.55f, InSpiritLands = true,
                Description = "Брод через реку у подножия хребта." });
            c.Add(new MapNodeDef { Id = "shrine", Name = Names.NodeShrine, Type = NodeType.SpiritPlace, X = 0.55f, Y = 0.18f, InSpiritLands = true,
                Description = "Груда камней с лентами. Место силы " + Names.SpiritMaster + "." });
            c.Add(new MapNodeDef { Id = "wolf", Name = Names.NodeWolf, Type = NodeType.Battle, EncounterId = "e_wolf", X = 0.72f, Y = 0.30f, InSpiritLands = true,
                Description = "Урочище, откуда ушли волки. Теперь там нечисть." });
            c.Add(new MapNodeDef { Id = "ravine", Name = Names.NodeRavine, Type = NodeType.Battle, EncounterId = "e_ravine", X = 0.75f, Y = 0.70f,
                Description = "Тёмный распадок, по нему нечисть ходит к стойбищу." });
            c.Add(new MapNodeDef { Id = "lair", Name = Names.NodeLair, Type = NodeType.BossLair, EncounterId = "e_boss", X = 0.90f, Y = 0.50f,
                StartsRevealed = false,
                Requirement = new Requirement { FlagSet = FlagLairKnown },
                LockedHint = "Путь к логову неизвестен. Расспросите в стойбище после нескольких побед.",
                Description = "Пещера, из которой пахнет гарью и железом." });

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
            var intro = new StoryEventDef { Id = "intro", Title = Names.Camp, Trigger = EventTrigger.NewGame, Priority = 100 };
            intro.Lines.Add(new EventLine(null, "Над озером " + Names.Lake + " третью ночь стоит чёрный туман. Из него выходят мракуны."));
            intro.Lines.Add(new EventLine(Names.Elder, Names.Hero + ", нечисть бьёт наших у воды. Собери людей и очисти берег. Только береги их: каждый воин здесь чей-то сын."));
            intro.Lines.Add(new EventLine(Names.Hero, "Соберу. Но кто-то должен остаться и стеречь стойбище."));
            c.Add(intro);

            // 2. Просьба кузнеца (военный путь)
            var smith = new StoryEventDef { Id = "req_smith", Title = "Просьба кузнеца", Trigger = EventTrigger.VisitSettlement, NodeId = "camp", Priority = 10,
                Requirement = new Requirement { MinClearedBattles = 1 } };
            smith.Lines.Add(new EventLine(Names.Smith, "Горн остывает, железа нет. Дай золота на руду, и я накую наконечников. Копейщики будут дешевле и злее."));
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

            // 4. Беженцы (развилка между путями)
            var refugees = new StoryEventDef { Id = "req_refugees", Title = "Беженцы с Распадка", Trigger = EventTrigger.VisitSettlement, NodeId = "camp", Priority = 8,
                Requirement = new Requirement { MinClearedBattles = 3 } };
            refugees.Lines.Add(new EventLine(null, "К стойбищу пришли люди из сожжённого кочевья. Многие ранены, но молодые просятся в войско."));
            refugees.Lines.Add(new EventLine(Names.Elder, "Принять всех нам тяжело. Решай, " + Names.Hero + "."));
            refugees.Choices.Add(Choice("Взять молодых в войско", "Восемь парней получают копья. Стойбище становится строже.",
                new Effect(EffectType.AddSquad, 8, Spearman), new Effect(EffectType.MilitaryPath, 1), new Effect(EffectType.SetFlag, 0, FlagRefugeesTaken)));
            refugees.Choices.Add(Choice("Отдать их на попечение шаманки", "Шаманка выхаживает раненых. Беженцы приносят старые песни и обереги.",
                new Effect(EffectType.ShamanPath, 1), new Effect(EffectType.Morale, 8), new Effect(EffectType.Provisions, -5)));
            refugees.Choices.Add(Choice("Отправить дальше, к соседям", "Беженцы уходят. Кто-то в стойбище отводит глаза.",
                new Effect(EffectType.Morale, -6), new Effect(EffectType.Gold, 40)));
            c.Add(refugees);

            // 5. Путь к логову открывается
            var lair = new StoryEventDef { Id = "lair_reveal", Title = "След Многоглава", Trigger = EventTrigger.VisitSettlement, NodeId = "camp", Priority = 20,
                Requirement = new Requirement { MinClearedBattles = 4, FlagNotSet = FlagLairKnown } };
            lair.Lines.Add(new EventLine(Names.Elder, "Охотники нашли след: огромный, как от телеги, и не одна голова тянула его. Нечисть ведёт " + Names.Boss + "."));
            lair.Lines.Add(new EventLine(Names.Elder, "Логово за Распадком. Иди, когда соберёшься с силами. Назад оттуда не отступают."));
            lair.Choices.Add(Choice("Я найду его", "На карте открылось логово.",
                new Effect(EffectType.SetFlag, 0, FlagLairKnown), new Effect(EffectType.RevealNode, 0, "lair")));
            c.Add(lair);

            // 6. Странник на гари
            var wanderer = new StoryEventDef { Id = "burnt_wanderer", Title = Names.Wanderer, Trigger = EventTrigger.EnterNode, NodeId = "burnt", Priority = 5 };
            wanderer.Lines.Add(new EventLine(Names.Wanderer, "Не ходите туда ночью. Блазни бьют со спины и не дают ответить. Дай хлеба, расскажу, как их бить."));
            var wYes = Choice("Дать 5 провизии", "«Ставь копья в первый ряд и не гонись за ними. Лучники пусть бьют, пока блазни вязнут». Армия ободрилась.",
                new Effect(EffectType.Provisions, -5), new Effect(EffectType.Morale, 5), new Effect(EffectType.HeroExperience, 40));
            wYes.Requirement = new Requirement { MinProvisions = 5 };
            wanderer.Choices.Add(wYes);
            wanderer.Choices.Add(Choice("Прогнать", "Странник плюёт под ноги и исчезает в дыму."));
            c.Add(wanderer);

            // 7. Перед боссом
            var bossTalk = new StoryEventDef { Id = "boss_intro", Title = Names.NodeLair, Trigger = EventTrigger.EnterNode, NodeId = "lair", Priority = 5 };
            bossTalk.Lines.Add(new EventLine(Names.Boss, "Сколько вас пришло? Неважно. Каждый, кто ляжет здесь, станет моим."));
            bossTalk.Lines.Add(new EventLine(Names.Hero, "Сегодня здесь ляжешь ты."));
            c.Add(bossTalk);

            // 8. Финал
            var outro = new StoryEventDef { Id = "outro", Title = "Туман уходит", Trigger = EventTrigger.AfterBattle, EncounterId = "e_boss", Priority = 100 };
            outro.Lines.Add(new EventLine(null, "Туман над озером " + Names.Lake + " рассеивается к утру. Стойбище жжёт костры в честь живых и павших."));
            outro.Lines.Add(new EventLine(Names.Elder, "Ты вернула нам озеро. Но на западе, говорят, туман гуще. Путь только начинается."));
            c.Add(outro);
        }
    }
}
