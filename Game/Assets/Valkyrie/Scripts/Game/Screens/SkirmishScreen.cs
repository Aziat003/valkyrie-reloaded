using System.Collections.Generic;
using UnityEngine;
using Valkyrie.Core.Campaign;
using Valkyrie.Core.Content;
using Valkyrie.Core.Crafting;
using Valkyrie.Core.Data;
using Valkyrie.Core.Skirmish;
using Valkyrie.Game.Skirmishes;
using Valkyrie.Game.UI;

namespace Valkyrie.Game.Screens
{
    /// <summary>Интерфейс личного боя: здоровье, выносливость, мана, остаток врагов, подсказки и итог.</summary>
    public class SkirmishScreen
    {
        private static readonly Color HealthColor = new Color(0.78f, 0.24f, 0.20f);
        private static readonly Color StaminaColor = new Color(0.86f, 0.72f, 0.30f);
        private static readonly Color ManaColor = new Color(0.32f, 0.60f, 0.90f);

        public void Draw(GameRoot root)
        {
            Skirmish k = root.CurrentSkirmish;
            SkirmishView view = root.SkirmishView;
            if (k == null) return;

            foreach (KeyValuePair<Vector3, float> f in view.FoeHealth())
            {
                Vector2 g;
                if (view.ToGui(f.Key, out g)) Bar(new Rect(g.x - 34, g.y - 4, 68, 7), f.Value, Ui.EnemyColor, null);
            }
            if (k.Outcome == SkirmishOutcome.InProgress) DrawCues(view);
            DrawNumbers(view);
            DrawHurtEdges(view);
            DrawHero(root, k, view.TiredFlash);
            DrawFoes(root, k);

            if (k.Outcome != SkirmishOutcome.InProgress)
            {
                if (view.EndShown) DrawResult(root, k);
                return;
            }
            if (view.Paused) { DrawPause(root, k, view); return; }

            if (k.EdgeCloseness > 0.8f)
            {
                var warn = new Rect(Ui.Width / 2 - 330, 130, 660, 46);
                Ui.Fill(warn, new Color(0, 0, 0, 0.7f));
                GUI.Label(warn, Ui.Colored("За вешками вы отойдёте к своей армии", Ui.Accent), Ui.Center);
            }
            DrawHeld(k, view);
            string help = (k.HasShot ? "ЛКМ — выстрел" : "ЛКМ — удар") + " · ПКМ — блок · Пробел — уклонение" + (HasWave(k) ? " · Q — волна силы" : "") + (k.Potions > 0 ? " · E — отвар" : "") +
                          (view.Weapons.Count > 1 ? " · 1–" + Mathf.Min(9, view.Weapons.Count) + " — оружие" : "") + " · Shift — бег · Esc — пауза";
            float width = Ui.Small.CalcSize(new GUIContent(help)).x + 24f;
            var r = new Rect(Ui.Width / 2 - width / 2, Ui.Height - 34, width, 26);
            Ui.Fill(r, new Color(0.05f, 0.06f, 0.08f, 0.6f));
            GUI.Label(r, help, new GUIStyle(Ui.SmallCenter) { wordWrap = false });
        }

        private static bool HasWave(Skirmish k) { return k.MaxMana >= k.WaveCost; }

        /// <summary>Оружие с номерами клавиш, взятое выделено.</summary>
        private static void DrawHeld(Skirmish k, SkirmishView view)
        {
            DrawSupplies(k, Ui.Height - 64 - (view.Weapons.Count < 2 ? 0 : view.Weapons.Count * 28));
            if (view.Weapons.Count < 2) return;
            float y = Ui.Height - 60 - view.Weapons.Count * 28;
            for (int i = 0; i < view.Weapons.Count; i++)
            {
                bool held = view.HeldWeapon.Kind == view.Weapons[i].Kind;
                var r = new Rect(Ui.Width - 236, y + i * 28, 212, 26);
                Ui.Fill(r, new Color(0.05f, 0.06f, 0.08f, held ? 0.85f : 0.5f));
                GUI.Label(new Rect(r.x + 10, r.y + 2, r.width - 12, 24), (i + 1) + "  " + (held ? Ui.Colored(view.Weapons[i].Name, Ui.Accent) : view.Weapons[i].Name), Ui.Small);
            }
        }

