using System.Collections.Generic;
using UnityEngine;
using Valkyrie.Core.Audio;
using Valkyrie.Core.Campaign;
using Valkyrie.Core.Content;
using Valkyrie.Core.Crafting;
using Valkyrie.Core.Data;
using Valkyrie.Core.World;
using Valkyrie.Game.Audio;
using Valkyrie.Game.UI;
using Valkyrie.Game.World;

namespace Valkyrie.Game.Screens
{
    /// <summary>
    /// Интерфейс поверх открытого мира. Курсор во время бега спрятан, поэтому у каждой кнопки есть клавиша.
    /// Здесь цели, мини-карта, подписи над стаями,
    /// подсказки у мест и вопрос перед боем.
    /// </summary>
    public class WorldScreen
    {
        private const float MapSize = 250f;
        private static readonly Color WoodDot = new Color(0.80f, 0.55f, 0.30f);
        private static readonly Color StoneDot = new Color(0.62f, 0.76f, 0.86f);

        private static readonly Color HorseDot = new Color(0.82f, 0.55f, 1f);

        private StoryGoal _goal;         // главная цель с меткой в этой земле, null — сюжет пройден
        private PlaceDef _exit;          // открыт вопрос об уходе в соседние земли
        private LootDef _chest;          // открыт сундук: ждём, кому достанется золото
        private bool _help = true;
        private bool _menu;              // пауза по Esc

        public void Draw(GameRoot root)
        {
            WorldView view = root.WorldView;
            WorldSession w = root.World;
            _goal = w.MainGoal(); // один раз на проход: её показывают метка, панель целей и мини-карта

            DrawHorseLabel(view); // первой: подписи врагов важнее и ложатся поверх
            DrawFoeLabels(view, w);
            DrawPlaceLabels(view, w);
            DrawCompanionLabels(view);
            DrawGoalLabel(view, w);
            CommonPanels.TopBar(root);
            Event key = Event.current;
            if (key.type == EventType.KeyDown && key.keyCode == KeyCode.Escape && view.Contact == null && _exit == null && _chest == null)
            {
                key.Use();
                _menu = !_menu;
            }
            bool modal = view.Contact != null || _exit != null || _chest != null || _menu;
            HeroTab? tab;
            bool openArmy;
            bool openChampions = DrawGoals(root, w, out tab, out openArmy) && !modal;
            DrawMinimap(root, view, w);
            bool useHorse = DrawHorseButton(view) && !modal;
            DrawHelp(view);
            if (openChampions) { root.OpenChampions(); return; }
            if (openArmy && !modal) { root.OpenArmy(); return; }
            if (tab.HasValue && !modal) { root.OpenHero(tab.Value); return; }

            if (!modal)
            {
                Collect(root, view, w);
                root.Toast(view.TakeMinedText());
                PlaceDef near = NearestPlace(view, w);
                Event e = Event.current;
                bool act = e.type == EventType.KeyDown && e.keyCode == KeyCode.E;
                if (e.type == EventType.KeyDown && e.keyCode == KeyCode.M) { e.Use(); root.OpenRegionMap(); return; }
                if (e.type == EventType.KeyDown && e.keyCode == KeyCode.G) { e.Use(); root.OpenChampions(); return; }
                if (e.type == EventType.KeyDown && e.keyCode == KeyCode.V) { e.Use(); root.OpenArmy(); return; }
                HeroTab pressed;
                if (HeroScreen.TabPressed(out pressed)) { root.OpenHero(pressed); return; }
                if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Tab) { e.Use(); root.NextHero(); }
                if (e.type == EventType.KeyDown && e.keyCode == KeyCode.H) { e.Use(); _help = !_help; }
                if (e.type == EventType.KeyDown && e.keyCode == KeyCode.F) { e.Use(); useHorse = true; }
                if (useHorse) root.Toast(view.UseHorse());
                if (view.HerbInReach >= 0)
                {
                    if (DrawHerb(view, w) || act)
                    {
                        if (act) e.Use();
                        root.Toast(view.GatherHerb());
                    }
                }
                else if (view.DepositInReach >= 0)
                {
                    if (DrawDeposit(view, w) || act)
                    {
                        if (act) e.Use();
                        root.Toast(view.Chop());
                    }
                }
                else if (near != null)
                {
                    if (w.Discover(near)) root.Toast("Найдено место: " + near.Name + ". " + near.Description);
                    if (DrawPrompt(near) || act)
                    {
                        if (act) e.Use();
                        Interact(root, w, near);
                    }
                }
            }
            else if (view.Contact != null) DrawFightQuestion(root, view, w);
            else if (_exit != null) DrawExitQuestion(root, w);
            else if (_chest != null) DrawChestQuestion(root, w);
            else DrawMenu(root);

