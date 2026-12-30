using Valkyrie.Core.Data;
using Valkyrie.Core.World;

namespace Valkyrie.Core.Content
{
    /// <summary>
    /// Волчье Урочище: глухой лес между хребтом и лагерем Регулов. Волки ушли, их логово заняла нечисть.
    /// Обходная дорога к лагерю для тех, кто не хочет идти через Распад.
    /// </summary>
    public static class WolfWorld
    {
        public const string Id = "wolf";
        public const string PlaceSouth = "u_exit_south";
        public const string PlaceWest = "u_exit_west";
        public const string PlaceEast = "u_exit_east";
        public const string PlaceStoneWolf = "u_stone_wolf";
        public const string PlaceSheWolf = "u_she_wolf";
        public const string PlaceWinterCamp = "u_winter_camp";

        /// <summary>Встречи бродячих стай. Вызывается из DefaultContent.Create.</summary>
        public static void AddEncounters(GameContent c)
        {
            c.Add(Enc("u_road", "Псы на лесной дороге", 165, 5, 6, S(DefaultContent.MistHound, 23), S(DefaultContent.AshThrower, 16), S(DefaultContent.MistHound, 20), S(DefaultContent.Darkling, 36)));
            c.Add(Enc("u_roots", "Ожившие пни", 170, 0, 7, S(DefaultContent.RootBrute, 13), S(DefaultContent.RootBrute, 12), S(DefaultContent.Haunt, 26), S(DefaultContent.EmberImp, 22)));
            c.Add(Enc("u_patrol", "Дозор Регулов в лесу", 180, 8, 6, S(DefaultContent.Regul, 35), S(DefaultContent.RegulShooter, 28), S(DefaultContent.RegulShield, 20), S(DefaultContent.RegulRider, 12)));
            DefaultContent.Captives(c.Encounter("u_patrol"), 10);
            c.Add(Enc("u_west", "Блазни под старыми елями", 165, 5, 6, S(DefaultContent.Haunt, 31), S(DefaultContent.Darkling, 43), S(DefaultContent.Haunt, 28)));
            c.Add(Enc("u_raiders", "Клыкачи у брошенного лагеря", 185, 9, 5, S(DefaultContent.OrcBlade, 18), S(DefaultContent.OrcBlade, 17), S(DefaultContent.OrcBlade, 15)));
            DefaultContent.HoldOut(c.Encounter("u_west"), 6);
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
                Id = Id, Name = Names.NodeWolf, Seed = 97, HasLake = false, HasBridge = false, Gloomy = true, DeepForest = true,
                BackLabel = "Вернуться в урочище", FoesGoal = "Выгнать нечисть из урочища",
                Start = P(108, 32)
            };
            w.NodeIds.Add("wolf");

            w.Roads.Add(WorldMap.Rounded(new[] { P(108, -60), P(108, 20), P(116, 70), P(96, 116), P(132, 156), P(176, 170), P(226, 146), P(270, 156), P(302, 150), P(385, 150) }, 1));
            w.Roads.Add(WorldMap.Rounded(new[] { P(-60, 204), P(20, 204), P(66, 196), P(104, 166), P(130, 154) }, 1));
            w.Roads.Add(new[] { P(168, 166), P(178, 196), P(176, 222) });

            w.Places.Add(new PlaceDef
            {
                Id = PlaceSouth, Kind = PlaceKind.Exit, Name = "Дорога к броду",
                Position = P(108, 18), Radius = 8f, ExitFromNodeId = "wolf", NodeId = "ford",
                Description = "Лес редеет, внизу шумит вода. Там " + Names.NodeFord + "."
            });
            w.Places.Add(new PlaceDef
            {
                Id = PlaceWest, Kind = PlaceKind.Exit, Name = "Тропа на вершину",
                Position = P(18, 204), Radius = 8f, ExitFromNodeId = "wolf", NodeId = "shrine",
                Description = "Выше лес кончается и начинается снег. Там " + Names.NodeShrine + "."
            });
            w.Places.Add(new PlaceDef
            {
                Id = PlaceEast, Kind = PlaceKind.Exit, Name = "Тропа на восток",
                Position = P(302, 150), Radius = 8f, ExitFromNodeId = "wolf", NodeId = "lair",
                Description = "Ветер приносит оттуда дым и стук топоров. Кто-то рубит лес на частокол."
            });
            w.Places.Add(new PlaceDef
            {
                Id = PlaceStoneWolf, Kind = PlaceKind.Landmark, Name = "Каменный волк",
                Position = P(176, 226), Radius = 9f, FlattenRadius = 17f,
                Description = "Его поставили прежде, чем пришли люди. Волки выли у его ног каждую осень. В эту осень здесь тихо."
            });
            w.Places.Add(new PlaceDef
            {
                Id = PlaceSheWolf, Kind = PlaceKind.Talk, Name = "Старая волчица",
                Position = P(70, 150), Radius = 6f, FlattenRadius = 5f, Action = "Подойти",
                Description = "Седая, с рваным ухом. Она не ушла со стаей и не рычит, только смотрит.",
                Look = PersonLook.Wolf, Event = SheWolfTalk(),
                RepeatLine = "Волчица поднимает голову, узнаёт тебя и снова кладёт её на лапы."
            });
            w.Places.Add(new PlaceDef
            {
                Id = PlaceWinterCamp, Kind = PlaceKind.Landmark, Name = "Брошенное зимовьё",
                Position = P(240, 78), Radius = 8f, FlattenRadius = 9f,
                Description = "Котёл перевёрнут, лыжи стоят у стены. Охотники ушли пешком и быстро."
            });

