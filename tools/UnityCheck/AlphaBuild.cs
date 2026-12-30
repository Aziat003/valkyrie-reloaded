// Сборка игры, которую можно отдать другому человеку. В игру не входит.
// Положите файл в Assets/Editor проверочной копии (без файлов *Capture.cs) и запустите:
//   Unity.exe -batchmode -quit -projectPath <копия> -executeMethod AlphaBuild.Run -alphaout <пустая папка>
// Имя продукта отличается от «Game», поэтому сохранения из редактора эта сборка не трогает.
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using Valkyrie.Game;

public static class AlphaBuild
{
    public static void Run()
    {
        string[] a = Environment.GetCommandLineArgs();
        int at = Array.IndexOf(a, "-alphaout");
        if (at < 0 || at + 1 >= a.Length) throw new Exception("Нужен параметр -alphaout <папка>");
        string dir = a[at + 1];
        if (Directory.Exists(dir) && Directory.GetFileSystemEntries(dir).Length > 0) throw new Exception("Папка не пустая: " + dir);
        string[] extra = Directory.GetFiles(Application.dataPath, "*Capture.cs", SearchOption.AllDirectories);
        if (extra.Length > 0) throw new Exception("Уберите проверочные файлы: " + string.Join(", ", extra));

        const string scene = "Assets/AlphaBoot.unity"; // всё создаётся кодом, сцена пустая
        var made = UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene);
        UnityEditor.SceneManagement.EditorSceneManager.SaveScene(made, scene);
        PlayerSettings.productName = "Valkyrie Reloaded Alpha";
        PlayerSettings.bundleVersion = GameVersion.Number;
        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { scene },
            locationPathName = Path.Combine(dir, "Valkyrie.exe"),
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None,
        });
        Debug.Log("ALPHA BUILD " + report.summary.result + " " + GameVersion.Number + " ошибок " + report.summary.totalErrors);
        if (report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
    }
}
