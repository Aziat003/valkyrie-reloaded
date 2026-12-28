// Проверка сундуков и быстрого боя. В игру не входит.
// Положите файл в Assets проверочной копии, соберите и запустите Valkyrie.exe -chestcapture <папка>.
// Стирает сохранение своей сборки, поэтому имя продукта у неё должно отличаться от игры.
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEngine;
using Valkyrie.Core.Campaign;
using Valkyrie.Core.Content;
using Valkyrie.Core.World;
using Valkyrie.Game;
using Valkyrie.Game.Screens;
using Valkyrie.Game.World;

public class ChestCapture : MonoBehaviour
{
    static string Dir;
    GameRoot R;
    int errors;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        string[] a = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-chestcapture") Dir = a[i + 1];
        if (Dir == null) return;
        if (Application.productName == "Game") { Debug.Log("CAP REFUSED: это сборка игры, сохранение настоящее"); return; }
        Directory.CreateDirectory(Dir);
        Application.runInBackground = true;
        AudioListener.volume = 0f; // проверка идёт на чужом компьютере: без звука
        new GameObject("Cap").AddComponent<ChestCapture>();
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

    static object Hidden(object o, string field) { return o.GetType().GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(o); }

    IEnumerator NewGame()
    {
        R.GoToMainMenu();
        R.NewGame();
        R.Session.State.Flags.Add(StoryContent.FlagSpearTaken);
        for (int i = 0; i < 10 && R.Screen == ScreenId.Event; i++) { R.ChooseInEvent(-1); yield return null; }
        yield return new WaitForSeconds(0.8f);
    }

    IEnumerator Run()
    {
        yield return null; yield return null;
        R = FindAnyObjectByType<GameRoot>();
        R.WorldView.MouseLook = false;
        yield return NewGame();

        // Сундук: герой встаёт рядом, вопрос должен открыться сам и только один раз
        LootDef chest = R.World.Def.Loot.Find(l => l.Kind == LootKind.Gold);
        Check("chest in land", chest != null);
        if (chest != null)
        {
            ((HeroMotor)Hidden(R.WorldView, "_motor")).Place(chest.Position);
            yield return new WaitForSeconds(0.5f);
            yield return Shot("01_chest_question");
            Check("not taken before answer", !R.World.IsCollected(chest));
            int morale = R.Session.State.Morale;
            R.Toast(R.World.Collect(chest, true));
            foreach (FieldInfo f in typeof(GameRoot).GetFields(BindingFlags.NonPublic | BindingFlags.Instance))
                if (f.FieldType == typeof(WorldScreen)) typeof(WorldScreen).GetField("_chest", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(f.GetValue(R), null);
            yield return new WaitForSeconds(0.5f);
            yield return Shot("02_chest_shared");
            Debug.Log("CAP morale " + morale + " -> " + R.Session.State.Morale);
            Check("taken once", R.World.IsCollected(chest) && R.World.Collect(chest) == null);
        }

        R.OpenHero(HeroTab.Gear); yield return new WaitForSeconds(0.3f); yield return Shot("03_gear");
        yield return NewGame();

        // Быстрый бой: победа и поражение
        FoePackDef foe = R.World.Def.Foes[0];
        R.WorldView.Contact = foe;
        yield return new WaitForSeconds(0.4f);
        yield return Shot("04_fight_question");
        foreach (Squad q in R.Session.State.Army) q.Count = 60;
        R.WorldView.Contact = null;
        R.FightFoe(foe, false, true);
        for (int i = 0; i < 5 && R.Screen == ScreenId.Event; i++) { R.ChooseInEvent(-1); yield return null; }
        yield return new WaitForSeconds(0.3f);
        Debug.Log("CAP after quick win " + R.Screen);
        yield return Shot("05_quick_win");
        Check("pack beaten", R.World.IsDefeated(foe));
        R.CloseReport();
        for (int i = 0; i < 5 && R.Screen == ScreenId.Event; i++) { R.ChooseInEvent(-1); yield return null; }
        yield return new WaitForSeconds(0.5f);
        Check("back in world", R.Screen == ScreenId.World);
        yield return Shot("05b_back");

        yield return NewGame();
        foe = R.World.Def.Foes[R.World.Def.Foes.Count - 1];
        foreach (Squad q in R.Session.State.Army) q.Count = 1;
        R.FightFoe(foe, false, true);
        for (int i = 0; i < 5 && R.Screen == ScreenId.Event; i++) { R.ChooseInEvent(-1); yield return null; }
        yield return new WaitForSeconds(0.3f);
        Debug.Log("CAP after quick loss " + R.Screen);
        yield return Shot("06_quick_loss");
        Check("pack stands", !R.World.IsDefeated(foe));

        // Кнопка «До конца» в самой битве, в обычном и узком окне
        yield return NewGame();
        R.FightFoe(R.World.Def.Foes[0]);
        for (int i = 0; i < 5 && R.Screen == ScreenId.Event; i++) { R.ChooseInEvent(-1); yield return null; }
        yield return new WaitForSeconds(1f);
        yield return Shot("07_battle_buttons");
        Screen.SetResolution(1024, 768, false);
        yield return new WaitForSeconds(0.6f);
        yield return Shot("08_battle_narrow");
        R.FinishQuickly();
        yield return new WaitForSeconds(0.3f);
        Debug.Log("CAP after finish " + R.Screen);
        yield return Shot("09_after_finish");
        Debug.Log("CAP ERRORS " + errors);
        Application.Quit();
    }
}
