using System;
using System.Collections.Generic;
using UnityEngine;
using Valkyrie.Core.Audio;
using Valkyrie.Core.Battle;
using Valkyrie.Core.Campaign;
using Valkyrie.Core.Content;
using Valkyrie.Core.Crafting;
using Valkyrie.Core.Data;
using Valkyrie.Core.Skirmish;
using Valkyrie.Core.World;
using Valkyrie.Game.Audio;
using Valkyrie.Game.Screens;
using Valkyrie.Game.Skirmishes;
using Valkyrie.Game.UI;
using Valkyrie.Game.Views;
using Valkyrie.Game.World;

namespace Valkyrie.Game
{
    public enum ScreenId
    {
        MainMenu,
        World,
        Map,
        Settlement,
        Shrine,
        Event,
        Skirmish,
        Battle,
        Champions,
        Army,
        Workshop,
        Hero,
        Report,
        End,
        Settings
    }

    /// <summary>
    /// Корень игры: держит сессию, переключает экраны и ведёт поток
    /// «карта → событие → бой → итоги → поселение». Вся логика правил в Valkyrie.Core.
    /// </summary>
    public class GameRoot : MonoBehaviour
    {
        [Tooltip("Пауза между ходами врагов, сек.")]
        public float EnemyTurnDelay = 0.45f;

        public GameContent Content { get; private set; }
        public GameSession Session { get; private set; }
        public ScreenId Screen { get; private set; }
        public Battle CurrentBattle { get; private set; }
        public BattleView BattleView { get; private set; }
        public Skirmish CurrentSkirmish { get; private set; }
        public SkirmishResult SkirmishResult { get; private set; }
        public SkirmishView SkirmishView { get; private set; }
        public WorldSession World { get; private set; }
        public WorldView WorldView { get; private set; }
        public BattleReport LastReport { get; private set; }
        public bool AutoBattle;

        // Событие на экране и что делать после него
        public StoryEventDef CurrentEvent { get; private set; }
        public ChoiceResult CurrentChoiceResult { get; private set; }
        private Action _afterEvent;

        private readonly List<string> _toasts = new List<string>();
        private float _toastTimer;
        private float _aiTimer;
        private Camera _camera;
        private WorldMap _worldMap;      // локация, которая сейчас на экране
        private List<WorldDef> _worldDefs;
        private readonly Dictionary<string, WorldMap> _maps = new Dictionary<string, WorldMap>(); // рельеф одинаков для всех партий
        private FoePackDef _worldFoe;    // стая, с которой идёт бой
        private string _lastEncounterId;
        private float _worldSaveTimer;

        private readonly MainMenuScreen _mainMenu = new MainMenuScreen();
        private readonly WorldScreen _world = new WorldScreen();
        private readonly MapScreen _map = new MapScreen();
        private readonly SettlementScreen _settlement = new SettlementScreen();
        private readonly ShrineScreen _shrine = new ShrineScreen();
        private readonly EventScreen _event = new EventScreen();
        private readonly SkirmishScreen _skirmish = new SkirmishScreen();
        private readonly BattleScreen _battle = new BattleScreen();
        private readonly ChampionScreen _champions = new ChampionScreen();
        private readonly WorkshopScreen _workshop = new WorkshopScreen();
        private ScreenId _championsBack = ScreenId.Map;
        private readonly ArmyScreen _army = new ArmyScreen();
        private ScreenId _armyBack = ScreenId.Map;
        private readonly HeroScreen _hero = new HeroScreen();
        private ScreenId _heroBack = ScreenId.Map;
        private readonly ReportScreen _report = new ReportScreen();
        private readonly EndScreen _end = new EndScreen();
        private readonly SettingsScreen _settings = new SettingsScreen();
        private ScreenId _settingsBack = ScreenId.MainMenu;
        private BattleTip _tip;           // подсказка, которую сейчас видит игрок
        private int _tipEvents;           // сколько событий боя уже сверено с подсказкой

