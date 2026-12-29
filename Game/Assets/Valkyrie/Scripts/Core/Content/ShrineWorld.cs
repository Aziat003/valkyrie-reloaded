using Valkyrie.Core.Data;
using Valkyrie.Core.World;

namespace Valkyrie.Core.Content
{
    /// <summary>
    /// Каменное Темя: заснеженная вершина с местом силы. Сюда приходят не по сюжету, а за помощью:
    /// уважить хозяина места подношением или помериться с ним силой.
    /// </summary>
    public static class ShrineWorld
    {
        public const string Id = "shrine";
        public const string PlaceSouth = "s_exit_south";
        public const string PlaceEast = "s_exit_east";
        public const string PlaceShrine = "s_shrine";
        public const string PlaceHerder = "s_herder";
        public const string PlaceSpring = "s_spring";
        public const string PlaceBroken = "s_broken";

        /// <summary>Встречи бродячих стай. Вызывается из DefaultContent.Create.</summary>
        public static void AddEncounters(GameContent c)
        {
            c.Add(Enc("s_trail", "Блазни на верхней тропе", 150, 5, 5, S(DefaultContent.Haunt, 23), S(DefaultContent.MistHound, 16), S(DefaultContent.Haunt, 19), S(DefaultContent.RootBrute, 7)));
            c.Add(Enc("s_breakers", "Регулы ломают камни", 170, 8, 4, S(DefaultContent.Regul, 28), S(DefaultContent.RegulShield, 16), S(DefaultContent.RegulShooter, 20), S(DefaultContent.RegulMedic, 5)));
            DefaultContent.Captives(c.Encounter("s_breakers"), 8);
            c.Add(Enc("s_guards", "Потревоженные стражи", 165, 0, 4, S(DefaultContent.StoneGuard, 11), S(DefaultContent.StoneGuard, 10), S(DefaultContent.StoneGuard, 10)));
            c.Add(Enc("s_wind", "Псы с перевала", 155, 5, 4, S(DefaultContent.MistHound, 21), S(DefaultContent.Haunt, 21), S(DefaultContent.MistHound, 18)));
            DefaultContent.HoldOut(c.Encounter("s_wind"), 6);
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
                Id = Id, Name = Names.NodeShrine, Seed = 83, HasLake = false, HasBridge = false, Snowy = true,
                Peak = P(164, 196), PeakHeight = 19f, PeakRadius = 105f,
                BackLabel = "Вернуться на вершину", FoesGoal = "Очистить склоны",
                Start = P(150, 32)
            };
            w.NodeIds.Add("shrine");

            // Тропа поднимается по склону петлёй и спускается к востоку
            w.Roads.Add(WorldMap.Rounded(new[] { P(150, -60), P(150, 20), P(138, 60), P(92, 104), P(84, 154), P(120, 190), P(158, 188) }, 1));
            w.Roads.Add(WorldMap.Rounded(new[] { P(168, 188), P(204, 176), P(244, 190), P(276, 172), P(302, 170), P(385, 170) }, 1));

            w.Places.Add(new PlaceDef
            {
                Id = PlaceSouth, Kind = PlaceKind.Exit, Name = "Спуск в падь",
                Position = P(150, 18), Radius = 8f, ExitFromNodeId = "shrine", NodeId = "hollow",
                Description = "Два дня вниз по склону. Там " + Names.NodeHollow + "."
            });
            w.Places.Add(new PlaceDef
            {
                Id = PlaceEast, Kind = PlaceKind.Exit, Name = "Тропа в лес",
                Position = P(302, 170), Radius = 8f, ExitFromNodeId = "shrine", NodeId = "wolf",
                Description = "Снег кончается у первых деревьев. Дальше " + Names.NodeWolf + "."
            });
            w.Places.Add(new PlaceDef
            {
                Id = PlaceShrine, Kind = PlaceKind.Shrine, Name = "Место силы",
                Position = P(164, 192), Radius = 10f, FlattenRadius = 19f,
                Description = "Груда камней с выцветшими лентами. Ветер здесь стихает, и кажется, что камни слушают."
            });
            w.Places.Add(new PlaceDef
            {
                Id = PlaceHerder, Kind = PlaceKind.Talk, Name = "Кош пастуха",
                Position = P(112, 74), Radius = 6f, FlattenRadius = 7f,
                Description = "Последняя юрта перед вершиной. Хозяин не прячется: говорит, прятаться тут не от кого и не за чем.",
                Look = PersonLook.Hunter, Event = HerderTalk(),
                RepeatLine = Names.Herder + ": «Наверху не кричи. Он не глухой»."
            });
            w.Places.Add(new PlaceDef
            {
                Id = PlaceSpring, Kind = PlaceKind.Spring, Name = "Тёплый ключ",
                Position = P(244, 226), Radius = 7f, FlattenRadius = 6f,
                Description = "Вода не замерзает и пахнет железом. Раненые встают после неё на ноги."
            });
            w.Places.Add(new PlaceDef
            {
                Id = PlaceBroken, Kind = PlaceKind.Landmark, Name = "Сбитые камни",
                Position = P(72, 204), Radius = 8f, FlattenRadius = 9f,
                Description = "Регулы сбросили камни с мест и искали под ними. Стражи, которых они разбудили, больше не узнают своих."
            });

