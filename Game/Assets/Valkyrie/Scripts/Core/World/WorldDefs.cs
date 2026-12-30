using System;
using System.Collections.Generic;
using Valkyrie.Core.Data;

namespace Valkyrie.Core.World
{
    /// <summary>Точка на земле. X — на восток, Z — на север, в метрах.</summary>
    [Serializable]
    public struct WorldPoint
    {
        public float X;
        public float Z;

        public WorldPoint(float x, float z) { X = x; Z = z; }

        public float DistanceTo(WorldPoint o)
        {
            float dx = X - o.X, dz = Z - o.Z;
            return (float)Math.Sqrt(dx * dx + dz * dz);
        }

        public override string ToString() { return "(" + X.ToString("0.0") + "; " + Z.ToString("0.0") + ")"; }
    }

    public enum PlaceKind
    {
        Camp,       // стойбище: открывает экран поселения
        Talk,       // человек, с которым можно поговорить
        Spring,     // целебный ключ: раз в несколько дней поднимает раненых
        Stones,     // камни силы: один раз восстанавливают ману и мораль
        Landmark,   // просто примечательное место
        Exit,       // дорога в соседнюю точку карты региона
        Shrine      // место силы духа-хозяина: подношение или вызов
    }

    /// <summary>Место в открытом мире, к которому можно подойти.</summary>
    public class PlaceDef
    {
        public string Id;
        public string Name;
        public string Description;   // показывается, когда место найдено
        public PlaceKind Kind;
        public WorldPoint Position;
        public float Radius = 8f;        // на каком расстоянии можно взаимодействовать
        public float FlattenRadius;      // 0 — землю не ровняем
        public string NodeId;            // Camp: точка карты; Exit: куда ведёт дорога
        public string ExitFromNodeId;    // Exit: от какой точки карты идёт дорога
        public StoryEventDef Event;      // Talk: разговор
        public string RepeatLine;        // Talk: что говорит потом
        public string EarlyLine;         // Talk: что видно, пока условие разговора не выполнено
        public string Action;            // Talk: подпись кнопки; пусто — «Поговорить»
        public PersonLook Look;          // кто стоит у места разговора
        public bool NoPerson;            // Talk: здесь никто не стоит, осматривают само место
    }

    /// <summary>Вражеская стая, которая бродит по миру. Столкновение начинает бой на гексах.</summary>
    public class FoePackDef
    {
        public string Id;
        public string EncounterId;
        public string NodeId;            // если стая стоит на точке карты региона
        public WorldPoint Home;
        public WorldPoint? Approach;     // где появляется герой, придя к стае по карте региона
        public float RoamRadius = 10f;
        public int Captives;             // сколько пленных ведут с собой: видны, пока стая не разбита
        public float SightRadius = 24f;  // с какого расстояния замечает героя
        public float LeashRadius = 45f;  // дальше от дома не гонится
    }

    public enum LootKind { Gold, Provisions }

    public class LootDef
    {
        public string Id;
        public LootKind Kind;
        public int Amount;
        public WorldPoint Position;
    }

    /// <summary>Травы, которые герой собирает пешком.</summary>
    public enum HerbKind
    {
        Skyleaf,  // настой маны
        Redroot,  // мазь для раненых, отвар
        Honeycup  // провизия, отвар
    }

    public struct HerbSpot
    {
        public HerbKind Kind;
        public WorldPoint Position;
    }

    /// <summary>
    /// Когда сорвана трава на месте с номером Index. Через несколько дней вырастает снова.
    /// World — id локации, пустая строка в старых сохранениях означает берег Ун-Таля.
    /// </summary>
    [Serializable]
    public class HerbPick
    {
        public string World = "";
        public int Index;
        public int Day;
    }

    /// <summary>День, когда бродячую стаю разбили в последний раз.</summary>
    [Serializable]
    public class FoeRest
    {
        public string Id = "";
        public int Day;
    }

    public enum PropKind { Larch, Birch, Bush, Rock, DeadTree, CharredTree }

    /// <summary>Дерево, камень или куст. BlockRadius больше нуля — сквозь него не пройти.</summary>
    public struct Prop
    {
        public PropKind Kind;
        public WorldPoint Position;
        public float Scale;
        public float Rotation; // градусы
        public float BlockRadius;
    }

    public enum StructureKind { Yurt, Campfire, Banner, StandingStone, Mound, Pier, Boat, Cart, Monolith, BurntYurt, Grave, EmberLog, Tent, Palisade, RegulBanner, WhiteStone, CagedCart, Cage, Cairn, StoneWolf, Boulder, Fence, LogHouse, Watchtower, HitchingPost }

    /// <summary>Постройка или сооружение. Модель выбирает Unity-слой, проходимость считает WorldMap.</summary>
    public class StructureDef
    {
        public StructureKind Kind;
        public WorldPoint Position;
        public float Rotation;     // градусы, 0 — лицом на север
        public float Scale = 1f;
        public float BlockRadius;  // 0 — не мешает ходить
    }

    public enum PersonLook { Fisher, Captive, Hunter, Wolf }

