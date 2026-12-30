using Valkyrie.Core.Data;
using Valkyrie.Core.World;

namespace Valkyrie.Core.Content
{
    /// <summary>
    /// Первая локация открытого мира: берег Ун-Таля. Внутри неё лежат две точки
    /// карты региона, стойбище и берег. Две дороги ведут к соседним точкам.
    /// </summary>
    public static class UntalWorld
    {
        public const string Id = "untal";
        public const string PlaceCamp = "w_camp";
        public const string PlaceGrave = "w_grave";
        public const string PlaceFisher = "w_fisher";
        public const string PlaceStones = "w_stones";
        public const string PlaceBarrow = "w_barrow";
        public const string PlaceNorthPass = "w_exit_north";
        public const string PlaceEastRoad = "w_exit_east";

        /// <summary>Встречи бродячих стай. Вызывается из DefaultContent.Create.</summary>
        public static void AddEncounters(GameContent c)
        {
            c.Add(Enc("w_grove", "Мракуны в лиственничнике", 35, 4, 6, S(DefaultContent.Darkling, 8), S(DefaultContent.Darkling, 5)));
            c.Add(Enc("w_cape", "Дозор у мыса", 30, 2, 3, S(DefaultContent.Darkling, 9)));
            c.Add(Enc("w_road", "Нечисть на восточной дороге", 50, 6, 4, S(DefaultContent.Darkling, 9), S(DefaultContent.Haunt, 3)));
            c.Add(Enc("w_barrow", "Стражи кургана", 90, 0, 5, S(DefaultContent.Haunt, 6), S(DefaultContent.Haunt, 4)));
        }

        private static EncounterDef Enc(string id, string name, int gold, int provisions, int obstacles, params EnemyStackDef[] enemies)
        {
            var e = new EncounterDef { Id = id, Name = name, RewardGold = gold, RewardProvisions = provisions, Obstacles = obstacles };
            e.Enemies.AddRange(enemies);
            return e;
        }

        private static EnemyStackDef S(string unit, int count) { return new EnemyStackDef(unit, count); }
        private static WorldPoint P(float x, float z) { return new WorldPoint(x, z); }

        /// <summary>Точка на берегу: x и расстояние от воды.</summary>
        private static WorldPoint Shore(float x, float inland) { return new WorldPoint(x, WorldMap.ShoreZ(x) + inland); }

