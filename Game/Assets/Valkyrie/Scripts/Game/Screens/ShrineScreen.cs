using UnityEngine;
using Valkyrie.Core.Campaign;
using Valkyrie.Core.Content;
using Valkyrie.Game.UI;

namespace Valkyrie.Game.Screens
{
    /// <summary>Место силы духа-хозяина: подношение или вызов.</summary>
    public class ShrineScreen
    {
        public void Draw(GameRoot root)
        {
            GameSession s = root.Session;
            CommonPanels.TopBar(root);
            var r = new Rect(Ui.Width / 2 - 520, CommonPanels.TopBarHeight + 60, 1040, 560);
            Ui.PanelBox(r);
            GUI.Label(new Rect(r.x + 24, r.y + 16, r.width - 48, 40), Names.NodeShrine, Ui.Header);

            string text = "Груда камней, перевязанных выцветшими лентами. Ветер здесь стихает. " + Names.SpiritMaster +
                          " смотрит на вашу армию.\n\n";
            if (s.HasFlag(s.Settings.BlessingFlag)) text += Ui.Colored("Дух принял ваше подношение. В его землях воины стоят крепче.", Ui.Good) + "\n";
            if (s.HasFlag(s.Settings.SpiritAngryFlag)) text += Ui.Colored("Дух помнит ваш вызов и поражение. Подношений он больше не примет.", Ui.Bad) + "\n";
            if (s.SpiritDefeated) text += Ui.Colored("Вы победили хозяина. Его дар с вами, спор решён: ни подношений, ни новых вызовов.", Ui.Accent) + "\n";
            if (!s.SpiritDefeated) text += "\nПодношение: −" + s.Settings.OfferingProvisions + " провизии, мораль +" + s.Settings.MoraleOffering +
                    ", +" + s.Settings.BlessingDefense + " к защите во всех боях в землях духа.\n" +
                    "Вызов: тяжёлый бой с хозяином и его каменными стражами. Победа даёт редкий дар (лидерство и мана). Поражение почти всегда стоит армии.";
            GUI.Label(new Rect(r.x + 24, r.y + 64, r.width - 48, 300), text, Ui.Body);

            float y = r.yMax - 150;
            if (Ui.Btn(new Rect(r.x + 24, y, 480, 56), "Сделать подношение", s.CanMakeOffering, Ui.BigButton))
            {
                string msg;
                s.MakeOffering(out msg);
                root.Toast(msg);
                root.Save();
            }
            if (Ui.Btn(new Rect(r.xMax - 504, y, 480, 56), "Бросить вызов хозяину", s.CanChallengeSpirit && s.CanFight, Ui.BigButton))
                root.StartBattle(GameSession.SpiritEncounterId);
            if (s.CanChallengeSpirit && root.Screen == ScreenId.Shrine && SkirmishScreen.AloneButton(root, new Rect(r.xMax - 504, r.yMax - 76, 480, 52), GameSession.SpiritEncounterId))
            {
                root.StartSkirmish(GameSession.SpiritEncounterId);
                return;
            }
            if (Ui.Btn(new Rect(r.x + 24, r.yMax - 76, 480, 52), "Отойти от камней")) root.OpenMap();
        }
    }
}