            view.Paused = view.Contact != null || _exit != null || _chest != null || _menu;
            view.CursorFree = Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt);
        }

        // ------------------------------------------------------------------
        // Действия
        // ------------------------------------------------------------------

        private void Collect(GameRoot root, WorldView view, WorldSession w)
        {
            if (Event.current.type != EventType.Repaint) return;
            foreach (LootDef l in w.Def.Loot)
                if (!w.IsCollected(l) && l.Position.DistanceTo(view.HeroPoint) < 2.4f)
                {
                    if (l.Kind == LootKind.Gold) { _chest = l; return; }
                    root.Toast(w.Collect(l));
                }
        }

        private static PlaceDef NearestPlace(WorldView view, WorldSession w)
        {
            PlaceDef best = null;
            float bestDist = float.MaxValue;
            foreach (PlaceDef p in w.Def.Places)
            {
                float d = p.Position.DistanceTo(view.HeroPoint);
                if (d < p.Radius && d < bestDist) { best = p; bestDist = d; }
            }
            return best;
        }

        private static string ActionLabel(PlaceDef p)
        {
            switch (p.Kind)
            {
                case PlaceKind.Camp: return "Войти в стойбище";
                case PlaceKind.Talk: return p.Action ?? "Поговорить";
                case PlaceKind.Stones: return "Коснуться камней";
                case PlaceKind.Shrine: return "К хозяину места";
                case PlaceKind.Spring: return "Напоить раненых";
                case PlaceKind.Exit: return "Уйти по дороге";
                default: return null;
            }
        }

        private bool DrawPrompt(PlaceDef p)
        {
            string action = ActionLabel(p);
            var r = new Rect(Ui.Width / 2 - 300, Ui.Height - 250, 600, action != null ? 122 : 74);
            Ui.PanelBox(r);
            GUI.Label(new Rect(r.x + 10, r.y + 6, r.width - 20, 34), "<b>" + Ui.Colored(p.Name, Ui.Accent) + "</b>", Ui.Center);
            GUI.Label(new Rect(r.x + 10, r.y + 36, r.width - 20, 32), p.Description, new GUIStyle(Ui.Small) { alignment = TextAnchor.MiddleCenter });
            return action != null && Ui.Btn(new Rect(r.x + 160, r.y + 74, 280, 40), action + "  [E]");
        }

        private static bool DrawHerb(WorldView view, WorldSession w)
        {
            HerbKind kind = w.Map.Herbs[view.HerbInReach].Kind;
            var r = new Rect(Ui.Width / 2 - 230, Ui.Height - 190, 460, 104);
            Ui.PanelBox(r);
            GUI.Label(new Rect(r.x + 10, r.y + 5, r.width - 20, 28), "<b>" + Ui.Colored(WorldSession.HerbName(kind), Ui.Accent) + "</b>, " + WorldSession.HerbUse(kind), Ui.Center);
            return Ui.Btn(new Rect(r.x + 110, r.y + 50, 240, 40), "Собрать  [E]");
        }

        private static bool DrawDeposit(WorldView view, WorldSession w)
        {
            bool wood = w.Deposits[view.DepositInReach].Material == MaterialKind.Wood;
            var r = new Rect(Ui.Width / 2 - 230, Ui.Height - 190, 460, 104);
            Ui.PanelBox(r);
            GUI.Label(new Rect(r.x + 10, r.y + 5, r.width - 20, 28),
                "<b>" + Ui.Colored(wood ? "Поваленные стволы" : "Годный камень", Ui.Accent) + "</b>, для мастерской +" + w.Game.Settings.Crafting.DepositYield, Ui.Center);
            return Ui.Btn(new Rect(r.x + 110, r.y + 50, 240, 40), (wood ? "Рубить" : "Колоть") + "  [E]");
        }

        private void DrawMenu(GameRoot root)
        {
            Ui.Fill(new Rect(0, 0, Ui.Width, Ui.Height), new Color(0, 0, 0, 0.45f));
            var r = new Rect(Ui.Width / 2 - 200, Ui.Height / 2 - 230, 400, 450);
            Ui.PanelBox(r);
            GUI.Label(new Rect(r.x, r.y + 14, r.width, 42), "Пауза", new GUIStyle(Ui.Header) { alignment = TextAnchor.MiddleCenter });
            float y = r.y + 72;
            if (Ui.Btn(new Rect(r.x + 40, y, 320, 50), "Продолжить", true, Ui.BigButton)) _menu = false;
            if (Ui.Btn(new Rect(r.x + 40, y + 240, 320, 50), root.Session.State.Hero.Name + ": развитие", true, Ui.BigButton)) { _menu = false; root.OpenHero(HeroTab.Growth); }
            if (Ui.Btn(new Rect(r.x + 40, y + 60, 320, 50), "Герои", true, Ui.BigButton)) { _menu = false; root.OpenChampions(); }
            if (Ui.Btn(new Rect(r.x + 40, y + 120, 320, 50), "Карта региона", true, Ui.BigButton)) { _menu = false; root.OpenRegionMap(); }
            if (Ui.Btn(new Rect(r.x + 40, y + 180, 320, 50), "Настройки", true, Ui.BigButton)) root.OpenSettings();
            if (Ui.Btn(new Rect(r.x + 40, y + 300, 320, 50), "Главное меню", true, Ui.BigButton)) { _menu = false; root.GoToMainMenu(); }
        }

        private void Interact(GameRoot root, WorldSession w, PlaceDef p)
        {
            switch (p.Kind)
            {
                case PlaceKind.Camp:
                    root.EnterCamp(p);
                    break;
                case PlaceKind.Talk:
                    StoryEventDef talk = w.TalkEvent(p);
                    if (talk != null) root.ShowEvent(talk, root.GoToMapOrPlace);
                    else root.Toast(w.TalkLine(p));
                    break;
                case PlaceKind.Stones:
                    root.Toast(w.TouchStones());
                    root.Save();
                    break;
                case PlaceKind.Shrine:
                    root.EnterShrine();
                    break;
                case PlaceKind.Spring:
                    root.Toast(w.UseSpring());
                    root.Save();
                    break;
                case PlaceKind.Exit:
                    _exit = p;
                    break;
            }
        }

        // ------------------------------------------------------------------
        // Вопросы
        // ------------------------------------------------------------------

        private void DrawFightQuestion(GameRoot root, WorldView view, WorldSession w)
        {
            FoePackDef foe = view.Contact;
            EncounterDef enc = root.Session.Content.Encounter(foe.EncounterId);
            string goal = enc.GoalText;
            Rect r = Question(enc.Name, goal != null ? 56 : 0);
            var parts = new List<string>();
            foreach (EnemyStackDef s in enc.Enemies) parts.Add(root.Session.Content.Unit(s.UnitId).NamePlural + " ×" + s.Count);
            double threat = w.Threat(foe);
            int share = w.IsDefeated(foe) ? 2 : 1; // новая стая на месте разбитой
            string text = Ui.Colored(string.Join(", ", parts.ToArray()), Ui.Bad) + "\nПо силе: " + ThreatText(threat) +
                          "\nНаграда: " + enc.RewardGold / share + " золота" + (enc.RewardProvisions / share > 0 ? ", " + enc.RewardProvisions / share + " провизии" : "");
            if (goal != null) text += "\n" + Ui.Colored(goal, Ui.Accent);
            GUI.Label(new Rect(r.x + 24, r.y + 62, r.width - 48, r.height - 148), text, Ui.Center);
            if (Ui.Btn(new Rect(r.x + 24, r.yMax - 76, 200, 54), "В бой!", root.Session.CanFight, Ui.BigButton))
            {
                view.Contact = null;
                root.FightFoe(foe);
                return;
            }
            if (SkirmishScreen.AloneButton(root, new Rect(r.x + 240, r.yMax - 76, 200, 54), foe.EncounterId))
            {
                view.Contact = null;
                root.FightFoe(foe, true);
                return;
            }
            if (Ui.Btn(new Rect(r.xMax - 224, r.yMax - 76, 200, 54), "Отойти", true, Ui.BigButton)) view.AvoidContact();
            if (Ui.Btn(new Rect(r.x + 24, r.yMax + 10, 306, 44), "Быстрый бой: сразу к итогу", root.Session.CanFight))
            {
                view.Contact = null;
                root.FightFoe(foe, false, true);
                return;
            }
            if (Ui.Btn(new Rect(r.xMax - 330, r.yMax + 10, 306, 44), "Расставить войско")) root.OpenArmy();
        }

        private void DrawChestQuestion(GameRoot root, WorldSession w)
        {
            if (!w.Def.Loot.Contains(_chest)) { _chest = null; return; } // загрузили другую игру или землю
            Rect r = Question("Сундук");
            GUI.Label(new Rect(r.x + 24, r.y + 62, r.width - 48, 110),
                "Внутри " + Ui.Colored(_chest.Amount + " золота", Ui.Accent) + ". Воины смотрят на тебя.\nМораль войска сейчас: " + root.Session.State.Morale + " из 100.", Ui.Center);
            bool keep = Ui.Btn(new Rect(r.x + 40, r.yMax - 76, 290, 54), "Оставить себе", true, Ui.BigButton);
            bool share = Ui.Btn(new Rect(r.xMax - 330, r.yMax - 76, 290, 54), "Войску: мораль +" + GameSession.ShareMorale(_chest.Amount), true, Ui.BigButton);
            if (!keep && !share) return;
            root.Toast(w.Collect(_chest, share));
            _chest = null;
            GameAudio.Play(Sfx.Coins, 1f, 0f);
            root.Save();
        }

        private void DrawExitQuestion(GameRoot root, WorldSession w)
        {
            PlaceDef p = _exit;
            Rect r = Question(p.Name);
            int need = w.ExitProvisions(p);
            GUI.Label(new Rect(r.x + 24, r.y + 62, r.width - 48, 110),
                "Дорога ведёт дальше: " + root.Session.Content.Node(p.NodeId).Name + ".\nПереход съест " + need + " провизии, у вас " + root.Session.State.Provisions + ".", Ui.Center);
            if (Ui.Btn(new Rect(r.x + 40, r.yMax - 76, 270, 54), "В путь", true, Ui.BigButton))
            {
                _exit = null;
                root.LeaveWorld(p);
                return;
            }
            if (Ui.Btn(new Rect(r.xMax - 310, r.yMax - 76, 270, 54), "Остаться", true, Ui.BigButton)) _exit = null;
        }

        private static Rect Question(string title, float extra = 0f)
        {
            Ui.Fill(new Rect(0, 0, Ui.Width, Ui.Height), new Color(0, 0, 0, 0.35f));
            var r = new Rect(Ui.Width / 2 - 340, Ui.Height / 2 - 140, 680, 270 + extra);
            Ui.PanelBox(r);
            GUI.Label(new Rect(r.x + 20, r.y + 14, r.width - 40, 42), title, new GUIStyle(Ui.Header) { alignment = TextAnchor.MiddleCenter });
            return r;
        }

        private static string ThreatText(double threat)
        {
            return Ui.Colored(WorldSession.ThreatLabel(threat), threat < 0.35 ? Ui.Good : threat < 0.7 ? Ui.Accent : Ui.Bad);
        }

        // ------------------------------------------------------------------
        // Подписи и панели
        // ------------------------------------------------------------------

        private static bool ToGui(Vector3 world, out Vector2 gui, out float distance)
        {
            Camera cam = Camera.main;
            gui = Vector2.zero;
            distance = 0f;
            if (cam == null) return false;
            Vector3 s = cam.WorldToScreenPoint(world);
            if (s.z < 1f) return false;
            distance = s.z;
            gui = new Vector2(s.x / Ui.Scale, (Screen.height - s.y) / Ui.Scale);
            return true;
        }

        private static void DrawFoeLabels(WorldView view, WorldSession w)
        {
            foreach (WorldView.FoeInfo f in view.Foes())
            {
                Vector2 g;
                float dist;
                if (!ToGui(f.LabelPoint, out g, out dist) || dist > 110f) continue;
                EncounterDef enc = w.Game.Content.Encounter(f.Def.EncounterId);
                int count = 0;
                foreach (EnemyStackDef s in enc.Enemies) count += s.Count;
                string text = (f.Chasing ? Ui.Colored("<b>!</b> ", Ui.Bad) : "") + enc.Name + " · " + count;
                Tag(g, text, ThreatText(w.Threat(f.Def)));
            }
        }

        private static void DrawPlaceLabels(WorldView view, WorldSession w)
        {
            foreach (PlaceDef p in w.Def.Places)
            {
                float d = p.Position.DistanceTo(view.HeroPoint);
                if (d < p.Radius || d > 90f) continue;
                Vector2 g;
                float dist;
                float y = w.Map.GroundHeight(p.Position.X, p.Position.Z) + (p.Kind == PlaceKind.Talk ? 3.2f : 5.5f);
                if (ToGui(new Vector3(p.Position.X, y, p.Position.Z), out g, out dist))
                    Tag(g, Ui.Colored(w.IsFound(p) ? p.Name : "?", Ui.Accent), null);
            }
        }

        /// <summary>Куда идти по сюжету: метка видна издалека, вблизи её сменяет подпись самого места.</summary>
        private void DrawGoalLabel(WorldView view, WorldSession w)
        {
            if (_goal == null || _goal.Target == null) return;
            WorldPoint at = _goal.Target.Value;
            float d = at.DistanceTo(view.HeroPoint);
            Vector2 g;
            float dist;
            float height = _goal.PlaceId != null ? 5.5f : 8f; // над подписью самого места
            if (d <= 14f || !ToGui(new Vector3(at.X, w.Map.GroundHeight(at.X, at.Z) + height, at.Z), out g, out dist)) return;
            g.y = Mathf.Max(g.y, CommonPanels.TopBarHeight + 34f); // не прячется под верхней панелью
            Tag(g, "<b>" + Ui.Colored("Цель", Ui.Accent) + "</b> · " + Mathf.RoundToInt(d) + " м", null);
        }

        private static void DrawCompanionLabels(WorldView view)
        {
            foreach (KeyValuePair<Vector3, string> c in view.Companions())
            {
                Vector2 g;
                float dist;
                if (ToGui(c.Key, out g, out dist) && dist < 30f) Tag(g, Ui.Colored(c.Value, Ui.Good), null);
            }
        }

        private static float _panelBottom = 432f; // низ левой панели: её высота зависит от целей

        private static void Tag(Vector2 g, string line1, string line2)
        {
            float width = Mathf.Max(Ui.Small.CalcSize(new GUIContent(line1)).x, line2 == null ? 0f : Ui.Small.CalcSize(new GUIContent(line2)).x) + 18f;
            // Под панелями целей и мини-карты подписи не рисуем
            if (g.y < _panelBottom && g.x - width / 2 < 410f || g.y < 446f && g.x + width / 2 > Ui.Width - MapSize - 30f) return;
            var r = new Rect(g.x - width / 2, g.y - (line2 == null ? 24 : 46), width, line2 == null ? 26 : 48);
            Ui.Fill(r, new Color(0.05f, 0.06f, 0.08f, 0.68f));
            var style = new GUIStyle(Ui.Small) { alignment = TextAnchor.MiddleCenter, wordWrap = false };
            style.normal.textColor = new Color(0.92f, 0.92f, 0.92f);
            GUI.Label(new Rect(r.x, r.y + 1, r.width, 24), line1, style);
            if (line2 != null) GUI.Label(new Rect(r.x, r.y + 23, r.width, 24), line2, style);
        }

        /// <summary>Цели, за кого играем и кнопки экранов. true — нажали «Герои», tab — нажали один из экранов предводителя.</summary>
        private bool DrawGoals(GameRoot root, WorldSession w, out HeroTab? tab, out bool army)
        {
            tab = null;
            GameSession s = root.Session;
            List<string> goals = w.Goals();
            StoryGoal main = _goal, side = StoryGoal.Side(s);
            string story = main != null ? "<b>" + Ui.Colored(main.Text, Ui.Accent) + "</b>" : null;
            if (side != null) story = (story != null ? story + "\n" : "") + "По желанию: " + side.Text;
            var storyStyle = new GUIStyle(Ui.Body) { fontSize = 17 };
            float storyHeight = story != null ? storyStyle.CalcHeight(new GUIContent(story), 362f) + 6f : 0f;
            var r = new Rect(16, CommonPanels.TopBarHeight + 14, 390, 52 + storyHeight + goals.Count * 27);
            Ui.PanelBox(r);
            GUI.Label(new Rect(r.x + 14, r.y + 6, r.width - 28, 36), w.Def.Name, Ui.Header);
            if (story != null) GUI.Label(new Rect(r.x + 14, r.y + 42, r.width - 28, storyHeight), story, storyStyle);
            for (int i = 0; i < goals.Count; i++)
                GUI.Label(new Rect(r.x + 14, r.y + 44 + storyHeight + i * 27, r.width - 28, 27), goals[i], new GUIStyle(Ui.Body) { fontSize = 16 });
            float half = (r.width - 6) / 2f;
            var button = new Rect(r.x, r.yMax + 8, half, 38);
            bool champions = Ui.Btn(button, CommonPanels.ChampionsLabel(s));
            army = Ui.Btn(new Rect(r.x + half + 6, button.y, half, 38), "Войско  [V]");
            float y = button.yMax + 6;
            _panelBottom = y + 162;
            if (Ui.Btn(new Rect(r.x, y, half, 36), s.AnyPerkAvailable ? Ui.Colored("Новое умение!  [K]", Ui.Accent) : "Развитие  [K]")) tab = HeroTab.Growth;
            if (Ui.Btn(new Rect(r.x + half + 6, y, half, 36), "Снаряжение  [I]")) tab = HeroTab.Gear;
            if (Ui.Btn(new Rect(r.x, y + 42, half, 36), "Бестиарий  [B]")) tab = HeroTab.Bestiary;
            if (Ui.Btn(new Rect(r.x + half + 6, y + 42, half, 36), "Журнал  [J]")) tab = HeroTab.Journal;
            if (Ui.Btn(new Rect(r.x, y + 84, r.width, 36), "Рюкзак и припасы  [R]")) tab = HeroTab.Bag;
            if (Ui.Btn(new Rect(r.x, y + 126, r.width, 36), "Вы играете за: " + Ui.Colored(s.ActiveName, Ui.Good) + "  [Tab]")) root.NextHero();
            return champions;
        }

        private void DrawMinimap(GameRoot root, WorldView view, WorldSession w)
        {
            var r = new Rect(Ui.Width - MapSize - 24, CommonPanels.TopBarHeight + 14, MapSize + 8, MapSize + 52);
            Ui.PanelBox(r);
            var map = new Rect(r.x + 4, r.y + 4, MapSize, MapSize);
            GUI.DrawTexture(map, view.MapTexture);
            foreach (PlaceDef p in w.Def.Places)
                if (w.IsFound(p)) Dot(map, w, p.Position, 9f, Ui.Accent);
            for (int i = 0; i < w.Deposits.Count; i++) // добычу видно только поблизости: её всё равно нужно поискать
                if (w.Deposits[i].Position.DistanceTo(view.HeroPoint) < 60f && w.DepositIsFull(i))
                    Dot(map, w, w.Deposits[i].Position, 5f, w.Deposits[i].Material == MaterialKind.Wood ? WoodDot : StoneDot);
            foreach (WorldView.FoeInfo f in view.Foes())
                Dot(map, w, f.Position, 8f, f.Position.DistanceTo(view.HeroPoint) < 80f ? Ui.Bad : Color.Lerp(Ui.Bad, Color.black, 0.45f)); // дальние стаи темнее

            if (_goal != null && _goal.Target != null) Dot(map, w, _goal.Target.Value, 13f, Ui.Good);

            if (!view.Mounted) Dot(map, w, view.HorsePoint, 11f, HorseDot);
            Vector2 hero = Dot(map, w, view.HeroPoint, 9f, Color.white);
            float a = view.HeroHeading * Mathf.Deg2Rad;
            Ui.Line(hero, hero + new Vector2(Mathf.Sin(a), -Mathf.Cos(a)) * 14f, 3f, Color.white);
            if (Ui.Btn(new Rect(r.x + 4, map.yMax + 5, MapSize, 38), "Карта региона  [M]")) root.OpenRegionMap();
        }

        /// <summary>Кнопка коня под мини-картой. Пока до цели далеко, а герой идёт пешком, она выделена.</summary>
        private bool DrawHorseButton(WorldView view)
        {
            var r = new Rect(Ui.Width - MapSize - 24, CommonPanels.TopBarHeight + 14 + MapSize + 58, MapSize + 8, 38);
            string text = view.Mounted ? "Спешиться  [F]" : view.HorseIsNear ? "Сесть на коня  [F]" : "Подозвать коня  [F]";
            bool far = !view.Mounted && _goal != null && _goal.Target != null && _goal.Target.Value.DistanceTo(view.HeroPoint) > 70f;
            return Ui.Btn(r, far ? Ui.Colored(text, Ui.Accent) : text);
        }

        private static void DrawHorseLabel(WorldView view)
        {
            Vector2 g;
            float dist;
            if (view.Mounted || !ToGui(view.HorseLabelPoint, out g, out dist) || dist > 60f) return;
            Tag(g, Ui.Colored("Ваш конь", HorseDot), view.HorseIsNear ? "F — сесть" : null);
        }

        private static Vector2 Dot(Rect map, WorldSession w, WorldPoint p, float size, Color color)
        {
            var at = new Vector2(map.x + p.X / w.Def.Size * map.width, map.yMax - p.Z / w.Def.Size * map.height);
            Ui.Fill(new Rect(at.x - size / 2 - 1.5f, at.y - size / 2 - 1.5f, size + 3, size + 3), new Color(0, 0, 0, 0.8f));
            Ui.Fill(new Rect(at.x - size / 2, at.y - size / 2, size, size), color);
            return at;
        }

        private void DrawHelp(WorldView view)
        {
            string horse = view.Mounted ? "F — спешиться" : view.HorseIsNear ? "F — сесть на коня" : "F — подозвать коня";
            string text = _help
                ? "WASD — бег · мышь — камера · Shift — " + (view.Mounted ? "галоп" : "быстрее") + " · Пробел — прыжок · " + horse + " · E — действие, сбор · Tab — сменить героя · Alt — курсор · Esc — пауза · H — скрыть"
                : "H — подсказка";
            float width = Ui.Small.CalcSize(new GUIContent(text)).x + 24f;
            var r = new Rect(16, Ui.Height - 40, width, 28);
            Ui.Fill(r, new Color(0.05f, 0.06f, 0.08f, 0.6f));
            GUI.Label(new Rect(r.x + 12, r.y + 2, r.width - 12, 26), text, new GUIStyle(Ui.Small) { wordWrap = false });
        }
    }
}
