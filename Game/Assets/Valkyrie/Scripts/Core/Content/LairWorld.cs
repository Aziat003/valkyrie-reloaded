using Valkyrie.Core.Data;
using Valkyrie.Core.World;

namespace Valkyrie.Core.Content
{
    /// <summary>
    /// Лагерь Регулов: последняя земля первой игры. Частокол посреди открытой низины, внутри клетка,
    /// у которой ждёт Многоглав. На востоке большая вода, по ней увозят пленных.
    /// </summary>
    public static class LairWorld
    {
        public const string Id = "lair";
        public const string PlaceWest = "l_exit_west";
        public const string PlaceNorth = "l_exit_north";
        public const string PlaceHunters = "l_hunters";
        public const string PlaceSpring = "l_spring";
        public const string PlaceCamp = "l_camp";
        public const string PlaceCage = "l_cage";
        public const string PlaceDock = "l_dock";

        /// <summary>Встречи бродячих стай. Вызывается из DefaultContent.Create.</summary>
        public static void AddEncounters(GameContent c)
        {
            c.Add(Enc("l_pickets", "Дозор на подходе к лагерю", 270, 8, 4, S(DefaultContent.Regul, 39), S(DefaultContent.RegulWarden, 17), S(DefaultContent.RegulShield, 22), S(DefaultContent.RegulShooter, 29), S(DefaultContent.RegulRider, 16)));
            c.Add(Enc("l_hounds", "Стая из тумана", 275, 0, 5, S(DefaultContent.MistHound, 27), S(DefaultContent.Haunt, 31), S(DefaultContent.RootBrute, 12), S(DefaultContent.MistHound, 26), S(DefaultContent.AshThrower, 20)));
            DefaultContent.HoldOut(c.Encounter("l_hounds"), 6);
            c.Add(Enc("l_drowned", "Топляки у большой воды", 280, 6, 5, S(DefaultContent.Drowned, 23), S(DefaultContent.Darkling, 44), S(DefaultContent.Haunt, 29), S(DefaultContent.Drowned, 22)));
            c.Add(Enc("l_dock", "Охрана причала", 285, 10, 4, S(DefaultContent.RegulWarden, 20), S(DefaultContent.Regul, 44), S(DefaultContent.RegulShield, 24), S(DefaultContent.RegulShooter, 33), S(DefaultContent.RegulMedic, 9)));
            DefaultContent.Leader(c.Encounter("l_dock"), DefaultContent.RegulWarden);
        }

        private static EncounterDef Enc(string id, string name, int gold, int provisions, int obstacles, params EnemyStackDef[] enemies)
        {
            var e = new EncounterDef { Id = id, Name = name, RewardGold = gold, RewardProvisions = provisions, Obstacles = obstacles };
            e.Enemies.AddRange(enemies);
            return e;
        }

        private static EnemyStackDef S(string unit, int count) { return new EnemyStackDef(unit, count); }
        private static WorldPoint P(float x, float z) { return new WorldPoint(x, z); }

        // Частокол: прямоугольник с воротами на западе и на юге
        private const float West = 150f, East = 230f, South = 124f, North = 200f, GateZ = 162f, GateX = 190f;

