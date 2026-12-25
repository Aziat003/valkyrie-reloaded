using System.Collections.Generic;
using UnityEngine;

namespace Valkyrie.Game.UI
{
    /// <summary>
    /// Портреты героев из Assets/Valkyrie/Resources/Champions. Имя файла: id + "_m" или "_f".
    /// Сначала ищем портрет звания (rank_slasher_f), затем общий портрет героя (champion_warrior_f).
    /// Нет ни одного: рисуем заглушку с первой буквой имени.
    /// </summary>
    public static class ChampionPortraits
    {
        private static readonly Dictionary<string, Texture2D> Cache = new Dictionary<string, Texture2D>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() { Cache.Clear(); }

        public static void Draw(Rect r, string championId, string rankId, bool female, string name)
        {
            string suffix = female ? "_f" : "_m";
            Texture2D tex = Load(rankId + suffix) ?? Load(championId + suffix);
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

        private static Texture2D Load(string file)
        {
            Texture2D tex;
            if (!Cache.TryGetValue(file, out tex))
            {
                tex = Resources.Load<Texture2D>("Champions/" + file);
                Cache[file] = tex;
            }
            return tex != null ? tex : null; // «пустой» объект Unity превращаем в настоящий null для ??
        }
    }
}