        private void Awake()
        {
            Content = DefaultContent.Create();
            List<string> errors = Content.Validate();
            foreach (string e in errors) Debug.LogError("[Valkyrie] Ошибка содержимого: " + e);

            _camera = Camera.main;
            if (_camera == null)
            {
                var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
                _camera = camGo.AddComponent<Camera>();
            }
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = Ui.Background;
            _camera.orthographic = true;

            var viewGo = new GameObject("Battle View");
            viewGo.transform.SetParent(transform, false);
            BattleView = viewGo.AddComponent<BattleView>();

            var worldGo = new GameObject("World View");
            worldGo.transform.SetParent(transform, false);
            WorldView = worldGo.AddComponent<WorldView>();

            var skirmishGo = new GameObject("Skirmish View");
            skirmishGo.transform.SetParent(transform, false);
            SkirmishView = skirmishGo.AddComponent<SkirmishView>();
            gameObject.AddComponent<GameAudio>();
            if (FindAnyObjectByType<AudioListener>() == null) _camera.gameObject.AddComponent<AudioListener>();
            Screen = ScreenId.MainMenu;
        }

        private Tune? TuneNow()
        {
            switch (Screen)
            {
                case ScreenId.Battle:
                case ScreenId.Skirmish: return Tune.Battle;
                case ScreenId.Settlement:
                case ScreenId.Workshop: return Tune.Camp;
                case ScreenId.End: return null;
                case ScreenId.Settings: return _settingsBack == ScreenId.Settlement ? Tune.Camp : Tune.World;
                default: return Tune.World;
            }
        }

        /// <summary>Фон там, где стоит герой. В бою тише, в меню и на экране конца его нет.</summary>
        private void UpdateAmbience()
        {
            bool fight = Screen == ScreenId.Battle || Screen == ScreenId.Skirmish;
            bool here = World != null && World.HeroIsHere && (WorldIsShown || fight);
            foreach (Ambient id in Ambients)
                GameAudio.Surround(id, here ? Ambience.Level(id, World.Map, WorldView.HeroPoint, World.RaisedStructures) * (fight ? 0.5f : 1f) : 0f);
        }

        private static readonly Ambient[] Ambients = (Ambient[])Enum.GetValues(typeof(Ambient));

        private void Update()
        {
            GameAudio.Want(TuneNow());
            UpdateAmbience();
            if (_toasts.Count > 0)
            {
                _toastTimer -= Time.deltaTime;
                if (_toastTimer <= 0)
                {
                    _toasts.RemoveAt(0);
                    _toastTimer = 3f;
                }
            }

            if (Session != null && Session.News.Count > 0)
            {
                foreach (string news in Session.News) Toast(news);
                Session.News.Clear();
            }

            UpdateWorld();
            if (Screen == ScreenId.Skirmish && SkirmishResult == null && CurrentSkirmish.Outcome != SkirmishOutcome.InProgress)
            {
                SkirmishResult = Session.FinishSkirmish(CurrentSkirmish);
                Save(); // рана и мораль остаются, даже если выйти из игры
            }

            BattleView.Hurry = AutoBattle;
            if (Screen == ScreenId.Battle && CurrentBattle != null) ObserveTips();
            if (Screen == ScreenId.Battle && CurrentBattle != null && CurrentBattle.Outcome == BattleOutcome.InProgress && !BattleView.Busy)
            {
                bool botTurn = CurrentBattle.IsEnemyTurn || (AutoBattle && CurrentBattle.IsPlayerTurn);
                if (botTurn)
                {
                    _aiTimer -= Time.deltaTime;
                    if (_aiTimer <= 0f)
                    {
                        _aiTimer = (AutoBattle ? EnemyTurnDelay * 0.5f : EnemyTurnDelay) / GameSettings.BattleSpeed;
                        BattleAI.TakeTurn(CurrentBattle);
                    }
                }
                else
                {
                    _aiTimer = EnemyTurnDelay / GameSettings.BattleSpeed;
                }
            }
        }

        private void OnGUI()
        {
            Ui.Begin();
            Ui.Fill(new Rect(0, 0, Ui.Width, Ui.Height), BackgroundColor());
            ReadHotkeys();
            switch (Screen)
            {
                case ScreenId.MainMenu: _mainMenu.Draw(this); break;
                case ScreenId.World: _world.Draw(this); break;
                case ScreenId.Map: _map.Draw(this); break;
                case ScreenId.Settlement: _settlement.Draw(this); break;
                case ScreenId.Shrine: _shrine.Draw(this); break;
                case ScreenId.Event: _event.Draw(this); break;
                case ScreenId.Skirmish: _skirmish.Draw(this); break;
                case ScreenId.Battle: _battle.Draw(this); break;
                case ScreenId.Champions: _champions.Draw(this); break;
                case ScreenId.Army: _army.Draw(this); break;
                case ScreenId.Workshop: _workshop.Draw(this); break;
                case ScreenId.Hero: _hero.Draw(this); break;
                case ScreenId.Report: _report.Draw(this); break;
                case ScreenId.End: _end.Draw(this); break;
                case ScreenId.Settings: _settings.Draw(this); break;
            }
            DrawToasts();
        }

