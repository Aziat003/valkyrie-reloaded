// Проверочный прогон личного боя: бот играет сам и сохраняет снимки. В игру не входит.
// Положите файл в Assets проверочной копии проекта, соберите и запустите Valkyrie.exe -capture <папка>.
using System.Collections;
using System.IO;
using UnityEngine;
using Valkyrie.Core.Skirmish;
using Valkyrie.Core.World;
using Valkyrie.Game;

public class SkirmishCapture : MonoBehaviour
{
    static string Dir;
    GameRoot R;
    string mode = "fight";
    int frame;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        string[] a = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-capture") Dir = a[i + 1];
        if (Dir == null) return;
        Directory.CreateDirectory(Dir);
        Application.runInBackground = true;
        AudioListener.volume = 0f; // проверка идёт на чужом компьютере: без звука
        new GameObject("Cap").AddComponent<SkirmishCapture>();
    }

    IEnumerator Shot(string n)
    {
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(Path.Combine(Dir, n + ".png"));
        Debug.Log("CAP " + n);
        yield return null;
    }

    IEnumerator Wait(float t) { float e = Time.time + t; while (Time.time < e) { Keep(); yield return null; } }

    void Keep() { if (R.Screen == ScreenId.Skirmish && R.SkirmishView.Started && R.SkirmishView.Paused) R.SkirmishView.Resume(); }

    SkirmishInput Bot()
    {
        frame++;
        Skirmish k = R.CurrentSkirmish;
        var input = new SkirmishInput();
        SkirmishFoe best = null;
        foreach (SkirmishFoe f in k.Foes) if (f.IsAlive && (best == null || f.Position.DistanceTo(k.HeroPosition) < best.Position.DistanceTo(k.HeroPosition))) best = f;
        if (best == null || mode == "idle") return input;
        float d = Mathf.Max(0.01f, best.Position.DistanceTo(k.HeroPosition));
        input.AimX = (best.Position.X - k.HeroPosition.X) / d;
        input.AimZ = (best.Position.Z - k.HeroPosition.Z) / d;
        if (mode == "parry") { foreach (SkirmishFoe f in k.Foes) input.Block |= Skirmish.TimeToStrike(f) <= k.Style.ParryWindow * 0.5f; /* сигнал даётся раньше, с поправкой на реакцию человека */ return input; }
        if (mode == "back") { input.AimX = -input.AimX; input.AimZ = -input.AimZ; return input; }
        if (mode == "block") { input.Block = true; return input; }
        if (mode == "wave") { input.Wave = true; mode = "fight"; return input; }
        if (mode == "dodge") { input.Dodge = true; input.MoveX = input.AimZ; input.MoveZ = -input.AimX; mode = "fight"; return input; }
        if (d > 2.2f) { input.MoveX = input.AimX; input.MoveZ = input.AimZ; input.Run = d > 6f; }
        else input.Attack = frame % 6 == 0;
        return input;
    }

    IEnumerator WaitFor(System.Func<bool> c, float limit) { float e = Time.time + limit; while (!c() && Time.time < e) { Keep(); yield return null; } }

    void Start() { StartCoroutine(Run()); }

    IEnumerator Run()
    {
        yield return null; yield return null;
        R = FindAnyObjectByType<GameRoot>();
        R.WorldView.MouseLook = false;
        R.NewGame(); R.Session.State.Flags.Add(Valkyrie.Core.Content.StoryContent.FlagSpearTaken);
        for (int i = 0; i < 10 && R.Screen == ScreenId.Event; i++) { R.ChooseInEvent(-1); yield return null; }
        yield return Wait(1f);
        R.WorldView.Contact = R.World.Def.Foes[0];
        yield return Wait(0.5f);
        yield return Shot("01_question");
        R.SkirmishView.InputSource = Bot;
        R.WorldView.Contact = null;
        R.FightFoe(R.World.Def.Foes[0], true);
        yield return Wait(0.6f);
        yield return Shot("02_intro");
        R.SkirmishView.Resume();
        yield return Wait(0.5f);
        yield return Shot("03_start");
        Skirmish k = R.CurrentSkirmish;
        yield return WaitFor(() => k.Action == HeroAction.Attack, 10f);
        for (int i = 0; i < 6; i++) { yield return Shot("04_swing" + i); yield return Wait(0.03f); }
        yield return WaitFor(() => k.Action == HeroAction.Attack && k.ComboStep == 2, 10f);
        for (int i = 0; i < 5; i++) { yield return Shot("05_finisher" + i); yield return Wait(0.06f); }
        k.HeroHealth = k.HeroMaxHealth; // дальше герой стоит под ударами
        mode = "parry";
        yield return WaitFor(() => k.Foes.Exists(f => f.Action == FoeAction.Windup && f.ActionTime > f.WindupTime * 0.3f && !k.ParryCue(f)), 8f);
        yield return Shot("05b_cue_red");
        yield return WaitFor(() => k.Foes.Exists(f => k.ParryCue(f)), 4f);
        yield return Shot("05b_cue_gold");
        int parried = k.Events.FindAll(e => e.Type == SkirmishEventType.Parried).Count;
        yield return WaitFor(() => k.Events.FindAll(e => e.Type == SkirmishEventType.Parried).Count > parried, 8f);
        Debug.Log("CAP parry " + k.Events.Exists(e => e.Type == SkirmishEventType.Parried));
        yield return Wait(0.25f);
        yield return Shot("05b_open");
        mode = "back";
        R.SkirmishView.CameraYaw = k.HeroHeading + 180f;
        yield return WaitFor(() => k.Foes.Exists(f => f.Action == FoeAction.Windup && f.ActionTime > 0.2f), 8f);
        yield return Shot("05c_behind");
        R.SkirmishView.CameraYaw = k.HeroHeading;
        mode = "block";
        yield return WaitFor(() => { foreach (SkirmishFoe f in k.Foes) if (f.Action == FoeAction.Windup && f.ActionTime > 0.35f) return true; return false; }, 6f);
        yield return Shot("06_block_windup");
        yield return Wait(0.4f);
        yield return Shot("07_block_after");
        mode = "dodge";
        yield return WaitFor(() => k.Action == HeroAction.Dodge && k.ActionTime > 0.1f, 2f); yield return Shot("08_dodge");
        yield return WaitFor(() => k.Action == HeroAction.Free, 2f);
        mode = "wave";
        yield return WaitFor(() => k.Action == HeroAction.Wave && k.ActionTime > 0.32f, 2f);
        yield return Shot("09_wave0"); yield return Wait(0.1f); yield return Shot("09_wave1");
        yield return WaitFor(() => k.Outcome != SkirmishOutcome.InProgress, 60f);
        Debug.Log("CAP outcome " + k.Outcome + " slain " + k.Slain + " hp " + k.HeroHealth + " t " + k.Elapsed);
        yield return Wait(0.4f); yield return Shot("10_end");
        yield return Wait(1.5f); yield return Shot("11_result");
        R.BattleAfterSkirmish();
        yield return Wait(0.8f); yield return Shot("12_battle");

        foreach (string enc in new[] { "e_burnt", "e_spirit", "e_ravine" })
        {
            R.GoToMainMenu(); R.NewGame(); R.Session.State.Flags.Add(Valkyrie.Core.Content.StoryContent.FlagSpearTaken);
            for (int i = 0; i < 10 && R.Screen == ScreenId.Event; i++) { R.ChooseInEvent(-1); yield return null; }
            mode = "fight";
            R.StartSkirmish(enc); yield return Wait(0.4f);
            R.SkirmishView.Resume();
            k = R.CurrentSkirmish;
            yield return WaitFor(() => k.Action == HeroAction.Attack && k.ActionTime > 0.2f, 12f);
            yield return Shot("20_" + enc + "_a");
            yield return Wait(2.5f); yield return Shot("20_" + enc + "_b");
            mode = "idle";
            yield return WaitFor(() => k.Outcome != SkirmishOutcome.InProgress, 90f);
            Debug.Log("CAP " + enc + " " + k.Outcome + " slain " + k.Slain);
            yield return Wait(0.6f); yield return Shot("20_" + enc + "_down");
            yield return Wait(1.5f); yield return Shot("20_" + enc + "_result");
        }
        R.BattleAfterSkirmish();
        yield return Wait(0.8f); yield return Shot("21_battle_injured");

        // Герои отряда с готовыми моделями
        foreach (string id in new[] { "champion_warrior", "champion_archer", "champion_healer" })
        {
            R.GoToMainMenu(); R.NewGame(); R.Session.State.Flags.Add(Valkyrie.Core.Content.StoryContent.FlagSpearTaken);
            for (int i = 0; i < 10 && R.Screen == ScreenId.Event; i++) { R.ChooseInEvent(-1); yield return null; }
            string msg;
            if (R.Session.FindChampion(id) == null) R.Session.State.Champions.Add(new Valkyrie.Core.Campaign.ChampionState { Id = id, RankId = R.Session.Content.Champion(id).RootRankId });
            Debug.Log("CAP " + id + " active " + R.Session.SetActive(id, out msg) + " " + msg);
            mode = "fight";
            R.StartSkirmish("e_shore"); yield return Wait(0.4f);
            yield return Shot("30_" + id + "_intro");
            R.SkirmishView.Resume();
            k = R.CurrentSkirmish;
            k.HeroHealth = k.HeroMaxHealth;
            yield return WaitFor(() => k.Action == HeroAction.Attack, 12f);
            for (int i = 0; i < 4; i++) { yield return Shot("30_" + id + "_hit" + i); yield return Wait(0.05f); }
            mode = "block"; yield return Wait(0.6f); yield return Shot("30_" + id + "_block");
            mode = "dodge"; yield return WaitFor(() => k.Action == HeroAction.Dodge && k.ActionTime > 0.12f, 3f); yield return Shot("30_" + id + "_dodge");
            mode = "idle";
            yield return WaitFor(() => k.Outcome != SkirmishOutcome.InProgress, 120f);
            yield return Wait(1f); yield return Shot("30_" + id + "_down");
            Debug.Log("CAP " + id + " " + k.Outcome);
        }
        float t0 = Time.realtimeSinceStartup; int n0 = Time.frameCount;
        Debug.Log("CAP avg fps " + (Time.frameCount / Time.realtimeSinceStartup));
        yield return Wait(0.5f);
        Application.Quit();
    }
}
