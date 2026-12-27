// Проверка войска: открывает имеющееся сохранение, снимает расстановку, управляющего, стойбище и бой с подсветкой хода.
// В игру не входит. Положите файл в Assets проверочной копии, а копию сохранения — в папку данных этой копии,
// соберите и запустите Valkyrie.exe -armycapture <папка>.
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Valkyrie.Core.Battle;
using Valkyrie.Core.Campaign;
using Valkyrie.Core.Content;
using Valkyrie.Core.Data;
using Valkyrie.Game;
using Valkyrie.Game.Screens;

public class ArmyCapture : MonoBehaviour
{
    static string Dir;
    GameRoot R;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        string[] a = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-armycapture") Dir = a[i + 1];
        if (Dir == null) return;
        Directory.CreateDirectory(Dir);
        Application.runInBackground = true;
        new GameObject("Cap").AddComponent<ArmyCapture>();
    }

    IEnumerator Shot(string n)
    {
        yield return new WaitForSeconds(0.4f);
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(Path.Combine(Dir, n + ".png"));
        Debug.Log("CAP " + n);
        yield return null;
    }

    void Dump(string at)
    {
        GameSession s = R.Session;
        Debug.Log("CAP STATE " + at + ": day " + s.State.Day + " node " + s.State.CurrentNodeId + " leadership " + s.LeadershipUsed + "/" + s.State.Hero.Leadership + " governor '" + s.State.Settlement.GovernorId + "'");
        foreach (Squad q in s.State.Army) Debug.Log("CAP SQUAD " + s.SquadName(q) + " x" + q.Count + " wounded " + q.Wounded + " vet " + q.IsVeteran + " trained " + q.TrainedCount + " cell " + q.Cell + " joined " + q.JoinedVeterans.Count);
        foreach (ChampionState c in s.State.Champions) Debug.Log("CAP CHAMPION " + c.Id + " " + c.RankId + " down " + c.IsDown + " cell " + c.Cell);
    }

    void Start() { StartCoroutine(Run()); }

    IEnumerator Run()
    {
        yield return null; yield return null;
        R = FindAnyObjectByType<GameRoot>();
        R.WorldView.MouseLook = false;
        bool saved = SaveSystem.HasSave && SaveSystem.Load() != null;
        Debug.Log("CAP SAVE " + (saved ? "opens" : "none"));
        if (saved) R.ContinueGame(); else R.NewGame();
        for (int i = 0; i < 10 && R.Screen == ScreenId.Event; i++) { R.ChooseInEvent(-1); yield return null; }
        Dump("opened");
        yield return new WaitForSeconds(1.5f);
        yield return Shot("01_opened");
        R.OpenArmy(); yield return Shot("02_army_from_save"); R.CloseArmy();

        // Полное войско: три героя, четыре отряда новобранцев и три ветеранских
        GameSession s = R.Session;
        string msg;
        s.ReturnToSettlement();
        s.State.Hero.Leadership = 3000; s.State.Gold = 3000; s.State.Provisions = 200;
        foreach (string u in new[] { DefaultContent.Spearman, DefaultContent.Archer, DefaultContent.Rider, DefaultContent.Shieldman }) s.AddSquad(u, 9, u == DefaultContent.Archer);
        foreach (string u in new[] { DefaultContent.Spearman, DefaultContent.Archer, DefaultContent.Rider })
            if (!s.State.Army.Exists(q => q.IsVeteran && q.UnitId == u) && s.State.Army.Count < 7)
            {
                var vet = new Squad { Uid = s.State.NextSquadUid++, UnitId = u, Count = 14, Wounded = 2, IsVeteran = true, BattlesSurvived = 4 };
                vet.VeteranName = s.MakeVeteranName(vet);
                if (u == DefaultContent.Spearman) vet.JoinedVeterans.Add(s.MakeVeteranName(vet));
                s.State.Army.Add(vet);
            }
        foreach (ChampionDef d in s.Content.Champions)
            if (s.FindChampion(d.Id) == null) s.State.Champions.Add(new ChampionState { Id = d.Id, RankId = d.RootRankId });
        foreach (ChampionState c in s.State.Champions) c.IsDown = false;
        Dump("full");
        R.OpenArmy(); yield return Shot("03_army_full"); R.CloseArmy();

        List<FormationSlot> f = s.Formation();
        s.PlaceInFormation(f[0], 2, 3);
        s.PlaceInFormation(f[1], 0, 0);
        s.PlaceInFormation(f.Find(x => x.Champion != null), 2, 4);
        s.SetGovernor(ChampionContent.Archer, out msg); Debug.Log("CAP " + msg);
        R.OpenArmy(); yield return Shot("04_army_governor"); R.CloseArmy();
        R.EnterCamp(R.World.Def.Places.Find(p => p.Kind == Valkyrie.Core.World.PlaceKind.Camp));
        for (int i = 0; i < 10 && R.Screen == ScreenId.Event; i++) { if (R.CurrentChoiceResult != null) R.FinishEvent(null); else R.ChooseInEvent(R.CurrentEvent.Choices.Count > 0 ? R.CurrentEvent.Choices.Count - 1 : -1); yield return null; }
        yield return Shot("05_settlement");
        R.OpenWorkshop(); yield return Shot("06_workshop"); R.CloseWorkshop();
        R.OpenHero(HeroTab.Bag); yield return Shot("07_bag"); R.CloseHero();
        R.OpenChampions(); yield return Shot("08_champions"); R.CloseChampions();
        R.OpenRegionMap(); yield return Shot("09_map");
        R.ReturnToLake();
        yield return new WaitForSeconds(1f);
        yield return Shot("10_world");
        R.WorldView.Contact = R.World.Def.Foes[0];
        yield return Shot("11_question");
        R.OpenArmy(); yield return null; R.CloseArmy(); yield return null;
        Debug.Log("CAP contact kept " + (R.WorldView.Contact != null) + " screen " + R.Screen);
        R.WorldView.Contact = null;

        // Бой: построение с экрана, подсветка у отряда, героя и врага
        f = s.Formation();
        R.StartBattle("e_shore");
        Battle b = R.CurrentBattle;
        foreach (FormationSlot x in f)
        {
            BattleUnit u = b.Units.Find(q => x.Squad != null ? q.SquadUid == x.Squad.Uid : q.ChampionId == x.Champion.Id);
            Debug.Log("CAP place " + u.DisplayName + " " + (u.Position == Valkyrie.Core.Hex.HexCoord.FromOffset(x.Col, x.Row) ? "ok" : "WRONG"));
        }
        R.EnemyTurnDelay = 1.5f;
        bool squad = false, hero = false, enemy = false;
        for (int i = 0; i < 60 && !(squad && hero && enemy) && b.Outcome == BattleOutcome.InProgress; i++)
        {
            BattleUnit a = b.Active;
            if (a.Side == BattleSide.Enemy)
            {
                if (!enemy) { enemy = true; yield return Shot("12_turn_enemy"); }
                float until = Time.time + 4f;
                while (b.Active == a && Time.time < until) yield return null;
                continue;
            }
            if (a.ChampionId != null && !hero) { hero = true; yield return Shot("12_turn_hero"); }
            else if (a.ChampionId == null && !squad) { squad = true; yield return Shot("12_turn_squad"); }
            b.Defend();
            yield return null;
        }
        R.GoToMainMenu(); R.ContinueGame();
        Dump("reopened");
        yield return new WaitForSeconds(0.5f);
        Application.Quit();
    }
}