        /// <summary>Экраны героев открываются клавишами и из стойбища, и с карты. В открытом мире клавиши читает WorldScreen: там бывают вопросы поверх игры.</summary>
        private void ReadHotkeys()
        {
            if (Screen != ScreenId.Map && Screen != ScreenId.Settlement && Screen != ScreenId.Shrine) return;
            HeroTab tab;
            if (HeroScreen.TabPressed(out tab)) { OpenHero(tab); return; }
            Event e = Event.current;
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.G) { e.Use(); OpenChampions(); }
            else if (e.type == EventType.KeyDown && e.keyCode == KeyCode.V) { e.Use(); OpenArmy(); }
        }

        // ==================================================================
        // Открытый мир
        // ==================================================================

        /// <summary>Мир виден сам и служит фоном для диалогов, стойбища и итогов боя.</summary>
        private bool WorldIsShown
        {
            get
            {
                if (World == null || !World.HeroIsHere) return false;
                return Screen == ScreenId.World || Screen == ScreenId.Event || Screen == ScreenId.Settlement || Screen == ScreenId.Shrine || Screen == ScreenId.Workshop || Screen == ScreenId.Report;
            }
        }

        private Color BackgroundColor()
        {
            if (Screen == ScreenId.Battle || Screen == ScreenId.World || Screen == ScreenId.Skirmish) return Color.clear;
            return WorldIsShown ? new Color(0.03f, 0.04f, 0.06f, 0.55f) : Ui.Background;
        }

        private void UpdateWorld()
        {
            // Личный бой идёт на той же земле, но без стай и людей из мира
            WorldView.SceneryOnly = Screen == ScreenId.Skirmish;
            WorldView.SetVisible(WorldIsShown || Screen == ScreenId.Skirmish);
            if (Screen != ScreenId.World)
            {
                WorldView.Paused = true;
                return;
            }
            _worldSaveTimer += Time.deltaTime;
            if (_worldSaveTimer > 20f) Save();
        }

        private void OnApplicationQuit()
        {
            if (Screen == ScreenId.World) Save();
        }

        private void SetSession(GameSession session)
        {
            Session = session;
            World = null;
            // Карта общая для всех партий. Если на ней стоят чужие постройки, строим её заново
            foreach (string id in new List<string>(_maps.Keys))
                if (_maps[id].Raised.Exists(b => !session.HasBuilding(b))) _maps.Remove(id);
            EnterLand(session.State.CurrentNodeId);
            _worldFoe = null;
        }

        /// <summary>
        /// Подключить локацию, в которой лежит точка карты. Если эта земля ещё не сделана
        /// открытым миром, остаётся прежняя (она нужна как место для личного боя).
        /// </summary>
        private void EnterLand(string nodeId)
        {
            if (_worldDefs == null) _worldDefs = WorldCatalog.CreateAll();
            WorldDef def = _worldDefs.Find(d => d.NodeIds.Contains(nodeId));
            if (def == null) def = World != null ? World.Def : _worldDefs[0];
            if (World != null && World.Def == def) return;
            if (!_maps.TryGetValue(def.Id, out _worldMap)) _maps[def.Id] = _worldMap = new WorldMap(def);
            World = new WorldSession(Session, _worldMap);
            WorldView.Bind(World, _camera);
        }

        /// <summary>Герой вошёл в стойбище пешком: сначала просьбы жителей, потом экран поселения.</summary>
        public void EnterCamp(PlaceDef camp)
        {
            World.EnterCamp(camp);
            Save();
            ShowSettlementEventsThen(() => Screen = ScreenId.Settlement);
        }

        /// <summary>Подойти к месту силы пешком.</summary>
        public void EnterShrine()
        {
            Save();
            Screen = ScreenId.Shrine;
        }

