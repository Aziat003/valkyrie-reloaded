using Valkyrie.Core.Data;
using Valkyrie.Core.World;

namespace Valkyrie.Core.Content
{
    /// <summary>
    /// Четвёртая локация открытого мира: Брод Белых Камней. Широкая река делит землю пополам,
    /// перейти её можно только вброд, а на том берегу стоит застава Регулов.
    /// </summary>
    public static class FordWorld
    {
        public const string Id = "ford";
        public const string PlaceWest = "r_exit_west";
        public const string PlaceSouth = "r_exit_south";
        public const string PlaceNorth = "r_exit_north";
        public const string PlaceEast = "r_exit_east";
        public const string PlaceFerry = "r_ferry";
        public const string PlaceStones = "r_white_stones";
        public const string PlacePost = "r_post";

        /// <summary>Встречи бродячих стай. Вызывается из DefaultContent.Create.</summary>
        public static void AddEncounters(GameContent c)
        {
            c.Add(Enc("r_bank", "Мракуны у воды", 170, 5, 4, S(DefaultContent.Drowned, 12), S(DefaultContent.Darkling, 25), S(DefaultContent.Drowned, 9)));
            c.Add(Enc("r_hills", "Блазни на холмах", 180, 0, 5, S(DefaultContent.Haunt, 17), S(DefaultContent.MistHound, 11), S(DefaultContent.Haunt, 15), S(DefaultContent.AshThrower, 7)));
            c.Add(Enc("r_riders", "Дозор Регулов на горной дороге", 195, 6, 4, S(DefaultContent.Regul, 21), S(DefaultContent.RegulShooter, 16), S(DefaultContent.RegulShield, 12), S(DefaultContent.RegulRider, 5)));
            DefaultContent.Captives(c.Encounter("r_riders"), 8);
            c.Add(Enc("r_east", "Нечисть у восточной дороги", 190, 6, 5, S(DefaultContent.Drowned, 11), S(DefaultContent.Haunt, 17), S(DefaultContent.RootBrute, 7), S(DefaultContent.Darkling, 23)));
        }

        private static EncounterDef Enc(string id, string name, int gold, int provisions, int obstacles, params EnemyStackDef[] enemies)
        {
            var e = new EncounterDef { Id = id, Name = name, RewardGold = gold, RewardProvisions = provisions, Obstacles = obstacles };
            e.Enemies.AddRange(enemies);
            return e;
        }

        private static EnemyStackDef S(string unit, int count) { return new EnemyStackDef(unit, count); }
        private static WorldPoint P(float x, float z) { return new WorldPoint(x, z); }

