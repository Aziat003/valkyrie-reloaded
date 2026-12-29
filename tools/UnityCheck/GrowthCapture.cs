// Проверка уровней и умений героев, удара с замаха и трофеев. В игру не входит.
// Положите файл в Assets проверочной копии, соберите и запустите Valkyrie.exe -growthcapture <папка>.
// Стирает сохранение своей сборки, поэтому имя продукта у неё должно отличаться от игры.
using System.Collections;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;
using Valkyrie.Core.Battle;
using Valkyrie.Core.Campaign;
using Valkyrie.Core.Content;
using Valkyrie.Core.Data;
using Valkyrie.Core.Hex;
using Valkyrie.Core.World;
using Valkyrie.Game;
using Valkyrie.Game.Screens;
using Valkyrie.Game.World;

public class GrowthCapture : MonoBehaviour
{
    static string Dir;
    GameRoot R;
    int errors;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        string[] a = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-growthcapture") Dir = a[i + 1];
        if (Dir == null) return;
        if (Application.productName == "Game") { Debug.Log("CAP REFUSED: это сборка игры, сохранение настоящее"); return; }
        Directory.CreateDirectory(Dir);
        Application.runInBackground = true;
        AudioListener.volume = 0f; // проверка идёт на чужом компьютере: без звука
        new GameObject("Cap").AddComponent<GrowthCapture>();
    }

    void Start()
    {
        Application.logMessageReceived += (m, s, t) => { if (t == LogType.Error || t == LogType.Exception) errors++; };
        StartCoroutine(Run());
    }

    IEnumerator Shot(string n)
    {
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(Path.Combine(Dir, n + ".png"));
        Debug.Log("CAP " + n);
        yield return null;
    }

    static void Check(string what, bool ok) { Debug.Log("CAP CHECK " + (ok ? "OK " : "FAIL ") + what); }

    IEnumerator NewGame()
    {
        R.GoToMainMenu();
        R.NewGame();
        R.Session.State.Flags.Add(StoryContent.FlagSpearTaken);
        for (int i = 0; i < 10 && R.Screen == ScreenId.Event; i++) { R.ChooseInEvent(-1); yield return null; }
        yield return new WaitForSeconds(0.8f);
    }

    static void Set(object o, string field, object value) { o.GetType().GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).SetValue(o, value); }

    /// <summary>Экран игры лежит в закрытом поле GameRoot: ищем по типу.</summary>
    T ScreenOf<T>() where T : class
    {
        foreach (FieldInfo f in typeof(GameRoot).GetFields(BindingFlags.NonPublic | BindingFlags.Instance))
            if (f.FieldType == typeof(T)) return (T)f.GetValue(R);
        return null;
    }

    IEnumerator SkipEvents()
    {
        for (int i = 0; i < 10 && R.Screen == ScreenId.Event; i++) { R.ChooseInEvent(-1); yield return null; }
    }

    IEnumerator Settle()
    {
        float until = Time.time + 20f;
        do yield return null; while (R.BattleView.Busy && Time.time < until);
    }

    IEnumerator Run()
    {
        yield return null; yield return null;
        R = FindAnyObjectByType<GameRoot>();
        R.WorldView.MouseLook = false;
        yield return NewGame();
        yield return Champions();
        yield return Gear();
        yield return WindUp(true);
        yield return WindUp(false);
        yield return Goals();
        yield return Habits();
        yield return Report();
        Debug.Log("CAP ERRORS " + errors);
        Application.Quit();
    }

    IEnumerator Champions()
    {
        GameSession s = R.Session;
        string msg;
        foreach (string node in new[] { "shore", "hollow", "ford" }) s.NodeState(node).Cleared = true;
        foreach (ChampionDef c in s.Content.Champions)
        {
            bool joined = s.RecruitChampion(c.Id, out msg);
            if (!joined) s.State.Champions.Add(new ChampionState { Id = c.Id, RankId = c.RootRankId });
            Debug.Log("CAP JOIN " + c.Id + " " + joined + " " + msg);
        }

        // Старое сохранение: опыт есть, списка умений в файле ещё нет
        foreach (ChampionState ch in s.State.Champions) ch.Experience = s.ChampionXpForLevel(6);
        s.State.Hero.Name = "Добдон"; // прежнее имя героя
        s.State.Journal.Add(new JournalEntry { Day = 1, Text = "Проверка имени: Добдон, без Добдона, к Добдону." });
        R.Save();
        string json = File.ReadAllText(SaveSystem.SavePath);
        string old = Regex.Replace(json, ",\\s*\"Skills\"\\s*:\\s*\\[[^\\]]*\\]", "");
        Check("skills cut from save", old.Length < json.Length);
        File.WriteAllText(SaveSystem.SavePath, old);
        R.GoToMainMenu();
        R.ContinueGame();
        yield return SkipEvents();
        yield return new WaitForSeconds(0.8f);
        s = R.Session;
        Check("old save opens", s != null && s.State.Champions.Count == 3);
        Check("hero renamed", s.State.Hero.Name == Names.Hero);
        Check("journal renamed", s.State.Journal.Exists(j => j.Text.Contains(Names.HeroDative)) && !s.State.Journal.Exists(j => j.Text.Contains("Добдон")));
        yield return Shot("00_old_save_name");
        R.OpenHero(HeroTab.Journal);
        yield return new WaitForSeconds(0.3f);
        yield return Shot("00b_old_save_journal");
        R.CloseHero();
        foreach (ChampionState ch in s.State.Champions) Check("points " + ch.Id + " = " + s.SkillPoints(ch), s.SkillPoints(ch) == 5);

        ChampionScreen screen = ScreenOf<ChampionScreen>();
        int n = 0;
        foreach (ChampionState ch in s.State.Champions)
        {
            R.OpenChampions();
            Set(screen, "_selected", ch.Id);
            Set(screen, "_skills", false);
            yield return new WaitForSeconds(0.3f);
            yield return Shot("01_ranks_" + n);
            Set(screen, "_skills", true);
            yield return new WaitForSeconds(0.2f);
            yield return Shot("02_skills_" + n);
            foreach (ChampionSkillDef k in s.SkillsOf(ch.Id)) if (k.Tier == 1) { Check("learn " + k.Id, s.LearnSkill(ch, k.Id, out msg)); break; }
            yield return new WaitForSeconds(0.2f);
            yield return Shot("03_learned_" + n);
            n++;
        }
        // Раны: по одной каждого вида
        for (int i = 0; i < s.State.Champions.Count; i++)
        {
            ChampionState ch = s.State.Champions[i];
            ch.Injury = (ChampionInjury)(1 + i % 3);
            ch.InjuryDaysLeft = 3;
            Set(screen, "_selected", ch.Id);
            Set(screen, "_skills", false);
            yield return new WaitForSeconds(0.2f);
            yield return Shot("03b_injury_" + ch.Injury);
        }
        R.CloseChampions();
        R.OpenArmy();
        yield return new WaitForSeconds(0.3f);
        yield return Shot("03c_army_injuries");
        R.CloseArmy();
        PlaceDef camp = R.World.Def.Places.Find(p => p.Kind == PlaceKind.Camp);
        if (camp != null)
        {
            R.EnterCamp(camp);
            yield return SkipEvents();
            yield return new WaitForSeconds(0.5f);
            yield return Shot("03d_camp_injuries");
            R.GoToMapOrPlace();
            yield return new WaitForSeconds(0.3f);
        }
        R.Save();
        GameState back = SaveSystem.Load();
        Check("skills saved", back != null && back.Champions.TrueForAll(c => c.Skills.Count == 1));
        Check("injuries saved", back != null && back.Champions.TrueForAll(c => c.Injury != ChampionInjury.None && c.InjuryDaysLeft == 3));
        R.OpenHero(HeroTab.Growth);
        yield return new WaitForSeconds(0.3f);
        yield return Shot("04_perks");
        Screen.SetResolution(1024, 768, false);
        yield return new WaitForSeconds(0.6f);
        yield return Shot("05_perks_narrow");
        R.CloseHero();
        R.OpenChampions();
        Set(screen, "_skills", true);
        yield return new WaitForSeconds(0.3f);
        yield return Shot("06_skills_narrow");
        R.CloseChampions();
        Screen.SetResolution(1920, 1080, false);
        yield return new WaitForSeconds(0.6f);
    }

    IEnumerator Gear()
    {
        GameSession s = R.Session;
        foreach (GearDef g in s.Content.Gear)
        {
            if (g.DropFrom != null && !s.State.Hero.Gear.Contains(g.Id)) s.State.Hero.Gear.Add(g.Id);
            if (g.DropFrom == null || !s.State.Hero.Gear.Contains(g.Id)) continue;
            if (g.Slot == GearSlot.Armor) s.State.Hero.ArmorId = g.Id; else s.State.Hero.CharmId = g.Id;
        }
        HeroScreen screen = ScreenOf<HeroScreen>();
        R.OpenHero(HeroTab.Gear);
        yield return new WaitForSeconds(0.3f);
        yield return Shot("07_gear_top");
        Set(screen, "_gearScroll", new Vector2(0, 400));
        yield return new WaitForSeconds(0.2f);
        yield return Shot("08_gear_middle");
        Set(screen, "_gearScroll", new Vector2(0, 9999));
        yield return new WaitForSeconds(0.2f);
        yield return Shot("09_gear_bottom");
        R.CloseHero();
    }

    /// <summary>Битва с корневиками: дождаться замаха и либо уйти из-под удара, либо остаться.</summary>
    IEnumerator WindUp(bool stay)
    {
        string name = stay ? "stay" : "leave";
        Battle b = null;
        BattleUnit brute = null;
        // Корневик может пасть раньше, чем замахнётся: числа боёв постоянные, пробуем несколько
        for (uint seed = 1; seed <= 6 && brute == null; seed++)
        {
            R.Session.State.Random = new Valkyrie.Core.Util.GameRandom(seed);
            foreach (Squad q in R.Session.State.Army) q.Count = 40;
            R.StartBattle("h_gate");
            yield return SkipEvents();
            yield return new WaitForSeconds(1f);
            b = R.CurrentBattle;
            float limit = Time.time + 60f;
            // Свои ждут в защите, пока корневик не подойдёт на две клетки и не замахнётся
            while (b.Outcome == BattleOutcome.InProgress && Time.time < limit)
            {
                brute = b.Units.Find(u => u.IsAlive && u.WindUpCells != null);
                if (brute != null) break;
                if (b.IsPlayerTurn && !R.BattleView.Busy) b.Defend();
                yield return null;
            }
            Debug.Log("CAP WINDUP seed " + seed + " seen " + (brute != null));
            if (brute != null) break;
            if (b.Outcome == BattleOutcome.InProgress) b.Retreat();
            R.FinishBattle();
            yield return SkipEvents();
            R.CloseReport();
            yield return SkipEvents();
        }
        float until;
        Check(name + " wind-up seen", brute != null);
        if (brute == null) yield break;
        var cells = new System.Collections.Generic.List<HexCoord>(brute.WindUpCells);
        Debug.Log("CAP WINDUP " + name + " cells " + string.Join(" ", cells.ConvertAll(c => c.ToString()).ToArray()) + " from " + brute.Position + " far " + HexCoord.Distance(brute.Position, cells[0]));
        yield return new WaitForSeconds(0.35f);
        yield return Shot("10_" + name + "_windup");
        yield return Settle();
        yield return Shot("11_" + name + "_marked");

        int seen = b.Events.Count;
        until = Time.time + 60f;
        while (brute.IsAlive && brute.WindUpCells != null && b.Outcome == BattleOutcome.InProgress && Time.time < until)
        {
            if (b.IsPlayerTurn && !R.BattleView.Busy)
            {
                bool moved = false;
                if (!stay && b.IsMarked(b.Active.Position))
                {
                    HexCoord? safe = null;
                    foreach (HexCoord h in b.ReachableFor(b.Active).Keys) if (!b.IsMarked(h)) { safe = h; break; }
                    if (safe.HasValue) moved = b.MoveTo(safe.Value);
                    Debug.Log("CAP LEAVE " + b.Log.Count + " moved " + moved);
                }
                if (!moved && b.IsPlayerTurn) b.Defend();
            }
            yield return null;
        }
        // Удар уже посчитан, показ идёт следом: снимаем его по кадрам
        for (int i = 0; i < 6; i++) { yield return Shot("12_" + name + "_strike" + i); yield return new WaitForSeconds(0.2f); }
        int hits = 0, misses = 0;
        for (int i = seen; i < b.Events.Count; i++)
        {
            BattleEvent e = b.Events[i];
            if (e.ActorId != brute.Id) continue;
            if (e.Type == BattleEventType.Attack) hits++;
            if (e.Type == BattleEventType.WindUp && e.TargetId < 0) misses++;
        }
        Debug.Log("CAP STRIKE " + name + " hits " + hits + " misses " + misses + " bruteAlive " + brute.IsAlive);
        if (brute.IsAlive) Check(name + (stay ? " is hit" : " is missed or hits fewer"), stay ? hits > 0 : misses > 0 || hits < 2);
        yield return Settle();
        if (b.Outcome == BattleOutcome.InProgress) b.Retreat();
        R.FinishBattle();
        yield return SkipEvents();
        R.CloseReport();
        yield return SkipEvents();
    }

    /// <summary>Битвы с целью: вопрос перед боем, полоска цели, вожак, пленные.</summary>
    IEnumerator Goals()
    {
        foreach (string id in new[] { "g_creek", "s_wind", "r_riders", "v_rear" })
        {
            EncounterDef enc = R.Session.Content.Encounter(id);
            R.WorldView.Contact = new FoePackDef { Id = "check_" + id, EncounterId = id, Home = R.World.Def.Foes[0].Home };
            yield return new WaitForSeconds(0.4f);
            yield return Shot("20_" + id + "_question");
            R.WorldView.Contact = null;
            foreach (Squad q in R.Session.State.Army) q.Count = 60;
            R.StartBattle(id);
            yield return SkipEvents();
            yield return new WaitForSeconds(1f);
            Battle b = R.CurrentBattle;
            Check(id + " goal " + b.Goal, b.Goal == enc.Goal);
            yield return Shot("21_" + id + "_battle");
            if (b.Goal == BattleGoal.SlayLeader) Check(id + " leader on field", b.Get(b.LeaderUnitId) != null);
            if (b.Goal == BattleGoal.Captives)
            {
                Check(id + " captives on field", b.CaptivesAt.HasValue);
                float until = Time.time + 60f;
                while (b.CaptivesAt.HasValue && b.Outcome == BattleOutcome.InProgress && Time.time < until)
                {
                    if (b.IsPlayerTurn && !R.BattleView.Busy)
                    {
                        // Переставляем отряд сразу к пленным: проверяем показ, а не дорогу
                        foreach (HexCoord h in b.CaptivesAt.Value.Neighbors())
                            if (b.Grid.IsWalkable(h) && !b.IsOccupied(h)) { b.Active.Position = h; break; }
                        yield return new WaitForSeconds(0.3f);
                        b.Defend();
                    }
                    yield return null;
                }
                Check(id + " captives freed", b.CaptivesFreed);
                for (int i = 0; i < 3; i++) { yield return Shot("22_" + id + "_freed" + i); yield return new WaitForSeconds(0.25f); }
            }
            yield return Settle();
            if (b.Outcome == BattleOutcome.InProgress) b.Retreat();
            R.FinishBattle();
            yield return SkipEvents();
            R.CloseReport();
            yield return SkipEvents();
            yield return new WaitForSeconds(0.3f);
        }
    }

    /// <summary>Повадки врагов: описание под курсором, справочник, закрытая щитами цель, блазень сквозь строй.</summary>
    IEnumerator Habits()
    {
        GameSession s = R.Session;
        foreach (string unit in new[] { DefaultContent.Haunt, DefaultContent.MistHound, DefaultContent.RegulShield, DefaultContent.RegulRider, DefaultContent.RootBrute, DefaultContent.SpiritMaster })
        {
            if (!s.State.Bestiary.Exists(e => e.UnitId == unit)) s.State.Bestiary.Add(new BestiaryEntry { UnitId = unit });
            s.State.Bestiary.Find(e => e.UnitId == unit).Slain = 5;
            Set(ScreenOf<HeroScreen>(), "_foe", unit);
            R.OpenHero(HeroTab.Bestiary);
            yield return new WaitForSeconds(0.2f);
            yield return Shot("30_bestiary_" + unit);
            R.CloseHero();
        }

        // Стрелок целится в отряд, который стоит вплотную к латникам
        foreach (Squad q in s.State.Army) q.Count = 60;
        R.StartBattle("l_pickets");
        yield return SkipEvents();
        yield return new WaitForSeconds(1f);
        Battle b = R.CurrentBattle;
        BattleUnit shield = b.Units.Find(u => u.Def.Id == DefaultContent.RegulShield), mate = b.Units.Find(u => u.Def.Id == DefaultContent.Regul);
        HexCoord low = HexCoord.FromOffset(BattleSetup.Columns - 2, BattleSetup.Rows - 1);
        if (b.Grid.IsWalkable(low) && !b.IsOccupied(low)) mate.Position = low; // нижний край: окно описания не должно уйти за экран
        foreach (HexCoord h in mate.Position.Neighbors()) if (b.Grid.IsWalkable(h) && !b.IsOccupied(h)) { shield.Position = h; break; }
        Check("covered by shields", b.IsCovered(mate));
        float until = Time.time + 60f;
        while (b.Outcome == BattleOutcome.InProgress && Time.time < until && !(b.IsPlayerTurn && !R.BattleView.Busy && b.CanShoot(b.Active)))
        {
            if (b.IsPlayerTurn && !R.BattleView.Busy) b.Defend();
            yield return null;
        }
        R.BattleView.HoverOverride = b.IsCovered(mate) ? mate.Position : shield.Position;
        yield return new WaitForSeconds(0.3f);
        yield return Shot("31_covered_target");
        R.BattleView.HoverOverride = null;
        b.Retreat();
        R.FinishBattle();
        yield return SkipEvents();
        R.CloseReport();
        yield return SkipEvents();

        // Блазень за спинами: ставим его вплотную к нашему отряду и смотрим, как он пройдёт дальше
        R.StartBattle("h_wagons");
        yield return SkipEvents();
        yield return new WaitForSeconds(1f);
        b = R.CurrentBattle;
        int through = 0, seen = b.Events.Count, shots = 0;
        until = Time.time + 90f;
        while (b.Outcome == BattleOutcome.InProgress && Time.time < until && through < 2)
        {
            if (b.IsPlayerTurn && !R.BattleView.Busy) b.Defend();
            for (; seen < b.Events.Count; seen++)
            {
                BattleEvent e = b.Events[seen];
                if (e.Type != BattleEventType.Move || !b.Get(e.ActorId).Def.Has(UnitTags.Phasing)) continue;
                bool crossed = false;
                for (int i = 0; i + 1 < e.Path.Count; i++) if (b.IsOccupied(e.Path[i]) && b.UnitAt(e.Path[i]).Id != e.ActorId) crossed = true;
                if (!crossed) continue;
                through++;
                for (int i = 0; i < 6; i++) { yield return Shot("32_phasing_" + shots++); yield return new WaitForSeconds(0.12f); }
            }
            yield return null;
        }
        Debug.Log("CAP PHASING crossed " + through);
        if (b.Outcome == BattleOutcome.InProgress) b.Retreat();
        R.FinishBattle();
        yield return SkipEvents();
        R.CloseReport();
        yield return SkipEvents();
    }

    /// <summary>Итоги с самым длинным списком: все отряды, все герои и редкая добыча.</summary>
    IEnumerator Report()
    {
        GameSession s = R.Session;
        s.State.Hero.Gear.Clear();
        foreach (Squad q in s.State.Army) q.Count = 60;
        R.StartBattle("h_gate");
        yield return SkipEvents();
        yield return new WaitForSeconds(0.5f);
        R.FinishQuickly();
        yield return SkipEvents();
        yield return new WaitForSeconds(0.3f);
        BattleReport rep = R.LastReport;
        if (rep == null) { Check("report", false); yield break; }
        if (!rep.Messages.Exists(m => m.Contains("обыча: ")))
        {
            GearDef longest = null;
            foreach (GearDef g in s.Content.Gear) if (g.DropFrom != null && (longest == null || g.Description.Length > longest.Description.Length)) longest = g;
            rep.Messages.Add("Редкая добыча: " + longest.Name + ". " + longest.Description);
        }
        for (int i = 1; i <= 18; i++) rep.Messages.Add("Проверка прокрутки, строка " + i + ". Мораль войска выросла, в стойбище их можно позвать в копейщики.");
        rep.Messages.Add(R.Session.ChampionName(R.Session.State.Champions[0]) + ": " + GameSession.InjuryText(R.Session.State.Champions[0]) + " Рана пройдёт сама, лечение только ставит на ноги.");
        Debug.Log("CAP REPORT squads " + rep.Squads.Count + " champions " + rep.Champions.Count + " messages " + rep.Messages.Count);
        yield return new WaitForSeconds(0.2f);
        yield return Shot("13_report");
        Set(ScreenOf<ReportScreen>(), "_scroll", new Vector2(0, 9999));
        yield return new WaitForSeconds(0.2f);
        yield return Shot("14_report_bottom");
    }
}
