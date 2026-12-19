using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Ana menü butonları (Hafta 9: LevelManager / ButonClicked).
/// Butonların OnClick olayları Inspector'da bu metotlara bağlıdır.
/// </summary>
public class MenuManager : MonoBehaviour
{
    public TMP_Text highScoreText;
    public GameObject helpPanel;
    public TMP_Text difficultyText;

    void Start()
    {
        Time.timeScale = 1f;
        helpPanel.SetActive(false);
        Sfx.StartMusic();
        RefreshHighScore();
        RefreshDifficulty();
    }

    public void CycleDifficulty()
    {
        DifficultySettings.Current = DifficultySettings.Next(DifficultySettings.Current);
        RefreshDifficulty();
        RefreshHighScore(); // rekor seçili zorluğa aittir
    }

    void RefreshDifficulty()
    {
        if (difficultyText != null) difficultyText.text = $"Zorluk: {DifficultySettings.ToTurkish(DifficultySettings.Current)}";
    }

    public void PlayGame()
    {
        SceneManager.LoadScene(1); // Build Settings: 0 = AnaMenu, 1 = Oyun
    }

    public void ToggleHelp()
    {
        helpPanel.SetActive(!helpPanel.activeSelf);
    }

    public void ResetHighScore()
    {
        foreach (Difficulty difficulty in System.Enum.GetValues(typeof(Difficulty)))
            PlayerPrefs.DeleteKey(GameManager.HighScoreKeyFor(difficulty));
        PlayerPrefs.DeleteKey(GameManager.BestHeightKey);
        PlayerPrefs.Save();
        RefreshHighScore();
    }

    public void QuitGame()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false; // editörde Quit çalışmadığı için
#endif
    }

    void RefreshHighScore()
    {
        highScoreText.text = $"En Yüksek Skor ({DifficultySettings.ToTurkish(DifficultySettings.Current)}): {GameManager.GetHighScore()}";
    }
}
