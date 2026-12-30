// Проверка записанных звуков и фона. В игру не входит.
// Положите файл в Assets проверочной копии, соберите и запустите Valkyrie.exe -audiocapture <папка>.
// Стирает сохранение своей сборки, поэтому имя продукта у неё должно отличаться от игры.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using Valkyrie.Core.Audio;
using Valkyrie.Core.Campaign;
using Valkyrie.Game;
using Valkyrie.Game.Audio;

public class AudioCapture : MonoBehaviour
{
    static string Dir;
    readonly StringBuilder _log = new StringBuilder();
    GameRoot R;
    int errors;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        string[] a = Environment.GetCommandLineArgs();
        for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-audiocapture") Dir = a[i + 1];
        if (Dir == null) return;
        if (Application.productName == "Game") { Debug.Log("CAP REFUSED: это сборка игры, сохранение настоящее"); return; }
        Directory.CreateDirectory(Dir);
        Application.runInBackground = true;
        AudioListener.volume = 0f; // без звука: проверка идёт на чужом компьютере
        new GameObject("Cap").AddComponent<AudioCapture>();
    }

    void Start()
    {
        Application.logMessageReceived += (m, s, t) => { if (t == LogType.Error || t == LogType.Exception) { errors++; _log.AppendLine("ERROR " + m); } };
        StartCoroutine(Run());
    }

    void Say(string s) { _log.AppendLine(s); Debug.Log("CAP " + s); }
    void Check(string what, bool ok) { Say((ok ? "OK " : "FAIL ") + what); }

    AudioSource Playing(string clip)
    {
        return Array.Find(R.GetComponents<AudioSource>(), s => s.isPlaying && s.clip != null && s.clip.name == clip);
    }

    IEnumerator Run()
    {
        yield return null; yield return null;
        R = FindAnyObjectByType<GameRoot>();
        SaveSystem.Delete();

        foreach (Sfx id in Enum.GetValues(typeof(Sfx)))
        {
            int recorded = 0;
            while (Resources.Load<AudioClip>("Audio/" + id + "_" + (recorded + 1)) != null) recorded++;
            bool single = Resources.Load<AudioClip>("Audio/" + id) != null;
            Say("SFX " + id + ": " + (recorded > 0 ? recorded + " записей" : single ? "1 запись" : "из кода"));
        }
        yield return new WaitForSecondsRealtime(15f); // остальное собирается из кода

        // Каждый звук должен заиграть, варианты не должны повторяться подряд
        foreach (Sfx id in Enum.GetValues(typeof(Sfx)))
        {
            var heard = new HashSet<string>();
            string last = null;
            bool repeated = false, variants = Resources.Load<AudioClip>("Audio/" + id + "_2") != null;
            for (int i = 0; i < 12; i++)
            {
                GameAudio.Play(id);
                yield return new WaitForSecondsRealtime(0.05f);
                AudioSource newest = null;
                foreach (AudioSource s in R.GetComponents<AudioSource>())
                    if (!s.loop && s.isPlaying && s.clip != null && (s.clip.name == id.ToString() || s.clip.name.StartsWith(id + "_")) && (newest == null || s.time < newest.time)) newest = s;
                if (newest == null) continue;
                if (last == newest.clip.name && variants) repeated = true;
                last = newest.clip.name;
                heard.Add(last);
            }
            Check("play " + id + ", разных: " + heard.Count, heard.Count > 0 && !repeated);
        }

        R.NewGame(1);
        for (int i = 0; i < 10 && R.Screen == ScreenId.Event; i++) { R.ChooseInEvent(-1); yield return null; }
        yield return new WaitForSecondsRealtime(4f);
        foreach (Ambient id in Enum.GetValues(typeof(Ambient)))
        {
            AudioSource s = Playing(id.ToString());
            Say("AMBIENT мир " + id + ": нужно " + Ambience.Level(id, R.World.Map, R.WorldView.HeroPoint).ToString("0.00") + ", играет " + (s == null ? "нет" : s.volume.ToString("0.00")));
        }
        Check("ветер в мире", Playing("Wind") != null);
        ScreenCapture.CaptureScreenshot(Path.Combine(Dir, "world.png"));
        yield return null;

        R.StartBattle("e_hollow");
        yield return new WaitForSecondsRealtime(4f);
        AudioSource wind = Playing("Wind");
        Say("AMBIENT битва Wind: " + (wind == null ? "нет" : wind.volume.ToString("0.00")));
        Check("музыка битвы", Playing("Battle") != null);

        R.GoToMainMenu();
        yield return new WaitForSecondsRealtime(4f);
        Check("в меню фон молчит", Playing("Wind") == null);
        Check("ошибок " + errors, errors == 0);
        File.WriteAllText(Path.Combine(Dir, "audio.txt"), _log.ToString());
        Application.Quit();
    }
}
