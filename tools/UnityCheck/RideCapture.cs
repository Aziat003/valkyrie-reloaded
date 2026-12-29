// Проверка готового коня, посадки всадников, мешков, камня-залежи, насыпи. В игру не входит.
// Положите файл в Assets проверочной копии, соберите и запустите Valkyrie.exe -ridecapture <папка>.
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
using Valkyrie.Core.Crafting;
using Valkyrie.Game;
using Valkyrie.Game.Screens;
using Valkyrie.Game.World;

public class RideCapture : MonoBehaviour
{
    static string Dir;
    GameRoot R;
    int errors;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        string[] a = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-ridecapture") Dir = a[i + 1];
        if (Dir == null) return;
        if (Application.productName == "Game") { Debug.Log("CAP REFUSED: это сборка игры, сохранение настоящее"); return; }
        Directory.CreateDirectory(Dir);
        Application.runInBackground = true;
        AudioListener.volume = 0f; // проверка идёт на чужом компьютере: без звука
        new GameObject("Cap").AddComponent<RideCapture>();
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

    static object Hidden(object o, string field) { return o.GetType().GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(o); }

    static void Check(string what, bool ok) { Debug.Log("CAP CHECK " + (ok ? "OK " : "FAIL ") + what); }

    IEnumerator NewGame()
    {
        R.GoToMainMenu();
        R.NewGame();
        R.Session.State.Flags.Add(StoryContent.FlagSpearTaken);
        for (int i = 0; i < 10 && R.Screen == ScreenId.Event; i++) { R.ChooseInEvent(-1); yield return null; }
        yield return new WaitForSeconds(0.8f);
    }

    IEnumerator SkipEvents()
    {
        for (int i = 0; i < 10 && R.Screen == ScreenId.Event; i++) { R.ChooseInEvent(-1); yield return null; }
    }

    IEnumerator Run()
    {
        yield return null; yield return null;
        R = FindAnyObjectByType<GameRoot>();
        R.WorldView.MouseLook = false;
        yield return NewGame();
        GameSession s = R.Session;
        string msg;
        foreach (string node in new[] { "shore", "hollow", "ford" }) s.NodeState(node).Cleared = true;
        foreach (ChampionDef c in s.Content.Champions)
            if (!s.RecruitChampion(c.Id, out msg)) s.State.Champions.Add(new ChampionState { Id = c.Id, RankId = c.RootRankId });

        WorldView v = R.WorldView;
        var motor = (HeroMotor)Hidden(v, "_motor");
        yield return Look("sack", R.World.Def.Loot.Find(l => l.Kind == LootKind.Provisions)?.Position);
        int stone = R.World.Deposits.FindIndex(d => d.Material == MaterialKind.Stone);
        yield return Look("stone", stone < 0 ? (WorldPoint?)null : R.World.Deposits[stone].Position);

        // На коня: стоя, шагом и галопом, вместе со спутниками
        float yaw;
        WorldPoint field = Field(out yaw);
        R.World.HeroPosition = field;
        R.World.HorsePosition = field;
        v.SyncHero();
        v.Face(yaw);
        yield return new WaitForSeconds(0.6f);
        if (!v.Mounted)
        {
            for (int i = 0; i < 20 && !v.HorseIsNear; i++) { v.UseHorse(); yield return new WaitForSeconds(0.5f); }
            v.UseHorse();
        }
        yield return new WaitForSeconds(1f);
        Check("mounted", v.Mounted);
        yield return Shot("10_ride_stand");
        foreach (bool gallop in new[] { false, true })
        {
            bool fast = gallop;
            R.World.HeroPosition = field;
            v.SyncHero();
            v.Face(yaw);
            v.InputSource = () => new HeroInput { Forward = 1f, Sprint = fast };
            float until = Time.time + 3f;
            int n = 0;
            float next = Time.time + 1f;
            while (Time.time < until)
            {
                if (Time.time > next && n < 6) { next += 0.12f; yield return Shot("11_ride_" + (gallop ? "gallop" : "walk") + n++); }
                yield return null;
            }
            Check((gallop ? "gallop " : "trot ") + motor.Speed, motor.Speed > (gallop ? HeroMotor.GallopSpeed : HeroMotor.TrotSpeed) * 0.8f);
        }
        v.InputSource = () => default(HeroInput);
        yield return new WaitForSeconds(1.2f);
        v.UseHorse();
        yield return new WaitForSeconds(0.8f);
        Check("dismounted", !v.Mounted);
        yield return Shot("12_dismounted");
        // Кони в битве: конный разъезд
        foreach (Squad q in s.State.Army) q.Count = 60;
        R.StartBattle("v_scouts");
        yield return SkipEvents();
        yield return new WaitForSeconds(1f);
        yield return Shot("13_battle_riders");
        Debug.Log("CAP ERRORS " + errors);
        Application.Quit();
    }

    /// <summary>Самая длинная ровная полоса земли: на склоне конь упирается и галопа не видно.</summary>
    WorldPoint Field(out float yaw)
    {
        WorldMap map = R.World.Map;
        WorldPoint best = R.World.Def.Start;
        float longest = -1f;
        yaw = 0f;
        for (float x = 50f; x <= 270f; x += 10f)
            for (float z = 50f; z <= 270f; z += 10f)
                for (int k = 0; k < 8; k++)
                {
                    float sx = Mathf.Sin(k * 45f * Mathf.Deg2Rad), sz = Mathf.Cos(k * 45f * Mathf.Deg2Rad), run = 0f;
                    for (; run < 120f; run += 2f)
                    {
                        float px = x + sx * run, pz = z + sz * run;
                        if (!map.CanStand(px, pz) || !map.CanStand(px + sz * 3f, pz - sx * 3f) || !map.CanStand(px - sz * 3f, pz + sx * 3f)) break;
                        if (Mathf.Abs(map.GroundHeight(px + sx * 2f, pz + sz * 2f) - map.GroundHeight(px, pz)) > 0.4f) break;
                    }
                    if (run <= longest) continue;
                    longest = run;
                    best = new WorldPoint(x, z);
                    yaw = k * 45f;
                }
        Debug.Log("CAP FIELD " + best.X + " " + best.Z + " run " + longest);
        return best;
    }

    IEnumerator Look(string name, WorldPoint? at)
    {
        Check(name + " in land", at.HasValue);
        if (!at.HasValue) yield break;
        ((HeroMotor)Hidden(R.WorldView, "_motor")).Place(new WorldPoint(at.Value.X + 2.2f, at.Value.Z));
        yield return new WaitForSeconds(0.8f);
        yield return Shot("01_" + name);
    }
}
