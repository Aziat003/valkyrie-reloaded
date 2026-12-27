using System.Collections.Generic;
using Valkyrie.Core.Campaign;
using Valkyrie.Core.Content;
using Valkyrie.Core.Data;

namespace Valkyrie.Core.World
{
    /// <summary>Что делать дальше по сюжету и, если это в текущей земле, куда идти.</summary>
    public class StoryGoal
    {
        public string Text;
        public string NodeId;      // точка карты региона
        public string PlaceId;     // место в открытом мире, если цель не вся точка
        public WorldPoint? Target; // куда вести игрока в текущей земле

        /// <summary>Главная цель или null, когда сюжет пройден.</summary>
        public static StoryGoal Current(GameSession s)
        {
            if (s.HeroIsUnarmed) return new StoryGoal { Text = "Подойти к камням у воды", NodeId = "camp", PlaceId = UntalWorld.PlaceGrave };
            if (s.HasFlag(StoryContent.FlagShoreStart) && !s.EventSeen(StoryContent.Welcome)) return At("camp", "Подняться к трём кострам");
            if (!Cleared(s, "shore")) return At("shore", "Прогнать мракунов с берега");
            if (!Cleared(s, "ravine"))
            {
                if (!Cleared(s, "hollow")) return At("hollow", "Найти след колонны: " + Names.NodeHollow);
                if (!Cleared(s, "burnt")) return At("burnt", "Расспросить о враге: " + Names.NodeBurnt);
                if (!Cleared(s, "ford")) return At("ford", "Выбить заставу Регулов: " + Names.NodeFord);
                return At("ravine", "Отбить пленных: " + Names.NodeRavine);
            }
            if (!s.EventSeen(StoryContent.MentorLesson)) return At("camp", "Поговорить с Балтией в стойбище");
            if (!s.HasFlag(DefaultContent.FlagLairKnown))
                return s.ClearedBattles < 4 ? At("ford", "Выбить заставу Регулов: " + Names.NodeFord) : At("camp", "Узнать у старейшины, где лагерь Регулов");
            return Cleared(s, "lair") ? null : At("lair", "Разбить лагерь Регулов");
        }

        /// <summary>Побочная цель или null.</summary>
        public static StoryGoal Side(GameSession s)
        {
            if (s.EventSeen(StoryContent.AvayaLeft) && !s.EventSeen(StoryContent.Ribbon))
                return new StoryGoal { Text = "Поискать след Аваи: " + Names.NodeHollow, NodeId = "hollow", PlaceId = HollowWorld.PlaceRibbon };
            if (s.EventSeen(StoryContent.Ribbon) && !s.EventSeen("avaya_ribbon_home")) return At("camp", "Отнести ленту шаманке");
            return null;
        }

        private static StoryGoal At(string node, string text) { return new StoryGoal { Text = text, NodeId = node }; }

        private static bool Cleared(GameSession s, string node) { return s.NodeState(node).Cleared; }

        /// <summary>Найти цель в этой земле: само место, стая на точке карты или дорога, которая ведёт туда короче всего.</summary>
        public StoryGoal Locate(GameSession s, WorldDef def)
        {
            Target = null;
            if (def.NodeIds.Contains(NodeId))
            {
                foreach (PlaceDef p in def.Places)
                    if (PlaceId != null ? p.Id == PlaceId : p.Kind == PlaceKind.Camp && p.NodeId == NodeId) Target = p.Position;
                if (Target == null)
                    foreach (FoePackDef f in def.Foes) if (f.NodeId == NodeId) Target = f.Home;
                return this;
            }
            int best = int.MaxValue;
            foreach (PlaceDef p in def.Places)
            {
                if (p.Kind != PlaceKind.Exit) continue;
                int steps = Steps(s, p.NodeId, NodeId);
                if (steps < best) { best = steps; Target = p.Position; }
            }
            return this;
        }

        private static int Steps(GameSession s, string from, string to)
        {
            var far = new Dictionary<string, int> { { from, 0 } };
            var queue = new Queue<string>();
            queue.Enqueue(from);
            while (queue.Count > 0)
            {
                string at = queue.Dequeue();
                if (at == to) return far[at];
                foreach (MapNodeDef n in s.Neighbors(at))
                    if (!far.ContainsKey(n.Id)) { far[n.Id] = far[at] + 1; queue.Enqueue(n.Id); }
            }
            return int.MaxValue;
        }
    }
}
