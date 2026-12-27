using System.Collections.Generic;
using Valkyrie.Core.World;

namespace Valkyrie.Core.Content
{
    /// <summary>
    /// Какие земли региона сделаны открытым миром. Остальные точки пока живут на карте с точками.
    /// Новая земля: файл с описанием, как HollowWorld, и строка здесь.
    /// </summary>
    public static class WorldCatalog
    {
        public static List<WorldDef> CreateAll()
        {
            return new List<WorldDef> { UntalWorld.Create(), HollowWorld.Create(), BurntWorld.Create(), FordWorld.Create(), RavineWorld.Create(), LairWorld.Create(), ShrineWorld.Create(), WolfWorld.Create() };
        }
    }
}