            w.Foes.Add(new FoePackDef { Id = "uf_den", EncounterId = "e_wolf", NodeId = "wolf", Home = P(178, 212), Approach = P(150, 162), RoamRadius = 5f, SightRadius = 24f });
            w.Foes.Add(new FoePackDef { Id = "uf_road", EncounterId = "u_road", Home = P(112, 84), RoamRadius = 8f, SightRadius = 20f });
            w.Foes.Add(new FoePackDef { Id = "uf_roots", EncounterId = "u_roots", Home = P(250, 242), RoamRadius = 6f, SightRadius = 17f });
            w.Foes.Add(new FoePackDef { Id = "uf_patrol", EncounterId = "u_patrol", Home = P(258, 146), RoamRadius = 9f, SightRadius = 20f });
            w.Foes.Add(new FoePackDef { Id = "uf_west", EncounterId = "u_west", Home = P(74, 218), RoamRadius = 8f, SightRadius = 18f });
            w.Foes.Add(new FoePackDef { Id = "uf_raiders", EncounterId = "u_raiders", Home = P(242, 78), RoamRadius = 6f, SightRadius = 18f });

            Food(w, "ul_south", 6, P(130, 48));
            Gold(w, "ul_road", 55, P(82, 92));
            Gold(w, "ul_west", 60, P(66, 238));
            Food(w, "ul_den", 9, P(190, 234));
            Gold(w, "ul_den2", 80, P(162, 236));
            Gold(w, "ul_roots", 75, P(262, 254));
            Food(w, "ul_camp", 12, P(248, 84));
            Gold(w, "ul_camp2", 45, P(232, 68));
            AddStructures(w);
            return w;
        }

        private static void AddStructures(WorldDef w)
        {
            w.Build(StructureKind.StoneWolf, 176f, 232f, 180f, 2.4f);
            // Валуны логова полукругом
            w.Build(StructureKind.Boulder, 163f, 228f, 20f, 1.8f, 1.9f);
            w.Build(StructureKind.Boulder, 166f, 236f, 110f, 2f, 2.1f);
            w.Build(StructureKind.Boulder, 187f, 236f, 70f, 2f, 2.2f);
            w.Build(StructureKind.Boulder, 190f, 227f, 160f, 1.7f, 1.8f);

            w.Build(StructureKind.Tent, 240f, 84f, 180f, 2f);
            w.Build(StructureKind.Tent, 232f, 78f, 90f, 2f);
            w.Build(StructureKind.EmberLog, 241f, 74f, 40f, 0.9f, 0.7f);
            w.Build(StructureKind.Cart, 249f, 76f, 30f, 1.6f);

            w.Build(StructureKind.Banner, 100f, 22f, 0f, 0.3f);
            w.Build(StructureKind.Banner, 116f, 22f, 0f, 0.3f);
            w.Build(StructureKind.Banner, 22f, 196f, 0f, 0.3f);
            w.Build(StructureKind.Banner, 22f, 212f, 0f, 0.3f);
            w.Build(StructureKind.RegulBanner, 298f, 142f, 0f, 0.3f);
            w.Build(StructureKind.RegulBanner, 298f, 158f, 0f, 0.3f);
        }

        private static void Gold(WorldDef w, string id, int amount, WorldPoint p)
        {
            w.Loot.Add(new LootDef { Id = id, Kind = LootKind.Gold, Amount = amount, Position = p });
        }

        private static void Food(WorldDef w, string id, int amount, WorldPoint p)
        {
            w.Loot.Add(new LootDef { Id = id, Kind = LootKind.Provisions, Amount = amount, Position = p });
        }

        private static StoryEventDef SheWolfTalk()
        {
            var ev = new StoryEventDef { Id = "u_she_wolf_talk", Title = "Старая волчица", Trigger = EventTrigger.Manual };
            ev.Lines.Add(new EventLine(null, "Волчица лежит под вывороченным корнем. Рёбра видно сквозь шерсть. Когда ты подходишь, она не встаёт, но переводит взгляд с тебя на тропу к логову и обратно."));
            ev.Lines.Add(new EventLine(Names.Hero, "Твои ушли. А ты осталась сторожить. Знаю я одного такого."));
            var feed = new EventChoice { Text = "Оставить ей мяса (5 провизии)", ResultText = "Она ест не сразу, сначала отворачивается. Ночью над лесом поднимается один голос, и воины у костров впервые спят спокойно." };
            feed.Requirement = new Requirement { MinProvisions = 5 };
            feed.Effects.Add(new Effect(EffectType.Provisions, -5));
            feed.Effects.Add(new Effect(EffectType.Morale, 12));
            ev.Choices.Add(feed);
            var follow = new EventChoice { Text = "Посмотреть, куда она глядит", ResultText = "Под корнем у тропы лежит охотничья сумка, сухая и целая. Хозяин за ней не вернулся." };
            follow.Effects.Add(new Effect(EffectType.Gold, 70));
            follow.Effects.Add(new Effect(EffectType.HeroExperience, 30));
            ev.Choices.Add(follow);
            return ev;
        }
    }
}
