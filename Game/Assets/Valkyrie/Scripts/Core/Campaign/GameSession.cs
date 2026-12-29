using System;
using System.Collections.Generic;
using Valkyrie.Core.Battle;
using Valkyrie.Core.Content;
using Valkyrie.Core.Data;
using Valkyrie.Core.Util;

namespace Valkyrie.Core.Campaign
{
    /// <summary>Итоги перехода по карте.</summary>
    public class TravelResult
    {
        public bool Success;
        public string Message;
        public int ProvisionsSpent;
        public bool Hungry;
    }

    /// <summary>Итоги применения выбора в событии.</summary>
    public class ChoiceResult
    {
        public readonly List<string> Messages = new List<string>();
        public string StartEncounterId; // если выбор начинает бой
    }

    /// <summary>Что случилось с одним отрядом в бою.</summary>
    public class SquadReport
    {
        public string Name;
        public int Before;
        public int Killed;
        public int Wounded;
        public int After;
        public bool Destroyed;
        public bool BecameVeteran;
        public bool WasVeteran;
    }

    public class BattleReport
    {
        public BattleOutcome Outcome;
        public string EncounterName;
        public int Gold;
        public int Provisions;
        public int Experience;
        public int MoraleChange;
        public int LevelsGained;
        public readonly List<SquadReport> Squads = new List<SquadReport>();
        public readonly List<ChampionReport> Champions = new List<ChampionReport>();
        public readonly List<string> Messages = new List<string>();
    }

    /// <summary>
    /// Правила кампании поверх GameState: карта, стойбище, события, итоги боёв.
    /// Unity-слой вызывает только эти методы и ничего не меняет в состоянии напрямую.
    /// </summary>
    public partial class GameSession
    {
        public readonly GameContent Content;
        public readonly GameState State;

        public GameSession(GameContent content, GameState state)
        {
            Content = content;
            State = state;
            PrepareHero();
            PrepareBag();
            PrepareArmy();
            UnlockRecruits(null); // в сохранениях прежних версий этих воинов ещё не было
        }

        /// <summary>Сложность партии. Её можно менять по ходу игры.</summary>
        public DifficultyDef Difficulty { get { return DifficultyDef.For(State.Difficulty); } }

        public CampaignSettings Settings { get { return Content.Settings; } }

        // ==================================================================
        // Новая игра
        // ==================================================================

        public static GameSession NewGame(GameContent content, uint seed)
        {
            CampaignSettings s = content.Settings;
            var st = new GameState
            {
                Random = new GameRandom(seed),
                Gold = s.StartGold,
                Provisions = s.StartProvisions,
                Morale = s.StartMorale,
                CurrentNodeId = s.StartNodeId
            };
            st.Hero.Name = Names.Hero;
            st.Hero.Leadership = s.StartLeadership;
            st.Hero.MaxMana = s.StartMana;
            st.Hero.Mana = s.StartMana;
            st.Hero.Spells.AddRange(s.StartingSpells);

            var session = new GameSession(content, st);
            foreach (StartingSquad sq in s.StartingArmy) session.AddSquad(sq.UnitId, sq.Count, false);

            foreach (MapNodeDef n in content.NodeList)
                st.Nodes.Add(new NodeState { Id = n.Id, Revealed = n.StartsRevealed, Visited = n.Id == s.StartNodeId });

            // Кого можно нанять в стойбище
            st.Settlement.Recruits.Add(new RecruitSlot { UnitId = DefaultContent.Spearman, Available = 20, RegenPerRest = 6 });
            st.Settlement.Recruits.Add(new RecruitSlot { UnitId = DefaultContent.Archer, Available = 12, RegenPerRest = 4 });
            st.Settlement.Recruits.Add(new RecruitSlot { UnitId = DefaultContent.Rider, Available = 4, RegenPerRest = 2 });
            return session;
        }

        // ==================================================================
        // Общие запросы
        // ==================================================================

        public bool HasFlag(string flag) { return !string.IsNullOrEmpty(flag) && State.Flags.Contains(flag); }

        public void SetFlag(string flag)
        {
            if (!string.IsNullOrEmpty(flag) && !State.Flags.Contains(flag)) State.Flags.Add(flag);
        }

        public NodeState NodeState(string id)
        {
            foreach (NodeState n in State.Nodes) if (n.Id == id) return n;
            var created = new NodeState { Id = id, Revealed = true };
            State.Nodes.Add(created);
            return created;
        }

