// Проверка общей версии: открывает имеющееся сохранение, снимает экраны героя, рюкзак, спутников, бой луком и топором.
// В игру не входит. Положите файл в Assets проверочной копии, а копию сохранения — в папку данных этой копии,
// соберите и запустите Valkyrie.exe -mergecapture <папка>.
using System.Collections;
using System.IO;
using UnityEngine;
using Valkyrie.Core.Campaign;
using Valkyrie.Core.Content;
using Valkyrie.Core.Crafting;
using Valkyrie.Core.Skirmish;
using Valkyrie.Core.World;
using Valkyrie.Game;
using Valkyrie.Game.Screens;

public class MergeCapture : MonoBehaviour
{
    static string Dir;
    GameRoot R;
    int frame;
    bool idle;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        string[] a = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-mergecapture") Dir = a[i + 1];
        if (Dir == null) return;
        Directory.CreateDirectory(Dir);
        Application.runInBackground = true;
        new GameObject("Cap").AddComponent<MergeCapture>();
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
        if (best == null || idle) return input;
        float d = Mathf.Max(0.01f, best.Position.DistanceTo(k.HeroPosition));
        input.AimX = (best.Position.X - k.HeroPosition.X) / d;
        input.AimZ = (best.Position.Z - k.HeroPosition.Z) / d;
        input.Drink = k.HeroHealth < k.HeroMaxHealth * 0.6f && d > 4f;
        if (d > (k.HasShot ? 12f : k.StrikeReach - 0.4f)) { input.MoveX = input.AimX; input.MoveZ = input.AimZ; input.Run = d > 6f; }
        else input.Attack = frame % 6 == 0;
        return input;
    }

    void Start() { StartCoroutine(Run()); }

    void Dump(string at)
    {
        GameState s = R.Session.State;
        Debug.Log("CAP STATE " + at + ": day " + s.Day + " level " + s.Hero.Level + " gold " + s.Gold + " won " + s.BattlesWon + " node " + s.CurrentNodeId + " weapon " + R.Session.HeroWeapon.Id +
                  " wood " + s.Crafting.Wood + " stone " + s.Crafting.Stone + " store " + string.Join(",", s.Crafting.Store.ToArray()) + " perks " + s.Hero.Perks.Count + "+" + R.Session.PerkPoints + " foes " + s.Bestiary.Count + " journal " + s.Journal.Count);
        foreach (Squad q in s.Army) Debug.Log("CAP SQUAD " + R.Session.SquadName(q) + " " + q.Count + " wounded " + q.Wounded);
        foreach (ChampionState c in s.Champions) Debug.Log("CAP CHAMPION " + c.Id + " " + c.RankId + " female " + c.IsFemale + " down " + c.IsDown);
    }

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
        yield return Wait(1.5f); yield return Shot("01_opened_" + R.Screen);
        GameSession s = R.Session;
        string msg;

        // Экраны героя с тем, что в сохранении
        foreach (HeroTab tab in new[] { HeroTab.Growth, HeroTab.Gear, HeroTab.Bestiary, HeroTab.Journal, HeroTab.Bag })
        {
            R.OpenHero(tab);
            yield return Wait(0.3f); yield return Shot("02_" + tab);
        }
        R.CloseHero();

        // Полный рюкзак в стойбище
        s.State.Gold = 3000; s.State.BattlesWon = 6; s.State.Hero.Leadership = 400; s.Crafting.Wood = s.Crafting.Stone = 150;
        s.ReturnToSettlement();
        WorldPoint far = R.World.HeroPosition; // вооружение отрядов делают только у юрт
        R.World.HeroPosition = R.World.Def.Place(UntalWorld.PlaceCamp).Position;
        foreach (var def in s.Content.Champions) if (s.FindChampion(def.Id) == null) s.RecruitChampion(def.Id, def.FemaleByDefault, out msg);
        foreach (string id in new[] { ItemContent.Skyleaf, ItemContent.Redroot, ItemContent.Honeycup }) s.AddItem(id, 9);
        foreach (string id in new[] { ItemContent.BrewMana, ItemContent.BrewSalve, ItemContent.BrewHealth, ItemContent.BrewHealth, ItemContent.MakeArrows, ItemContent.Tips, ItemContent.Shields }) { s.Make(id, s.State.Army[0], out msg); Debug.Log("CAP " + msg); }
        foreach (string id in new[] { WeaponContent.Axe1, WeaponContent.Axe2, WeaponContent.Bow1, WeaponContent.Bow2, WeaponContent.Sword2, WeaponContent.Staff2, WeaponContent.Spear2 }) { s.Craft(id, out msg); Debug.Log("CAP " + msg); }
        foreach (HeroTab tab in new[] { HeroTab.Bag, HeroTab.Gear }) { R.OpenHero(tab); R.Toast("Проверка сообщения"); yield return Wait(0.3f); yield return Shot("03_full_" + tab); }
        R.CloseHero();
        R.OpenWorkshop(); yield return Wait(0.3f); yield return Shot("04_workshop"); R.CloseWorkshop();
        yield return Wait(0.3f); yield return Shot("05_settlement");

        // Лучник до выбора пути и на обоих путях, в двух обликах. Экран открываем на нём: ему одному пора выбрать звание
        ChampionState archer = s.FindChampion(ChampionContent.Archer);
        foreach (string rank in new[] { ChampionContent.Hunter, ChampionContent.Sharpshooter, ChampionContent.Horseman })
            foreach (bool female in new[] { true, false })
            {
                archer.RankId = rank; archer.IsFemale = female;
                foreach (ChampionState c in s.State.Champions) c.Experience = c == archer ? 5000 : 0;
                R.OpenChampions(); yield return Wait(0.3f); yield return Shot("06_archer_" + rank + (female ? "_f" : "_m")); R.CloseChampions();
            }
        archer.RankId = ChampionContent.Hunter; archer.IsFemale = true;

        // Открытый мир со спутниками: пешком, верхом, после смены героя
        R.World.HeroPosition = far;
        R.ReturnToLake();
        for (int i = 0; i < 10 && R.Screen == ScreenId.Event; i++) { R.ChooseInEvent(-1); yield return null; }
        yield return Wait(1f); yield return Shot("07_party_" + R.Screen);
        foreach (string id in new[] { WeaponContent.Bow2, WeaponContent.Axe2, WeaponContent.Sword2 }) { s.EquipHero(id, out msg); yield return Wait(0.4f); yield return Shot("07_back_" + id); }
        R.NextHero(); yield return Wait(1f); yield return Shot("08_as_champion");
        s.SetActive("", out msg);
        yield return Wait(0.5f);

        // Бои: лук, топор, лук без стрел, герой отряда
        R.SkirmishView.InputSource = Bot;
        foreach (string id in new[] { WeaponContent.Bow2, WeaponContent.Axe2, "noarrows", "champion" })
        {
            s.State.Hero.InjuredUntilDay = 0;
            s.SetActive(id == "champion" ? ChampionContent.Archer : "", out msg);
            idle = false;
            R.StartSkirmish("e_shore");
            Skirmish k = R.CurrentSkirmish;
            string weapon = id == "noarrows" ? WeaponContent.Bow2 : id;
            if (id != "champion") R.SkirmishView.WantWeapon(R.SkirmishView.Weapons.FindIndex(w => w.Id == weapon));
            if (id == "noarrows") k.ArrowsLeft = 1;
            yield return Wait(0.4f); yield return Shot("09_" + id + "_intro");
            R.SkirmishView.Resume();
            yield return WaitFor(() => k.Action == HeroAction.Attack, 15f);
            for (int i = 0; i < 8; i++) { yield return Shot("09_" + id + "_hit" + i); yield return Wait(0.04f); }
            // Посреди боя: отвар и смена оружия
            idle = true;
            yield return WaitFor(() => k.Action == HeroAction.Free, 3f);
            if (id == WeaponContent.Bow2)
            {
                k.HeroHealth = k.HeroMaxHealth * 0.3f;
                R.SkirmishView.InputSource = () => new SkirmishInput { Drink = true };
                yield return WaitFor(() => k.Action == HeroAction.Drink, 3f);
                yield return Wait(0.4f); yield return Shot("09_drink");
                R.SkirmishView.InputSource = Bot;
                yield return WaitFor(() => k.Action == HeroAction.Free, 3f);
                R.SkirmishView.WantWeapon(0); yield return Wait(0.3f); yield return Shot("09_switched");
                Debug.Log("CAP switched to " + s.HeroWeapon.Id);
                R.SkirmishView.WantWeapon(R.SkirmishView.Weapons.FindIndex(w => w.Kind == WeaponKind.Bow));
            }
            idle = false;
            yield return WaitFor(() => k.Outcome != SkirmishOutcome.InProgress, 60f);
            Debug.Log("CAP " + id + " " + k.Outcome + " slain " + k.Slain + "/" + k.VanguardSize + " t " + k.Elapsed + " arrows " + k.ArrowsShot + " potions " + k.PotionsDrunk);
            yield return Wait(1.6f); yield return Shot("09_" + id + "_result");
            R.GoToMainMenu();
            R.ContinueGame();
            s = R.Session;
            foreach (ChampionState c in s.State.Champions) c.IsDown = false;
            yield return Wait(0.5f);
        }
        s.SetActive("", out msg);
        R.Save();
        R.GoToMainMenu(); R.ContinueGame();
        Dump("reopened");
        Debug.Log("CAP avg fps " + (Time.frameCount / Time.realtimeSinceStartup));
        yield return Wait(0.5f);
        Application.Quit();
    }
}