        /// <summary>Принять бой со стаей. alone — сначала герой выходит один, quick — сразу к итогу.</summary>
        public void FightFoe(FoePackDef foe, bool alone = false, bool quick = false)
        {
            string encounter = World.BeginFight(foe);
            // Разговор перед боем за точку карты: в открытом мире он случается у самой стаи, а не на въезде
            StoryEventDef before = string.IsNullOrEmpty(foe.NodeId) ? null : Session.NextEvent(EventTrigger.EnterNode, foe.NodeId);
            if (before != null) { ShowEvent(before, () => FightFoe(foe, alone, quick)); return; }
            _worldFoe = foe;
            if (alone) StartSkirmish(encounter);
            else StartBattle(encounter);
            if (Screen != ScreenId.Battle && Screen != ScreenId.Skirmish) _worldFoe = null;
            else if (quick && Screen == ScreenId.Battle) FinishQuickly();
        }

        /// <summary>Уйти из локации по дороге. Дальше работает обычный переход по карте региона.</summary>
        public void LeaveWorld(PlaceDef exit)
        {
            World.PrepareExit(exit);
            TravelTo(exit.NodeId);
        }

        /// <summary>С карты региона вернуться в открытый мир: из другой земли — к стойбищу, как после отступления.</summary>
        public void ReturnToLake()
        {
            if (!World.HeroIsHere)
            {
                Session.ReturnToSettlement();
                PlaceHeroInWorld(Session.State.CurrentNodeId);
            }
            OpenMap();
        }

        public void OpenRegionMap()
        {
            Save();
            Screen = ScreenId.Map;
        }

        // ==================================================================
        // Сообщения
        // ==================================================================

        public void Toast(string message)
        {
            if (string.IsNullOrEmpty(message)) return;
            if (_toasts.Count == 0) _toastTimer = 3f;
            _toasts.Add(message);
            if (_toasts.Count > 6) _toasts.RemoveAt(0);
        }

        /// <summary>Последнее сообщение, пока оно не погасло.</summary>
        public string LastToast { get { return _toasts.Count > 0 ? _toasts[_toasts.Count - 1] : null; } }

        private void DrawToasts()
        {
            if (Screen == ScreenId.Hero && _hero.ShowsToasts) return;
            // В открытом мире низ экрана занят подсказками, поэтому сообщения идут сверху
            bool top = Screen == ScreenId.World;
            // На этих экранах низ занят карточками и кнопками, у каждого своё свободное место
            float x = Ui.Width / 2 - 380, w = 760, y = top ? CommonPanels.TopBarHeight + 14 : Ui.Height - 60;
            if (Screen == ScreenId.Settlement) { x = Ui.Width - 516; w = 500; }
            else if (Screen == ScreenId.Workshop) { x = Ui.Width / 2 - 200; w = 464; }
            else if (Screen == ScreenId.Army) { x = Ui.Width - 700; w = 640; y = Ui.Height - 130; }
            else if (Screen == ScreenId.Champions) { x = 20; w = 352; y = Ui.Height - 264; }
            for (int i = _toasts.Count - 1; i >= 0; i--)
            {
                // Длинное сообщение растёт от своего края экрана внутрь
                float h = Mathf.Max(44f, Ui.Center.CalcHeight(new GUIContent(_toasts[i]), w - 24) + 12f);
                var r = new Rect(x, top ? y : y + 44 - h, w, h);
                Ui.Fill(r, new Color(0, 0, 0, 0.75f));
                GUI.Label(new Rect(r.x + 12, r.y, r.width - 24, r.height), _toasts[i], Ui.Center);
                y += top ? h + 6 : -h - 6;
            }
        }

        // ==================================================================
        // Поток игры
        // ==================================================================

        public void NewGame(int difficulty = 0)
        {
            SaveSystem.KeepAsPrevious();
            SetSession(GameSession.NewGame(Content, (uint)DateTime.Now.Ticks));
            Session.State.Difficulty = difficulty;
            Session.SetFlag(StoryContent.FlagShoreStart);
            float heading = World.PlaceHeroAtOpening();
            WorldView.SyncHero();
            WorldView.Face(heading);
            StoryEventDef intro = Session.NextEvent(EventTrigger.NewGame, null);
            if (intro != null) ShowEvent(intro, GoToMapOrPlace);
            else GoToMapOrPlace();
        }

        public void ContinueGame()
        {
            GameState state = SaveSystem.Load();
            if (state == null)
            {
                Toast("Сохранение не найдено или устарело.");
                return;
            }
            Open(state);
        }

        /// <summary>Вернуть партию, которую сменила «Новая игра». Текущая при этом становится прошлой.</summary>
        public void RestorePrevious()
        {
            Save();
            if (!SaveSystem.SwapWithPrevious()) { Toast("Прошлая партия не читается."); return; }
            ContinueGame();
        }