        public MapNodeDef CurrentNode { get { return Content.Node(State.CurrentNodeId); } }

        public int ClearedBattles
        {
            get
            {
                int n = 0;
                foreach (NodeState ns in State.Nodes)
                {
                    if (!ns.Cleared) continue;
                    MapNodeDef def;
                    if (Content.Nodes.TryGetValue(ns.Id, out def) && def.Type == NodeType.Battle) n++;
                }
                return n;
            }
        }

        public int TotalUnits
        {
            get { int n = 0; foreach (Squad s in State.Army) if (!s.IsAway) n += s.Count; return n; }
        }

        public int LeadershipUsed
        {
            get
            {
                int n = ChampionLeadershipUsed;
                foreach (Squad s in State.Army) n += (s.Count + s.Wounded) * Content.Unit(s.UnitId).LeadershipCost;
                return n;
            }
        }

        public int LeadershipFree { get { return Math.Max(0, State.Hero.Leadership - LeadershipUsed); } }

        public bool IsVictory { get { return HasFlag(Settings.VictoryFlag); } }

        /// <summary>Поражение: в армии не осталось ни одного воина, даже раненого, и ни одного героя на ногах. Управляющего можно вернуть в войско, поэтому с ним игра продолжается.</summary>
        public bool IsDefeat
        {
            get
            {
                int n = 0;
                foreach (Squad s in State.Army) n += s.Count + s.Wounded;
                ChampionState governor = Governor;
                return n <= 0 && !HasStandingChampion && (governor == null || governor.IsDown);
            }
        }

        /// <summary>Есть кому выйти в бой (раненые не воюют).</summary>
        public bool CanFight { get { return TotalUnits > 0 || HasStandingChampion; } }

        public bool Meets(Requirement r)
        {
            if (r == null) return true;
            if (!string.IsNullOrEmpty(r.FlagSet) && !HasFlag(r.FlagSet)) return false;
            if (!string.IsNullOrEmpty(r.FlagNotSet) && HasFlag(r.FlagNotSet)) return false;
            if (!string.IsNullOrEmpty(r.ClearedNode) && !NodeState(r.ClearedNode).Cleared) return false;
            if (!string.IsNullOrEmpty(r.EventSeen) && !EventSeen(r.EventSeen)) return false;
            if (!string.IsNullOrEmpty(r.ChampionPresent) && FindChampion(r.ChampionPresent) == null) return false;
            if (!string.IsNullOrEmpty(r.ChampionAbsent) && FindChampion(r.ChampionAbsent) != null) return false;
            if (State.Day < r.MinDay) return false;
            if (r.NewDay && State.Day <= State.LastEventDay) return false;
            if (ClearedBattles < r.MinClearedBattles) return false;
            if (State.Gold < r.MinGold) return false;
            if (State.Provisions < r.MinProvisions) return false;
            return true;
        }

        public bool EventSeen(string id) { return State.FiredEvents.Contains(id); }

        /// <summary>Партия только началась: герой ещё не взял отцовское копьё.</summary>
        public bool HeroIsUnarmed { get { return HasFlag(StoryContent.FlagShoreStart) && !HasFlag(StoryContent.FlagSpearTaken); } }

        public string SquadName(Squad s)
        {
            if (s.IsVeteran && !string.IsNullOrEmpty(s.VeteranName)) return s.VeteranName;
            return Content.Unit(s.UnitId).NamePlural;
        }

        public void ChangeMorale(int delta)
        {
            State.Morale = Math.Max(0, Math.Min(100, State.Morale + delta));
        }

        public static string MoraleLabel(int morale)
        {
            if (morale >= 85) return "Боевой дух высок";
            if (morale >= 65) return "Бодры";
            if (morale >= 35) return "Спокойны";
            if (morale >= 15) return "Ропщут";
            return "На грани бегства";
        }

        // ==================================================================
        // Армия
        // ==================================================================

        public Squad AddSquad(string unitId, int count, bool trained)
        {
            // Новобранцы вливаются в обычный отряд того же типа, но не в ветеранский: обученные и нет стоят вместе
            foreach (Squad s in State.Army)
            {
                if (s.UnitId == unitId && !s.IsVeteran && !s.IsAway)
                {
                    s.Count += count;
                    SetTrained(s, s.TrainedCount + (trained ? count : 0));
                    return s;
                }
            }
            if (State.Army.Count >= Settings.MaxSquads) return null;
            var sq = new Squad { Uid = State.NextSquadUid++, UnitId = unitId, Count = count, Trained = trained, TrainedCount = trained ? count : 0 };
            State.Army.Add(sq);
            return sq;
        }