        public static WorldDef Create()
        {
            var w = new WorldDef
            {
                Id = Id, Name = Names.NodeLair, Seed = 73, HasLake = false, HasBridge = false, Gloomy = true,
                BackLabel = "Вернуться к лагерю", FoesGoal = "Разбить лагерь и дозоры",
                Start = P(32, 110)
            };
            w.NodeIds.Add("lair");

            w.River = WorldMap.Rounded(new[] { P(300, 385), P(296, 280), P(284, 200), P(292, 110), P(284, 30), P(288, -60) }, 2);
            w.RiverBed = 14f;
            w.RiverBank = 34f;

            w.Roads.Add(WorldMap.Rounded(new[] { P(-60, 110), P(20, 110), P(70, 116), P(112, 160), P(150, GateZ), P(186, GateZ) }, 1));
            w.Roads.Add(WorldMap.Rounded(new[] { P(96, 385), P(96, 300), P(84, 240), P(100, 190), P(114, 162) }, 1));
            w.Roads.Add(WorldMap.Rounded(new[] { P(GateX, 160), P(GateX, 124), P(196, 100), P(244, 104), P(254, 160), P(252, 206) }, 1));

            w.Places.Add(new PlaceDef
            {
                Id = PlaceWest, Kind = PlaceKind.Exit, Name = "Дорога в ущелье",
                Position = P(18, 110), Radius = 8f, ExitFromNodeId = "lair", NodeId = "ravine",
                Description = "Там, откуда ты пришёл, " + Names.NodeRavine + "."
            });
            w.Places.Add(new PlaceDef
            {
                Id = PlaceNorth, Kind = PlaceKind.Exit, Name = "Тропа к хребту",
                Position = P(96, 302), Radius = 8f, ExitFromNodeId = "lair", NodeId = "wolf",
                Description = "Тропа уходит в лес. Там " + Names.NodeWolf + "."
            });
            w.Places.Add(new PlaceDef
            {
                Id = PlaceHunters, Kind = PlaceKind.Talk, Name = "Стан охотников",
                Position = P(58, 156), Radius = 6f, FlattenRadius = 7f,
                Description = "Охотники Унари лежат в траве и считают огни за частоколом.",
                Look = PersonLook.Hunter, Event = HuntersTalk(),
                RepeatLine = Names.Hunter + ": «Клетку на ночь накрывают. Боятся, что он увидит воду»."
            });
            w.Places.Add(new PlaceDef
            {
                Id = PlaceSpring, Kind = PlaceKind.Spring, Name = "Чистый родник",
                Position = P(60, 246), Radius = 7f, FlattenRadius = 6f,
                Description = "Туман обходит эту воду стороной. Раненые встают после неё на ноги."
            });
            w.Places.Add(new PlaceDef
            {
                Id = PlaceCamp, Kind = PlaceKind.Landmark, Name = "За частоколом",
                Position = P(178, GateZ), Radius = 12f, FlattenRadius = 48f,
                Description = "Палатки стоят по верёвке, песок между ними разметён. Так живут люди, которым запретили помнить дом."
            });
            w.Places.Add(new PlaceDef
            {
                Id = PlaceCage, Kind = PlaceKind.Landmark, Name = "Клетка",
                Position = P(214, GateZ), Radius = 9f,
                Description = "Прутья толщиной в руку, цепи мокрые, хотя дождя не было. Внутри пахнет озером."
            });
            w.Places.Add(new PlaceDef
            {
                Id = PlaceDock, Kind = PlaceKind.Landmark, Name = "Причал",
                Position = P(254, 212), Radius = 8f, FlattenRadius = 5f,
                Description = "Следы многих ног обрываются у воды. Лодки ушли на восток несколько дней назад."
            });

            w.Foes.Add(new FoePackDef { Id = "lf_boss", EncounterId = "e_boss", NodeId = "lair", Home = P(200, GateZ), Approach = P(126, 160), RoamRadius = 3f, SightRadius = 26f, LeashRadius = 30f });
            w.Foes.Add(new FoePackDef { Id = "lf_pickets", EncounterId = "l_pickets", Home = P(98, 140), RoamRadius = 8f, SightRadius = 20f });
            w.Foes.Add(new FoePackDef { Id = "lf_hounds", EncounterId = "l_hounds", Home = P(118, 252), RoamRadius = 11f });
            w.Foes.Add(new FoePackDef { Id = "lf_drowned", EncounterId = "l_drowned", Home = P(238, 78), RoamRadius = 9f, SightRadius = 20f });
            w.Foes.Add(new FoePackDef { Id = "lf_dock", EncounterId = "l_dock", Home = P(250, 200), RoamRadius = 5f, SightRadius = 18f });

            Food(w, "ll_west", 6, P(46, 90));
            Gold(w, "ll_hunters", 40, P(44, 172));
            Food(w, "ll_north", 7, P(118, 278));
            Gold(w, "ll_hounds", 75, P(150, 244));
            Gold(w, "ll_camp1", 90, P(222, 186));
            Food(w, "ll_camp2", 12, P(222, 136));
            Gold(w, "ll_south", 60, P(170, 72));
            Gold(w, "ll_dock", 85, P(246, 222));
            AddStructures(w);
            return w;
        }

