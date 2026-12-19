using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Oyun sahnesini Play modunda çalıştırıp ana mekanikleri otomatik sınayan duman testi.
/// Editörde: Prizma > Duman Testini Çalıştır
/// Komut satırında: Unity.exe -batchmode -projectPath . -executeMethod PrizmaSmokeTest.RunFromCommandLine
/// (-quit verilmez; test bitince Unity çıkış kodu 0 = başarılı, 1 = hata ile kapanır.)
/// Ekran görüntüleri: Screenshots/ klasörü.
/// </summary>
[InitializeOnLoad]
public static class PrizmaSmokeTest
{
    const string RunningKey = "PrizmaSmokeTest.Running";
    const string ExitKey = "PrizmaSmokeTest.ExitWhenDone";
    public const string PrevDifficultyKey = "PrizmaSmokeTest.PrevDifficulty";

    static PrizmaSmokeTest()
    {
        // Play moduna girerken domain yeniden yüklenir; durum SessionState'te taşınır.
        EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
    }

    [MenuItem("Prizma/Duman Testini Çalıştır", priority = 20)]
    public static void RunFromMenu() => Start(false);

    public static void RunFromCommandLine() => Start(true);

    static void Start(bool exitWhenDone)
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Oyun.unity");
        SessionState.SetBool(RunningKey, true);
        SessionState.SetBool(ExitKey, exitWhenDone);
        // Testteki can/süre beklentileri Normal zorluğa göre: oyuncunun seçimi test bitince geri yüklenir
        SessionState.SetInt(PrevDifficultyKey, (int)DifficultySettings.Current);
        DifficultySettings.Current = Difficulty.Normal;
        EditorApplication.isPlaying = true;
    }

    static void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(RunningKey, false)) return;
        SessionState.SetBool(RunningKey, false);
        new GameObject("SmokeTestRunner").AddComponent<SmokeTestRunner>().exitWhenDone = SessionState.GetBool(ExitKey, false);
    }
}