        public Squad FindSquad(int uid)
        {
            foreach (Squad s in State.Army) if (s.Uid == uid) return s;
            return null;
        }

        private void RemoveEmptySquads()
        {
            State.Army.RemoveAll(s => s.Count <= 0 && s.Wounded <= 0);
        }

        public string MakeVeteranName(Squad squad)
        {
            GameRandom r = State.Random;
            string name = Names.VeteranSyllablesStart[r.Range(0, Names.VeteranSyllablesStart.Length - 1)]
                        + Names.VeteranSyllablesEnd[r.Range(0, Names.VeteranSyllablesEnd.Length - 1)];
            string epithet = Names.VeteranEpithetsGenitive[r.Range(0, Names.VeteranEpithetsGenitive.Length - 1)];
            UnitDef def = Content.Unit(squad.UnitId);
            return def.NamePlural + " " + name + "а " + epithet; // «Копейщики Аргана Стойкого»
        }

        // ==================================================================
        // Герой
        // ==================================================================

        public int XpToNextLevel { get { return (int)(Settings.BaseXpToLevel * Math.Pow(State.Hero.Level, 1.5) * (State.Hero.Level >= Settings.SlowLevelsFrom ? Settings.SlowLevelsFactor : 1)); } }

        /// <summary>Добавить опыт герою. Возвращает число полученных уровней.</summary>
        public int AddHeroExperience(int xp)
        {
            HeroState h = State.Hero;
            h.Experience += Math.Max(0, xp);
            int levels = 0;
            while (h.Experience >= XpToNextLevel)
            {
                h.Experience -= XpToNextLevel;
                h.Level++;
                levels++;
                h.Leadership += Settings.LeadershipPerLevel;
                h.MaxMana += Settings.ManaPerLevel;
                h.Mana = h.MaxMana;
                if (h.Level % 2 == 0) h.AttackBonus++; else h.DefenseBonus++;
                Log(h.Name + ": уровень " + h.Level + ". Можно выбрать новое умение.");
            }
            return levels;
        }

        // ==================================================================
        // Карта
        // ==================================================================

        public List<MapNodeDef> Neighbors(string nodeId)
        {
            var list = new List<MapNodeDef>();
            foreach (MapEdgeDef e in Content.EdgesOf(nodeId))
            {
                string other = e.A == nodeId ? e.B : e.A;
                if (NodeState(other).Revealed) list.Add(Content.Node(other));
            }
            return list;
        }

        public int ProvisionsPerDay
        {
            get { return 1 + TotalUnits / Math.Max(1, Settings.UnitsPerProvision); }
        }

        public bool CanTravel(string nodeId, out string reason)
        {
            reason = null;
            MapEdgeDef edge = Content.EdgeBetween(State.CurrentNodeId, nodeId);
            if (edge == null) { reason = "Туда нет прямой дороги."; return false; }
            MapNodeDef def = Content.Node(nodeId);
            if (!NodeState(nodeId).Revealed) { reason = def.LockedHint ?? "Это место ещё не найдено."; return false; }
            if (!Meets(def.Requirement)) { reason = def.LockedHint ?? "Пока туда не пройти."; return false; }
            return true;
        }

        public TravelResult Travel(string nodeId)
        {
            var result = new TravelResult();
            string reason;
            if (!CanTravel(nodeId, out reason))
            {
                result.Message = reason;
                return result;
            }
            MapEdgeDef edge = Content.EdgeBetween(State.CurrentNodeId, nodeId);
            int need = edge.Days * ProvisionsPerDay;
            PassDays(edge.Days);
            if (State.Provisions >= need)
            {
                State.Provisions -= need;
                result.ProvisionsSpent = need;
                result.Message = "Переход занял " + edge.Days + " дн., съедено " + need + " провизии.";
            }
            else
            {
                result.ProvisionsSpent = State.Provisions;
                State.Provisions = 0;
                result.Hungry = true;
                ChangeMorale(Settings.MoraleHunger * edge.Days);
                result.Message = "Провизии не хватило. Армия голодает, мораль падает.";
            }
            // Долгий путь без отдыха тоже утомляет
            if (edge.Days >= 2) ChangeMorale(-2);

            State.CurrentNodeId = nodeId;
            NodeState(nodeId).Visited = true;
            result.Success = true;
            Log("Переход: " + Content.Node(nodeId).Name + ". " + result.Message);
            return result;
        }