        /// <summary>Отвары и стрелы над списком оружия.</summary>
        private static void DrawSupplies(Skirmish k, float bottom)
        {
            var r = new Rect(Ui.Width - 236, bottom - 32, 212, 30);
            Ui.Fill(r, new Color(0.05f, 0.06f, 0.08f, 0.6f));
            string arrows = Ui.Colored(Mathf.Max(0, k.ArrowsLeft).ToString(), k.ArrowsLeft == 0 && k.Style.Kind == WeaponKind.Bow ? Ui.Bad : Color.white);
            GUI.Label(new Rect(r.x + 10, r.y + 4, r.width - 12, 24), "Стрелы: " + arrows + "     Отвар [E]: " + Ui.Colored(k.Potions.ToString(), Color.white), Ui.Small);
        }

        private static string FighterName(GameRoot root, string championId)
        {
            Valkyrie.Core.Campaign.ChampionState ch = string.IsNullOrEmpty(championId) ? null : root.Session.FindChampion(championId);
            return ch != null ? root.Session.ChampionTitle(ch) : root.Session.State.Hero.Name + ", ур. " + root.Session.State.Hero.Level;
        }

        private static Texture2D _edges;

        private static void Bar(Rect r, float share, Color color, string text)
        {
            Ui.Fill(new Rect(r.x - 2, r.y - 2, r.width + 4, r.height + 4), new Color(0, 0, 0, 0.75f));
            Ui.Fill(new Rect(r.x, r.y, r.width * Mathf.Clamp01(share), r.height), color);
            if (text != null) GUI.Label(r, text, new GUIStyle(Ui.SmallCenter) { normal = { textColor = Color.white } });
        }

        private static void DrawHero(GameRoot root, Skirmish k, float tired)
        {
            float x = 28, y = Ui.Height - 142;
            var panel = new Rect(x - 12, y - 42, 384, 136);
            Ui.Fill(panel, new Color(0.05f, 0.06f, 0.08f, 0.6f));
            GUI.Label(new Rect(x, y - 38, 360, 30), "<b>" + FighterName(root, k.ChampionId) + "</b>", Ui.Label);
            Bar(new Rect(x, y, 360, 24), k.HeroHealth / k.HeroMaxHealth, HealthColor, Mathf.CeilToInt(k.HeroHealth) + " / " + Mathf.CeilToInt(k.HeroMaxHealth));
            Bar(new Rect(x, y + 32, 360, 12), k.HeroStamina / Skirmish.MaxStamina, StaminaColor, null);
            if (tired > 0f) // нажатие не прошло из-за усталости
            {
                Ui.Fill(new Rect(x - 2, y + 30, 364, 16), new Color(0.9f, 0.2f, 0.12f, tired * 0.8f));
                GUI.Label(new Rect(x, y + 25, 360, 26), "Нет сил", new GUIStyle(Ui.SmallCenter) { normal = { textColor = new Color(1f, 1f, 1f, tired) } });
            }
            int max = k.MaxMana;
            if (HasWave(k)) Bar(new Rect(x, y + 52, 360, 20), k.Mana / (float)Mathf.Max(1, max), ManaColor, "Мана " + k.Mana + " / " + max + "   волна [Q]: " + k.WaveCost);
        }

        private static void DrawFoes(GameRoot root, Skirmish k)
        {
            var r = new Rect(Ui.Width / 2 - 260, 18, 520, 66);
            Ui.Fill(r, new Color(0.05f, 0.06f, 0.08f, 0.6f));
            GUI.Label(new Rect(r.x, r.y + 4, r.width, 28), root.Session.Content.Encounter(k.EncounterId).Name + ": осталось " + k.FoesLeft + " из " + k.VanguardSize, Ui.Center);
            Bar(new Rect(r.x + 20, r.y + 40, r.width - 40, 12), k.FoesHealthLeft, Ui.EnemyColor, null);
        }