        /// <summary>Войско погибло, но сложность позволяет вернуться к партии перед этой битвой.</summary>
        public bool CanRetryLostBattle { get { return Session != null && Session.IsDefeat && Session.Difficulty.CanRetryLostBattle && SaveSystem.HasBattleSave; } }

        public void RetryLostBattle()
        {
            GameState state = SaveSystem.LoadBeforeBattle();
            if (state == null) { Toast("Запись перед битвой не читается."); return; }
            Open(state);
        }

        private void Open(GameState state)
        {
            state.Hero.Name = Names.Hero; // в старых сохранениях осталось прежнее имя
            foreach (JournalEntry j in state.Journal) j.Text = Names.RenameHero(j.Text);
            SetSession(new GameSession(Content, state));
            GoToMapOrPlace();
        }

        public void Save()
        {
            _worldSaveTimer = 0f;
            if (Session != null) SaveSystem.Save(Session.State);
        }

        public void OpenSettings()
        {
            _settingsBack = Screen;
            Screen = ScreenId.Settings;
        }

        public void CloseSettings()
        {
            GameSettings.Save();
            Save();
            Screen = _settingsBack;
        }

        public void GoToMainMenu()
        {
            Save();
            EndBattleView();
            Screen = ScreenId.MainMenu;
        }

        /// <summary>Открыть экран, который соответствует текущей точке карты.</summary>
        public void GoToMapOrPlace()
        {
            if (Session.IsVictory) { Screen = ScreenId.End; return; }
            if (Session.IsDefeat) { Screen = ScreenId.End; return; }
            Save();
            if (World.HeroIsHere) { Screen = ScreenId.World; return; }
            MapNodeDef node = Session.CurrentNode;
            if (node.Type == NodeType.Settlement) Screen = ScreenId.Settlement;
            else if (node.Type == NodeType.SpiritPlace) Screen = ScreenId.Shrine;
            else Screen = ScreenId.Map;
        }

        public void OpenMap()
        {
            Save();
            Screen = World.HeroIsHere ? ScreenId.World : ScreenId.Map;
        }

        /// <summary>Экран героев. Открывается из стойбища или с карты и возвращает туда же.</summary>
        public void OpenChampions()
        {
            _championsBack = Screen;
            _champions.Open(Session);
            Screen = ScreenId.Champions;
        }

        /// <summary>Развитие, снаряжение, бестиарий, журнал. Закрывается туда, откуда открыли.</summary>
        public void OpenHero(HeroTab tab)
        {
            if (Screen != ScreenId.Hero) { _heroBack = Screen; _toasts.Clear(); } // сообщения из мира не должны закрывать вкладки
            _hero.Open(tab);
            Screen = ScreenId.Hero;
        }

        public void CloseHero()
        {
            Save();
            Screen = _heroBack;
        }

        /// <summary>Управлять следующим героем отряда.</summary>
        public void NextHero()
        {
            string msg;
            Session.NextActive(out msg);
            Toast(msg);
        }

        public void CloseChampions()
        {
            Save();
            Screen = _championsBack;
        }

        /// <summary>Места в войске, расстановка перед боем и управляющий. Закрывается туда, откуда открыли.</summary>
        public void OpenArmy()
        {
            _armyBack = Screen;
            _army.Open();
            Screen = ScreenId.Army;
        }

        public void CloseArmy()
        {
            Save();
            Screen = _armyBack;
        }

        /// <summary>Мастерская и добыча: только из стойбища.</summary>
        public void OpenWorkshop() { Screen = ScreenId.Workshop; }

        public void CloseWorkshop()
        {
            Save();
            Screen = ScreenId.Settlement;
        }

        public void TravelTo(string nodeId)
        {
            string from = Session.State.CurrentNodeId;
            TravelResult r = Session.Travel(nodeId);
            Toast(r.Message);
            if (!r.Success) return;
            PlaceHeroInWorld(nodeId, from);
            StoryEventDef ev = World.HeroIsHere ? null : Session.NextEvent(EventTrigger.EnterNode, nodeId); // в открытом мире — см. FightFoe
            if (ev != null) ShowEvent(ev, AfterArrival);
            else AfterArrival();
        }