        public static WorldDef Create()
        {
            var w = new WorldDef
            {
                Id = Id, Name = Names.NodeFord, Seed = 47, HasLake = false, HasBridge = false,
                BackLabel = "Вернуться к броду", FoesGoal = "Отбить брод и дороги",
                Start = P(32, 188)
            };
            w.NodeIds.Add("ford");

            w.River = WorldMap.Rounded(new[] { P(196, 385), P(188, 300), P(150, 230), P(158, 165), P(176, 100), P(150, 40), P(152, -60) }, 2);
            w.RiverBed = 10f;
            w.RiverBank = 30f;
            w.Ford = P(158, 166);
            w.FordLine = new[] { P(126, 166), P(192, 166) };

            w.Roads.Add(WorldMap.Rounded(new[] { P(-60, 188), P(20, 188), P(70, 182), P(110, 166), P(204, 166), P(236, 178), P(246, 230), P(258, 270), P(262, 304), P(262, 385) }, 1));
            w.Roads.Add(WorldMap.Rounded(new[] { P(96, -60), P(96, 20), P(86, 70), P(104, 120), P(104, 168) }, 1));
            w.Roads.Add(WorldMap.Rounded(new[] { P(222, 170), P(246, 140), P(262, 104), P(304, 96), P(385, 96) }, 1));

            w.Places.Add(new PlaceDef
            {
                Id = PlaceWest, Kind = PlaceKind.Exit, Name = "Тропа в падь",
                Position = P(18, 188), Radius = 8f, ExitFromNodeId = "ford", NodeId = "hollow",
                Description = "Между холмами темнеет " + Names.NodeHollow + "."
            });
            w.Places.Add(new PlaceDef
            {
                Id = PlaceSouth, Kind = PlaceKind.Exit, Name = "Дорога на гарь",
                Position = P(96, 18), Radius = 8f, ExitFromNodeId = "ford", NodeId = "burnt",
                Description = "С юга тянет дымом. Там " + Names.NodeBurnt + "."
            });
            w.Places.Add(new PlaceDef
            {
                Id = PlaceNorth, Kind = PlaceKind.Exit, Name = "Горная дорога",
                Position = P(262, 302), Radius = 8f, ExitFromNodeId = "ford", NodeId = "wolf",
                Description = "Дорога уходит к хребту. Дальше " + Names.NodeWolf + "."
            });
            w.Places.Add(new PlaceDef
            {
                Id = PlaceEast, Kind = PlaceKind.Exit, Name = "Дорога пленных",
                Position = P(302, 96), Radius = 8f, ExitFromNodeId = "ford", NodeId = "ravine",
                Description = "Земля сбита сотнями ног. Дальше " + Names.NodeRavine + "."
            });
            w.Places.Add(new PlaceDef
            {
                Id = PlaceFerry, Kind = PlaceKind.Talk, Name = "Дом перевозчика",
                Position = P(106, 106), Radius = 6f, FlattenRadius = 7f,
                Description = "Лодка разбита, хозяин сидит на пороге и смотрит на тот берег.",
                Event = FerrymanTalk(),
                RepeatLine = Names.Ferryman + ": «Держись белых камней. Шаг в сторону, и река заберёт»."
            });
            w.Places.Add(new PlaceDef
            {
                Id = PlaceStones, Kind = PlaceKind.Landmark, Name = "Белые камни",
                Position = P(128, 176), Radius = 8f,
                Description = "Камни отмечают мелкое место. Каждое племя " + Names.People + " положило сюда свой, чтобы дорога была общей."
            });
            w.Places.Add(new PlaceDef
            {
                Id = PlacePost, Kind = PlaceKind.Landmark, Name = "Застава Регулов",
                Position = P(220, 170), Radius = 10f, FlattenRadius = 20f,
                Description = "Частокол и ровный ряд палаток. На доске у входа счёт пленных: только числа, ни одного имени."
            });

            // Застава стоит у самого выхода из воды: мимо неё не пройти
            w.Foes.Add(new FoePackDef { Id = "rf_post", EncounterId = "e_ford", NodeId = "ford", Home = P(206, 167), Approach = P(112, 168), RoamRadius = 5f, SightRadius = 24f });
            w.Foes.Add(new FoePackDef { Id = "rf_bank", EncounterId = "r_bank", Home = P(104, 232), RoamRadius = 10f, SightRadius = 20f });
            w.Foes.Add(new FoePackDef { Id = "rf_hills", EncounterId = "r_hills", Home = P(52, 82), RoamRadius = 9f, SightRadius = 18f });
            w.Foes.Add(new FoePackDef { Id = "rf_riders", EncounterId = "r_riders", Home = P(250, 246), RoamRadius = 10f });
            w.Foes.Add(new FoePackDef { Id = "rf_east", EncounterId = "r_east", Home = P(260, 112), RoamRadius = 9f, SightRadius = 20f });

            Food(w, "rl_west", 5, P(58, 206));
            Gold(w, "rl_bank", 35, P(94, 250));
            Gold(w, "rl_hills", 50, P(40, 66));
            Food(w, "rl_ferry", 4, P(118, 94));
            Gold(w, "rl_post1", 60, P(228, 182));
            Food(w, "rl_post2", 10, P(230, 158));
            Gold(w, "rl_north", 40, P(230, 270));
            Food(w, "rl_east", 6, P(276, 116));
            Gold(w, "rl_south", 45, P(222, 66));
            AddStructures(w);
            return w;
        }