            w.Foes.Add(new FoePackDef { Id = "sf_trail", EncounterId = "s_trail", Home = P(90, 128), RoamRadius = 8f, SightRadius = 20f });
            w.Foes.Add(new FoePackDef { Id = "sf_breakers", EncounterId = "s_breakers", Home = P(82, 212), RoamRadius = 5f, SightRadius = 20f });
            w.Foes.Add(new FoePackDef { Id = "sf_guards", EncounterId = "s_guards", Home = P(126, 254), RoamRadius = 6f, SightRadius = 18f });
            w.Foes.Add(new FoePackDef { Id = "sf_wind", EncounterId = "s_wind", Home = P(262, 184), RoamRadius = 10f });

            Food(w, "sl_south", 6, P(172, 52));
            Gold(w, "sl_herder", 40, P(98, 62));
            Gold(w, "sl_broken", 70, P(62, 214));
            Gold(w, "sl_guards", 80, P(118, 266));
            Food(w, "sl_peak", 6, P(186, 222));
            Gold(w, "sl_east", 50, P(236, 134));
            Food(w, "sl_spring", 7, P(256, 238));
            AddStructures(w);
            return w;
        }

        private static void AddStructures(WorldDef w)
        {
            // Круг камней вокруг места силы: проходы с юга, запада и востока
            for (int i = 0; i < 12; i++)
            {
                if (i == 0 || i == 3 || i == 9) continue;
                double a = i * System.Math.PI / 6;
                w.Build(StructureKind.StandingStone, 164f + (float)System.Math.Sin(a) * -13f, 194f - (float)System.Math.Cos(a) * 13f, i * 30f, 0.8f, i % 2 == 0 ? 1.25f : 0.9f);
            }
            w.Build(StructureKind.Cairn, 164f, 196f, 0f, 2.2f, 0.75f);
            w.Build(StructureKind.Banner, 159f, 199f, 20f, 0.3f);
            w.Build(StructureKind.Banner, 169f, 199f, -20f, 0.3f);

            w.Build(StructureKind.Yurt, 106f, 80f, 150f, 3.4f);
            w.Build(StructureKind.Campfire, 113f, 78f, 0f, 0.9f);

            w.Build(StructureKind.StandingStone, 66f, 200f, 15f, 0.8f, 0.6f);
            w.Build(StructureKind.StandingStone, 74f, 197f, 200f, 0.8f, 0.5f);
            w.Build(StructureKind.WhiteStone, 70f, 208f, 40f, 1f, 1.2f);
            w.Build(StructureKind.WhiteStone, 76f, 206f, 120f, 1f, 0.9f);
            w.Build(StructureKind.Cart, 86f, 200f, 70f, 1.6f);
            w.Build(StructureKind.RegulBanner, 80f, 196f, 0f, 0.3f);

            w.Build(StructureKind.Banner, 142f, 22f, 0f, 0.3f);
            w.Build(StructureKind.Banner, 158f, 22f, 0f, 0.3f);
            w.Build(StructureKind.Banner, 298f, 162f, 0f, 0.3f);
            w.Build(StructureKind.Banner, 298f, 178f, 0f, 0.3f);
        }

        private static void Gold(WorldDef w, string id, int amount, WorldPoint p)
        {
            w.Loot.Add(new LootDef { Id = id, Kind = LootKind.Gold, Amount = amount, Position = p });
        }

        private static void Food(WorldDef w, string id, int amount, WorldPoint p)
        {
            w.Loot.Add(new LootDef { Id = id, Kind = LootKind.Provisions, Amount = amount, Position = p });
        }

        private static StoryEventDef HerderTalk()
        {
            var ev = new StoryEventDef { Id = "s_herder_talk", Title = "Кош пастуха", Trigger = EventTrigger.Manual };
            ev.Lines.Add(new EventLine(Names.Herder, "К хозяину идёшь? Он примет еду, если её мало у самого дарящего. А может выйти и помериться силой. Второе я видел раз, и смотрел издалека."));
            ev.Lines.Add(new EventLine(Names.Hero, "Он поможет против Регулов?"));
            ev.Lines.Add(new EventLine(Names.Herder, "Он гора. Гора не помогает. Но на своей земле она может подставить спину."));
            var share = new EventChoice { Text = "Поделиться едой и погреться (4 провизии)", ResultText = "Воины садятся к чужому огню. Пастух рассказывает, где тропа ломается под снегом, и смеётся впервые за зиму." };
            share.Requirement = new Requirement { MinProvisions = 4 };
            share.Effects.Add(new Effect(EffectType.Provisions, -4));
            share.Effects.Add(new Effect(EffectType.Morale, 8));
            ev.Choices.Add(share);
            var ask = new EventChoice { Text = "Расспросить о стражах", ResultText = "«Бей и отходи. Они медленные, но не устают». Пастух показывает на снегу, как они поворачиваются." };
            ask.Effects.Add(new Effect(EffectType.HeroExperience, 50));
            ev.Choices.Add(ask);
            return ev;
        }
    }
}
