using Valkyrie.Core.Data;
using Valkyrie.Core.World;

namespace Valkyrie.Core.Content
{
    /// <summary>
    /// Вторая локация открытого мира: Кривая Падь. Узкая извилистая долина с ручьём между
    /// крутыми склонами. С юга в неё приходят от озера, на севере и востоке дороги дальше.
    /// </summary>
    public static class HollowWorld
    {
        public const string Id = "hollow";
        public const string PlaceSouth = "h_exit_south";
        public const string PlaceNorth = "h_exit_north";
        public const string PlaceEast = "h_exit_east";
        public const string PlaceTracker = "h_tracker";
        public const string PlaceSpring = "h_spring";
        public const string PlaceWagons = "h_wagons";
        public const string PlaceRibbon = "h_ribbon";

        /// <summary>Встречи бродячих стай. Вызывается из DefaultContent.Create.</summary>
        public static void AddEncounters(GameContent c)
        {
            c.Add(Enc("h_gate", "Мракуны у входа в падь", 80, 4, 4, S(DefaultContent.Darkling, 16), S(DefaultContent.RootBrute, 4), S(DefaultContent.Darkling, 13)));
            c.Add(Enc("h_wagons", "Блазни у обоза", 110, 6, 5, S(DefaultContent.Haunt, 9), S(DefaultContent.Darkling, 17), S(DefaultContent.Haunt, 7)));
            DefaultContent.Captives(c.Encounter("h_wagons"), 6);
            c.Add(Enc("h_north", "Дозор Регулов на верхней тропе", 130, 4, 4, S(DefaultContent.Regul, 16), S(DefaultContent.RegulShooter, 11), S(DefaultContent.Regul, 13)));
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
                Id = Id, Name = Names.NodeHollow, Seed = 23, HasLake = false,
                BackLabel = "Вернуться в падь", FoesGoal = "Очистить падь от врагов",
                Start = P(154, 36)
            };
            w.NodeIds.Add("hollow");

            // Дно долины: главное русло змеёй, рукав на восток, два кармана
            w.Valleys.Add(new[] { P(150, -60), P(150, 40), P(95, 85), P(70, 135), P(120, 175), P(190, 170), P(240, 205), P(225, 255), P(170, 285), P(160, 385) });
            w.Valleys.Add(new[] { P(240, 205), P(290, 190), P(385, 185) });
            w.Valleys.Add(new[] { P(95, 85), P(140, 104), P(158, 111) });
            w.Valleys.Add(new[] { P(190, 170), P(187, 205), P(170, 226) });

            w.River = WorldMap.Rounded(new[] { P(178, 385), P(180, 296), P(232, 268), P(256, 232), P(258, 202), P(238, 184), P(200, 156), P(162, 157), P(157, 172), P(154, 186), P(118, 188), P(84, 165), P(56, 140), P(80, 73), P(136, 30), P(138, -60) }, 2);
            w.RiverBank = 9f;
            w.RiverBed = 1.5f;
            w.Bridge = P(157, 172);
            w.Ford = P(258, 202);

            w.Roads.Add(WorldMap.Rounded(new[] { P(154, -60), P(154, 20), P(152, 44), P(104, 90), P(80, 134), P(120, 170), P(136, 172), P(180, 172), P(232, 204), P(216, 250), P(166, 280), P(158, 300), P(156, 385) }, 1));
            w.Roads.Add(new[] { P(232, 204), w.Ford, P(300, 189), P(385, 185) });
            w.Roads.Add(new[] { P(104, 90), P(140, 104), P(154, 110) });
            w.Roads.Add(new[] { P(186, 174), P(187, 205), P(172, 222) });

