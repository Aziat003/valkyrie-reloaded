using Valkyrie.Core.Data;

namespace Valkyrie.Core.Content
{
    /// <summary>
    /// Герои отряда и их деревья развития. У каждого: начальное звание, развилка из двух путей
    /// и высшее звание на каждом пути. Числа баланса героев собраны здесь.
    /// </summary>
    public static class ChampionContent
    {
        public const string Warrior = "champion_warrior";
        public const string Archer = "champion_archer";
        public const string Healer = "champion_healer";

        public const string Duelist = "rank_duelist";
        public const string Shieldbearer = "rank_shieldbearer";
        public const string LivingWall = "rank_living_wall";
        public const string Slasher = "rank_slasher";
        public const string BattleStorm = "rank_battle_storm";

        public const string Hunter = "rank_hunter";
        public const string Sharpshooter = "rank_sharpshooter";
        public const string FalconEye = "rank_falcon_eye";
        public const string Horseman = "rank_horseman";
        public const string SteppeWind = "rank_steppe_wind";

        public const string Herbalist = "rank_herbalist";
        public const string WaterKeeper = "rank_water_keeper";
        public const string LakeHeart = "rank_lake_heart";
        public const string StormSpeaker = "rank_storm_speaker";
        public const string StormVoice = "rank_storm_voice";

        private const int SecondRankXp = 100;
        private const int ThirdRankXp = 1200;

        public static void AddTo(GameContent c)
        {
            AddWarrior(c);
            AddArcher(c);
            AddHealer(c);
            AddSkills(c);
        }

        /// <summary>Умения растут весь поход, когда звания уже выбраны. По три ветки на героя, по четыре ступени.</summary>
        private static void AddSkills(GameContent c)
        {
            Branch(c, Warrior, "Сила", "power",
                new ChampionSkillDef { Name = "Тяжёлая рука", DamagePercent = 8 },
                new ChampionSkillDef { Name = "Точный замах", Attack = 1 },
                new ChampionSkillDef { Name = "Удар с плеча", DamagePercent = 10 },
                new ChampionSkillDef { Name = "Без жалости", Attack = 2, DamagePercent = 10 });
            Branch(c, Warrior, "Стойкость", "body",
                new ChampionSkillDef { Name = "Старые шрамы", Health = 20 },
                new ChampionSkillDef { Name = "Глухая защита", Defense = 1 },
                new ChampionSkillDef { Name = "Кость и жила", Health = 30 },
                new ChampionSkillDef { Name = "Не упаду", Defense = 1, Regeneration = 6 });
            Branch(c, Warrior, "Вожак", "lead",
                new ChampionSkillDef { Name = "Лёгкий шаг", Speed = 1 },
                new ChampionSkillDef { Name = "Плечом к плечу", AuraDefense = 1 },
                new ChampionSkillDef { Name = "Боевой клич", AuraAttack = 1 },
                new ChampionSkillDef { Name = "Первым в сечу", Move = 1, Speed = 1 });

            Branch(c, Archer, "Меткость", "power",
                new ChampionSkillDef { Name = "Верный глаз", DamagePercent = 8 },
                new ChampionSkillDef { Name = "Слабое место", Attack = 1 },
                new ChampionSkillDef { Name = "Крепкая рука", DamagePercent = 10 },
                new ChampionSkillDef { Name = "Один вдох", Attack = 2, DamagePercent = 10 });
            Branch(c, Archer, "Закалка", "body",
                new ChampionSkillDef { Name = "Зимовки в степи", Health = 20 },
                new ChampionSkillDef { Name = "Уйти от удара", Defense = 1 },
                new ChampionSkillDef { Name = "Долгий след", Health = 20 },
                new ChampionSkillDef { Name = "Живучая", Defense = 1, Regeneration = 6 });
            Branch(c, Archer, "Охота", "lead",
                new ChampionSkillDef { Name = "Быстрые ноги", Speed = 1 },
                new ChampionSkillDef { Name = "Чтение следа", Move = 1 },
                new ChampionSkillDef { Name = "Загонщица", AuraAttack = 1 },
                new ChampionSkillDef { Name = "Быстрее ветра", Speed = 2, AuraDefense = 1 });

            Branch(c, Healer, "Посох", "power",
                new ChampionSkillDef { Name = "Искра", DamagePercent = 8 },
                new ChampionSkillDef { Name = "Твёрдый голос", Attack = 1 },
                new ChampionSkillDef { Name = "Раскат", DamagePercent = 10 },
                new ChampionSkillDef { Name = "Гнев тихой", Attack = 2, DamagePercent = 10 });
            Branch(c, Healer, "Травы", "body",
                new ChampionSkillDef { Name = "Горький отвар", Mending = 3 },
                new ChampionSkillDef { Name = "Себя не забыть", Health = 15 },
                new ChampionSkillDef { Name = "Тёплые ладони", Mending = 4 },
                new ChampionSkillDef { Name = "Живой корень", Mending = 4, Regeneration = 6 });
            Branch(c, Healer, "Голос озера", "lead",
                new ChampionSkillDef { Name = "Тихая вода", AuraDefense = 1 },
                new ChampionSkillDef { Name = "Течение", Speed = 1 },
                new ChampionSkillDef { Name = "Песня берега", AuraAttack = 1 },
                new ChampionSkillDef { Name = "Озеро за спиной", AuraDefense = 1, Defense = 1 });
        }

