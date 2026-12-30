using Valkyrie.Core.Data;
using Valkyrie.Core.World;

namespace Valkyrie.Core.Content
{
    /// <summary>
    /// Третья локация открытого мира: Старая Гарь. Выгоревший холмистый лес с тёмным ручьём.
    /// С запада приходят от озера, на севере дорога к броду, на востоке к Распаду.
    /// </summary>
    public static class BurntWorld
    {
        public const string Id = "burnt";
        public const string PlaceWest = "g_exit_west";
        public const string PlaceNorth = "g_exit_north";
        public const string PlaceEast = "g_exit_east";
        public const string PlaceWanderer = "g_wanderer";
        public const string PlaceCamp = "g_burnt_camp";
        public const string PlaceTree = "g_tree";

        /// <summary>Встречи бродячих стай. Вызывается из DefaultContent.Create.</summary>
        public static void AddEncounters(GameContent c)
        {
            c.Add(Enc("g_embers", "Мракуны в золе", 135, 4, 5, S(DefaultContent.EmberImp, 14), S(DefaultContent.Darkling, 21), S(DefaultContent.EmberImp, 12)));
            c.Add(Enc("g_creek", "Блазни у тёмного ручья", 145, 0, 5, S(DefaultContent.Haunt, 14), S(DefaultContent.AshThrower, 12), S(DefaultContent.Darkling, 21), S(DefaultContent.RootBrute, 4)));
            DefaultContent.Leader(c.Encounter("g_creek"), DefaultContent.RootBrute);
            c.Add(Enc("g_patrol", "Дозор Регулов на восточной дороге", 155, 5, 4, S(DefaultContent.Regul, 20), S(DefaultContent.RegulShooter, 15), S(DefaultContent.Regul, 18)));
            c.Add(Enc("g_raiders", "Клыкачи обирают гарь", 140, 7, 4, S(DefaultContent.OrcBlade, 9), S(DefaultContent.OrcBlade, 8), S(DefaultContent.OrcBlade, 7)));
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
                Id = Id, Name = Names.NodeBurnt, Seed = 31, HasLake = false, Burnt = true,
                BackLabel = "Вернуться на гарь", FoesGoal = "Очистить гарь от врагов",
                Start = P(32, 160)
            };
            w.NodeIds.Add("burnt");
            w.LivingTrees.Add(P(196, 236)); // вокруг уцелевшей лиственницы огонь не прошёл

            w.River = WorldMap.Rounded(new[] { P(262, 385), P(258, 300), P(238, 240), P(222, 185), P(227, 130), P(212, 70), P(206, -60) }, 1);
            w.RiverBank = 14f;
            w.RiverBed = 2.5f;
            w.Bridge = P(226, 141);
            w.Ford = P(238, 240);

            w.Roads.Add(WorldMap.Rounded(new[] { P(-60, 160), P(20, 160), P(70, 172), P(120, 150), P(160, 166), P(160, 220), P(142, 262), P(150, 304), P(150, 385) }, 1));
            w.Roads.Add(WorldMap.Rounded(new[] { P(148, 160), P(190, 142), P(212, 141), P(242, 141), P(276, 126), P(304, 128), P(385, 128) }, 1));
            w.Roads.Add(new[] { P(120, 154), P(140, 112), P(158, 84) });
            w.Roads.Add(new[] { P(160, 214), P(190, 230), w.Ford, P(268, 232) });

            w.Places.Add(new PlaceDef
            {
                Id = PlaceWest, Kind = PlaceKind.Exit, Name = "Дорога к озеру",
                Position = P(18, 160), Radius = 8f, ExitFromNodeId = "burnt", NodeId = "shore",
                Description = "За последними живыми деревьями блестит " + Names.Lake + "."
            });
            w.Places.Add(new PlaceDef
            {
                Id = PlaceNorth, Kind = PlaceKind.Exit, Name = "Дорога к реке",
                Position = P(150, 302), Radius = 8f, ExitFromNodeId = "burnt", NodeId = "ford",
                Description = "Гарь кончается, впереди шумит вода. Дальше " + Names.NodeFord + "."
            });
            w.Places.Add(new PlaceDef
            {
                Id = PlaceEast, Kind = PlaceKind.Exit, Name = "Дорога на восток",
                Position = P(302, 128), Radius = 8f, ExitFromNodeId = "burnt", NodeId = "ravine",
                Description = "Два дня пути. Здесь вели пленных. Дальше " + Names.NodeRavine + "."
            });
            w.Places.Add(new PlaceDef
            {
                Id = PlaceWanderer, Kind = PlaceKind.Talk, Name = "Костёр странника",
                Position = P(74, 186), Radius = 6f, FlattenRadius = 6f,
                Description = "Единственный живой огонь на всей гари. Возле него сидит человек без имени.",
                Event = WandererTalk(),
                RepeatLine = Names.Wanderer + ": «Днём блазни вялые. Ночью держи копья в первом ряду»."
            });
            w.Places.Add(new PlaceDef
            {
                Id = PlaceCamp, Kind = PlaceKind.Landmark, Name = "Сожжённая стоянка",
                Position = P(160, 78), Radius = 11f, FlattenRadius = 17f,
                Description = "Здесь жило соседнее племя " + Names.People + ". Регулы пришли сюда днём раньше, чем к вам. От стоянки пожар ушёл в лес."
            });
            w.Places.Add(new PlaceDef
            {
                Id = PlaceTree, Kind = PlaceKind.Landmark, Name = "Уцелевшая лиственница",
                Position = P(196, 236), Radius = 9f, FlattenRadius = 5f,
                Description = "Огонь обошёл это дерево кругом. Кто-то успел повязать на камень синюю ленту."
            });

