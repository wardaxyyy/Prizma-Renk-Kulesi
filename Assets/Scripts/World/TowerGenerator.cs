using UnityEngine;

/// <summary>
/// Kuleyi her oyunda prosedürel olarak yeniden üretir: platformlar, zıplama pedleri, testereler,
/// zaman kristalleri, kontrol noktaları ve en tepede hedef prizma.
/// Erişilebilirlik kuralları: iki platform arası dikey boşluk zıplama yüksekliğinin (~2.4 birim)
/// altında, yatay adım koşu menzilinin altında tutulur. Kontrol noktası platformları her zaman nötrdür.
/// Testere görülme olasılığı oyuncu yükseldikçe artar.
/// </summary>
public class TowerGenerator : MonoBehaviour
{
    [Header("Prefablar")]
    public ColorPlatform platformPrefab;
    public BouncePad bouncePadPrefab;
    public SawEnemy sawPrefab;
    public TimeCrystal crystalPrefab;
    public Checkpoint checkpointPrefab;
    public GoalPrism goalPrefab;

    [Header("Yerleşim")]
    [Tooltip("0 = her oyunda farklı kule, başka bir sayı = hep aynı kule (test için)")]
    [SerializeField] int seed = 0;
    [SerializeField] int platformCount = 45;
    [SerializeField] float firstPlatformY = 1.2f;
    [SerializeField] Vector2 verticalGap = new Vector2(1.6f, 2.1f);
    [SerializeField] float maxHorizontalStep = 4f;
    [SerializeField] float edgePadding = 2f;
    [SerializeField] int checkpointEvery = 10;

    [Header("Olasılıklar")]
    [SerializeField, Range(0f, 1f)] float neutralChance = 0.15f;
    [SerializeField, Range(0f, 1f)] float bouncePadChance = 0.07f;
    [SerializeField, Range(0f, 1f)] float crystalChance = 0.18f;
    [Tooltip("Kule tepesindeki testere olasılığı (başta 0'dan başlar)")]
    [SerializeField, Range(0f, 1f)] float maxSawChance = 0.4f;
    [Tooltip("Kule tepesindeki renk değiştiren platform olasılığı (başta 0'dan başlar)")]
    [SerializeField, Range(0f, 1f)] float maxCyclingChance = 0.35f;
    [SerializeField] Vector2 cycleInterval = new Vector2(2.5f, 4f);

    const float PlatformHalfHeight = 0.25f; // platform sprite'ı 0.5 birim yüksek

    void Start()
    {
        Random.InitState(seed != 0 ? seed : System.Environment.TickCount);
        Generate();
    }

    void Generate()
    {
        Camera cam = Camera.main;
        float halfWidth = cam.orthographicSize * cam.aspect - edgePadding;
        float x = 0f;
        float y = firstPlatformY;
        float hazard = DifficultySettings.CurrentPreset.hazardMultiplier;

        for (int i = 0; i < platformCount; i++)
        {
            if (i > 0) y += Random.Range(verticalGap.x, verticalGap.y);
            x = Mathf.Clamp(x + Random.Range(-maxHorizontalStep, maxHorizontalStep), -halfWidth, halfWidth);

            float progress = i / (float)platformCount;
            Vector3 position = new Vector3(x, y, 0f);
            float top = y + PlatformHalfHeight;
            bool isCheckpoint = i > 0 && i % checkpointEvery == 0;

            if (isCheckpoint)
            {
                ColorPlatform safe = SpawnPlatform(position, ColorType.Notr);
                safe.paintable = false;
                Instantiate(checkpointPrefab, new Vector3(x, top + 0.5f, 0f), Quaternion.identity, transform);
                continue;
            }

            if (i > 2 && Random.value < bouncePadChance)
            {
                Instantiate(bouncePadPrefab, position, Quaternion.identity, transform);
                continue;
            }

            ColorType color = Random.value < neutralChance ? ColorType.Notr : ColorPalette.RandomPlayable();
            ColorPlatform platform = SpawnPlatform(position, color);
            // Renk değiştiren platform geçişi bozmaz: oyuncu rengini her an yenisine uydurabilir
            if (i > 8 && color != ColorType.Notr && Random.value < maxCyclingChance * hazard * progress)
                platform.SetCycling(Random.Range(cycleInterval.x, cycleInterval.y));

            if (i > 4 && Random.value < maxSawChance * hazard * progress)
            {
                SawEnemy saw = Instantiate(sawPrefab, new Vector3(x, top + 0.45f, 0f), Quaternion.identity, transform);
                saw.SetPatrol(1f, Random.Range(1f, 2f));
            }
            else if (Random.value < crystalChance)
            {
                Instantiate(crystalPrefab, new Vector3(x, top + 1f, 0f), Quaternion.identity, transform);
            }
        }

        // Tepe: geniş nötr platform ve hedef prizma
        y += verticalGap.y;
        ColorPlatform summit = SpawnPlatform(new Vector3(0f, y, 0f), ColorType.Notr);
        summit.paintable = false;
        summit.transform.localScale = new Vector3(2f, 1f, 1f);
        Vector3 goalPosition = new Vector3(0f, y + PlatformHalfHeight + 1.2f, 0f);
        Instantiate(goalPrefab, goalPosition, Quaternion.identity, transform);

        GameManager.Instance.SetGoalHeight(goalPosition.y);
    }

    ColorPlatform SpawnPlatform(Vector3 position, ColorType color)
    {
        ColorPlatform platform = Instantiate(platformPrefab, position, Quaternion.identity, transform);
        platform.SetColor(color);
        return platform;
    }
}