        private static void Branch(GameContent c, string champion, string title, string key, params ChampionSkillDef[] skills)
        {
            for (int i = 0; i < skills.Length; i++)
            {
                skills[i].Id = champion + "_" + key + "_" + (i + 1); // лежит в сохранениях: не менять
                skills[i].ChampionId = champion;
                skills[i].Branch = title;
                skills[i].Tier = i + 1;
                c.ChampionSkills.Add(skills[i]);
            }
        }

        private static void AddWarrior(GameContent c)
        {
            c.Add(new ChampionDef
            {
                Id = Warrior, Name = Names.ChampionWarrior, RootRankId = Duelist, NodeId = "shore", GovernorRecruitDiscount = 15,
                Rumor = "Ночью в тумане на берегу кто-то кричит и бьёт в щит.",
                Story = "Последний из дружины хана. Решает, стать щитом для своих или идти первым в гущу врагов."
            });
            Rank(c, 0, Names.RankDuelist, "Начальное звание. Крепкий боец ближнего боя.",
                new UnitDef { Id = Duelist, Level = 1, Health = 90, Attack = 7, Defense = 7, DamageMin = 8, DamageMax = 12, Speed = 5, Move = 3 }, Shieldbearer, Slasher);
            Rank(c, SecondRankXp, Names.RankShieldbearer, "Путь щита: держит строй и прикрывает соседей.",
                new UnitDef { Id = Shieldbearer, Level = 2, Health = 150, Attack = 8, Defense = 12, DamageMin = 10, DamageMax = 15, Speed = 4, Move = 3,
                    Tags = UnitTags.AlwaysRetaliates, AuraDefense = 2 }, LivingWall);
            Rank(c, ThirdRankXp, Names.RankLivingWall, "Высшее звание пути щита. Пробить почти невозможно.",
                new UnitDef { Id = LivingWall, Level = 3, Health = 230, Attack = 10, Defense = 16, DamageMin = 14, DamageMax = 20, Speed = 4, Move = 3,
                    Tags = UnitTags.AlwaysRetaliates, AuraDefense = 3, Regeneration = 15 });
            Rank(c, SecondRankXp, Names.RankSlasher, "Путь клинка: бьёт сразу нескольких, но защита слабее.",
                new UnitDef { Id = Slasher, Level = 2, Health = 120, Attack = 10, Defense = 7, DamageMin = 13, DamageMax = 19, Speed = 6, Move = 4,
                    Tags = UnitTags.Cleave }, BattleStorm);
            Rank(c, ThirdRankXp, Names.RankBattleStorm, "Высшее звание пути клинка. Рубит всех вокруг, и никто не успевает ответить.",
                new UnitDef { Id = BattleStorm, Level = 3, Health = 180, Attack = 13, Defense = 9, DamageMin = 22, DamageMax = 30, Speed = 7, Move = 4,
                    Tags = UnitTags.Cleave | UnitTags.NoRetaliation });
        }

