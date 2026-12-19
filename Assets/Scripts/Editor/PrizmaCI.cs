using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Komut satırından (batchmode) kurulum için yardımcılar.
///   Unity.exe -batchmode -projectPath . -executeMethod PrizmaCI.ImportTmpEssentials   (-quit YOK: import asenkron, bitince kendisi çıkar)
///   Unity.exe -batchmode -quit -projectPath . -executeMethod PrizmaCI.BuildGame
///   Unity.exe -batchmode -quit -projectPath . -executeMethod PrizmaCI.BuildWindows   (Builds/Windows/PrizmaRenkKulesi.exe)
/// Editörde aynı işler menüden yapılır (Window > TextMeshPro, Prizma > Oyunu Kur).
/// </summary>
public static class PrizmaCI
{
    public static void ImportTmpEssentials()
    {
        if (AssetDatabase.FindAssets("t:TMP_Settings", new[] { "Assets" }).Length > 0)
        {
            Debug.Log("[PrizmaCI] TMP Essentials zaten var.");
            EditorApplication.Exit(0);
            return;
        }
        string package = Directory.GetFiles("Library/PackageCache", "TMP Essential Resources.unitypackage", SearchOption.AllDirectories)
            .FirstOrDefault();
        if (package == null) throw new FileNotFoundException("TMP Essential Resources.unitypackage bulunamadı.");

        // ImportPackage asenkron çalışır: Unity'yi import bittiğinde kapat
        AssetDatabase.importPackageCompleted += _ =>
        {
            Debug.Log("[PrizmaCI] TMP Essentials içe aktarıldı: " + package);
            EditorApplication.Exit(0);
        };
        AssetDatabase.importPackageFailed += (_, error) =>
        {
            Debug.LogError("[PrizmaCI] TMP Essentials içe aktarılamadı: " + error);
            EditorApplication.Exit(1);
        };
        AssetDatabase.ImportPackage(package, false);
    }

    public static void BuildGame()
    {
        PrizmaSceneBuilder.BuildAll();
        if (!File.Exists("Assets/Scenes/Oyun.unity")) throw new System.Exception("[PrizmaCI] Kurulum tamamlanmadı (log'daki DisplayDialog mesajına bakın).");
        Debug.Log("[PrizmaCI] Kurulum bitti.");
    }

    /// <summary>Yalnızca ana menü sahnesini yeniden üretir.</summary>
    public static void BuildMenu() => PrizmaSceneBuilder.BuildMenuScene();

    public static void BuildWindows()
    {
        var options = new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
            locationPathName = "Builds/Windows/PrizmaRenkKulesi.exe",
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };
        var report = BuildPipeline.BuildPlayer(options);
        Debug.Log($"[PrizmaCI] Build sonucu: {report.summary.result}, {report.summary.totalSize / (1024 * 1024)} MB, {report.summary.totalErrors} hata");
        if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded) throw new System.Exception("[PrizmaCI] Build başarısız.");
    }
}
