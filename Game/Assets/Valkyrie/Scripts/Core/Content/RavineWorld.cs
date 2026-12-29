using Valkyrie.Core.Data;
using Valkyrie.Core.World;

namespace Valkyrie.Core.Content
{
    /// <summary>
    /// Пятая локация открытого мира: Чёрный Распад. Тёмное сухое ущелье, по которому ведут пленных.
    /// Прямая дорога упирается в колонну, а расщелина на юге обходит её стороной.
    /// </summary>
    public static class RavineWorld
    {
        public const string Id = "ravine";
        public const string PlaceWest = "v_exit_west";
        public const string PlaceNorth = "v_exit_north";
        public const string PlaceEast = "v_exit_east";
        public const string PlaceRunaway = "v_runaway";
        public const string PlaceNamesStone = "v_names";
        public const string PlaceColumn = "v_column";

        /// <summary>Встречи бродячих стай. Вызывается из DefaultContent.Create.</summary>
        public static void AddEncounters(GameContent c)
        {
            c.Add(Enc("v_west", "Нечисть у входа в ущелье", 250, 6, 5, S(DefaultContent.Darkling, 37), S(DefaultContent.RootBrute, 11), S(DefaultContent.AshThrower, 17), S(DefaultContent.Haunt, 23), S(DefaultContent.EmberImp, 19)));
            c.Add(Enc("v_scouts", "Конный разъезд Регулов", 255, 6, 3, S(DefaultContent.RegulRider, 13), S(DefaultContent.Regul, 28), S(DefaultContent.RegulShooter, 23), S(DefaultContent.RegulRider, 12)));
            c.Add(Enc("v_gully", "Мглистые псы в расщелине", 260, 0, 6, S(DefaultContent.MistHound, 18), S(DefaultContent.Haunt, 23), S(DefaultContent.RootBrute, 8), S(DefaultContent.MistHound, 17), S(DefaultContent.Haunt, 17)));
            c.Add(Enc("v_rear", "Заслон на восточной дороге", 265, 8, 4, S(DefaultContent.Regul, 32), S(DefaultContent.RegulWarden, 14), S(DefaultContent.RegulShield, 19), S(DefaultContent.RegulShooter, 26), S(DefaultContent.RegulMedic, 5)));
            DefaultContent.Leader(c.Encounter("v_rear"), DefaultContent.RegulWarden);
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
                Id = Id, Name = Names.NodeRavine, Seed = 61, HasLake = false, HasBridge = false, Gloomy = true,
                BackLabel = "Вернуться в ущелье", FoesGoal = "Очистить ущелье от врагов",
                Start = P(32, 110)
            };
            w.NodeIds.Add("ravine");

            // Главное ущелье, рукав с севера от брода и расщелина в обход
            w.Valleys.Add(new[] { P(-60, 110), P(40, 110), P(90, 140), P(135, 128), P(175, 152), P(205, 200), P(250, 192), P(290, 214), P(385, 214) });
            w.Valleys.Add(new[] { P(70, 385), P(70, 290), P(98, 232), P(84, 182), P(90, 140) });
            w.Valleys.Add(new[] { P(135, 128), P(138, 66), P(200, 38), P(262, 60), P(278, 122), P(250, 192) });

            w.Roads.Add(WorldMap.Rounded(new[] { P(-60, 110), P(40, 110), P(90, 138), P(135, 130), P(175, 154), P(206, 194), P(250, 194), P(290, 214), P(385, 214) }, 1));
            w.Roads.Add(WorldMap.Rounded(new[] { P(70, 385), P(70, 290), P(96, 232), P(84, 182), P(92, 138) }, 1));

            w.Places.Add(new PlaceDef
            {
                Id = PlaceWest, Kind = PlaceKind.Exit, Name = "Дорога на гарь",
                Position = P(18, 110), Radius = 8f, ExitFromNodeId = "ravine", NodeId = "burnt",
                Description = "Два дня пути назад. Там " + Names.NodeBurnt + "."
            });
            w.Places.Add(new PlaceDef
            {
                Id = PlaceNorth, Kind = PlaceKind.Exit, Name = "Дорога к броду",
                Position = P(70, 302), Radius = 8f, ExitFromNodeId = "ravine", NodeId = "ford",
                Description = "Ущелье открывается к реке. Там " + Names.NodeFord + "."
            });
            w.Places.Add(new PlaceDef
            {
                Id = PlaceEast, Kind = PlaceKind.Exit, Name = "Дорога на восток",
                Position = P(302, 214), Radius = 8f, ExitFromNodeId = "ravine", NodeId = "lair",
                Description = "Сюда уходят все следы. Кто пойдёт за ними вслепую, выйдет прямо на дозоры."
            });
            w.Places.Add(new PlaceDef
            {
                Id = PlaceRunaway, Kind = PlaceKind.Talk, Name = "Дым в расщелине",
                Position = P(140, 72), Radius = 6f, FlattenRadius = 5f,
                Description = "Костёр сложен так, чтобы его не было видно с дороги. Рядом человек с верёвкой на запястье.",
                Look = PersonLook.Captive, Event = RunawayTalk(),
                RepeatLine = Names.Runaway + ": «Иди расщелиной. Она выводит им за спину»."
            });
            w.Places.Add(new PlaceDef
            {
                Id = PlaceNamesStone, Kind = PlaceKind.Landmark, Name = "Камень с именами",
                Position = P(262, 66), Radius = 8f, FlattenRadius = 5f,
                Description = "Пленные выцарапали здесь свои имена, чтобы их было кому прочесть. Некоторые ты знаешь."
            });
            w.Places.Add(new PlaceDef
            {
                Id = PlaceColumn, Kind = PlaceKind.Landmark, Name = "Стоянка колонны",
                Position = P(208, 196), Radius = 11f, FlattenRadius = 14f,
                Description = "Возы с решётками вместо бортов. Соломы внутри на день пути, замки снаружи."
            });