        public static WorldDef Create()
        {
            var w = new WorldDef
            {
                Id = Id, Name = Names.NodeShore, Seed = 7,
                BackLabel = "Вернуться к озеру", FoesGoal = "Очистить берег от нечисти",
                Start = P(98, 137), // у края стойбища, лицом к озеру
                Opening = Shore(104, 4) // у самой воды, лицом к могиле хана и сгоревшим юртам
            };
            w.NodeIds.Add("camp");
            w.NodeIds.Add("shore");
            w.Island = P(118, 34);

            w.River = new[] { P(178, 380), P(170, 300), P(172, 268), P(186, 215), P(168, 165), P(174, 115), P(178, 70) };
            w.Bridge = P(169, 158);
            w.Ford = P(179, 241);

            WorldPoint fisher = Shore(46, 5);
            WorldPoint stones = Shore(232, 12);

            // Стойбище → мост → восток; стойбище → север; тропы к рыбаку, мысу и кургану
            w.Roads.Add(new[] { P(84, 152), P(112, 146), P(140, 154), P(158, 158), P(180, 158), P(214, 150), P(250, 156), P(284, 148), P(345, 150) });
            w.Roads.Add(new[] { P(84, 152), P(92, 184), P(114, 214), P(112, 252), P(122, 282), P(120, 345) });
            w.Roads.Add(new[] { P(84, 152), P(64, 128), fisher });
            w.Roads.Add(new[] { P(214, 150), P(228, 122), P(232, 90), stones });
            w.Roads.Add(new[] { P(114, 214), P(146, 232), w.Ford, P(212, 240), P(244, 236) });

            w.Places.Add(new PlaceDef
            {
                Id = PlaceCamp, Kind = PlaceKind.Camp, NodeId = "camp", Name = Names.Camp,
                Position = P(84, 152), Radius = 13f, FlattenRadius = 21f,
                Description = "Здесь нанимают воинов, лечат раненых и отдыхают."
            });
            w.Places.Add(new PlaceDef
            {
                Id = PlaceFisher, Kind = PlaceKind.Talk, Name = "Рыбачья пристань",
                Position = fisher, Radius = 6f,
                Description = "Старик чинит сеть и поглядывает на туман.",
                Event = FisherTalk(),
                RepeatLine = Names.Fisher + ": «Туман редеет, когда бьёшь тех, кто в нём ходит. Я по воде вижу»."
            });
            w.Places.Add(new PlaceDef
            {
                Id = PlaceStones, Kind = PlaceKind.Stones, Name = "Гудящие камни",
                Position = stones, Radius = 7f, FlattenRadius = 5f,
                Description = "Камни на мысу гудят, когда ветер идёт с озера. В них дремлет сила."
            });
            w.Places.Add(new PlaceDef
            {
                Id = PlaceBarrow, Kind = PlaceKind.Landmark, Name = "Курган Безымянных",
                Position = P(258, 238), Radius = 11f, FlattenRadius = 12f,
                Description = "Здесь лежат воины, чьи имена никто не записал. Туман держится за них крепче всего."
            });
            w.Places.Add(new PlaceDef
            {
                Id = PlaceGrave, Kind = PlaceKind.Talk, NoPerson = true, Action = "Подойти к могиле", Name = "Могила хана",
                Position = P(96, 123), Radius = 9f, FlattenRadius = 4f, // видна с места старта
                Description = "Хан " + Names.Father + " лежит под камнями, лицом к озеру.",
                Event = StoryContent.GraveTalk(),
                RepeatLine = "Камни молчат. Ветер с озера перебирает траву между ними."
            });
            w.Places.Add(new PlaceDef
            {
                Id = PlaceNorthPass, Kind = PlaceKind.Exit, Name = "Северный проход",
                Position = P(120, 304), Radius = 8f, ExitFromNodeId = "camp", NodeId = "hollow",
                Description = "За проходом " + Names.NodeHollow + "."
            });
            w.Places.Add(new PlaceDef
            {
                Id = PlaceEastRoad, Kind = PlaceKind.Exit, Name = "Восточная дорога",
                Position = P(304, 149), Radius = 8f, ExitFromNodeId = "shore", NodeId = "burnt",
                Description = "Ветер несёт оттуда золу. Дальше " + Names.NodeBurnt + "."
            });

            WorldPoint shorePack = Shore(134, 13);
            w.Foes.Add(new FoePackDef
            {
                Id = "f_shore", EncounterId = "e_shore", NodeId = "shore", Home = shorePack, RoamRadius = 7f, SightRadius = 20f,
                Approach = P(shorePack.X - 34f, shorePack.Z + 12f)
            });
            w.Foes.Add(new FoePackDef { Id = "f_grove", EncounterId = "w_grove", Home = P(60, 226), RoamRadius = 12f });
            w.Foes.Add(new FoePackDef { Id = "f_cape", EncounterId = "w_cape", Home = P(222, 118), RoamRadius = 10f });
            w.Foes.Add(new FoePackDef { Id = "f_road", EncounterId = "w_road", Home = P(262, 154), RoamRadius = 12f });
            w.Foes.Add(new FoePackDef { Id = "f_barrow", EncounterId = "w_barrow", Home = P(242, 230), RoamRadius = 8f, SightRadius = 18f });

            Gold(w, "l_pier", 15, Shore(66, 6));
            Food(w, "l_beach", 4, Shore(98, 5));
            Gold(w, "l_cape", 30, Shore(240, 6));
            Food(w, "l_grove", 6, P(44, 240));
            Gold(w, "l_grove2", 25, P(74, 246));
            Food(w, "l_road", 5, P(278, 166));
            Gold(w, "l_barrow", 60, P(266, 250));
            Food(w, "l_ford", 4, P(200, 252));
            Gold(w, "l_hill", 20, P(140, 196));
            Food(w, "l_north", 5, P(136, 276));
            AddStructures(w, fisher, stones);
            return w;
        }

