using System;
using System.Collections.Generic;
using UnityEngine;
using Valkyrie.Core.Battle;
using Valkyrie.Core.Campaign;
using Valkyrie.Core.Content;
using Valkyrie.Core.Data;
using Valkyrie.Game.Screens;
using Valkyrie.Game.UI;
using Valkyrie.Game.Views;

namespace Valkyrie.Game
{
    public enum ScreenId
    {
        MainMenu,
        Map,
        Settlement,
        Shrine,
        Event,
        Battle,
        Champions,
        Report,
        End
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

        private readonly MainMenuScreen _mainMenu = new MainMenuScreen();
        private readonly MapScreen _map = new MapScreen();
        private readonly SettlementScreen _settlement = new SettlementScreen();
        private readonly ShrineScreen _shrine = new ShrineScreen();
        private readonly EventScreen _event = new EventScreen();
        private readonly BattleScreen _battle = new BattleScreen();
        private readonly ChampionScreen _champions = new ChampionScreen();
        private ScreenId _championsBack = ScreenId.Map;
        private readonly ReportScreen _report = new ReportScreen();
        private readonly EndScreen _end = new EndScreen();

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
            Screen = ScreenId.MainMenu;
        }

        private void Update()
        {
            if (_toasts.Count > 0)
            {
                _toastTimer -= Time.deltaTime;
                if (_toastTimer <= 0)
                {
                    _toasts.RemoveAt(0);
                    _toastTimer = 3f;
                }
            }

            if (Screen == ScreenId.Battle && CurrentBattle != null && CurrentBattle.Outcome == BattleOutcome.InProgress)
            {
                bool botTurn = CurrentBattle.IsEnemyTurn || (AutoBattle && CurrentBattle.IsPlayerTurn);
                if (botTurn)
                {
                    _aiTimer -= Time.deltaTime;
                    if (_aiTimer <= 0f)
                    {
                        _aiTimer = AutoBattle ? EnemyTurnDelay * 0.5f : EnemyTurnDelay;
                        BattleAI.TakeTurn(CurrentBattle);
                    }
                }
                else
                {
                    _aiTimer = EnemyTurnDelay;
                }
            }
        }

        private void OnGUI()
        {
            Ui.Begin();
            Ui.Fill(new Rect(0, 0, Ui.Width, Ui.Height), Screen == ScreenId.Battle ? Color.clear : Ui.Background);
            switch (Screen)
            {
                case ScreenId.MainMenu: _mainMenu.Draw(this); break;
                case ScreenId.Map: _map.Draw(this); break;
                case ScreenId.Settlement: _settlement.Draw(this); break;
                case ScreenId.Shrine: _shrine.Draw(this); break;
                case ScreenId.Event: _event.Draw(this); break;
                case ScreenId.Battle: _battle.Draw(this); break;
                case ScreenId.Champions: _champions.Draw(this); break;
                case ScreenId.Report: _report.Draw(this); break;
                case ScreenId.End: _end.Draw(this); break;
            }
            DrawToasts();
        }

        // ==================================================================
        // Сообщения
        // ==================================================================

        public void Toast(string message)
        {
            if (string.IsNullOrEmpty(message)) return;
            if (_toasts.Count == 0) _toastTimer = 3f;
            _toasts.Add(message);
            if (_toasts.Count > 4) _toasts.RemoveAt(0);
        }

        private void DrawToasts()
        {
            float y = Ui.Height - 60;
            for (int i = _toasts.Count - 1; i >= 0; i--)
            {
                var r = new Rect(Ui.Width / 2 - 380, y, 760, 44);
                Ui.Fill(r, new Color(0, 0, 0, 0.75f));
                GUI.Label(r, _toasts[i], Ui.Center);
                y -= 50;
            }
        }

        // ==================================================================
        // Поток игры
        // ==================================================================

        public void NewGame()
        {
            Session = GameSession.NewGame(Content, (uint)DateTime.Now.Ticks);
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
            Session = new GameSession(Content, state);
            GoToMapOrPlace();
        }

        public void Save()
        {
            if (Session != null) SaveSystem.Save(Session.State);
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
            MapNodeDef node = Session.CurrentNode;
            if (node.Type == NodeType.Settlement) Screen = ScreenId.Settlement;
            else if (node.Type == NodeType.SpiritPlace) Screen = ScreenId.Shrine;
            else Screen = ScreenId.Map;
        }

        public void OpenMap()
        {
            Save();
            Screen = ScreenId.Map;
        }

        /// <summary>Экран героев. Открывается из стойбища или с карты и возвращает туда же.</summary>
        public void OpenChampions()
        {
            _championsBack = Screen;
            _champions.Open(Session);
            Screen = ScreenId.Champions;
        }

        public void CloseChampions()
        {
            Save();
            Screen = _championsBack;
        }

        public void TravelTo(string nodeId)
        {
            TravelResult r = Session.Travel(nodeId);
            Toast(r.Message);
            if (!r.Success) return;
            StoryEventDef ev = Session.NextEvent(EventTrigger.EnterNode, nodeId);
            if (ev != null) ShowEvent(ev, AfterArrival);
            else AfterArrival();
        }

        private void AfterArrival()
        {
            MapNodeDef node = Session.CurrentNode;
            if (node.Type == NodeType.Settlement)
            {
                ShowSettlementEventsThen(() => GoToMapOrPlace());
                return;
            }
            GoToMapOrPlace();
        }

        /// <summary>Просьбы жителей показываются по очереди при заходе в стойбище.</summary>
        public void ShowSettlementEventsThen(Action then)
        {
            StoryEventDef ev = Session.NextEvent(EventTrigger.VisitSettlement, Session.CurrentNode.Id);
            if (ev == null) { then(); return; }
            ShowEvent(ev, () => ShowSettlementEventsThen(then));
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

        public void StartBattle(string encounterId)
        {
            if (!Session.CanFight)
            {
                Toast("Некому сражаться: все воины ранены. Вылечите их в стойбище.");
                return;
            }
            Save();
            CurrentBattle = Session.CreateBattle(encounterId);
            BattleView.Build(CurrentBattle, _camera);
            AutoBattle = false;
            _aiTimer = EnemyTurnDelay;
            Screen = ScreenId.Battle;
        }

        public void FinishBattle()
        {
            if (CurrentBattle == null) return;
            LastReport = Session.FinishBattle(CurrentBattle);
            if (CurrentBattle.Outcome != BattleOutcome.PlayerWon && !Session.IsDefeat)
            {
                Session.ReturnToSettlement();
                LastReport.Messages.Add("Армия отходит в " + Names.Camp + ".");
            }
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
            string encId = LastReport != null && LastReport.Outcome == BattleOutcome.PlayerWon ? FindLastEncounterId() : null;
            StoryEventDef after = encId != null ? Session.NextEvent(EventTrigger.AfterBattle, encId) : null;
            if (after != null) ShowEvent(after, GoToMapOrPlace);
            else GoToMapOrPlace();
        }

        private string FindLastEncounterId()
        {
            MapNodeDef node = Session.CurrentNode;
            if (!string.IsNullOrEmpty(node.EncounterId)) return node.EncounterId;
            if (node.Type == NodeType.SpiritPlace) return GameSession.SpiritEncounterId;
            return null;
        }

        public void NewGameAfterEnd()
        {
            SaveSystem.Delete();
            Screen = ScreenId.MainMenu;
        }
    }
}