    /// <summary>Невидимое препятствие: стенка большой постройки, которую не описать одним кругом.</summary>
    public struct BlockDef
    {
        public WorldPoint Position;
        public float Radius;

        public BlockDef(float x, float z, float radius) { Position = new WorldPoint(x, z); Radius = radius; }
    }

    /// <summary>Описание локации: места, стаи, находки, дороги, река. Рельеф строит WorldMap.</summary>
    public class WorldDef
    {
        public string Id;
        public string Name;
        public float Size = 320f;        // играбельный квадрат от 0 до Size
        public uint Seed = 7;
        public WorldPoint Start;         // где появляется герой, если неизвестно, откуда он пришёл
        public WorldPoint? OpeningView;  // что должно быть видно с этого места: на линии взгляда деревья не растут
        public WorldPoint? Opening;      // где начинается новая партия; пусто — там же, где Start
        public string BackLabel;         // кнопка возврата с карты региона
        public string FoesGoal;          // цель «победить все стаи»
        public bool HasLake = true;      // южнее линии берега озеро; иначе горы со всех сторон
        public bool Gloomy;              // тёмный камень и густая мгла
        public bool Snowy;               // снег на высоких местах
        public bool DeepForest;          // глухой лес почти без полян
        public WorldPoint? Peak;         // вершина посреди земли: пологий подъём со всех сторон
        public float PeakHeight, PeakRadius;
        public bool Burnt;               // лес выгорел: обугленные стволы, зола, дым
        /// <summary>Где на гари уцелел живой лес.</summary>
        public readonly List<WorldPoint> LivingTrees = new List<WorldPoint>();
        /// <summary>Дно долин. Если задано, земля вокруг поднимается крутыми склонами.</summary>
        public readonly List<WorldPoint[]> Valleys = new List<WorldPoint[]>();
        public readonly List<string> NodeIds = new List<string>(); // точки карты региона внутри локации
        public readonly List<PlaceDef> Places = new List<PlaceDef>();
        public readonly List<FoePackDef> Foes = new List<FoePackDef>();
        public readonly List<LootDef> Loot = new List<LootDef>();
        public readonly List<StructureDef> Structures = new List<StructureDef>();
        public readonly List<BlockDef> Sites = new List<BlockDef>(); // места под будущие постройки: деревья там не растут
        public readonly List<BlockDef> Blocks = new List<BlockDef>();
        public readonly List<WorldPoint[]> Roads = new List<WorldPoint[]>();
        public WorldPoint[] River;
        public float RiverBed = 3.5f;    // полуширина самого глубокого места
        public float RiverBank = 24f;    // на таком расстоянии от русла берег уже обычный
        public bool HasBridge = true;
        public WorldPoint Bridge;        // мост идёт с запада на восток
        public WorldPoint Ford;
        public WorldPoint[] FordLine;    // брод через широкую реку: мелко вдоль всей линии
        public WorldPoint Island;
        public WorldPoint Pier;          // начало настила у берега, тянется на юг

        public void Build(StructureKind kind, float x, float z, float rotation, float blockRadius, float scale = 1f)
        {
            Structures.Add(new StructureDef { Kind = kind, Position = new WorldPoint(x, z), Rotation = rotation, BlockRadius = blockRadius, Scale = scale });
        }

        /// <summary>Стойбище этой локации или null.</summary>
        public PlaceDef Camp { get { return Places.Find(p => p.Kind == PlaceKind.Camp); } }

        /// <summary>Дорога из точки карты fromNode в точку toNode или null.</summary>
        public PlaceDef Exit(string fromNode, string toNode)
        {
            return Places.Find(p => p.Kind == PlaceKind.Exit && p.ExitFromNodeId == fromNode && p.NodeId == toNode);
        }

        public PlaceDef Place(string id)
        {
            foreach (PlaceDef p in Places) if (p.Id == id) return p;
            throw new KeyNotFoundException("Нет места с id '" + id + "'");
        }

        public FoePackDef Foe(string id)
        {
            foreach (FoePackDef f in Foes) if (f.Id == id) return f;
            throw new KeyNotFoundException("Нет стаи с id '" + id + "'");
        }
    }

    /// <summary>Что игрок уже сделал в открытом мире. Сохраняется вместе с партией.</summary>
    [Serializable]
    public class WorldState
    {
        public bool Placed;       // позиция героя уже задана
        public string WorldId = ""; // в какой локации; в старых сохранениях пусто, это берег Ун-Таля
        public float HeroX;
        public float HeroZ;
        public List<string> Found = new List<string>();        // найденные места
        public List<string> Collected = new List<string>();    // подобранные находки
        public List<string> DefeatedFoes = new List<string>(); // побеждённые стаи
        public List<FoeRest> FoeRests = new List<FoeRest>();   // когда их разбили: со временем приходят новые
        public bool StonesUsed;
        public int SpringReadyDay; // с какого дня целебный ключ снова помогает
        public bool Mounted;      // герой в седле
        public bool HorsePlaced;
        public float HorseX;
        public float HorseZ;
        public List<HerbPick> Herbs = new List<HerbPick>();
    }
}