        private void PlaceHeroInWorld(string nodeId, string fromNodeId = null)
        {
            EnterLand(nodeId);
            if (!World.HeroIsHere) return; // эта земля пока только на карте
            float heading = World.PlaceHeroAt(nodeId, fromNodeId);
            WorldView.SyncHero();
            WorldView.Face(heading);
        }

        private void AfterArrival()
        {
            // В открытом мире жители говорят с героем, когда он войдёт в само стойбище
            if (Session.CurrentNode.Type == NodeType.Settlement && !World.HeroIsHere) ShowSettlementEventsThen(GoToMapOrPlace);
            else GoToMapOrPlace();
        }

        /// <summary>Просьбы жителей показываются по очереди при заходе в стойбище, но не больше двух: остальные подождут.</summary>
        public void ShowSettlementEventsThen(Action then, int limit = 2)
        {
            if (limit <= 0) { then(); return; }
            StoryEventDef ev = Session.NextEvent(EventTrigger.VisitSettlement, Session.CurrentNode.Id);
            if (ev == null) { then(); return; }
            ShowEvent(ev, () => ShowSettlementEventsThen(then, limit - 1));
        }

        public void ShowEvent(StoryEventDef ev, Action then)
        {
            CurrentEvent = ev;
            CurrentChoiceResult = null;
            _afterEvent = then;
            Screen = ScreenId.Event;
        }

        /// <summary>Игрок выбрал вариант (или -1 — «Далее» в событии без выбора).</summary>
        public void ChooseInEvent(int index)
        {
            if (CurrentEvent.Choices.Count == 0 || index < 0)
            {
                Session.MarkEventFired(CurrentEvent);
                FinishEvent(null);
                return;
            }
            CurrentChoiceResult = Session.ApplyChoice(CurrentEvent, index);
            Save();
        }

        /// <summary>Закрыть экран события после показа результата выбора.</summary>
        public void FinishEvent(string startEncounter)
        {
            string enc = startEncounter ?? (CurrentChoiceResult != null ? CurrentChoiceResult.StartEncounterId : null);
            Action then = _afterEvent;
            CurrentEvent = null;
            CurrentChoiceResult = null;
            _afterEvent = null;
            if (!string.IsNullOrEmpty(enc)) StartBattle(enc);
            else if (then != null) then();
            else GoToMapOrPlace();
        }

        // ==================================================================
        // Бой
        // ==================================================================

        /// <summary>Вылазка: герой один против передового отряда. После неё начинается битва на гексах.</summary>
        public void StartSkirmish(string encounterId)
        {
            string reason;
            if (!Session.CanSkirmish(encounterId, out reason))
            {
                Toast(reason);
                return;
            }
            Save();
            _toasts.Clear();
            WorldPoint center = SkirmishStage.Find(_worldMap, SkirmishStage.Anchor(_worldMap.Def, encounterId));
            // Враги идут с той стороны, где озеро и туман
            CurrentSkirmish = Session.CreateSkirmish(encounterId, center, Mathf.PI, (p, dx, dz) => _worldMap.Move(p, dx, dz));
            SkirmishResult = null;
            Screen = ScreenId.Skirmish;
            WorldView.SceneryOnly = true;
            WorldView.SetVisible(true);
            // Герою доступно лучшее каждого вида, герой отряда дерётся своим
            SkirmishView.Begin(CurrentSkirmish, _worldMap, WorldView.Materials, _camera,
                HeroLook.For(Session, Session.ActiveChampion), Session.ActiveChampion == null ? Session.HeroBestWeapons() : new List<WeaponDef>());
            SkirmishView.WeaponTaken = w => { string msg; Session.EquipHero(w.Id, out msg); };
        }

        /// <summary>Вылазка закончена, начинается битва армий.</summary>
        public void BattleAfterSkirmish()
        {
            string encounterId = CurrentSkirmish.EncounterId;
            SkirmishView.End();
            CurrentSkirmish = null;
            SkirmishResult = null;
            StartBattle(encounterId);
        }

        public void StartBattle(string encounterId)
        {
            if (!Session.CanFight)
            {
                Toast("Некому сражаться: воины ранены или в походе.");
                return;
            }
            Save();
            SaveSystem.SaveBeforeBattle(Session.State);
            CurrentBattle = Session.CreateBattle(encounterId);
            _lastEncounterId = encounterId;
            WorldView.SetVisible(false);
            var looks = new Dictionary<string, HeroLook>();
            foreach (ChampionState ch in Session.State.Champions) looks[ch.Id] = HeroLook.For(Session, ch);
            BattleView.Build(CurrentBattle, _camera, WorldView.Materials, LandOf(encounterId), looks);
            AutoBattle = false;
            _aiTimer = EnemyTurnDelay;
            _tip = null;
            _tipEvents = CurrentBattle.Events.Count;
            Screen = ScreenId.Battle;
            GameAudio.Play(Sfx.Horn, 1f, 0f);
        }