            w.Foes.Add(new FoePackDef { Id = "vf_column", EncounterId = "e_ravine", NodeId = "ravine", Home = P(204, 190), Approach = P(158, 140), RoamRadius = 5f, SightRadius = 24f, Captives = 7 });
            w.Foes.Add(new FoePackDef { Id = "vf_west", EncounterId = "v_west", Home = P(78, 134), RoamRadius = 7f, SightRadius = 20f });
            w.Foes.Add(new FoePackDef { Id = "vf_scouts", EncounterId = "v_scouts", Home = P(92, 218), RoamRadius = 9f });
            w.Foes.Add(new FoePackDef { Id = "vf_gully", EncounterId = "v_gully", Home = P(204, 40), RoamRadius = 7f, SightRadius = 20f });
            w.Foes.Add(new FoePackDef { Id = "vf_rear", EncounterId = "v_rear", Home = P(270, 206), RoamRadius = 6f, SightRadius = 20f });

            Food(w, "vl_west", 6, P(54, 104));
            Gold(w, "vl_north", 50, P(80, 256));
            Food(w, "vl_fork", 5, P(126, 122));
            Gold(w, "vl_gully1", 45, P(166, 50));
            Gold(w, "vl_gully2", 70, P(236, 44));
            Food(w, "vl_names", 8, P(272, 90));
            Gold(w, "vl_column", 80, P(218, 206));
            Food(w, "vl_east", 6, P(286, 206));
            AddStructures(w);
            return w;
        }

        private static void AddStructures(WorldDef w)
        {
            w.Build(StructureKind.Campfire, 137f, 75f, 0f, 0.9f);

            w.Build(StructureKind.StandingStone, 266f, 68f, 30f, 0.8f, 1.1f);
            w.Build(StructureKind.StandingStone, 263f, 72f, 110f, 0.8f, 0.7f);

            // Возы для пленных вдоль дороги
            w.Build(StructureKind.CagedCart, 214f, 201f, 70f, 1.9f);
            w.Build(StructureKind.CagedCart, 205f, 205f, 95f, 1.9f);
            w.Build(StructureKind.CagedCart, 221f, 193f, 40f, 1.9f);
            w.Build(StructureKind.Campfire, 199f, 199f, 0f, 0.9f);
            w.Build(StructureKind.Cart, 152f, 134f, 140f, 1.6f);
            w.Build(StructureKind.CagedCart, 116f, 140f, 25f, 1.9f);

            w.Build(StructureKind.Banner, 22f, 102f, 0f, 0.3f);
            w.Build(StructureKind.Banner, 22f, 118f, 0f, 0.3f);
            w.Build(StructureKind.RegulBanner, 62f, 298f, 0f, 0.3f);
            w.Build(StructureKind.RegulBanner, 78f, 298f, 0f, 0.3f);
            w.Build(StructureKind.RegulBanner, 298f, 206f, 0f, 0.3f);
            w.Build(StructureKind.RegulBanner, 298f, 222f, 0f, 0.3f);
        }

        private static void Gold(WorldDef w, string id, int amount, WorldPoint p)
        {
            w.Loot.Add(new LootDef { Id = id, Kind = LootKind.Gold, Amount = amount, Position = p });
        }

        private static void Food(WorldDef w, string id, int amount, WorldPoint p)
        {
            w.Loot.Add(new LootDef { Id = id, Kind = LootKind.Provisions, Amount = amount, Position = p });
        }

        private static StoryEventDef RunawayTalk()
        {
            var ev = new StoryEventDef { Id = "v_runaway_talk", Title = "Дым в расщелине", Trigger = EventTrigger.Manual };
            ev.Lines.Add(new EventLine(Names.Runaway, "Не зови громко, ущелье всё носит. Нас сбежало пятеро. Остальные там, на дороге, в возах."));
            ev.Lines.Add(new EventLine(Names.Hero, "Сколько их? Живы?"));
            ev.Lines.Add(new EventLine(Names.Runaway, "Живых берегут, им счёт ведут. С нашими идёт чужая женщина. Кандалы на ней тяжелее всех, а спокойнее неё там никого. Она и сказала, когда бежать."));
            var join = new EventChoice { Text = "Дать копья и поставить в строй (6 провизии)", ResultText = "Пятеро едят молча и быстро. Потом встают и спрашивают, где их место в ряду." };
            join.Requirement = new Requirement { MinProvisions = 6 };
            join.Effects.Add(new Effect(EffectType.Provisions, -6));
            join.Effects.Add(new Effect(EffectType.AddSquad, 5, DefaultContent.Spearman));
            ev.Choices.Add(join);
            var home = new EventChoice { Text = "Отправить к кострам и расспросить о дозорах", ResultText = "Беглец рисует на золе повороты и отмечает, где стоят дозоры. В стойбище их встретят." };
            home.Effects.Add(new Effect(EffectType.HeroExperience, 60));
            home.Effects.Add(new Effect(EffectType.Morale, 5));
            ev.Choices.Add(home);
            return ev;
        }
    }
}
