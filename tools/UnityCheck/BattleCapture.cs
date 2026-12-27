// Проверка битв на гексах: выбор клетки для удара, новые враги на поле и в личном бою, новые отряды в найме, бестиарий.
// В игру не входит. Положите файл в Assets проверочной копии, соберите и запустите Valkyrie.exe -battlecapture <папка>.
// Настоящую мышь не двигает: положение курсора подставляется в событие интерфейса.
using System.Collections;
using System.IO;
using UnityEngine;
using Valkyrie.Core.Battle;
using Valkyrie.Core.Campaign;
using Valkyrie.Core.Content;
using Valkyrie.Core.Data;
using Valkyrie.Core.Hex;
using Valkyrie.Game;
using Valkyrie.Game.Screens;
using Valkyrie.Game.UI;

public class BattleCapture : MonoBehaviour
{
    static string Dir;
    GameRoot R;
    Vector2? cursor; // в пикселях экрана, ось Y вниз

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        string[] a = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-battlecapture") Dir = a[i + 1];
        if (Dir == null) return;
        Directory.CreateDirectory(Dir);
        Application.runInBackground = true;
        new GameObject("Cap").AddComponent<BattleCapture>();
    }

    void Start() { StartCoroutine(Run()); }

    void OnGUI()
    {
        GUI.depth = 1000; // раньше экрана игры
        if (cursor.HasValue) Event.current.mousePosition = cursor.Value;
    }

    IEnumerator Shot(string n)
    {
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(Path.Combine(Dir, n + ".png"));
        Debug.Log("CAP " + n);
        yield return null;
    }

    IEnumerator Wait(float t) { float e = Time.time + t; while (Time.time < e) yield return null; }

    IEnumerator Run()
    {
        yield return null; yield return null;
        R = FindAnyObjectByType<GameRoot>();
        R.NewGame();
        for (int i = 0; i < 10 && R.Screen == ScreenId.Event; i++) { R.ChooseInEvent(-1); yield return null; }
        GameSession s = R.Session;
        foreach (string node in new[] { "shore", "hollow", "burnt", "ford" }) s.NodeState(node).Cleared = true;
        s = new GameSession(s.Content, s.State); // так открывается прежнее сохранение: новые отряды уже в найме
        foreach (RecruitSlot slot in R.Session.State.Settlement.Recruits) Debug.Log("CAP RECRUIT " + slot.UnitId + " " + slot.Available);
        foreach (UnitDef u in s.Content.Units.Values) if (u.Faction != Faction.Player) R.Session.State.Bestiary.Add(new BestiaryEntry { UnitId = u.Id, Slain = 5 });
        R.OpenHero(HeroTab.Bestiary); yield return Wait(0.3f); yield return Shot("01_bestiary"); R.CloseHero();

        foreach (string id in new[] { "e_hollow", "e_burnt", "e_ford", "e_wolf", "e_ravine", "e_boss" })
        {
            R.StartBattle(id);
            yield return Wait(0.6f);
            Battle b = R.CurrentBattle;
            yield return Shot("02_" + id + "_start");
            // До хода, в котором отряд игрока может ударить вблизи с разных сторон
            for (int guard = 0; guard < 60 && b.Outcome == BattleOutcome.InProgress; guard++)
            {
                if (b.IsPlayerTurn && !b.CanShoot(b.Active) && Best(b) != null) break;
                if (b.IsPlayerTurn) BattleAI.TakeTurn(b);
                yield return null;
            }
            BattleUnit target = b.IsPlayerTurn ? Best(b) : null;
            if (target == null) { Debug.Log("CAP " + id + " no melee"); continue; }
            yield return Wait(1.5f);
            int n = 0;
            foreach (var cell in b.MeleeCells(b.Active, target))
            {
                Vector3 to = R.BattleView.World(target.Position), from = R.BattleView.World(cell.Key);
                cursor = R.BattleView.GuiOf(Vector3.Lerp(to, from, 0.3f)) * Ui.Scale;
                yield return Wait(0.2f);
                HexCoord? shown = R.BattleView.StrikeFrom;
                Debug.Log("CAP STRIKE " + id + " wanted " + cell.Key + " shown " + (shown.HasValue ? shown.Value.ToString() : "none") + (shown.HasValue && shown.Value == cell.Key ? " OK" : " MISMATCH"));
                if (n < 3) yield return Shot("03_" + id + "_side" + n);
                n++;
            }
            cursor = null;
        }
        Debug.Log("CAP DONE");
        Application.Quit();
    }

    /// <summary>Враг, к которому активный отряд может подойти с наибольшего числа сторон (не меньше двух).</summary>
    static BattleUnit Best(Battle b)
    {
        BattleUnit best = null;
        int most = 1;
        foreach (BattleUnit t in b.Alive(BattleSide.Enemy))
        {
            int n = b.MeleeCells(b.Active, t).Count;
            if (n > most) { most = n; best = t; }
        }
        return best;
    }
}