        /// <summary>Есть ли на текущей точке невыигранный бой.</summary>
        public bool CurrentNodeHasBattle
        {
            get
            {
                MapNodeDef n = CurrentNode;
                return !string.IsNullOrEmpty(n.EncounterId) && !NodeState(n.Id).Cleared;
            }
        }

        public bool SpiritBlessingActiveHere
        {
            get { return HasFlag(Settings.BlessingFlag) && CurrentNode.InSpiritLands; }
        }

        // ==================================================================
        // События
        // ==================================================================

        /// <summary>Следующее подходящее событие для триггера (или null).</summary>
        public StoryEventDef NextEvent(EventTrigger trigger, string nodeOrEncounterId)
        {
            StoryEventDef best = null;
            foreach (StoryEventDef e in Content.Events)
            {
                if (e.Trigger != trigger) continue;
                if (e.Once && State.FiredEvents.Contains(e.Id)) continue;
                if ((trigger == EventTrigger.EnterNode || trigger == EventTrigger.VisitSettlement) && e.NodeId != nodeOrEncounterId) continue;
                if (trigger == EventTrigger.AfterBattle && e.EncounterId != nodeOrEncounterId) continue;
                if (!Meets(e.Requirement)) continue;
                if (best == null || e.Priority > best.Priority) best = e;
            }
            return best;
        }

        public bool IsChoiceAvailable(EventChoice choice) { return Meets(choice.Requirement); }

        /// <summary>Отметить событие показанным (для событий без выбора).</summary>
        public void MarkEventFired(StoryEventDef e)
        {
            if (!State.FiredEvents.Contains(e.Id)) State.FiredEvents.Add(e.Id);
            State.LastEventDay = State.Day;
            if (e.Choices.Count == 0) Log(e.Title + ".");
        }

        public ChoiceResult ApplyChoice(StoryEventDef e, int choiceIndex)
        {
            var result = new ChoiceResult();
            MarkEventFired(e);
            if (choiceIndex < 0 || choiceIndex >= e.Choices.Count) return result;
            EventChoice choice = e.Choices[choiceIndex];
            if (!IsChoiceAvailable(choice))
            {
                result.Messages.Add("Этот выбор сейчас недоступен.");
                return result;
            }
            if (!string.IsNullOrEmpty(choice.ResultText)) result.Messages.Add(choice.ResultText);
            Log(e.Title + ": " + choice.Text);
            result.StartEncounterId = ApplyEffects(choice.Effects, result.Messages);
            return result;
        }

