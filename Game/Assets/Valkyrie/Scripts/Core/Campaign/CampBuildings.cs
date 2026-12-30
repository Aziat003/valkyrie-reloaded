using System.Collections.Generic;
using Valkyrie.Core.World;

namespace Valkyrie.Core.Campaign
{
    /// <summary>
    /// Постройка стойбища. Она меняет правило, а не число, и ничего не стоит: цена в том, что вторую
    /// постройку этого же места уже не поставить.
    /// </summary>
    public class CampBuildingDef
    {
        public string Id, Name, Rule;
        public int Site;            // номер места, 0..2
        public readonly List<StructureDef> Look = new List<StructureDef>(); // положение от середины места

        public CampBuildingDef Add(StructureKind kind, float x, float z, float rotation, float blockRadius, float scale = 1f)
        {
            Look.Add(new StructureDef { Kind = kind, Position = new WorldPoint(x, z), Rotation = rotation, BlockRadius = blockRadius, Scale = scale });
            return this;
        }
    }

    public static class CampBuildings
    {
        public const string Healer = "healer", Drill = "drill", Circle = "circle", Watch = "watch", Stable = "stable", Memory = "memory";

        /// <summary>Сколько земель надо отбить, чтобы люди взялись за очередное место.</summary>
        public static readonly int[] NeedCleared = { 1, 3, 5 };
        public static readonly string[] SiteNames = { "За юртами", "У восточной дороги", "На северном лугу" };

        public static readonly List<CampBuildingDef> All = new List<CampBuildingDef>
        {
            new CampBuildingDef { Id = Healer, Site = 0, Name = "Дом лекарей", Rule = "После победы половина раненых сразу возвращается в строй, без золота и дороги домой. Раны героев проходят быстрее." }
                .Add(StructureKind.LogHouse, 0f, 0f, 135f, 3.4f).Add(StructureKind.Campfire, 4.2f, -3.6f, 0f, 0.9f),
            new CampBuildingDef { Id = Drill, Site = 0, Name = "Ратный двор", Rule = "Отряд становится ветеранским после двух побед, а не трёх." }
                .Add(StructureKind.Fence, -3f, 4f, 0f, 1.5f).Add(StructureKind.Fence, 0f, 4f, 0f, 1.5f).Add(StructureKind.Fence, 3f, 4f, 0f, 1.5f)
                .Add(StructureKind.Fence, -4.5f, 2.5f, 90f, 1.5f).Add(StructureKind.Fence, -4.5f, -0.5f, 90f, 1.5f)
                .Add(StructureKind.Banner, 3.6f, 2.6f, 0f, 0.3f).Add(StructureKind.HitchingPost, 0f, 0f, 90f, 0.9f),
            new CampBuildingDef { Id = Circle, Site = 1, Name = "Круг духов", Rule = "Первое заклинание в каждой битве не тратит ману." }
                .Add(StructureKind.StandingStone, 0f, 3.4f, 180f, 0.8f, 0.8f).Add(StructureKind.StandingStone, 3.2f, 1f, 252f, 0.8f, 0.7f)
                .Add(StructureKind.StandingStone, 2f, -2.8f, 324f, 0.8f, 0.75f).Add(StructureKind.StandingStone, -2f, -2.8f, 36f, 0.8f, 0.7f)
                .Add(StructureKind.StandingStone, -3.2f, 1f, 108f, 0.8f, 0.75f).Add(StructureKind.Campfire, 0f, 0f, 0f, 0.9f),
            new CampBuildingDef { Id = Watch, Site = 1, Name = "Сторожевая вышка", Rule = "Врага видно заранее: в первом раунде все ваши отряды ходят раньше чужих и на клетку дальше." }
                .Add(StructureKind.Watchtower, 0f, 0f, 60f, 2f),
            new CampBuildingDef { Id = Stable, Site = 2, Name = "Конный двор", Rule = "Отступление из битвы больше не стоит жизней: отход прикрывают конные." }
                .Add(StructureKind.HitchingPost, -2f, -2f, 0f, 0.9f).Add(StructureKind.HitchingPost, 2f, -2f, 0f, 0.9f)
                .Add(StructureKind.Fence, -3f, 3f, 0f, 1.5f).Add(StructureKind.Fence, 0f, 3f, 0f, 1.5f).Add(StructureKind.Fence, 3f, 3f, 0f, 1.5f)
                .Add(StructureKind.Fence, -4.5f, 1.5f, 90f, 1.5f).Add(StructureKind.Fence, 4.5f, 1.5f, 90f, 1.5f),
            new CampBuildingDef { Id = Memory, Site = 2, Name = "Камни памяти", Rule = "Войско не поддаётся страху и не падает духом, когда гибнут ветераны: их имена вырезаны здесь." }
                .Add(StructureKind.WhiteStone, 0f, 2f, 180f, 1f).Add(StructureKind.WhiteStone, -2.6f, 0.6f, 150f, 1f, 0.8f)
                .Add(StructureKind.WhiteStone, 2.6f, 0.6f, 210f, 1f, 0.8f).Add(StructureKind.Campfire, 0f, -1.6f, 0f, 0.9f)
        };

        public static CampBuildingDef Find(string id) { return All.Find(b => b.Id == id); }
    }
}
