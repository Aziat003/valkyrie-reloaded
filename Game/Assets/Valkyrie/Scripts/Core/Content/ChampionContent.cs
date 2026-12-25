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
        public const string Huntress = "champion_huntress";
        public const string Healer = "champion_healer";

        public const string Duelist = "rank_duelist";
        public const string Shieldbearer = "rank_shieldbearer";
        public const string LivingWall = "rank_living_wall";
        public const string Slasher = "rank_slasher";
        public const string BattleStorm = "rank_battle_storm";

        public const string Hunter = "rank_hunter";
        public const string Sharpshooter = "rank_sharpshooter";
        public const string FalconEye = "rank_falcon_eye";
        public const string Horsewoman = "rank_horsewoman";
        public const string SteppeWind = "rank_steppe_wind";

        public const string Herbalist = "rank_herbalist";
        public const string HearthKeeper = "rank_hearth_keeper";
        public const string HearthHeart = "rank_hearth_heart";
        public const string StormSpeaker = "rank_storm_speaker";
        public const string StormVoice = "rank_storm_voice";

        private const int SecondRankXp = 100;
        private const int ThirdRankXp = 380;

        public static void AddTo(GameContent c)
        {
            AddWarrior(c);
            AddHuntress(c);
            AddHealer(c);
        }

        private static void AddWarrior(GameContent c)
        {
            c.Add(new ChampionDef
            {
                Id = Warrior, Name = Names.ChampionWarrior, RootRankId = Duelist, RecruitCost = 80, MinClearedBattles = 0,
                Story = "Лучший боец стойбища. Решает, стать щитом для своих или идти первым в гущу врагов."
            });
            Rank(c, 0, "Начальное звание. Крепкий боец ближнего боя.",
                new UnitDef { Id = Duelist, Name = Names.RankDuelist, Level = 1, Health = 90, Attack = 7, Defense = 7, DamageMin = 9, DamageMax = 14, Speed = 5, Move = 3 },
                Names.ChampionWarrior, Shieldbearer, Slasher);
            Rank(c, SecondRankXp, "Путь щита: держит строй и прикрывает соседей.",
                new UnitDef { Id = Shieldbearer, Name = Names.RankShieldbearer, Level = 2, Health = 170, Attack = 8, Defense = 13, DamageMin = 12, DamageMax = 18, Speed = 4, Move = 3,
                    Tags = UnitTags.AlwaysRetaliates, AuraDefense = 2 },
                Names.ChampionWarrior, LivingWall);
            Rank(c, ThirdRankXp, "Высшее звание пути щита. Почти непробиваем.",
                new UnitDef { Id = LivingWall, Name = Names.RankLivingWall, Level = 3, Health = 280, Attack = 10, Defense = 18, DamageMin = 18, DamageMax = 26, Speed = 4, Move = 3,
                    Tags = UnitTags.AlwaysRetaliates, AuraDefense = 4, Regeneration = 20 },
                Names.ChampionWarrior);
            Rank(c, SecondRankXp, "Путь клинка: бьёт сразу нескольких, но хуже защищён.",
                new UnitDef { Id = Slasher, Name = Names.RankSlasher, Level = 2, Health = 130, Attack = 11, Defense = 7, DamageMin = 18, DamageMax = 26, Speed = 6, Move = 4,
                    Tags = UnitTags.Cleave },
                Names.ChampionWarrior, BattleStorm);
            Rank(c, ThirdRankXp, "Высшее звание пути клинка. Рубит всех вокруг, и никто не успевает ответить.",
                new UnitDef { Id = BattleStorm, Name = Names.RankBattleStorm, Level = 3, Health = 200, Attack = 15, Defense = 9, DamageMin = 30, DamageMax = 42, Speed = 7, Move = 4,
                    Tags = UnitTags.Cleave | UnitTags.NoRetaliation },
                Names.ChampionWarrior);
        }

        private static void AddHuntress(GameContent c)
        {
            c.Add(new ChampionDef
            {
                Id = Huntress, Name = Names.ChampionHuntress, RootRankId = Hunter, RecruitCost = 90, MinClearedBattles = 1,
                Story = "Охотница с дальних стоянок. Может остаться с луком или пересесть в седло."
            });
            Rank(c, 0, "Начальное звание. Стреляет издалека, в рукопашной слаба.",
                new UnitDef { Id = Hunter, Name = Names.RankHunter, Level = 1, Health = 60, Attack = 7, Defense = 3, DamageMin = 9, DamageMax = 13, Speed = 6, Move = 3,
                    Tags = UnitTags.Ranged },
                Names.ChampionHuntress, Sharpshooter, Horsewoman);
            Rank(c, SecondRankXp, "Путь лука: сильный выстрел по одной цели.",
                new UnitDef { Id = Sharpshooter, Name = Names.RankSharpshooter, Level = 2, Health = 85, Attack = 12, Defense = 4, DamageMin = 18, DamageMax = 24, Speed = 7, Move = 3,
                    Tags = UnitTags.Ranged },
                Names.ChampionHuntress, FalconEye);
            Rank(c, ThirdRankXp, "Высшее звание пути лука. Две стрелы за один ход.",
                new UnitDef { Id = FalconEye, Name = Names.RankFalconEye, Level = 3, Health = 120, Attack = 16, Defense = 6, DamageMin = 18, DamageMax = 26, Speed = 8, Move = 4,
                    Tags = UnitTags.Ranged | UnitTags.DoubleShot },
                Names.ChampionHuntress);
            Rank(c, SecondRankXp, "Путь седла: меняет лук на саблю, быстро налетает и уходит от ответа.",
                new UnitDef { Id = Horsewoman, Name = Names.RankHorsewoman, Level = 2, Health = 120, Attack = 10, Defense = 6, DamageMin = 16, DamageMax = 24, Speed = 9, Move = 6,
                    Tags = UnitTags.Mounted | UnitTags.NoRetaliation },
                Names.ChampionHuntress, SteppeWind);
            Rank(c, ThirdRankXp, "Высшее звание пути седла. Ведёт за собой тех, кто рядом.",
                new UnitDef { Id = SteppeWind, Name = Names.RankSteppeWind, Level = 3, Health = 190, Attack = 14, Defense = 8, DamageMin = 28, DamageMax = 38, Speed = 10, Move = 7,
                    Tags = UnitTags.Mounted | UnitTags.NoRetaliation, AuraAttack = 2 },
                Names.ChampionHuntress);
        }

        private static void AddHealer(GameContent c)
        {
            c.Add(new ChampionDef
            {
                Id = Healer, Name = Names.ChampionHealer, RootRankId = Herbalist, RecruitCost = 90, MinClearedBattles = 2,
                Story = "Ученица шаманки. Умеет и лечить, и звать грозу, но всерьёз освоит что-то одно."
            });
            Rank(c, 0, "Начальное звание. Лечит своих, бьёт слабо.",
                new UnitDef { Id = Herbalist, Name = Names.RankHerbalist, Level = 1, Health = 55, Attack = 5, Defense = 3, DamageMin = 5, DamageMax = 8, Speed = 5, Move = 3,
                    Tags = UnitTags.Ranged, Mending = 15 },
                Names.ChampionHealer, HearthKeeper, StormSpeaker);
            Rank(c, SecondRankXp, "Путь очага: сильнее лечит и укрывает соседей.",
                new UnitDef { Id = HearthKeeper, Name = Names.RankHearthKeeper, Level = 2, Health = 90, Attack = 6, Defense = 6, DamageMin = 7, DamageMax = 10, Speed = 5, Move = 3,
                    Tags = UnitTags.Ranged, Mending = 35, AuraDefense = 1 },
                Names.ChampionHealer, HearthHeart);
            Rank(c, ThirdRankXp, "Высшее звание пути очага. Рядом с ней воины крепче и злее.",
                new UnitDef { Id = HearthHeart, Name = Names.RankHearthHeart, Level = 3, Health = 140, Attack = 8, Defense = 9, DamageMin = 10, DamageMax = 14, Speed = 6, Move = 3,
                    Tags = UnitTags.Ranged, Mending = 60, AuraDefense = 3, AuraAttack = 2 },
                Names.ChampionHealer);
            Rank(c, SecondRankXp, "Путь грозы: больше не лечит, зато бьёт молнией по толпе.",
                new UnitDef { Id = StormSpeaker, Name = Names.RankStormSpeaker, Level = 2, Health = 70, Attack = 10, Defense = 4, DamageMin = 14, DamageMax = 20, Speed = 6, Move = 3,
                    Tags = UnitTags.Ranged | UnitTags.Splash },
                Names.ChampionHealer, StormVoice);
            Rank(c, ThirdRankXp, "Высшее звание пути грозы. Молния выкашивает целый строй.",
                new UnitDef { Id = StormVoice, Name = Names.RankStormVoice, Level = 3, Health = 110, Attack = 14, Defense = 6, DamageMin = 24, DamageMax = 34, Speed = 7, Move = 3,
                    Tags = UnitTags.Ranged | UnitTags.Splash },
                Names.ChampionHealer);
        }

        private static void Rank(GameContent c, int xp, string description, UnitDef unit, string championName, params string[] next)
        {
            unit.Faction = Faction.Player;
            unit.Tags |= UnitTags.Champion;
            unit.NamePlural = unit.Name;
            unit.ShortName = championName.Substring(0, 3);
            unit.LeadershipCost = 0; // лидерство берётся за героя (ChampionDef), а не за звание
            unit.RecruitCost = 0;
            unit.ExperienceValue = 30 * unit.Level; // ценность цели для ИИ
            c.Add(unit);

            var rank = new ChampionRankDef { Id = unit.Id, Title = unit.Name, Description = description, ExperienceRequired = xp };
            rank.Next.AddRange(next);
            c.Add(rank);
        }
    }
}