        private static void AddStructures(WorldDef w)
        {
            for (float z = South + 2f; z < North; z += 4f)
            {
                if (System.Math.Abs(z - GateZ) > 7f) w.Build(StructureKind.Palisade, West, z, 90f, 1.9f);
                w.Build(StructureKind.Palisade, East, z, 90f, 1.9f);
            }
            for (float x = West + 2f; x < East; x += 4f)
            {
                w.Build(StructureKind.Palisade, x, North, 0f, 1.9f);
                if (System.Math.Abs(x - GateX) > 7f) w.Build(StructureKind.Palisade, x, South, 0f, 1.9f);
            }

            w.Build(StructureKind.Watchtower, West + 4f, North - 4f, 0f, 2f);
            w.Build(StructureKind.Watchtower, West + 4f, South + 4f, 180f, 2f);

            // Палатки рядами вдоль стен
            for (int i = 0; i < 6; i++)
            {
                float x = 160f + i * 9f;
                w.Build(StructureKind.Tent, x, 190f, 180f, 2f);
                if (System.Math.Abs(x - GateX) > 6f) w.Build(StructureKind.Tent, x, 134f, 0f, 2f);
            }
            w.Build(StructureKind.Cage, 218f, GateZ, 270f, 0f);
            // Стенки клетки непроходимы, вход открыт к воротам
            for (int i = -2; i <= 2; i++) w.Blocks.Add(new BlockDef(222.5f, GateZ + i * 2f, 1.2f));
            for (int i = 0; i < 4; i++)
            {
                w.Blocks.Add(new BlockDef(215f + i * 2.2f, GateZ + 4.4f, 0.9f));
                w.Blocks.Add(new BlockDef(215f + i * 2.2f, GateZ - 4.4f, 0.9f));
            }
            w.Build(StructureKind.Campfire, 172f, 176f, 0f, 0.9f);
            w.Build(StructureKind.Campfire, 172f, 148f, 0f, 0.9f);
            w.Build(StructureKind.Campfire, 206f, 178f, 0f, 0.9f);
            w.Build(StructureKind.CagedCart, 214f, 146f, 20f, 1.9f);
            w.Build(StructureKind.Cart, 160f, 180f, 60f, 1.6f);
            w.Build(StructureKind.RegulBanner, 147f, GateZ - 7f, 0f, 0.3f);
            w.Build(StructureKind.RegulBanner, 147f, GateZ + 7f, 0f, 0.3f);
            w.Build(StructureKind.RegulBanner, GateX - 7f, 121f, 0f, 0.3f);
            w.Build(StructureKind.RegulBanner, GateX + 7f, 121f, 0f, 0.3f);

            w.Build(StructureKind.Campfire, 55f, 159f, 0f, 0.9f);
            w.Build(StructureKind.StandingStone, 64f, 250f, 20f, 0.8f, 0.8f);
            w.Build(StructureKind.StandingStone, 66f, 243f, 80f, 0.8f, 0.6f);
            w.Build(StructureKind.Boat, 261f, 218f, 60f, 1.4f);
            w.Build(StructureKind.CagedCart, 246f, 212f, 100f, 1.9f);

            w.Build(StructureKind.RegulBanner, 22f, 102f, 0f, 0.3f);
            w.Build(StructureKind.RegulBanner, 22f, 118f, 0f, 0.3f);
            w.Build(StructureKind.Banner, 88f, 298f, 0f, 0.3f);
            w.Build(StructureKind.Banner, 104f, 298f, 0f, 0.3f);
        }

        private static void Gold(WorldDef w, string id, int amount, WorldPoint p)
        {
            w.Loot.Add(new LootDef { Id = id, Kind = LootKind.Gold, Amount = amount, Position = p });
        }

        private static void Food(WorldDef w, string id, int amount, WorldPoint p)
        {
            w.Loot.Add(new LootDef { Id = id, Kind = LootKind.Provisions, Amount = amount, Position = p });
        }

        private static StoryEventDef HuntersTalk()
        {
            var ev = new StoryEventDef { Id = "l_hunters_talk", Title = "Стан охотников", Trigger = EventTrigger.Manual };
            ev.Lines.Add(new EventLine(Names.Hunter, "Двое ворот: к дороге и к воде. У клетки сотник сам стоит, " + Names.Captain + ". Ходит вокруг неё, как вокруг костра, и руки прячет."));
            ev.Lines.Add(new EventLine(Names.Hero, "Кто в клетке, видели?"));
            ev.Lines.Add(new EventLine(Names.Hunter, "Голов насчитали пять. Потом он на нас посмотрел, и считать расхотелось."));
            var join = new EventChoice { Text = "Взять стрелков с собой (120 золота)", ResultText = "Шестеро снимают с луков чехлы. «Золото оставим семьям», говорит старший." };
            join.Requirement = new Requirement { MinGold = 120 };
            join.Effects.Add(new Effect(EffectType.Gold, -120));
            join.Effects.Add(new Effect(EffectType.AddSquad, 6, DefaultContent.Archer));
            ev.Choices.Add(join);
            var fire = new EventChoice { Text = "Попросить их поднять шум у воды", ResultText = "Охотники уходят в туман. Войску легче идти к воротам, когда за частоколом смотрят в другую сторону." };
            fire.Effects.Add(new Effect(EffectType.Morale, 8));
            fire.Effects.Add(new Effect(EffectType.HeroExperience, 50));
            ev.Choices.Add(fire);
            return ev;
        }
    }
}
