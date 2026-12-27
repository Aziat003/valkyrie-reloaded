// Проверочный прогон оружия, добычи и мастерской: сохраняет снимки. В игру не входит.
// Положите файл в Assets проверочной копии проекта, соберите и запустите Valkyrie.exe -craftcapture <папка>.
using System.Collections;
using System.IO;
using UnityEngine;
using Valkyrie.Core.Campaign;
using Valkyrie.Core.Content;
using Valkyrie.Core.Crafting;
using Valkyrie.Core.Skirmish;
using Valkyrie.Core.World;
using Valkyrie.Game;
using Valkyrie.Game.World;

public class CraftCapture : MonoBehaviour
{
    static string Dir;
    GameRoot R;
    int frame;
    bool block;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        string[] a = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-craftcapture") Dir = a[i + 1];
        if (Dir == null) return;
        Directory.CreateDirectory(Dir);
        Application.runInBackground = true;
        new GameObject("Cap").AddComponent<CraftCapture>();
    }

    IEnumerator Shot(string n)
    {
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(Path.Combine(Dir, n + ".png"));
        Debug.Log("CAP " + n);
        yield return null;
    }

    void Keep() { if (R.Screen == ScreenId.Skirmish && R.SkirmishView.Started && R.SkirmishView.Paused) R.SkirmishView.Resume(); }
    IEnumerator Wait(float t) { float e = Time.time + t; while (Time.time < e) { Keep(); yield return null; } }
    IEnumerator WaitFor(System.Func<bool> c, float limit) { float e = Time.time + limit; while (!c() && Time.time < e) { Keep(); yield return null; } if (!c()) Debug.Log("CAP TIMEOUT"); }

    SkirmishInput Bot()
    {
        frame++;
        Skirmish k = R.CurrentSkirmish;
        var input = new SkirmishInput();
        SkirmishFoe best = null;
        foreach (SkirmishFoe f in k.Foes) if (f.IsAlive && (best == null || f.Position.DistanceTo(k.HeroPosition) < best.Position.DistanceTo(k.HeroPosition))) best = f;
        if (best == null) return input;
        float d = Mathf.Max(0.01f, best.Position.DistanceTo(k.HeroPosition));
        input.AimX = (best.Position.X - k.HeroPosition.X) / d;
        input.AimZ = (best.Position.Z - k.HeroPosition.Z) / d;
        if (block) { input.Block = true; return input; }
        if (d > (k.Style.IsRanged ? 10f : k.Style.Reach - 0.4f)) { input.MoveX = input.AimX; input.MoveZ = input.AimZ; input.Run = d > 6f; }
        else input.Attack = frame % 6 == 0;
        return input;
    }

    void Start() { StartCoroutine(Run()); }

    IEnumerator Run()
    {
        yield return null; yield return null;
        R = FindAnyObjectByType<GameRoot>();
        R.WorldView.MouseLook = false;
        R.NewGame();
        for (int i = 0; i < 10 && R.Screen == ScreenId.Event; i++) { R.ChooseInEvent(-1); yield return null; }
        GameSession s = R.Session;
        s.SetFlag(StoryContent.FlagSpearTaken); // без отцовского копья личный бой закрыт
        foreach (var def in s.Content.Champions) s.NodeState(def.NodeId).Cleared = true; // героев встречают по сюжету
        string msg;
        yield return Wait(1f);
        WorldPoint home = R.World.HeroPosition; // тихое место без врагов

        // Добыча на берегу: по одному месту каждого вида
        foreach (MaterialKind kind in new[] { MaterialKind.Wood, MaterialKind.Stone })
        {
            int i = R.World.Deposits.FindIndex(d => d.Material == kind);
            WorldPoint p = R.World.Deposits[i].Position;
            R.World.HeroPosition = R.World.Map.NearestStand(new WorldPoint(p.X + 1.6f, p.Z + 0.8f));
            R.WorldView.SyncHero();
            R.WorldView.View.Yaw = 200f;
            yield return Wait(1f);
            Debug.Log("CAP deposit " + kind + " in reach " + R.WorldView.DepositInReach);
            yield return Shot("01_" + kind + "_prompt");
            R.WorldView.Chop();
            yield return Wait(0.28f); yield return Shot("01_" + kind + "_up");
            yield return Wait(0.16f); yield return Shot("01_" + kind + "_down");
            yield return Wait(1.7f); yield return Shot("01_" + kind + "_done");
        }
        Debug.Log("CAP wood " + s.Crafting.Wood + " stone " + s.Crafting.Stone);

        // Оружие за спиной
        R.WorldView.Contact = null;
        R.World.HeroPosition = home;
        R.WorldView.SyncHero();
        yield return Wait(1f);
        foreach (string id in new[] { WeaponContent.Sword0, WeaponContent.Staff0, WeaponContent.Spear0 })
        {
            s.EquipHero(id, out msg);
            yield return Wait(0.3f); yield return Shot("02_back_" + id);
        }

        // Мастерская
        s.ReturnToSettlement();
        R.OpenWorkshop();
        yield return Wait(0.3f); yield return Shot("03_workshop_empty");
        s.State.Gold = 3000; s.State.BattlesWon = 4; s.State.Hero.Leadership = 400; s.Crafting.Wood = s.Crafting.Stone = 150;
        foreach (var def in s.Content.Champions) { s.RecruitChampion(def.Id, out msg); Debug.Log("CAP " + msg); }
        foreach (string id in new[] { WeaponContent.Sword1, WeaponContent.Staff1, WeaponContent.Bow1, WeaponContent.Sword2, WeaponContent.Staff2, WeaponContent.Spear2 }) { s.Craft(id, out msg); Debug.Log("CAP " + msg); }
        s.EquipChampion(s.State.Champions[0], WeaponContent.Sword1, out msg);
        s.SetCampWork(CampWork.Woodcutting, out msg);
        s.SendSquad(s.Content.Expeditions[2], s.State.Army[0], out msg);
        yield return Wait(0.3f); yield return Shot("04_workshop_full");
        R.CloseWorkshop();
        yield return Wait(0.3f); yield return Shot("05_settlement");
        s.Rest(out msg); s.Rest(out msg);
        yield return Wait(0.3f); yield return Shot("06_news");
        R.OpenChampions();
        yield return Wait(0.3f); yield return Shot("07_champions");
        R.CloseChampions();

        // Бой каждым видом оружия
        R.SkirmishView.InputSource = Bot;
        foreach (string id in new[] { WeaponContent.Sword0, WeaponContent.Sword2, WeaponContent.Staff0, WeaponContent.Staff2, WeaponContent.Spear2 })
        {
            s.State.Hero.InjuredUntilDay = 0;
            s.EquipHero(id, out msg); // в списке боя только лучшее каждого вида, походное берём заранее
            R.StartSkirmish("e_shore");
            Debug.Log("CAP held " + id + " = " + R.SkirmishView.HeldWeapon.Id);
            yield return Wait(0.4f);
            if (id == WeaponContent.Sword0) yield return Shot("08_intro");
            R.SkirmishView.Resume();
            Skirmish k = R.CurrentSkirmish;
            yield return Wait(0.3f); yield return Shot("09_" + id + "_ready");
            yield return WaitFor(() => k.Action == HeroAction.Attack, 10f);
            for (int i = 0; i < 5; i++) { yield return Shot("09_" + id + "_hit" + i); yield return Wait(0.03f); }
            yield return WaitFor(() => k.Action == HeroAction.Attack && k.ComboStep == 2 || k.Outcome != SkirmishOutcome.InProgress, 10f);
            for (int i = 0; i < 5; i++) { yield return Shot("09_" + id + "_finisher" + i); yield return Wait(0.06f); }
            block = true;
            yield return WaitFor(() => k.Blocking || k.Outcome != SkirmishOutcome.InProgress, 3f);
            yield return Wait(0.15f); yield return Shot("09_" + id + "_block");
            block = false;
            yield return WaitFor(() => k.Outcome != SkirmishOutcome.InProgress, 60f);
            Debug.Log("CAP " + id + " " + k.Outcome + " slain " + k.Slain + "/" + k.VanguardSize + " t " + k.Elapsed);
            yield return Wait(1.6f);
            R.GoToMainMenu();
            R.ContinueGame();
            s = R.Session;
        }
        Debug.Log("CAP avg fps " + (Time.frameCount / Time.realtimeSinceStartup));
        yield return Wait(0.5f);
        Application.Quit();
    }
}