        /// <summary>Применить последствия. Возвращает id встречи, если одно из них начинает бой.</summary>
        public string ApplyEffects(List<Effect> effects, List<string> messages)
        {
            string encounter = null;
            foreach (Effect fx in effects)
            {
                switch (fx.Type)
                {
                    case EffectType.Gold:
                        State.Gold = Math.Max(0, State.Gold + fx.Value);
                        messages.Add((fx.Value >= 0 ? "+" : "") + fx.Value + " золота");
                        break;
                    case EffectType.Provisions:
                        State.Provisions = Math.Max(0, State.Provisions + fx.Value);
                        messages.Add((fx.Value >= 0 ? "+" : "") + fx.Value + " провизии");
                        break;
                    case EffectType.Morale:
                        ChangeMorale(fx.Value);
                        messages.Add("Мораль " + (fx.Value >= 0 ? "+" : "") + fx.Value);
                        break;
                    case EffectType.MilitaryPath:
                        State.Settlement.MilitaryPoints += fx.Value;
                        messages.Add(Names.Camp + ": " + Names.PathMilitary + " +" + fx.Value);
                        break;
                    case EffectType.ShamanPath:
                        State.Settlement.ShamanPoints += fx.Value;
                        State.Hero.MaxMana += Settings.ShamanManaPerPoint * fx.Value;
                        messages.Add(Names.Camp + ": " + Names.PathShaman + " +" + fx.Value);
                        break;
                    case EffectType.SetFlag:
                        SetFlag(fx.StringArg);
                        break;
                    case EffectType.HeroExperience:
                    {
                        int lv = AddHeroExperience(fx.Value);
                        messages.Add("Опыт героя +" + fx.Value + (lv > 0 ? " (новый уровень!)" : ""));
                        break;
                    }
                    case EffectType.AddSquad:
                    {
                        Squad sq = AddSquad(fx.StringArg, fx.Value, false);
                        UnitDef def = Content.Unit(fx.StringArg);
                        messages.Add(sq != null ? "В армию вступили: " + def.NamePlural + " ×" + fx.Value
                                                : "Нет места для нового отряда: " + def.NamePlural + " остались в стойбище.");
                        if (sq == null) AddRecruits(fx.StringArg, fx.Value);
                        break;
                    }
                    case EffectType.RecruitPool:
                        AddRecruits(fx.StringArg, fx.Value);
                        messages.Add("Можно нанять ещё: " + Content.Unit(fx.StringArg).NamePlural + " ×" + fx.Value);
                        break;
                    case EffectType.StartEncounter:
                        encounter = fx.StringArg;
                        break;
                    case EffectType.RevealNode:
                        NodeState(fx.StringArg).Revealed = true;
                        break;
                    case EffectType.Leadership:
                        State.Hero.Leadership += fx.Value;
                        messages.Add("Лидерство +" + fx.Value);
                        break;
                    case EffectType.MaxMana:
                        State.Hero.MaxMana += fx.Value;
                        State.Hero.Mana += fx.Value;
                        messages.Add("Мана +" + fx.Value);
                        break;
                    case EffectType.LearnSpell:
                        if (LearnSpell(fx.StringArg)) messages.Add("Новое заклинание: " + Content.Spell(fx.StringArg).Name);
                        break;
                    case EffectType.JoinChampion:
                        messages.Add(JoinChampion(fx.StringArg));
                        break;
                }
            }
            return encounter;
        }

        private void AddRecruits(string unitId, int count)
        {
            foreach (RecruitSlot slot in State.Settlement.Recruits)
            {
                if (slot.UnitId == unitId) { slot.Available += count; return; }
            }
            State.Settlement.Recruits.Add(new RecruitSlot { UnitId = unitId, Available = count, RegenPerRest = 0 });
        }

        // ==================================================================
        // Бой
        // ==================================================================

        public Battle.Battle CreateBattle(string encounterId)
        {
            EncounterDef enc = Content.Encounter(encounterId);
            Battle.Battle b = BattleSetup.Create(Content, State, enc, SpiritBlessingActiveHere, TakeSkirmish(encounterId));
            b.Start();
            RecordEncounter(encounterId);
            return b;
        }

        /// <summary>Идёт бой со стаей, которая забрела на место уже разбитой: награда и опыт вдвое меньше.</summary>
        [NonSerialized] public bool RepeatFight;

        public const int CaptivesMorale = 6; // войско радо, что своих отбили