            w.Foes.Add(new FoePackDef { Id = "gf_night", EncounterId = "e_burnt", NodeId = "burnt", Home = P(150, 246), Approach = P(158, 204), RoamRadius = 8f, SightRadius = 22f });
            w.Foes.Add(new FoePackDef { Id = "gf_embers", EncounterId = "g_embers", Home = P(142, 98), RoamRadius = 8f, SightRadius = 20f });
            w.Foes.Add(new FoePackDef { Id = "gf_creek", EncounterId = "g_creek", Home = P(262, 226), RoamRadius = 8f, SightRadius = 20f });
            w.Foes.Add(new FoePackDef { Id = "gf_patrol", EncounterId = "g_patrol", Home = P(264, 134), RoamRadius = 9f });
            w.Foes.Add(new FoePackDef { Id = "gf_raiders", EncounterId = "g_raiders", Home = P(90, 92), RoamRadius = 8f, SightRadius = 20f });

            Food(w, "gl_west", 4, P(48, 142));
            Gold(w, "gl_wanderer", 25, P(62, 206));
            Gold(w, "gl_camp1", 40, P(172, 68));
            Food(w, "gl_camp2", 7, P(150, 62));
            Food(w, "gl_south", 5, P(92, 96));
            Gold(w, "gl_tree", 35, P(203, 246));
            Gold(w, "gl_creek", 55, P(278, 240));
            Food(w, "gl_east", 5, P(282, 142));
            AddStructures(w);
            return w;
        }

        private static void AddStructures(WorldDef w)
        {
            w.Build(StructureKind.Campfire, 72f, 189f, 0f, 0.9f);

            WorldPoint camp = w.Place(PlaceCamp).Position;
            float[] angles = { 35f, 95f, 150f, 215f, 275f };
            foreach (float angle in angles)
            {
                double a = angle * System.Math.PI / 180.0;
                w.Build(StructureKind.BurntYurt, camp.X + 13f * (float)System.Math.Sin(a), camp.Z + 13f * (float)System.Math.Cos(a), angle + 180f, 3.5f, angle == 150f ? 1.15f : 0.95f);
            }
            w.Build(StructureKind.Cart, 146f, 88f, 60f, 1.6f);
            w.Build(StructureKind.Grave, 164f, 82f, 30f, 1.3f);

            w.Build(StructureKind.StandingStone, 192f, 240f, 40f, 0.8f, 0.8f);

            // Тлеющие стволы: по ним видно, что пожар был недавно
            float[,] logs = { { 58, 152, 30 }, { 100, 168, 100 }, { 112, 132, 160 }, { 132, 176, 20 }, { 176, 180, 75 }, { 150, 222, 130 }, { 186, 160, 10 }, { 128, 246, 60 }, { 204, 122, 145 }, { 250, 156, 95 }, { 286, 116, 40 }, { 164, 278, 110 }, { 118, 82, 15 }, { 184, 98, 70 } };
            for (int i = 0; i < logs.GetLength(0); i++)
                w.Build(StructureKind.EmberLog, logs[i, 0], logs[i, 1], logs[i, 2], 0f, 0.9f + 0.1f * (i % 4));

            w.Build(StructureKind.Banner, 22f, 152f, 0f, 0.3f);
            w.Build(StructureKind.Banner, 22f, 168f, 0f, 0.3f);
            w.Build(StructureKind.Banner, 142f, 298f, 0f, 0.3f);
            w.Build(StructureKind.Banner, 158f, 298f, 0f, 0.3f);
            w.Build(StructureKind.RegulBanner, 298f, 120f, 0f, 0.3f);
            w.Build(StructureKind.RegulBanner, 298f, 136f, 0f, 0.3f);
        }

        private static void Gold(WorldDef w, string id, int amount, WorldPoint p)
        {
            w.Loot.Add(new LootDef { Id = id, Kind = LootKind.Gold, Amount = amount, Position = p });
        }

        private static void Food(WorldDef w, string id, int amount, WorldPoint p)
        {
            w.Loot.Add(new LootDef { Id = id, Kind = LootKind.Provisions, Amount = amount, Position = p });
        }

        /// <summary>Раньше странник встречал героя на карте с точками. Id прежний: кто уже говорил с ним, второй раз награду не получит.</summary>
        private static StoryEventDef WandererTalk()
        {
            var ev = new StoryEventDef { Id = "burnt_wanderer", Title = Names.Wanderer, Trigger = EventTrigger.Manual };
            ev.Lines.Add(new EventLine(Names.Wanderer, "Дальше по дороге блазни. Бьют со спины и не дают ответить. А за бродом уже Регулы. Многие из них сами были пленными, оттого и не жалеют никого."));
            ev.Lines.Add(new EventLine(Names.Hero, "Ты видел, куда увели людей?"));
            ev.Lines.Add(new EventLine(Names.Wanderer, "На восток, в Распад. Дай хлеба, расскажу, как бить блазней."));
            var feed = new EventChoice { Text = "Дать 5 провизии", ResultText = "«Ставь копья в первый ряд и не гонись за ними. Лучники пусть бьют, пока блазни вязнут». Армия ободрилась." };
            feed.Requirement = new Requirement { MinProvisions = 5 };
            feed.Effects.Add(new Effect(EffectType.Provisions, -5));
            feed.Effects.Add(new Effect(EffectType.Morale, 5));
            feed.Effects.Add(new Effect(EffectType.HeroExperience, 40));
            ev.Choices.Add(feed);
            ev.Choices.Add(new EventChoice { Text = "Уйти, не поделившись", ResultText = "Странник отворачивается к огню." });
            return ev;
        }
    }
}
