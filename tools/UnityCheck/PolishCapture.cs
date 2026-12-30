// Проверка звука, настроек, показа битвы и сохранений. В игру не входит.
// Положите файл в Assets проверочной копии, соберите и запустите Valkyrie.exe -polishcapture <папка>.
// Настоящую мышь не двигает: клетку под курсором задаёт через BattleView.HoverOverride.
// Стирает сохранение своей сборки, поэтому имя продукта у неё должно отличаться от игры.
using System.Collections;
using System.IO;
using UnityEngine;
using Valkyrie.Core.Audio;
using Valkyrie.Core.Battle;
using Valkyrie.Core.Campaign;
using Valkyrie.Core.Content;
using Valkyrie.Core.Data;
using Valkyrie.Core.Hex;
using Valkyrie.Game;
using Valkyrie.Game.Audio;

public class PolishCapture : MonoBehaviour
{
    static string Dir;
    GameRoot R;
    int errors;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        string[] a = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-polishcapture") Dir = a[i + 1];
        if (Dir == null) return;
        if (Application.productName == "Game") { Debug.Log("CAP REFUSED: это сборка игры, сохранение настоящее"); return; }
        Directory.CreateDirectory(Dir);
        Application.runInBackground = true;
        QualitySettings.vSyncCount = 0; // с погашенным экраном синхронизация даёт 7 кадров в секунду
        Application.targetFrameRate = -1;
        AudioListener.volume = 0f; // проверка идёт на чужом компьютере, часто ночью: без звука
        new GameObject("Cap").AddComponent<PolishCapture>();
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

    IEnumerator Wait(float t) { float e = Time.time + t; while (Time.time < e) yield return null; }

    static void Check(string what, bool ok) { Debug.Log("CAP CHECK " + (ok ? "OK " : "FAIL ") + what); }