        /// <summary>Перенести итоги боя в армию: потери, раненые, опыт, ветераны, мораль, награда.</summary>
        public BattleReport FinishBattle(Battle.Battle battle)
        {
            EncounterDef enc = Content.Encounter(battle.EncounterId);
            var report = new BattleReport { Outcome = battle.Outcome, EncounterName = enc.Name };
            bool won = battle.Outcome == BattleOutcome.PlayerWon;
            int share = RepeatFight ? 2 : 1;
            RepeatFight = false;

            State.Hero.Mana = Math.Max(0, battle.HeroMana);
            int woundedPercent = Settings.WoundedPercent + Settings.WoundedPercentShamanBonus * State.Settlement.ShamanPoints + Difficulty.WoundedPercent + (Wears(Content, State, GearPower.MoreWounded) ? MoreWoundedPercent : 0);
            woundedPercent = Math.Max(0, Math.Min(100, woundedPercent));
            if (battle.Outcome == BattleOutcome.PlayerLost) woundedPercent = 0; // поле боя осталось за врагом

            int moraleDelta = 0;
            foreach (BattleUnit bu in battle.Units)
            {
                if (bu.Side != BattleSide.Player) continue;
                Squad sq = FindSquad(bu.SquadUid);
                if (sq == null) continue;

                var sr = new SquadReport { Name = SquadName(sq), Before = sq.Count, WasVeteran = sq.IsVeteran };
                int dead = Math.Max(0, sq.Count - bu.Count), total = sq.Count + sq.Wounded;
                int wounded = dead * woundedPercent / 100;
                sq.Count = bu.Count;
                sq.Wounded += wounded;
                sq.Kills += bu.Kills;
                KeepTrainedShare(sq, total);
                sr.Killed = dead - wounded;
                sr.Wounded = wounded;
                sr.After = sq.Count;

                if (sq.Count <= 0)
                {
                    sr.Destroyed = true;
                    if (sq.IsVeteran)
                    {
                        moraleDelta += HasBuilding(CampBuildings.Memory) ? 0 : Settings.MoraleVeteranLost;
                        State.FallenVeterans.Add(sq.VeteranName);
                        State.FallenVeterans.AddRange(sq.JoinedVeterans);
                        report.Messages.Add(sq.VeteranName + " пали. Армия скорбит.");
                    }
                    else
                    {
                        moraleDelta += Settings.MoraleSquadLost;
                    }
                }
                else if (won)
                {
                    sq.BattlesSurvived++;
                    if (!sq.IsVeteran && sq.BattlesSurvived >= BattlesToVeteran)
                    {
                        sq.IsVeteran = true;
                        sq.VeteranName = MakeVeteranName(sq);
                        sr.BecameVeteran = true;
                        sr.Name = sq.VeteranName;
                        report.Messages.Add("Отряд стал ветеранским: " + sq.VeteranName + ". В стойбище их можно оставить наставниками.");
                    }
                }
                report.Squads.Add(sr);
            }
            int battleExperience = 0;
            foreach (BattleUnit bu in battle.Units)
            {
                if (bu.Side != BattleSide.Enemy) continue;
                battleExperience += bu.StartCount * bu.Def.ExperienceValue;
                RecordFoe(bu.Def.Id, bu.StartCount - bu.Count);
            }
            battleExperience /= share;
            foreach (BattleUnit bu in battle.Units)
                if (bu.ChampionId != null) FinishChampion(bu, won, battleExperience, report);

            // Отряд погиб полностью, но с ранеными: оставляем их в армии до лечения
            RemoveEmptySquads();
            MergeSquads(report.Messages);

            if (won)
            {
                moraleDelta += Settings.MoraleVictory;
                report.Experience = battleExperience + battle.SkirmishExperience;
                report.LevelsGained = AddHeroExperience(report.Experience);
                report.Gold = enc.RewardGold / share;
                report.Provisions = enc.RewardProvisions / share;
                State.Gold += report.Gold;
                State.Provisions += report.Provisions;
                State.BattlesWon++;
                Crafting.WorkDaysUsed = 0; // стало спокойнее, люди снова выходят на работу

                MapNodeDef node = CurrentNode;
                int cleared = ClearedBattles;
                if (node.EncounterId == enc.Id) NodeState(node.Id).Cleared = true;
                if (ClearedBattles > cleared && Array.IndexOf(CampBuildings.NeedCleared, ClearedBattles) >= 0)
                    report.Messages.Add("Люди вернулись в отбитую землю. В стойбище можно поставить новую постройку.");
                HealersAtWork(report.Messages);
                UnlockRecruits(report.Messages);
                string trophy = share == 1 ? TakeTrophy(enc, node.EncounterId == enc.Id) : null;
                if (trophy != null) report.Messages.Add(trophy);
                if (share == 1 && enc.Goal == BattleGoal.Captives)
                {
                    if (battle.CaptivesFreed || battle.CaptivesAt.HasValue) // дошли до них или перебили охрану раньше срока
                    {
                        AddRecruits(DefaultContent.Spearman, enc.Captives);
                        moraleDelta += CaptivesMorale;
                        report.Messages.Add("Пленные свободны: " + enc.Captives + ". Мораль +" + CaptivesMorale + ", а в стойбище их можно позвать в копейщики.");
                    }
                    else report.Messages.Add("Пленных увели. Спасти их не успели.");
                }
                if (share == 1) ApplyEffects(enc.OnVictory, report.Messages);
            }
            else
            {
                moraleDelta += Settings.MoraleDefeat;
                State.BattlesLost++;
                if (enc.IsSpiritChallenge) SetFlag(Settings.SpiritAngryFlag);
            }

            Log((won ? "Победа: " : "Бой не выигран: ") + enc.Name + "." + (won ? " Опыт +" + report.Experience + ", золото +" + report.Gold + "." : ""));
            foreach (string m in report.Messages) Log(m);
            ChangeMorale(moraleDelta);
            report.MoraleChange = moraleDelta;
            return report;
        }