        private static void AddArcher(GameContent c)
        {
            c.Add(new ChampionDef
            {
                Id = Archer, Name = Names.ChampionArcher, IsFemale = true, RootRankId = Hunter, NodeId = "hollow", GovernorFoodPerDay = 3,
                Rumor = "В Кривой Пади находят мракунов с одной стрелой в глазу. Чьи стрелы, никто не знает.",
                Story = "Охотница, что шла по следу колонны одна. Может остаться с луком или пересесть в седло."
            });
            Rank(c, 0, Names.RankHunter, "Начальное звание. Стреляет издалека, в рукопашной бьёт вполсилы.",
                new UnitDef { Id = Hunter, Level = 1, Health = 60, Attack = 6, Defense = 3, DamageMin = 7, DamageMax = 10, Speed = 6, Move = 3,
                    Tags = UnitTags.Ranged }, Sharpshooter, Horseman);
            Rank(c, SecondRankXp, Names.RankSharpshooter, "Путь лука: сильный выстрел по одной цели.",
                new UnitDef { Id = Sharpshooter, Level = 2, Health = 80, Attack = 10, Defense = 4, DamageMin = 14, DamageMax = 19, Speed = 7, Move = 3,
                    Tags = UnitTags.Ranged }, FalconEye);
            Rank(c, ThirdRankXp, Names.RankFalconEye, "Высшее звание пути лука. Две стрелы за один ход.",
                new UnitDef { Id = FalconEye, Level = 3, Health = 110, Attack = 13, Defense = 6, DamageMin = 14, DamageMax = 20, Speed = 8, Move = 4,
                    Tags = UnitTags.Ranged | UnitTags.DoubleShot });
            Rank(c, SecondRankXp, Names.RankHorseman, "Путь седла: меняет лук на саблю, быстро налетает и уходит от ответа.",
                new UnitDef { Id = Horseman, Level = 2, Health = 100, Attack = 8, Defense = 5, DamageMin = 11, DamageMax = 16, Speed = 9, Move = 6,
                    Tags = UnitTags.Mounted | UnitTags.NoRetaliation }, SteppeWind);
            Rank(c, ThirdRankXp, Names.RankSteppeWind, "Высшее звание пути седла. Ведёт за собой тех, кто рядом.",
                new UnitDef { Id = SteppeWind, Level = 3, Health = 150, Attack = 11, Defense = 7, DamageMin = 19, DamageMax = 26, Speed = 10, Move = 7,
                    Tags = UnitTags.Mounted | UnitTags.NoRetaliation, AuraAttack = 2 });
        }

        private static void AddHealer(GameContent c)
        {
            c.Add(new ChampionDef
            {
                Id = Healer, Name = Names.ChampionHealer, IsFemale = true, RootRankId = Herbalist, NodeId = "ford", GovernorHealDiscount = 50,
                Rumor = "Говорят, у брода Регулы держат пленную лекарку.",
                Story = "Лечила раненых по обе стороны. Умеет и лечить, и звать грозу. Всерьёз освоить можно что-то одно."
            });
            Rank(c, 0, Names.RankHerbalist, "Начальное звание. Лечит своих, бьёт слабо.",
                new UnitDef { Id = Herbalist, Level = 1, Health = 55, Attack = 5, Defense = 3, DamageMin = 5, DamageMax = 8, Speed = 5, Move = 3,
                    Tags = UnitTags.Ranged, Mending = 15 }, WaterKeeper, StormSpeaker);
            Rank(c, SecondRankXp, Names.RankWaterKeeper, "Путь воды: сильнее лечит и укрывает соседей.",
                new UnitDef { Id = WaterKeeper, Level = 2, Health = 90, Attack = 6, Defense = 6, DamageMin = 7, DamageMax = 10, Speed = 5, Move = 3,
                    Tags = UnitTags.Ranged, Mending = 35, AuraDefense = 1 }, LakeHeart);
            Rank(c, ThirdRankXp, Names.RankLakeHeart, "Высшее звание пути воды. Рядом воины крепче и злее.",
                new UnitDef { Id = LakeHeart, Level = 3, Health = 140, Attack = 8, Defense = 9, DamageMin = 10, DamageMax = 14, Speed = 6, Move = 3,
                    Tags = UnitTags.Ranged, Mending = 60, AuraDefense = 3, AuraAttack = 2 });
            Rank(c, SecondRankXp, Names.RankStormSpeaker, "Путь грозы: больше не лечит, зато бьёт молнией по толпе.",
                new UnitDef { Id = StormSpeaker, Level = 2, Health = 70, Attack = 9, Defense = 4, DamageMin = 11, DamageMax = 16, Speed = 6, Move = 3,
                    Tags = UnitTags.Ranged | UnitTags.Splash }, StormVoice);
            Rank(c, ThirdRankXp, Names.RankStormVoice, "Высшее звание пути грозы. Молния выкашивает целый строй.",
                new UnitDef { Id = StormVoice, Level = 3, Health = 105, Attack = 12, Defense = 6, DamageMin = 18, DamageMax = 25, Speed = 7, Move = 3,
                    Tags = UnitTags.Ranged | UnitTags.Splash });
        }

        private static void Rank(GameContent c, int xp, string title, string description, UnitDef unit, params string[] next)
        {
            unit.Faction = Faction.Player;
            unit.Tags |= UnitTags.Champion;
            unit.Name = title; // имя героя и звание подставляет BattleSetup
            unit.NamePlural = title;
            unit.ShortName = "Гер";
            unit.LeadershipCost = 0; // лидерство берётся за героя (ChampionDef), а не за звание
            unit.RecruitCost = 0;
            unit.ExperienceValue = 30 * unit.Level; // ценность цели для ИИ
            c.Add(unit);

            var rank = new ChampionRankDef { Id = unit.Id, Title = title, Description = description, ExperienceRequired = xp };
            rank.Next.AddRange(next);
            c.Add(rank);
        }
    }
}