        /// <summary>Знак над замахнувшимся и над открытым врагом. Кто замахнулся за спиной или вне кадра, на того показывает стрелка вокруг героя.</summary>
        private static void DrawCues(SkirmishView view)
        {
            foreach (SkirmishView.Cue c in view.Cues())
            {
                Color color = !c.Strikes || c.Now ? SkirmishModels.Gold : SkirmishModels.Danger;
                Vector2 g;
                bool seen = view.ToGui(c.Head, out g) && g.x > 20f && g.x < Ui.Width - 20f && g.y > 90f && g.y < Ui.Height - 40f;
                if (Mathf.Abs(c.Turn) > 115f) seen = false; // враг за спиной, между камерой и героем: знак над ним висел бы над самим героем
                if (seen)
                {
                    string text = !c.Strikes ? "Открыт" : c.Now ? GameSettings.Tips ? "ПКМ" : "!" : "!";
                    var style = new GUIStyle(Ui.Center) { fontSize = c.Strikes ? 32 : 22, fontStyle = FontStyle.Bold, wordWrap = false };
                    var r = new Rect(g.x - 80f, g.y - 40f, 160f, 40f);
                    style.normal.textColor = new Color(0f, 0f, 0f, 0.85f);
                    GUI.Label(new Rect(r.x + 2f, r.y + 2f, r.width, r.height), text, style);
                    style.normal.textColor = color;
                    GUI.Label(r, text, style);
                }
                else if (c.Strikes)
                {
                    Matrix4x4 old = GUI.matrix;
                    GUI.matrix = old * Matrix4x4.TRS(new Vector3(Ui.Width / 2f, Ui.Height / 2f, 0f), Quaternion.Euler(0f, 0f, c.Turn), Vector3.one);
                    for (int i = 0; i < 5; i++) Ui.Fill(new Rect(-55f + i * 11f, -300f - i * 7f, 110f - i * 22f, 7f), color); // остриём наружу
                    GUI.matrix = old;
                }
            }
        }