        /// <summary>После отступления армия возвращается в стойбище (без затрат провизии).</summary>
        public void ReturnToSettlement()
        {
            State.CurrentNodeId = Settings.SettlementNodeId;
        }

        // ==================================================================
        // Стойбище
        // ==================================================================

        public bool InSettlement { get { return CurrentNode.Type == NodeType.Settlement; } }

        public RecruitSlot RecruitSlot(string unitId)
        {
            foreach (RecruitSlot s in State.Settlement.Recruits) if (s.UnitId == unitId) return s;
            return null;
        }

        /// <summary>Добавить в стойбище воинов, которых привлекли победы.</summary>
        private void UnlockRecruits(List<string> messages)
        {
            foreach (RecruitUnlock u in Settings.RecruitUnlocks)
            {
                if (RecruitSlot(u.UnitId) != null || !IsCleared(u.NodeId)) continue;
                State.Settlement.Recruits.Add(new RecruitSlot { UnitId = u.UnitId, Available = u.Available, RegenPerRest = u.RegenPerRest });
                if (messages != null) messages.Add("В стойбище теперь можно нанять новый отряд: " + Content.Unit(u.UnitId).NamePlural + ".");
            }
        }

        private bool IsCleared(string nodeId)
        {
            foreach (NodeState n in State.Nodes) if (n.Id == nodeId) return n.Cleared;
            return false;
        }

        /// <summary>После скольких побед отряд становится ветеранским.</summary>
        public int BattlesToVeteran { get { return Settings.BattlesToVeteran - (HasBuilding(CampBuildings.Drill) ? 1 : 0); } }

        public int MilitaryDiscountPercent
        {
            get { return Math.Min(Settings.MaxMilitaryDiscount, State.Settlement.MilitaryPoints * Settings.MilitaryDiscountPerPoint); }
        }

        public int RecruitPrice(string unitId)
        {
            int baseCost = Content.Unit(unitId).RecruitCost;
            return Math.Max(1, baseCost * (100 - MilitaryDiscountPercent - GovernorRecruitDiscount) / 100);
        }

        /// <summary>Есть ли в стойбище наставник для этого типа воинов.</summary>
        public bool HasMentorFor(string unitId)
        {
            foreach (Mentor m in State.Settlement.Mentors) if (m.UnitId == unitId) return true;
            return false;
        }

        public int MaxRecruitable(string unitId)
        {
            RecruitSlot slot = RecruitSlot(unitId);
            if (slot == null) return 0;
            int byPool = slot.Available;
            int byGold = State.Gold / RecruitPrice(unitId);
            int byLeadership = LeadershipFree / Math.Max(1, Content.Unit(unitId).LeadershipCost);
            return Math.Max(0, Math.Min(byPool, Math.Min(byGold, byLeadership)));
        }

        public bool Recruit(string unitId, int count, out string message)
        {
            message = null;
            if (!InSettlement) { message = "Нанимать можно только в стойбище."; return false; }
            if (count <= 0) { message = "Сколько нанять?"; return false; }
            if (count > MaxRecruitable(unitId)) { message = "Не хватает золота, лидерства или желающих."; return false; }
            bool trained = HasMentorFor(unitId);
            Squad sq = AddSquad(unitId, count, trained);
            if (sq == null) { message = "В армии нет места для нового отряда (максимум " + Settings.MaxSquads + ")."; return false; }
            RecruitSlot(unitId).Available -= count;
            State.Gold -= count * RecruitPrice(unitId);
            message = "Нанято: " + Content.Unit(unitId).NamePlural + " ×" + count + (trained ? " (обучены наставником)" : "") + ".";
            return true;
        }

        public int HealCost(Squad sq)
        {
            int per = Math.Max(1, RecruitPrice(sq.UnitId) * Settings.HealCostPercent / 100);
            return WithHealDiscount(per * sq.Wounded);
        }

        private int WithHealDiscount(int cost) { return cost <= 0 ? 0 : Math.Max(1, cost * (100 - GovernorHealDiscount) / 100); }