        private static void AddStructures(WorldDef w)
        {
            // Белые камни по краям брода, посередине проход
            for (int i = 0; i < 9; i++)
            {
                float x = 130f + i * 7f;
                w.Build(StructureKind.WhiteStone, x, 172.5f + (i % 3) * 0.7f, i * 47f, 0.9f, 0.85f + 0.2f * (i % 3));
                w.Build(StructureKind.WhiteStone, x + 3f, 159.5f - (i % 2) * 0.9f, i * 71f, 0.9f, 0.8f + 0.25f * ((i + 1) % 3));
            }

            w.Build(StructureKind.Yurt, 100f, 114f, 150f, 3.1f);
            w.Build(StructureKind.Campfire, 109f, 110f, 0f, 0.9f);
            w.Build(StructureKind.Boat, 122f, 104f, 70f, 1.4f);

            // Частокол с двух сторон от дороги, палатки за ним
            for (int i = 0; i < 4; i++)
            {
                w.Build(StructureKind.Palisade, 200f, 176f + i * 4f, 90f, 1.9f);
                w.Build(StructureKind.Palisade, 200f, 156f - i * 4f, 90f, 1.9f);
            }
            for (int i = 0; i < 5; i++)
            {
                w.Build(StructureKind.Palisade, 202f + i * 4f, 190f, 0f, 1.9f);
                w.Build(StructureKind.Palisade, 202f + i * 4f, 142f, 0f, 1.9f);
            }
            w.Build(StructureKind.Watchtower, 204.5f, 186f, 270f, 2f); // смотрит на брод
            w.Build(StructureKind.Tent, 210f, 184f, 180f, 2f);
            w.Build(StructureKind.Tent, 217f, 184f, 180f, 2f);
            w.Build(StructureKind.Tent, 209f, 149f, 0f, 2f);
            w.Build(StructureKind.Tent, 216f, 149f, 0f, 2f);
            w.Build(StructureKind.Campfire, 214f, 177f, 0f, 0.9f);
            w.Build(StructureKind.Cart, 224f, 152f, 80f, 1.6f);
            w.Build(StructureKind.RegulBanner, 202f, 173f, 0f, 0.3f);
            w.Build(StructureKind.RegulBanner, 202f, 159f, 0f, 0.3f);

            w.Build(StructureKind.Banner, 22f, 180f, 0f, 0.3f);
            w.Build(StructureKind.Banner, 22f, 196f, 0f, 0.3f);
            w.Build(StructureKind.Banner, 88f, 22f, 0f, 0.3f);
            w.Build(StructureKind.Banner, 104f, 22f, 0f, 0.3f);
            w.Build(StructureKind.RegulBanner, 254f, 298f, 0f, 0.3f);
            w.Build(StructureKind.RegulBanner, 270f, 298f, 0f, 0.3f);
            w.Build(StructureKind.RegulBanner, 298f, 88f, 0f, 0.3f);
            w.Build(StructureKind.RegulBanner, 298f, 104f, 0f, 0.3f);
        }

        private static void Gold(WorldDef w, string id, int amount, WorldPoint p)
        {
            w.Loot.Add(new LootDef { Id = id, Kind = LootKind.Gold, Amount = amount, Position = p });
        }

        private static void Food(WorldDef w, string id, int amount, WorldPoint p)
        {
            w.Loot.Add(new LootDef { Id = id, Kind = LootKind.Provisions, Amount = amount, Position = p });
        }

        private static StoryEventDef FerrymanTalk()
        {
            var ev = new StoryEventDef { Id = "r_ferryman_talk", Title = "Дом перевозчика", Trigger = EventTrigger.Manual };
            ev.Lines.Add(new EventLine(Names.Ferryman, "Лодку они разбили первой. Теперь через реку одна дорога: по белым камням, прямо к их частоколу."));
            ev.Lines.Add(new EventLine(Names.Hero, "Пленных вели здесь?"));
            ev.Lines.Add(new EventLine(Names.Ferryman, "Две ночи подряд. Дальше на восток, в Распад. Застава ждёт следующую колонну. Со мной двое верховых, их стоянку сожгли на гари. Кони голодные, люди злые."));
            var hire = new EventChoice { Text = "Взять всадников (80 золота)", ResultText = "Двое всадников молча подводят коней. Один спрашивает только, далеко ли до частокола." };
            hire.Requirement = new Requirement { MinGold = 80 };
            hire.Effects.Add(new Effect(EffectType.Gold, -80));
            hire.Effects.Add(new Effect(EffectType.AddSquad, 2, DefaultContent.Rider));
            ev.Choices.Add(hire);
            var share = new EventChoice { Text = "Накормить людей и расспросить (5 провизии)", ResultText = "Перевозчик рассказывает, где у частокола проход и когда меняется дозор. Армия идёт к воде увереннее." };
            share.Requirement = new Requirement { MinProvisions = 5 };
            share.Effects.Add(new Effect(EffectType.Provisions, -5));
            share.Effects.Add(new Effect(EffectType.HeroExperience, 45));
            share.Effects.Add(new Effect(EffectType.Morale, 4));
            ev.Choices.Add(share);
            ev.Choices.Add(new EventChoice { Text = "Поблагодарить и идти к броду", ResultText = "Перевозчик кивает на реку: «Белых камней держись»." });
            return ev;
        }
    }
}