        private static void DrawNumbers(SkirmishView view)
        {
            foreach (SkirmishView.FloatingText t in view.Texts)
            {
                Vector2 g;
                if (!view.ToGui(t.Position + Vector3.up * t.Age * 0.6f, out g)) continue;
                Color c = t.Color;
                c.a = Mathf.Clamp01((0.9f - t.Age) * 3f);
                var style = new GUIStyle(Ui.Center) { fontSize = t.Big ? 30 : 22, fontStyle = FontStyle.Bold, wordWrap = false };
                var r = new Rect(g.x - 100, g.y - 20, 200, 40);
                style.normal.textColor = new Color(0, 0, 0, c.a * 0.8f);
                GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), t.Text, style);
                style.normal.textColor = c;
                GUI.Label(r, t.Text, style);
            }
        }

        /// <summary>Красные края экрана после пропущенного удара и при малом здоровье.</summary>
        private static void DrawHurtEdges(SkirmishView view)
        {
            float a = view.HurtFlash;
            if (a <= 0.01f) return;
            if (_edges == null)
            {
                const int n = 64;
                _edges = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float dx = Mathf.Abs((x + 0.5f) / n * 2f - 1f), dy = Mathf.Abs((y + 0.5f) / n * 2f - 1f);
                        float d = Mathf.Pow(Mathf.Pow(dx, 4f) + Mathf.Pow(dy, 4f), 0.25f);
                        _edges.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, (d - 0.72f) / 0.4f)));
                    }
                _edges.Apply();
            }
            Color old = GUI.color;
            GUI.color = new Color(0.7f, 0.05f, 0.03f, a * 0.65f);
            GUI.DrawTexture(new Rect(0, 0, Ui.Width, Ui.Height), _edges);
            GUI.color = old;
        }

        private static Rect Window(float width, float height, string title)
        {
            Ui.Fill(new Rect(0, 0, Ui.Width, Ui.Height), new Color(0, 0, 0, 0.35f));
            var r = new Rect(Ui.Width / 2 - width / 2, Ui.Height / 2 - height / 2, width, height);
            Ui.PanelBox(r);
            GUI.Label(new Rect(r.x + 20, r.y + 14, r.width - 40, 42), title, new GUIStyle(Ui.Header) { alignment = TextAnchor.MiddleCenter });
            return r;
        }

        private static void DrawPause(GameRoot root, Skirmish k, SkirmishView view)
        {
            bool choice = !view.Started && view.Weapons.Count > 1;
            if (choice) ChooseWeapon(view);
            Rect r = Window(choice ? (view.Weapons.Count > 4 ? 1240 : 1080) : 800, choice ? 632 : 486, view.Started ? "Пауза" : FighterName(root, k.ChampionId) + " против передового отряда");
            SkirmishSettings s = k.Settings;
            string text =
                "Навстречу выйдут " + Ui.Colored(k.VanguardSize.ToString(), Ui.Bad) + " врагов. Кого сразите, тот не выйдет на битву.\n\n" +
                Ui.Colored("WASD", Ui.Accent) + " — двигаться, " + Ui.Colored("мышь", Ui.Accent) + " — смотреть, " + Ui.Colored("Shift", Ui.Accent) + " — бежать\n" +
                Ui.Colored("Левая кнопка", Ui.Accent) + (k.Style.IsRanged ? " — выстрел туда, куда смотрит камера; третий подряд самый сильный\n" : " — удар, третий подряд самый сильный\n") +
                (view.Weapons.Count > 1 ? Ui.Colored("Цифры", Ui.Accent) + " — сменить оружие, хоть посреди боя\n" : "") +
                (k.Potions > 0 ? Ui.Colored("E", Ui.Accent) + " — выпить отвар: возвращает " + k.PotionHealPercent + "% здоровья\n" : "") +
                Ui.Colored("Правая кнопка", Ui.Accent) + " — блок; поднятый в последний миг отбивает удар и открывает врага\n" +
                Ui.Colored("Пробел", Ui.Accent) + " — уклонение" + (HasWave(k) ? ", " + Ui.Colored("Q", Ui.Accent) + " — волна силы за " + k.WaveCost + " маны" : "") + "\n\n" +
                "Красная дуга под врагом растёт — он замахнулся. " + Ui.Colored("Стала золотой — жмите блок.", Ui.Accent) + " Уйти к армии можно за край с вешками.\n" +
                Ui.Colored(k.ChampionId != "" ? "Если герой упадёт: лечение в стойбище, мораль " + s.MoraleFallen + "." : "Если упадёте: рана на " + s.InjuryDays + " дн., мораль " + s.MoraleFallen + ", без заклинаний в битве, враг ободрён.", Ui.Bad);
            GUI.Label(new Rect(r.x + 36, r.y + 66, r.width - 72, 326), text, Ui.Body);
            if (choice) DrawChoice(root, view, new Rect(r.x + 36, r.y + 364, r.width - 72, 170));
            bool enter = Event.current.type == EventType.KeyDown && (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter);
            if (Ui.Btn(new Rect(r.x + r.width / 2 - 170, r.yMax - 76, 340, 54), view.Started ? "Продолжить" : "К бою", true, Ui.BigButton) || enter)
            {
                if (enter) Event.current.Use();
                view.Resume();
            }
        }

        /// <summary>Цифры перед боем берут оружие сразу.</summary>
        private static void ChooseWeapon(SkirmishView view)
        {
            Event e = Event.current;
            if (e.type != EventType.KeyDown) return;
            int i = e.keyCode >= KeyCode.Alpha1 && e.keyCode <= KeyCode.Alpha9 ? e.keyCode - KeyCode.Alpha1
                  : e.keyCode >= KeyCode.Keypad1 && e.keyCode <= KeyCode.Keypad9 ? e.keyCode - KeyCode.Keypad1 : -1;
            if (i < 0 || i >= view.Weapons.Count) return;
            e.Use();
            view.WantWeapon(i);
        }

        private static void DrawChoice(GameRoot root, SkirmishView view, Rect r)
        {
            List<WeaponDef> list = view.Weapons;
            GUI.Label(new Rect(r.x, r.y, r.width, 26), "С чем выйти:", Ui.Label);
            float gap = 12f, w = (r.width - gap * (list.Count - 1)) / list.Count;
            for (int i = 0; i < list.Count; i++)
            {
                WeaponDef d = list[i];
                bool on = d.Kind == view.HeldWeapon.Kind; // в руках может быть и походное, хотя есть лучше
                string held = on && d != view.HeldWeapon ? Ui.Colored("В руках " + view.HeldWeapon.Name.ToLowerInvariant() + ", нажмите, чтобы взять это. ", Ui.Accent) : "";
                var card = new Rect(r.x + i * (w + gap), r.y + 30, w, r.height - 30);
                if (on) Ui.Fill(new Rect(card.x - 3, card.y - 3, card.width + 6, card.height + 6), Ui.Accent);
                bool click = Ui.Btn(card, "");
                GUI.Label(new Rect(card.x + 10, card.y + 6, w - 20, 26), Ui.Colored((i + 1) + ". " + d.Name, on ? Ui.Accent : Color.white), new GUIStyle(Ui.Label) { fontSize = 16, wordWrap = false });
                GUI.Label(new Rect(card.x + 10, card.y + 34, w - 20, card.height - 38), held + HeroWeaponText(root.Session, d), Ui.Small);
                if (click) view.WantWeapon(i);
            }
        }

        /// <summary>Как этим видом оружия дерутся и насколько оно сильнее походного.</summary>
        public static string HeroWeaponText(GameSession s, WeaponDef w)
        {
            WeaponDef basic = w; // самое простое оружие того же вида: у топора походного нет
            foreach (WeaponDef d in s.Content.Weapons.Values) if (d.Kind == w.Kind && d.Tier < basic.Tier) basic = d;
            string own = w.Id == WeaponContent.Spear0 ? "С ним Дарган встретил Регулов. " : ""; // память об отце только у его копья
            return own + basic.Description + (w.DamagePercent > 0 ? Ui.Colored(" Урон +" + w.DamagePercent + "%.", Ui.Good) : "");
        }

        private static void DrawResult(GameRoot root, Skirmish k)
        {
            SkirmishResult res = root.SkirmishResult;
            string title = res.Outcome == SkirmishOutcome.Cleared ? "Передовой отряд разбит" : res.Outcome == SkirmishOutcome.Fallen ? "Ранение: " + FighterName(root, res.ChampionId) : "Отход к армии";
            Rect r = Window(800, 380, title);
            string text = "Сражено врагов: " + Ui.Colored(res.Slain.ToString(), Ui.Accent) + " из " + res.VanguardSize + (res.TotalLosses < res.Slain ? ", но враг поднял " + Ui.Colored((res.Slain - res.TotalLosses).ToString(), Ui.Bad) : "") + "\n" +
                          "На битву не выйдут: " + Ui.Colored(LossesText(root, res), Ui.Good) + "\n";
            foreach (string m in res.Messages) text += "\n" + m;
            GUI.Label(new Rect(r.x + 36, r.y + 70, r.width - 72, 220), text, Ui.Body);
            if (Ui.Btn(new Rect(r.x + r.width / 2 - 170, r.yMax - 76, 340, 54), "К битве армий", true, Ui.BigButton)) root.BattleAfterSkirmish();
        }

        private static string LossesText(GameRoot root, SkirmishResult res)
        {
            EncounterDef enc = root.Session.Content.Encounter(res.EncounterId);
            var parts = new List<string>();
            var byUnit = new Dictionary<string, int>();
            for (int i = 0; i < res.LossesByStack.Length; i++)
            {
                if (res.LossesByStack[i] <= 0) continue;
                int n;
                byUnit.TryGetValue(enc.Enemies[i].UnitId, out n);
                byUnit[enc.Enemies[i].UnitId] = n + res.LossesByStack[i];
            }
            foreach (KeyValuePair<string, int> p in byUnit) parts.Add(root.Session.Content.Unit(p.Key).NamePlural + " ×" + p.Value);
            return parts.Count == 0 ? "никто не выбыл" : string.Join(", ", parts.ToArray());
        }

        /// <summary>Кнопка «Выйти одной»: личный бой перед битвой. Пока рана не зажила, показывает, сколько ждать. Общая для всех экранов, откуда начинается битва.</summary>
        public static bool AloneButton(GameRoot root, Rect r, string encounterId)
        {
            string reason;
            GameSession s = root.Session;
            bool can = s.CanSkirmish(encounterId, out reason);
            return Ui.Btn(r, s.HeroIsInjured && s.ActiveChampion == null ? "Рана: ещё " + s.HeroInjuryDaysLeft + " дн." : s.ActiveChampion != null ? "Выходит " + s.ActiveName : "Выйти одному", can, Ui.BigButton);
        }
    }
}
