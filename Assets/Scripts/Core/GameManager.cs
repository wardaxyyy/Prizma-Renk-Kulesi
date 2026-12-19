using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum GameState { Playing, Paused, GameOver, Won }

/// <summary>
/// Oyunun durumunu (skor, can, süre, boya mermisi) tutan tekil yönetici.
/// Ders örneğindeki PlayerScoreControl singleton'ının genişletilmiş hali:
/// diğer nesneler GameManager.Instance üzerinden skor ekler, can düşürür, süre kazandırır.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }
    public const string HighScoreKey = "EnYuksekSkor"; // Normal zorluk (önceki sürümlerle aynı anahtar)
    public const string BestHeightKey = "EnYuksekKule";

    [Header("Kurallar")]
    [SerializeField] float startTime = 100f;
    [SerializeField] int startLives = 3;
    [SerializeField] int startAmmo = 5;
    [SerializeField] int maxAmmo = 10;
    [Tooltip("Kazanınca kalan her saniye için verilen bonus puan")]
    [SerializeField] int timeBonusPerSecond = 10;

    [Header("Referanslar")]
    public Transform player;

    [Header("HUD")]
    public TMP_Text scoreText;
    public TMP_Text timeText;
    public TMP_Text livesText;
    public TMP_Text ammoText;
    public TMP_Text heightText;
    public TMP_Text colorText;

    [Header("Paneller")]
    public GameObject pausePanel;
    public GameObject gameOverPanel;
    public TMP_Text gameOverText;
    public GameObject winPanel;
    public TMP_Text winText;

    public GameState State { get; private set; } = GameState.Playing;
    public bool IsPlaying => State == GameState.Playing;
    public int Score { get; private set; }
    public int Lives { get; private set; }
    public int Ammo { get; private set; }
    public float TimeLeft { get; private set; }

    /// <summary>Art arda yakalanan, rengi tutan damla sayısı. Yanlış damla ya da can kaybı sıfırlar.</summary>
    public int Combo { get; private set; }
    /// <summary>1-3. damla x1, 4-6. damla x2, 7. damladan itibaren x3.</summary>
    public int ComboMultiplier => 1 + Mathf.Min(2, Mathf.Max(0, Combo - 1) / 3);

    /// <summary>0 = başlangıç, 1 = prizmaya ulaşıldı.</summary>
    public float Progress =>
        player == null ? 0f : Mathf.Clamp01((player.position.y - startHeight) / Mathf.Max(1f, goalHeight - startHeight));

    float startHeight;
    float goalHeight = 1f;
    int lastWarningSecond;

    // Oyun sonu istatistikleri
    int dropsCaught;
    int dropsMatched;
    int maxCombo;
    float maxHeight;
    float bestHeight;          // önceki oyunlardan kalan rekor yükseklik
    bool passedBestHeight;

    /// <summary>Her zorluğun rekoru ayrı tutulur: Kolay'da yapılan skor Zor rekoruyla yarışmaz.</summary>
    public static string HighScoreKeyFor(Difficulty difficulty) =>
        difficulty == Difficulty.Normal ? HighScoreKey : HighScoreKey + "_" + difficulty;

    public static int GetHighScore() => PlayerPrefs.GetInt(HighScoreKeyFor(DifficultySettings.Current), 0);
    public static float GetBestHeight() => PlayerPrefs.GetFloat(BestHeightKey, float.NegativeInfinity);

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        Time.timeScale = 1f; // önceki oyun duraklatılmış bırakıldıysa sıfırla

        DifficultySettings.Preset preset = DifficultySettings.CurrentPreset;
        Lives = startLives + preset.extraLives;
        Ammo = startAmmo;
        TimeLeft = startTime * preset.timeMultiplier;
    }

    void OnEnable() => PlayerColor.ColorChanged += OnPlayerColorChanged;
    void OnDisable() => PlayerColor.ColorChanged -= OnPlayerColorChanged;

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Start()
    {
        pausePanel.SetActive(false);
        gameOverPanel.SetActive(false);
        winPanel.SetActive(false);
        if (player != null) startHeight = maxHeight = player.position.y;
        bestHeight = GetBestHeight();
        if (bestHeight > startHeight + 1f) RecordLine.Spawn(bestHeight);
        Sfx.StartMusic();
        RefreshHud();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape)) TogglePause();
        if (!IsPlaying) return;

        TimeLeft -= Time.deltaTime;
        WarnLowTime();
        TrackHeight();
        if (TimeLeft <= 0f)
        {
            TimeLeft = 0f;
            EndGame(false, "Süre doldu!");
        }
        RefreshHud();
    }

    // ---------------- Oyun kuralları ----------------

    public void SetGoalHeight(float height) => goalHeight = height;

    /// <summary>Damla yakalanınca çağrılır: doğru damla komboyu artırır, yanlış damla sıfırlar.</summary>
    public void RegisterDrop(bool match)
    {
        Combo = match ? Combo + 1 : 0;
        dropsCaught++;
        if (match) dropsMatched++;
        maxCombo = Mathf.Max(maxCombo, Combo);
        RefreshHud();
    }

    public void AddScore(int amount)
    {
        if (!IsPlaying) return;
        Score += amount;
        // Dersteki kural "skor < 0 ise oyun biter" idi; burada can kaybettirip skoru sıfırlıyoruz.
        if (Score < 0)
        {
            Score = 0;
            LoseLife("Skorun eksiye düştü!");
        }
        RefreshHud();
    }

    public void AddTime(float seconds)
    {
        if (!IsPlaying) return;
        TimeLeft += seconds;
        RefreshHud();
    }

    public void AddAmmo(int amount)
    {
        Ammo = Mathf.Clamp(Ammo + amount, 0, maxAmmo);
        RefreshHud();
    }

    public bool TryUseAmmo()
    {
        if (!IsPlaying || Ammo <= 0) return false;
        Ammo--;
        RefreshHud();
        return true;
    }

    public void LoseLife(string reason)
    {
        if (!IsPlaying) return;
        Lives--;
        Combo = 0;
        Sfx.Play(SfxType.Hurt);
        CameraFollow.Shake();
        RefreshHud();
        if (Lives <= 0) EndGame(false, reason);
    }

    public void Win() => EndGame(true, "Prizmaya ulaştın!");

    void EndGame(bool won, string reason)
    {
        if (!IsPlaying) return;
        State = won ? GameState.Won : GameState.GameOver;
        Time.timeScale = 0f;
        Sfx.Play(won ? SfxType.Win : SfxType.Lose);

        TrackHeight(); // prizmaya ışınlanma gibi tek karelik yükselişler de sayılsın
        if (maxHeight > GetBestHeight())
        {
            PlayerPrefs.SetFloat(BestHeightKey, maxHeight);
            PlayerPrefs.Save();
        }

        int timeBonus = won ? Mathf.CeilToInt(TimeLeft) * timeBonusPerSecond : 0;
        Score += timeBonus;

        bool newRecord = Score > GetHighScore();
        if (newRecord)
        {
            PlayerPrefs.SetInt(HighScoreKeyFor(DifficultySettings.Current), Score);
            PlayerPrefs.Save();
        }

        string summary = $"{reason}\n\nSkor: {Score}" +
                         (won ? $"\n(Süre bonusu: +{timeBonus})" : "") +
                         $"\nEn yüksek: {GetHighScore()}" +
                         (newRecord ? "\n<color=#FFD75A>YENİ REKOR!</color>" : "") +
                         "\n" + StatsLine();

        if (won)
        {
            winText.text = summary;
            winPanel.SetActive(true);
        }
        else
        {
            gameOverText.text = summary;
            gameOverPanel.SetActive(true);
        }
        RefreshHud();
    }

    // ---------------- Duraklatma ve sahne geçişleri (UI butonları çağırır) ----------------

    public void TogglePause()
    {
        if (State == GameState.Playing)
        {
            State = GameState.Paused;
            Time.timeScale = 0f;
            pausePanel.SetActive(true);
        }
        else if (State == GameState.Paused)
        {
            ResumeGame();
        }
    }

    public void ResumeGame()
    {
        if (State != GameState.Paused) return;
        State = GameState.Playing;
        Time.timeScale = 1f;
        pausePanel.SetActive(false);
    }

    public void RestartGame()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void LoadMainMenu()
    {
        SceneManager.LoadScene(0);
    }

    /// <summary>Oyun sonu panelindeki küçük istatistik satırı.</summary>
    string StatsLine()
    {
        string drops = dropsCaught == 0
            ? "Damla: 0"
            : $"Damla: {dropsMatched}/{dropsCaught} doğru (%{Mathf.RoundToInt(100f * dropsMatched / dropsCaught)})";
        int tower = Mathf.RoundToInt(100f * Mathf.Clamp01((maxHeight - startHeight) / Mathf.Max(1f, goalHeight - startHeight)));
        return $"<size=75%><color=#B8B8C8>{DifficultySettings.ToTurkish(DifficultySettings.Current)} • {drops} • En uzun kombo: {maxCombo} • Kule: %{tower}</color></size>";
    }

    void TrackHeight()
    {
        if (player == null) return;
        maxHeight = Mathf.Max(maxHeight, player.position.y);
        if (passedBestHeight || bestHeight <= startHeight + 1f || maxHeight < bestHeight) return;
        passedBestHeight = true;
        Sfx.Play(SfxType.Pickup);
        FloatingText.Spawn(player.position + Vector3.up * 0.5f, "Rekor yükseklik!", new Color(1f, 0.84f, 0.35f));
    }

    // ---------------- HUD ----------------

    /// <summary>Son 10 saniyede her saniye bir uyarı sesi çalar.</summary>
    void WarnLowTime()
    {
        int second = Mathf.CeilToInt(TimeLeft);
        if (second > 10 || second == lastWarningSecond) return;
        lastWarningSecond = second;
        Sfx.Play(SfxType.Tick);
    }

    void OnPlayerColorChanged(ColorType color)
    {
        if (colorText == null) return;
        colorText.text = $"Renk: {ColorPalette.ToTurkish(color)}";
        colorText.color = ColorPalette.ToColor(color);
    }

    void RefreshHud()
    {
        scoreText.text = ComboMultiplier > 1 ? $"Skor: {Score}  <color=#FFD75A>x{ComboMultiplier}</color>" : $"Skor: {Score}";
        timeText.text = $"Süre: {Mathf.CeilToInt(TimeLeft)}";
        timeText.color = TimeLeft <= 15f ? new Color(1f, 0.45f, 0.45f) : Color.white;
        livesText.text = $"Can: {Lives}";
        ammoText.text = $"Boya: {Ammo}/{maxAmmo}";
        heightText.text = $"Kule: %{Mathf.RoundToInt(Progress * 100f)}";
    }
}