        /// <summary>Земля, где стоит этот враг: от неё зависят краски поля боя.</summary>
        private WorldDef LandOf(string encounterId)
        {
            return _worldDefs.Find(d => d.Foes.Exists(f => f.EncounterId == encounterId)) ?? World.Def;
        }

        /// <summary>Подсказка для хода игрока или null. Гаснет, когда он сделал то, о чём она говорит.</summary>
        public BattleTip Tip { get { return GameSettings.Tips && !AutoBattle ? _tip : null; } }

        public void DismissTip()
        {
            if (_tip != null) BattleTips.MarkSeen(Session, _tip.Id);
            _tip = null;
        }

        /// <summary>Игрок навёл мышь на врага и увидел, докуда тот достаёт.</summary>
        public void ThreatShown()
        {
            if (_tip != null && _tip.Id == BattleTips.Threat) DismissTip();
        }

        private void ObserveTips()
        {
            for (; _tipEvents < CurrentBattle.Events.Count; _tipEvents++)
                if (Tip != null) BattleTips.Observe(Session, CurrentBattle, _tip, CurrentBattle.Events[_tipEvents]);
            if (_tip != null && (BattleTips.IsSeen(Session, _tip.Id) || CurrentBattle.Outcome != BattleOutcome.InProgress)) _tip = null;
            if (CurrentBattle.IsPlayerTurn && !BattleView.Busy) _tip = BattleTips.Current(Session, CurrentBattle);
        }

        /// <summary>Довести битву до конца без показа и открыть итоги.</summary>
        public void FinishQuickly()
        {
            if (CurrentBattle == null) return;
            BattleAI.PlayOut(CurrentBattle);
            if (CurrentBattle.Outcome != BattleOutcome.InProgress) FinishBattle();
        }

        public void FinishBattle()
        {
            if (CurrentBattle == null) return;
            Session.RepeatFight = _worldFoe != null && string.IsNullOrEmpty(_worldFoe.NodeId) && World.IsDefeated(_worldFoe);
            LastReport = Session.FinishBattle(CurrentBattle);
            if (LastReport.LevelsGained > 0) GameAudio.Play(Sfx.LevelUp, 1f, 0f);
            if (LastReport.LevelsGained > 0) LastReport.Messages.Add("Новый уровень! Выберите умение: клавиша K.");
            if (CurrentBattle.Outcome != BattleOutcome.PlayerWon && !Session.IsDefeat)
            {
                Session.ReturnToSettlement();
                PlaceHeroInWorld(Session.State.CurrentNodeId);
                LastReport.Messages.Add("Армия отходит в " + Names.Camp + ".");
            }
            if (CurrentBattle.Outcome == BattleOutcome.PlayerWon && _worldFoe != null) World.MarkDefeated(_worldFoe);
            _worldFoe = null;
            EndBattleView();
            Save();
            Screen = ScreenId.Report;
        }

        private void EndBattleView()
        {
            if (BattleView != null) BattleView.Clear();
            CurrentBattle = null;
        }

        public void CloseReport()
        {
            string encId = LastReport != null && LastReport.Outcome == BattleOutcome.PlayerWon ? _lastEncounterId : null;
            ShowAfterBattleEvents(encId);
        }

        /// <summary>После одного боя может идти несколько сцен: судьба сотника, потом финал.</summary>
        private void ShowAfterBattleEvents(string encounterId)
        {
            StoryEventDef after = encounterId != null ? Session.NextEvent(EventTrigger.AfterBattle, encounterId) : null;
            if (after != null) ShowEvent(after, () => ShowAfterBattleEvents(encounterId));
            else GoToMapOrPlace();
        }

        public void NewGameAfterEnd()
        {
            // Проигранную битву можно переиграть и потом: «Продолжить» приведёт на тот же экран
            if (!CanRetryLostBattle) SaveSystem.Delete();
            Session = null;
            World = null;
            Screen = ScreenId.MainMenu;
        }
    }
}