        private static void AddStructures(WorldDef w, WorldPoint fisher, WorldPoint stones)
        {
            // Юрты полукругом, входом к трём кострам. Дороги проходят между ними
            WorldPoint camp = w.Place(PlaceCamp).Position;
            float[] angles = { 20f, 58f, 128f, 168f, 262f, 312f };
            foreach (float angle in angles)
            {
                double a = angle * System.Math.PI / 180.0;
                float x = camp.X + 14.5f * (float)System.Math.Sin(a), z = camp.Z + 14.5f * (float)System.Math.Cos(a);
                // Со стороны озера юрты сгорели при набеге
                bool burnt = angle == 128f || angle == 168f || angle == 262f;
                w.Build(burnt ? StructureKind.BurntYurt : StructureKind.Yurt, x, z, angle + 180f, 3.5f, angle == 312f ? 1.2f : 1f);
            }
            w.Build(StructureKind.Campfire, camp.X - 4f, camp.Z + 3f, 0f, 0.9f);
            w.Build(StructureKind.Campfire, camp.X + 4f, camp.Z + 4f, 40f, 0.9f);
            w.Build(StructureKind.Campfire, camp.X + 1f, camp.Z - 5f, 80f, 0.9f);
            w.Build(StructureKind.Banner, camp.X + 21f, camp.Z - 9f, 0f, 0.3f);
            w.Build(StructureKind.Banner, camp.X + 23f, camp.Z + 2f, 0f, 0.3f);

            // Места, где вырастут постройки игрока: см. CampBuildings
            w.Sites.Add(new BlockDef(74f, 181f, 8f));
            w.Sites.Add(new BlockDef(116f, 134f, 8f));
            w.Sites.Add(new BlockDef(122f, 164f, 8f));

            // Зимние срубы за кругом юрт, коновязь у дороги и загон для скота
            w.Build(StructureKind.LogHouse, 106f, 166f, 235f, 3.4f);
            w.Build(StructureKind.LogHouse, 59f, 146f, 75f, 3.4f);
            w.Build(StructureKind.HitchingPost, 104f, 153f, 12f, 0.9f);
            for (int i = 0; i < 4; i++)
            {
                float x = 50f + i * 3f;
                w.Build(StructureKind.Fence, x, 175f, 0f, 1.5f);
                if (i != 2) w.Build(StructureKind.Fence, x, 166f, 0f, 1.5f); // проём для ворот
            }
            for (int i = 0; i < 3; i++)
            {
                w.Build(StructureKind.Fence, 48.5f, 167.5f + i * 3f, 90f, 1.5f);
                w.Build(StructureKind.Fence, 60.5f, 167.5f + i * 3f, 90f, 1.5f);
            }

            w.Build(StructureKind.BurntYurt, 83f, 123f, 40f, 3.5f); // крайняя, ближе всех к воде
            WorldPoint grave = w.Place(PlaceGrave).Position;
            w.OpeningView = grave;
            w.Build(StructureKind.Grave, grave.X, grave.Z - 2.8f, 0f, 1.3f);

            w.Pier = P(fisher.X + 5f, WorldMap.ShoreZ(fisher.X + 5f));
            w.Build(StructureKind.Pier, w.Pier.X, w.Pier.Z, 180f, 0f);
            w.Build(StructureKind.Boat, fisher.X - 6f, WorldMap.ShoreZ(fisher.X - 6f) + 2.5f, 25f, 1.4f);
            w.Build(StructureKind.Boat, fisher.X + 9f, WorldMap.ShoreZ(fisher.X + 9f) - 9f, 200f, 0f);

            for (int i = 0; i < 7; i++)
            {
                if (i == 0) continue; // с севера вход в круг
                double a = i * 2 * System.Math.PI / 7;
                w.Build(StructureKind.StandingStone, stones.X + 5.2f * (float)System.Math.Sin(a), stones.Z + 5.2f * (float)System.Math.Cos(a),
                    i * 51f, 0.8f, 0.8f + 0.12f * (i % 3));
            }

            WorldPoint barrow = w.Place(PlaceBarrow).Position;
            w.Build(StructureKind.Mound, barrow.X + 6f, barrow.Z + 3f, 0f, 6f);
            w.Build(StructureKind.StandingStone, barrow.X - 4f, barrow.Z - 3f, 15f, 0.8f, 0.7f);
            w.Build(StructureKind.StandingStone, barrow.X - 1f, barrow.Z - 7f, 70f, 0.8f, 0.55f);

            w.Build(StructureKind.Cart, 270f, 160f, 110f, 1.6f);
            w.Build(StructureKind.Banner, 113f, 300f, 0f, 0.3f);
            w.Build(StructureKind.Banner, 127f, 300f, 0f, 0.3f);
            w.Build(StructureKind.Banner, 300f, 142f, 0f, 0.3f);
            w.Build(StructureKind.Banner, 300f, 157f, 0f, 0.3f);
            w.Build(StructureKind.Monolith, w.Island.X, w.Island.Z, 0f, 0f);
        }

        private static void Gold(WorldDef w, string id, int amount, WorldPoint p)
        {
            w.Loot.Add(new LootDef { Id = id, Kind = LootKind.Gold, Amount = amount, Position = p });
        }

        private static void Food(WorldDef w, string id, int amount, WorldPoint p)
        {
            w.Loot.Add(new LootDef { Id = id, Kind = LootKind.Provisions, Amount = amount, Position = p });
        }

        private static StoryEventDef FisherTalk()
        {
            var ev = new StoryEventDef { Id = "w_fisher_talk", Title = "Рыбачья пристань", Trigger = EventTrigger.Manual };
            ev.Lines.Add(new EventLine(Names.Fisher, "Живой! А я видел, как тебя сбросили с обрыва. Три ночи прошло. С тех пор сеть пустая, и туман стоит."));
            ev.Lines.Add(new EventLine(Names.Hero, "Кто ходит по берегу?"));
            ev.Lines.Add(new EventLine(Names.Fisher, "Регулы сломали камни на том берегу, и озеро отпустило мракунов. Они у воды и в лиственничнике. А на курган не суйся малым числом: там блазни, они бьют и ответить не дают."));
            var share = new EventChoice
            {
                Text = "Поделиться едой (3 провизии)",
                ResultText = "«Запомни: на мысу за рекой камни гудят. Положи на них ладонь перед большим боем»."
            };
            share.Requirement = new Requirement { MinProvisions = 3 };
            share.Effects.Add(new Effect(EffectType.Provisions, -3));
            share.Effects.Add(new Effect(EffectType.HeroExperience, 25));
            share.Effects.Add(new Effect(EffectType.Morale, 3));
            ev.Choices.Add(share);
            ev.Choices.Add(new EventChoice { Text = "Пожелать удачи и ехать дальше", ResultText = "Старик кивает и снова берётся за сеть." });
            return ev;
        }
    }
}