        public bool Heal(Squad sq, out string message)
        {
            message = null;
            if (!InSettlement) { message = "Лечить можно только в стойбище."; return false; }
            if (sq.IsAway) { message = "Отряд в походе."; return false; }
            if (sq.Wounded <= 0) { message = "Раненых нет."; return false; }
            int cost = HealCost(sq);
            if (State.Gold < cost) { message = "Не хватает золота на лечение."; return false; }
            State.Gold -= cost;
            message = SquadName(sq) + ": в строй вернулись " + sq.Wounded + ".";
            sq.Count += sq.Wounded;
            sq.Wounded = 0;
            return true;
        }

        public bool BuyProvisions(int amount, out string message)
        {
            message = null;
            if (!InSettlement) { message = "Провизию продают только в стойбище."; return false; }
            int cost = amount * Settings.ProvisionPrice;
            if (amount <= 0 || State.Gold < cost) { message = "Не хватает золота."; return false; }
            State.Gold -= cost;
            State.Provisions += amount;
            message = "Куплено " + amount + " провизии за " + cost + " золота.";
            return true;
        }

        /// <summary>Отдых в стойбище: день проходит, мана и мораль восстанавливаются, приходят новобранцы.</summary>
        public void Rest(out string message)
        {
            PassDays(1);
            State.Hero.Mana = State.Hero.MaxMana;
            ChangeMorale(Settings.MoraleRest);
            foreach (RecruitSlot s in State.Settlement.Recruits) s.Available += s.RegenPerRest;
            message = "Армия отдохнула. Мана восстановлена, мораль выросла, пришли новые добровольцы.";
            if (TotalUnits < Settings.VolunteersBelow && State.Gold < RecruitPrice(DefaultContent.Spearman) * Settings.VolunteersPerRest
                && LeadershipFree >= Content.Unit(DefaultContent.Spearman).LeadershipCost * Settings.VolunteersPerRest
                && AddSquad(DefaultContent.Spearman, Settings.VolunteersPerRest, false) != null)
                message = "Армия отдохнула. Войско поредело, а платить нечем: " + Settings.VolunteersPerRest + " копейщика пришли сами, без платы.";
        }

        /// <summary>Оставить ветеранов наставниками навсегда. Если в строю несколько ветеранских отрядов, остаётся один из них.</summary>
        public bool LeaveAsMentor(Squad sq, out string message)
        {
            message = null;
            if (!InSettlement) { message = "Наставников оставляют только в стойбище."; return false; }
            if (sq.IsAway) { message = "Отряд в походе."; return false; }
            if (!sq.IsVeteran) { message = "Наставниками могут стать только ветераны."; return false; }
            string name = MentorName(sq);
            State.Settlement.Mentors.Add(new Mentor { Name = name, UnitId = sq.UnitId, Count = MentorCount(sq) });
            DetachMentors(sq);
            message = name + " остаются в стойбище. Новые " + Content.Unit(sq.UnitId).NamePlural.ToLowerInvariant()
                      + " будут приходить обученными (+" + Settings.MentorTrainedAttackBonus + " к атаке).";
            return true;
        }

        // ==================================================================
        // Дух-хозяин
        // ==================================================================

        public bool CanMakeOffering
        {
            get
            {
                return CurrentNode.Type == NodeType.SpiritPlace && !HasFlag(Settings.BlessingFlag) && !SpiritDefeated
                       && !HasFlag(Settings.SpiritAngryFlag) && State.Provisions >= Settings.OfferingProvisions;
            }
        }

        /// <summary>Хозяин побеждён: дар уже получен, подношение ему не нужно.</summary>
        public bool SpiritDefeated { get { return HasFlag("spirit_gift"); } }

        public bool CanChallengeSpirit
        {
            get { return CurrentNode.Type == NodeType.SpiritPlace && !SpiritDefeated; }
        }

        public bool MakeOffering(out string message)
        {
            message = null;
            if (!CanMakeOffering) { message = "Дух не примет подношение."; return false; }
            State.Provisions -= Settings.OfferingProvisions;
            SetFlag(Settings.BlessingFlag);
            ChangeMorale(Settings.MoraleOffering);
            NodeState(State.CurrentNodeId).Cleared = true;
            bool taught = LearnSpell(DefaultContent.SpellStoneStance);
            message = Names.SpiritMaster + " принимает дар. В его землях ваши воины стоят крепче (+" + Settings.BlessingDefense + " к защите)."
                      + (taught ? " Он учит вас заклинанию «" + Names.SpellStoneStance + "»." : "");
            Log(message);
            return true;
        }

        public const string SpiritEncounterId = "e_spirit";
    }
}
