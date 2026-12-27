using System.Collections.Generic;
using UnityEngine;
using Valkyrie.Core.Content;
using Valkyrie.Core.Data;

namespace Valkyrie.Game.UI
{
    /// <summary>
    /// Портреты героев из Assets/Valkyrie/Resources/Champions. Имя файла: id + "_m" или "_f".
    /// Порядок поиска: портрет звания (rank_slasher_f), предыдущего звания на том же пути, общий портрет героя
    /// (champion_warrior_f), любой портрет из дерева этого героя. Нет ни одного: рисуем заглушку с первой буквой имени.
    /// </summary>
    public static class ChampionPortraits
    {
        private static readonly Dictionary<string, Texture2D> Cache = new Dictionary<string, Texture2D>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { Cache.Clear(); }

        public static void Draw(Rect r, GameContent content, ChampionDef def, string rankId, bool female)
        {
            Paint(r, Find(content, def, rankId, female ? "_f" : "_m"), def.Name.For(female));
        }

        /// <summary>Портрет предводительницы: файл hero_f.</summary>
        public static void DrawHero(Rect r, string name) { Paint(r, Load("hero_f"), name); }

        private static void Paint(Rect r, Texture2D tex, string name)
        {
            if (tex == null)
            {
                Ui.Fill(r, new Color(0.24f, 0.26f, 0.32f));
                GUI.Label(r, Ui.Colored(name.Substring(0, 1), Ui.Accent), r.height > 150 ? Ui.Title : Ui.Center);
                return;
            }
            // Заполняем рамку без искажений; лишнее срезаем снизу или поровну с боков, чтобы не терять лицо
            float frame = r.width / r.height;
            float image = tex.width / (float)tex.height;
            Rect uv = image > frame
                ? new Rect((1f - frame / image) / 2f, 0f, frame / image, 1f)
                : new Rect(0f, 1f - image / frame, 1f, image / frame);
            GUI.DrawTextureWithTexCoords(r, tex, uv);
        }

        private static Texture2D Find(GameContent content, ChampionDef def, string rankId, string suffix)
        {
            Texture2D tex = Load(rankId + suffix);
            if (tex != null) return tex;
            List<string> firstRanks = content.Rank(def.RootRankId).Next;
            foreach (string id in firstRanks)
                if (content.Rank(id).Next.Contains(rankId) && (tex = Load(id + suffix)) != null) return tex;
            tex = Load(def.Id + suffix);
            if (tex != null) return tex;
            foreach (string id in firstRanks)
                if ((tex = Load(id + suffix)) != null) return tex;
            return null;
        }

        private static Texture2D Load(string file)
        {
            Texture2D tex;
            if (!Cache.TryGetValue(file, out tex))
            {
                tex = Resources.Load<Texture2D>("Champions/" + file);
                Cache[file] = tex;
            }
            return tex;
        }
    }
}
