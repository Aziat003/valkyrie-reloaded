// Проверка готовой модели предводителя: пять видов оружия в личном бою, доспехи, спина в дороге. В игру не входит.
// Положите файл в Assets проверочной копии, соберите и запустите Valkyrie.exe -herocapture <папка>.
// Стирает сохранение своей сборки, поэтому имя продукта у неё должно отличаться от игры.
using System.Collections;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;
using Valkyrie.Core.Battle;
using Valkyrie.Core.Skirmish;
using Valkyrie.Core.Campaign;
using Valkyrie.Core.Content;
using Valkyrie.Core.Data;
using Valkyrie.Core.Hex;
using Valkyrie.Core.World;
using Valkyrie.Core.Crafting;
using Valkyrie.Game;
using Valkyrie.Game.Screens;
using Valkyrie.Game.World;

public class HeroCapture : MonoBehaviour
{
    static string Dir;
    GameRoot R;
    int errors;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        string[] a = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-herocapture") Dir = a[i + 1];
        if (Dir == null) return;
        if (Application.productName == "Game") { Debug.Log("CAP REFUSED: это сборка игры, сохранение настоящее"); return; }
        Directory.CreateDirectory(Dir);
        Application.runInBackground = true;
        AudioListener.volume = 0f; // проверка идёт на чужом компьютере: без звука
        new GameObject("Cap").AddComponent<HeroCapture>();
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

    string mode = "idle";

    SkirmishInput Bot()
    {
        Skirmish k = R.CurrentSkirmish;
        var input = new SkirmishInput();
        SkirmishFoe near = null;
        foreach (SkirmishFoe f in k.Foes) if (f.IsAlive && (near == null || f.Position.DistanceTo(k.HeroPosition) < near.Position.DistanceTo(k.HeroPosition))) near = f;
        k.HeroHealth = k.HeroMaxHealth; // смотрим движения, а не исход
        k.HeroStamina = Skirmish.MaxStamina;
        if (near == null) return input;
        float d = Mathf.Max(0.01f, near.Position.DistanceTo(k.HeroPosition));
        input.AimX = (near.Position.X - k.HeroPosition.X) / d;
        input.AimZ = (near.Position.Z - k.HeroPosition.Z) / d;
        if (mode == "attack") input.Attack = k.Action == HeroAction.Free || k.ActionTime > 0.25f;
        if (mode == "block") input.Block = true;
        if (mode == "side") { input.MoveX = input.AimZ; input.MoveZ = -input.AimX; }
        if (mode == "dodge") { input.Dodge = true; input.MoveX = input.AimZ; input.MoveZ = -input.AimX; mode = "idle"; }
        return input;
    }

    IEnumerator Until(System.Func<bool> done, float limit) { float end = Time.time + limit; while (!done() && Time.time < end) yield return null; }

    /// <summary>Видно ли тело и ровно ли один предмет оружия показан.</summary>
    void Arms(string where, HeroFigure f, WeaponKind kind, bool drawn)
    {
        int shown = 0;
        string names = "";
        bool body = false;
        foreach (Renderer r in f.GetComponentsInChildren<Renderer>()) if (r.enabled && r is SkinnedMeshRenderer) body = true;
        foreach (Transform t in f.GetComponentsInChildren<Transform>())
            foreach (WeaponKind w in System.Enum.GetValues(typeof(WeaponKind)))
                if (t.name == w.ToString() || t.name == w + "Back") { shown++; names += t.name + " "; }
        Check(where + " ready model", f.HasModel);
        Check(where + " body visible", body);
        Check(where + " one weapon: " + names, shown == 1 && names.Trim() == kind + (drawn ? "" : "Back"));
    }

    IEnumerator Run()
    {
        yield return null; yield return null;
        R = FindAnyObjectByType<GameRoot>();
        R.WorldView.MouseLook = false;
        string msg;
        foreach (string id in new[] { WeaponContent.Spear0, WeaponContent.Sword1, WeaponContent.Staff2, WeaponContent.Bow0, WeaponContent.Axe1 })
        {
            yield return NewGame();
            GameSession s = R.Session;
            WeaponDef w = s.Content.Weapon(id);
            if (w.Tier > 0) s.Crafting.Store.Add(id);
            s.AddItem(ItemContent.Arrow, 60);
            Check("equip " + id, s.HeroWeapon.Id == id || s.EquipHero(id, out msg));
            if (id == WeaponContent.Staff2) s.State.Hero.ArmorId = HeroContent.PlateArmor; // своих лат у модели нет: тело должно остаться
            R.OpenHero(HeroTab.Gear); yield return null; R.CloseHero(); // мир берёт новый облик после экрана
            yield return new WaitForSeconds(0.6f);
            yield return Shot("01_" + w.Kind + "_world");
            Arms("world " + w.Kind, (HeroFigure)Hidden(R.WorldView, "_hero"), w.Kind, false);

            mode = "idle";
            R.SkirmishView.InputSource = Bot;
            R.StartSkirmish("e_burnt");
            yield return new WaitForSeconds(0.4f);
            R.SkirmishView.Resume();
            yield return new WaitForSeconds(0.6f);
            Skirmish k = R.CurrentSkirmish;
            var hero = (HeroFigure)Hidden(R.SkirmishView, "_hero");
            Arms("fight " + w.Kind, hero, w.Kind, true);
            yield return Shot("02_" + w.Kind + "_stand");
            mode = "side";
            yield return new WaitForSeconds(0.5f);
            yield return Shot("03_" + w.Kind + "_side");
            mode = "attack";
            for (int step = 0; step < 3; step++)
            {
                int now = step;
                yield return Until(() => k.Action == HeroAction.Attack && k.ComboStep == now && k.ActionTime > 0.1f, 4f);
                yield return Shot("04_" + w.Kind + "_attack" + step);
            }
            // Блок и уклонение посреди удара
            yield return Until(() => k.Action == HeroAction.Attack && k.ActionTime < 0.15f, 3f);
            mode = "block";
            yield return Until(() => k.Blocking, 2f);
            yield return new WaitForSeconds(0.12f);
            var a = hero.GetComponentInChildren<Animator>();
            AnimatorStateInfo state = a.IsInTransition(0) ? a.GetNextAnimatorStateInfo(0) : a.GetCurrentAnimatorStateInfo(0);
            Check("block pose " + w.Kind, state.IsName("Block") || state.IsName("Block_" + w.Kind.ToString().ToLowerInvariant()));
            yield return Shot("05_" + w.Kind + "_block");
            yield return new WaitForSeconds(0.5f);
            mode = "attack";
            yield return Until(() => k.Action == HeroAction.Attack, 3f);
            mode = "dodge";
            yield return Until(() => k.Action == HeroAction.Dodge && k.ActionTime > 0.1f, 3f);
            yield return Shot("06_" + w.Kind + "_dodge");
            yield return new WaitForSeconds(0.4f);
            R.SkirmishView.InputSource = null;
            R.SkirmishView.End(); // иначе следующий снимок мира покажет застывший бой
        }
        Debug.Log("CAP ERRORS " + errors);
        Application.Quit();
    }
}