            w.Places.Add(new PlaceDef
            {
                Id = PlaceSouth, Kind = PlaceKind.Exit, Name = "Спуск к озеру",
                Position = P(154, 20), Radius = 8f, ExitFromNodeId = "hollow", NodeId = "camp",
                Description = "Тропа ведёт вниз, к берегу " + Names.LakeGenitive + "."
            });
            w.Places.Add(new PlaceDef
            {
                Id = PlaceNorth, Kind = PlaceKind.Exit, Name = "Тропа к вершине",
                Position = P(158, 300), Radius = 8f, ExitFromNodeId = "hollow", NodeId = "shrine",
                Description = "Два дня в гору. Там " + Names.NodeShrine + "."
            });
            w.Places.Add(new PlaceDef
            {
                Id = PlaceEast, Kind = PlaceKind.Exit, Name = "Тропа к реке",
                Position = P(300, 189), Radius = 8f, ExitFromNodeId = "hollow", NodeId = "ford",
                Description = "Издалека слышна большая вода. Дальше " + Names.NodeFord + "."
            });
            w.Places.Add(new PlaceDef
            {
                Id = PlaceTracker, Kind = PlaceKind.Talk, Name = "Стоянка следопыта",
                Position = P(97, 141), Radius = 6f, FlattenRadius = 6f,
                Description = "У потухшего костра сидит человек с луком и слушает склоны.",
                Event = TrackerTalk(),
                RepeatLine = Names.Tracker + ": «Нечисть бей в узком месте. А Регулов не жди: сами они не отступают»."
            });
            w.Places.Add(new PlaceDef
            {
                Id = PlaceSpring, Kind = PlaceKind.Spring, Name = "Тёплый ключ",
                Position = P(158, 111), Radius = 7f, FlattenRadius = 6f,
                Description = "Вода бьёт из-под камня и парит даже в мороз. Раненые встают после неё на ноги."
            });
            w.Places.Add(new PlaceDef
            {
                Id = PlaceRibbon, Kind = PlaceKind.Talk, NoPerson = true, Action = "Осмотреть ленту", Name = "Камень с лентой",
                Position = P(128, 162), Radius = 6f, FlattenRadius = 3f,
                Description = "Стоячий камень у тропы. На нём синяя лента с узлами.",
                Event = StoryContent.RibbonTalk(),
                EarlyLine = "Лента завязана недавно, узлы родовые. Прочесть их может только шаманка.",
                RepeatLine = "Здесь прошла Авая с детьми. Тропа дальше уходит в камни, следов нет."
            });
            w.Places.Add(new PlaceDef
            {
                Id = PlaceWagons, Kind = PlaceKind.Landmark, Name = "Брошенный обоз",
                Position = P(170, 226), Radius = 9f, FlattenRadius = 8f,
                Description = "Телеги целы, людей нет. Рядом с отпечатками сапог следы босых ног: пленных увели на восток."
            });

            // Засада стоит сразу за мостом: в самом узком месте
            w.Foes.Add(new FoePackDef { Id = "hf_ambush", EncounterId = "e_hollow", NodeId = "hollow", Home = P(208, 187), RoamRadius = 6f, SightRadius = 27f });
            w.Foes.Add(new FoePackDef { Id = "hf_gate", EncounterId = "h_gate", Home = P(112, 82), RoamRadius = 8f, SightRadius = 20f });
            w.Foes.Add(new FoePackDef { Id = "hf_wagons", EncounterId = "h_wagons", Home = P(176, 216), RoamRadius = 7f, SightRadius = 18f });
            w.Foes.Add(new FoePackDef { Id = "hf_north", EncounterId = "h_north", Home = P(208, 256), RoamRadius = 9f });

            Food(w, "hl_gate", 4, P(142, 60));
            Gold(w, "hl_bend", 25, P(84, 118));
            Food(w, "hl_camp", 3, P(104, 150));
            Gold(w, "hl_spring", 30, P(150, 118));
            Gold(w, "hl_wagon1", 45, P(163, 230));
            Food(w, "hl_wagon2", 8, P(174, 233));
            Gold(w, "hl_north", 35, P(196, 268));
            Food(w, "hl_east", 5, P(282, 196));
            AddStructures(w);
            return w;
        }