    IEnumerator Run()
    {
        yield return null; yield return null;
        R = FindAnyObjectByType<GameRoot>();
        SaveSystem.Delete();
        yield return Shot("01_menu");
        R.OpenSettings(); yield return Wait(0.2f); yield return Shot("02_settings_menu"); R.CloseSettings();

        // Звук: клипы собираются в фоне, музыка меню должна зазвучать
        float started = Time.realtimeSinceStartup;
        AudioSource[] sources = R.GetComponents<AudioSource>();
        while (Time.realtimeSinceStartup - started < 60f && !System.Array.Exists(sources, s => s.loop && s.isPlaying && s.volume > 0.1f)) yield return null;
        Check("music after " + (Time.realtimeSinceStartup - started).ToString("0.0") + " s", System.Array.Exists(sources, s => s.loop && s.isPlaying));
        Check("listener", FindAnyObjectByType<AudioListener>() != null);

        R.NewGame(1);
        Check("difficulty 1", R.Session.State.Difficulty == 1);
        for (int i = 0; i < 10 && R.Screen == ScreenId.Event; i++) { R.ChooseInEvent(-1); yield return null; }
        yield return Wait(1f);
        R.OpenSettings(); yield return Wait(0.2f); yield return Shot("03_settings_game"); R.CloseSettings();
        yield return Wait(0.5f); yield return Shot("04_world");

        foreach (SpellDef sp in R.Session.Content.Spells.Values)
            if (!R.Session.State.Hero.Spells.Contains(sp.Id)) R.Session.State.Hero.Spells.Add(sp.Id);
        // Варгат в войске: проверяем готовую модель героя, если она есть
        R.Session.NodeState("shore").Cleared = true;
        string joined;
        Check("champion joins", R.Session.RecruitChampion(ChampionContent.Warrior, out joined));
        Debug.Log("CAP MODEL champion " + (Resources.Load<GameObject>("Models/" + ChampionContent.Warrior) != null) + ", yurt " + (Resources.Load<GameObject>("Models/World/Yurt") != null));
        R.StartBattle("e_hollow");
        yield return Wait(0.8f); yield return Shot("05_battle_start");
        for (float t = 0f, n = 0f; ; n++) // средняя скорость кадров на поле
        {
            t += Time.unscaledDeltaTime;
            if (t > 3f) { Debug.Log("CAP FPS battle " + (n / t).ToString("0")); break; }
            yield return null;
        }
        Battle b = R.CurrentBattle;
        int shots = 0;
        while (b.Outcome == BattleOutcome.InProgress && b.Round < 30)
        {
            if (R.BattleView.Busy || !b.IsPlayerTurn) { yield return null; continue; }
            BattleUnit foe = null;
            foreach (BattleUnit t in b.Alive(BattleSide.Enemy)) if (foe == null || HexCoord.Distance(t.Position, b.Active.Position) < HexCoord.Distance(foe.Position, b.Active.Position)) foe = t;
            if (shots < 3 && foe != null)
            {
                R.BattleView.HoverOverride = foe.Position;
                yield return Wait(0.4f); yield return Shot("06_hover_" + shots);
                R.BattleView.HoverOverride = null;
                yield return null;
            }
            BattleAI.TakeTurn(b);
            yield return null; yield return null;
            Check("busy after action", R.BattleView.Busy);
            if (shots < 3) { yield return Wait(0.22f); yield return Shot("07_action_" + shots + "a"); yield return Wait(0.18f); yield return Shot("07_action_" + shots + "b"); }
            shots++;
        }
        while (R.BattleView.Busy) yield return null;
        bool match = true;
        foreach (BattleUnit u in b.Units) if (R.BattleView.ShownCount(u) != u.Count || R.BattleView.ShownHealth(u) != u.TotalHealth) match = false;
        Check("shown numbers equal rules", match);
        yield return Wait(0.3f); yield return Shot("08_battle_end");
        R.FinishBattle();
        int day = R.Session.State.Day;

        foreach (string id in new[] { "e_burnt", "e_ford", "e_wolf", "e_ravine", "e_boss", "e_shrine" }) // остальные враги и земли
        {
            if (!R.Session.Content.Encounters.ContainsKey(id)) { Debug.Log("CAP SKIP " + id); continue; }
            R.StartBattle(id);
            if (R.Screen != ScreenId.Battle) { Debug.Log("CAP SKIP " + id); continue; }
            yield return Wait(1f); yield return Shot("10_" + id);
        }
        while (R.BattleView.Busy) yield return null;

        // Новая игра не стирает прежнюю
        R.GoToMainMenu(); yield return Wait(0.3f);
        R.NewGame(0); yield return null;
        Check("previous kept", SaveSystem.HasPrevious);
        R.GoToMainMenu(); yield return Wait(0.3f); yield return Shot("09_menu_previous");
        R.RestorePrevious(); yield return null;
        Check("previous restored", R.Session.State.Difficulty == 1 && R.Session.State.Day == day);

        // Порванное сохранение читается из запасного
        R.Save(); R.Save();
        File.WriteAllText(SaveSystem.SavePath, "{ broken");
        Check("backup loads", SaveSystem.Load() != null);
        // Обход земель: общий вид и скорость кадров
        R.ContinueGame(); yield return null; // читается запасное сохранение
        var place = typeof(GameRoot).GetMethod("PlaceHeroInWorld", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        foreach (string node in new[] { "camp", "shore", "burnt", "ford", "wolf", "hollow", "ravine", "lair", "shrine" })
        {
            R.Session.State.CurrentNodeId = node;
            place.Invoke(R, new object[] { node, null });
            R.GoToMapOrPlace();
            yield return Wait(1.2f);
            if (R.Screen != ScreenId.World) { Debug.Log("CAP SKIP world " + node + ", экран " + R.Screen); continue; }
            float t = 0f; int n = 0;
            while (t < 1.5f) { t += Time.unscaledDeltaTime; n++; yield return null; }
            Debug.Log("CAP FPS world " + node + " " + (n / t).ToString("0"));
            yield return Shot("11_" + node);
        }
        // Качество графики: скорость и вид одного места
        R.Session.State.CurrentNodeId = "ford";
        place.Invoke(R, new object[] { "ford", null });
        R.GoToMapOrPlace();
        for (int q = 0; q < 3; q++)
        {
            GameSettings.Graphics = q; GameSettings.Save();
            yield return Wait(0.6f);
            float t = 0f; int n = 0;
            while (t < 1.5f) { t += Time.unscaledDeltaTime; n++; yield return null; }
            Debug.Log("CAP FPS graphics " + q + " " + (n / t).ToString("0"));
            yield return Shot("11_graphics_" + q);
        }
        GameSettings.Graphics = 0; GameSettings.Save();
        // Новые постройки вблизи: загон и сруб, коновязь, вышка у брода
        foreach (var v in new[] { ("camp", 56f, 156f, 0f), ("camp", 100f, 157f, 50f), ("camp", 101f, 146f, 25f), ("camp", 102f, 163f, 233f), ("camp", 101f, 160.7f, 233f), ("ford", 211f, 178f, 320f) })
        {
            R.Session.State.CurrentNodeId = v.Item1;
            place.Invoke(R, new object[] { v.Item1, null });
            R.GoToMapOrPlace();
            R.World.HeroPosition = new Valkyrie.Core.World.WorldPoint(v.Item2, v.Item3);
            R.WorldView.SyncHero();
            R.WorldView.Face(v.Item4);
            yield return Wait(0.8f); yield return Shot("12_" + v.Item1 + "_" + v.Item2);
        }
        // Постройки стойбища: окно выбора и оба набора на месте
        foreach (string land in new[] { "shore", "hollow", "burnt", "ford", "wolf" }) R.Session.NodeState(land).Cleared = true;
        var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        object camp = typeof(GameRoot).GetField("_settlement", flags).GetValue(R);
        for (int set = 0; set < 2; set++)
        {
            R.Session.State.Settlement.Buildings.Clear();
            typeof(GameRoot).GetMethod("SetSession", flags).Invoke(R, new object[] { R.Session });
            R.Session.State.CurrentNodeId = "camp";
            place.Invoke(R, new object[] { "camp", null });
            R.EnterCamp(R.World.Def.Place(UntalWorld.PlaceCamp));
            for (int i = 0; i < 10 && R.Screen == ScreenId.Event; i++) { R.ChooseInEvent(-1); yield return null; }
            yield return Wait(0.3f); yield return Shot("13_camp_" + set);
            foreach (CampBuildingDef made in CampBuildings.All.FindAll(x => CampBuildings.All.IndexOf(x) % 2 == set))
            {
                string msg;
                Check("build " + made.Id, R.Session.Build(made.Id, out msg));
                R.WorldView.RaiseCamp();
            }
            camp.GetType().GetField("_building", flags).SetValue(camp, true);
            yield return Wait(0.3f); yield return Shot("13_buildings_" + set);
            camp.GetType().GetField("_building", flags).SetValue(camp, false);
            R.OpenMap();
            foreach (var site in R.World.Def.Sites)
            {
                R.World.HeroPosition = R.World.Map.NearestStand(new Valkyrie.Core.World.WorldPoint(site.Position.X, site.Position.Z - 10f));
                R.WorldView.SyncHero();
                R.WorldView.Face(0f);
                yield return Wait(0.8f); yield return Shot("14_site_" + set + "_" + site.Position.X);
            }
        }
        Debug.Log("CAP ERRORS " + errors);
        Debug.Log("CAP DONE");
        Application.Quit();
    }
}