        private static void AddStructures(WorldDef w)
        {
            w.Build(StructureKind.Campfire, 95f, 144f, 0f, 0.9f);
            w.Build(StructureKind.Yurt, 101f, 136f, 300f, 2.6f, 0.75f);

            w.Build(StructureKind.StandingStone, 128f, 164.6f, 200f, 0.8f, 0.7f); // лента Аваи
            w.Build(StructureKind.StandingStone, 163f, 114f, 20f, 0.8f, 0.9f);
            w.Build(StructureKind.StandingStone, 161f, 118f, 80f, 0.8f, 0.6f);
            w.Build(StructureKind.StandingStone, 164f, 108f, 140f, 0.8f, 0.7f);

            w.Build(StructureKind.Cart, 166f, 222f, 40f, 1.6f);
            w.Build(StructureKind.Cart, 175f, 228f, 200f, 1.6f);
            w.Build(StructureKind.Cart, 167f, 233f, 110f, 1.6f);

            w.Build(StructureKind.Banner, 147f, 24f, 0f, 0.3f);
            w.Build(StructureKind.Banner, 161f, 24f, 0f, 0.3f);
            w.Build(StructureKind.Banner, 151f, 296f, 0f, 0.3f);
            w.Build(StructureKind.Banner, 165f, 296f, 0f, 0.3f);
            w.Build(StructureKind.Banner, 296f, 182f, 0f, 0.3f);
            w.Build(StructureKind.Banner, 296f, 197f, 0f, 0.3f);
        }

        private static void Gold(WorldDef w, string id, int amount, WorldPoint p)
        {
            w.Loot.Add(new LootDef { Id = id, Kind = LootKind.Gold, Amount = amount, Position = p });
        }

        private static void Food(WorldDef w, string id, int amount, WorldPoint p)
        {
            w.Loot.Add(new LootDef { Id = id, Kind = LootKind.Provisions, Amount = amount, Position = p });
        }

        private static StoryEventDef TrackerTalk()
        {
            var ev = new StoryEventDef { Id = "h_tracker_talk", Title = "Стоянка следопыта", Trigger = EventTrigger.Manual };
            ev.Lines.Add(new EventLine(Names.Tracker, "Тише. Падь слышит шаги раньше, чем ты видишь её саму."));
            ev.Lines.Add(new EventLine(Names.Hero, "Много их впереди?"));
            ev.Lines.Add(new EventLine(Names.Tracker, "За мостом засада: мракуны внизу, блазни на склоне. Выше по тропе дозор Регулов: люди в железе, молчат и не спят. Пленных провели здесь три ночи назад. У меня трое стрелков без хлеба и без дела."));
            var hire = new EventChoice { Text = "Нанять стрелков (50 золота)", ResultText = "Трое лучников молча берут колчаны и встают в строй." };
            hire.Requirement = new Requirement { MinGold = 50 };
            hire.Effects.Add(new Effect(EffectType.Gold, -50));
            hire.Effects.Add(new Effect(EffectType.AddSquad, 3, DefaultContent.Archer));
            ev.Choices.Add(hire);
            var share = new EventChoice { Text = "Поделиться едой и расспросить (4 провизии)", ResultText = "Следопыт чертит на земле изгибы пади. Армия идёт увереннее, когда знает дорогу." };
            share.Requirement = new Requirement { MinProvisions = 4 };
            share.Effects.Add(new Effect(EffectType.Provisions, -4));
            share.Effects.Add(new Effect(EffectType.HeroExperience, 35));
            share.Effects.Add(new Effect(EffectType.Morale, 4));
            ev.Choices.Add(share);
            ev.Choices.Add(new EventChoice { Text = "Поблагодарить и идти дальше", ResultText = "Следопыт прикладывает палец к губам и снова слушает склоны." });
            return ev;
        }
    }
}
