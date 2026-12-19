#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// PrizmaSmokeTest tarafından Play modunda sahneye eklenen test sürücüsü.
/// Editor klasöründeki MonoBehaviour'lar sahneye eklenemediği için burada duruyor.
/// #if UNITY_EDITOR sayesinde oyun build'ine girmez.
/// </summary>
public class SmokeTestRunner : MonoBehaviour
{
    public bool exitWhenDone;
    readonly List<string> failures = new List<string>();
    int passed;

    // Test coroutine'i istisna atarsa durur ve Finish hiç çağrılmaz: istisnayı yakalayıp testi hemen bitir
    void OnEnable() => Application.logMessageReceived += OnLog;
    void OnDisable() => Application.logMessageReceived -= OnLog;

    void OnLog(string message, string stackTrace, LogType type)
    {
        if (type != LogType.Exception) return;
        failures.Add("İstisna: " + message);
        StopAllCoroutines();
        Finish();
    }

    void Check(bool condition, string name, string detail = "")
    {
        if (condition) { passed++; Debug.Log($"[SMOKE] PASS  {name}"); }
        else { failures.Add(name); Debug.LogError($"[SMOKE] FAIL  {name} {detail}"); }
    }

    IEnumerator Start()
    {
        yield return null; // tüm Start'lar çalışsın
        GameManager gm = GameManager.Instance;
        PlayerColor pc = PlayerColor.Instance;
        Check(gm != null && pc != null, "Singletonlar hazır");
        DifficultySettings.Preset easy = DifficultySettings.For(Difficulty.Kolay), hard = DifficultySettings.For(Difficulty.Zor);
        Check(gm != null && gm.Lives == 3 && Mathf.Abs(gm.TimeLeft - 100f) < 1f
              && easy.timeMultiplier > 1f && easy.extraLives > 0 && easy.hazardMultiplier < 1f
              && hard.timeMultiplier < 1f && hard.extraLives < 0 && hard.hazardMultiplier > 1f,
              "Zorluk: Normal 100 sn / 3 can; Kolay daha uzun ve güvenli, Zor daha kısa ve tehlikeli", $"(can {gm?.Lives}, süre {gm?.TimeLeft:F0})");
        Check(GameManager.HighScoreKeyFor(Difficulty.Normal) == GameManager.HighScoreKey
              && new[] { Difficulty.Kolay, Difficulty.Normal, Difficulty.Zor }.Select(GameManager.HighScoreKeyFor).Distinct().Count() == 3,
              "Her zorluğun rekoru ayrı anahtarda saklanır");
        if (gm == null || pc == null) { Finish(); yield break; }

        Transform player = pc.transform;
        Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
        PlayerMovement move = player.GetComponent<PlayerMovement>();
        TowerGenerator tower = FindFirstObjectByType<TowerGenerator>();
        DropSpawner spawner = FindFirstObjectByType<DropSpawner>();
        spawner.enabled = false; // rastgele damlalar skor testlerini bozmasın

        Shot("01_baslangic");

        // --- Kule üretimi
        List<ColorPlatform> platforms = FindObjectsByType<ColorPlatform>(FindObjectsSortMode.None).OrderBy(p => p.transform.position.y).ToList();
        Check(platforms.Count >= 40, "Kule platformları üretildi", $"({platforms.Count})");
        Check(FindObjectsByType<Checkpoint>(FindObjectsSortMode.None).Length == 4, "4 kontrol noktası var");
        GoalPrism goal = FindFirstObjectByType<GoalPrism>();
        Check(goal != null, "Hedef prizma var");
        // Önceki koşudan rekor yükseklik kaldıysa çizgi çizilmiş olmalı (ilk koşuda anahtar yoktur)
        if (GameManager.GetBestHeight() > player.position.y + 1f)
            Check(GameObject.Find(RecordLine.ObjectName) != null, "Rekor yükseklik çizgisi çizilir");
        // Zıplama pedleri de basamaktır: boşluk hesabına katılır
        List<float> steps = platforms.Select(p => p.transform.position.y)
            .Concat(FindObjectsByType<BouncePad>(FindObjectsSortMode.None).Select(b => b.transform.position.y))
            .OrderBy(y => y).ToList();
        float maxGap = 0f;
        for (int i = 1; i < steps.Count; i++) maxGap = Mathf.Max(maxGap, steps[i] - steps[i - 1]);
        Check(maxGap <= 2.45f, "Platform boşlukları zıplama yüksekliğinin altında", $"(en büyük {maxGap:F2})");

        // --- Zemine iniş
        yield return new WaitForSeconds(1f);
        Check(move.IsGrounded && Mathf.Abs(player.position.y - 0.5f) < 0.2f, "Oyuncu zemine iniyor", $"(y={player.position.y:F2}, grounded={move.IsGrounded})");

        // --- Zıplama yüksekliği (Impulse 12, gravityScale 3 => ~2.45)
        float startY = player.position.y, peak = startY;
        rb.AddForce(Vector2.up * move.jumpForce, ForceMode2D.Impulse);
        for (float t = 0; t < 0.8f; t += Time.deltaTime) { peak = Mathf.Max(peak, player.position.y); yield return null; }
        Check(peak - startY > 2.2f && peak - startY < 2.7f, "Zıplama yüksekliği ~2.45", $"({peak - startY:F2})");
        yield return new WaitForSeconds(0.5f);

        // --- Renge göre katılık
        ColorPlatform colored = platforms.First(p => p.PlatformColor != ColorType.Notr && p.transform.position.y < 9f);
        float platY = colored.transform.position.y;
        ColorType other = (ColorType)(((int)colored.PlatformColor + 1) % 3);
        pc.SetColor(colored.PlatformColor);
        Teleport(rb, colored.transform.position + Vector3.up * 1.2f);
        yield return new WaitForSeconds(0.8f);
        Check(player.position.y > platY && move.IsGrounded, "Aynı renkteki platformda durur", $"(y={player.position.y:F2}, plat={platY:F2})");
        Shot("02_renkli_platform");
        pc.SetColor(other);
        yield return new WaitForSeconds(1.2f);
        Check(player.position.y < platY, "Farklı renkteki platformdan düşer", $"(y={player.position.y:F2}, plat={platY:F2})");

        // --- Renk değiştiren platform
        ColorType before = colored.PlatformColor;
        colored.SetCycling(0.3f);
        yield return new WaitForSeconds(0.45f);
        Check(colored.PlatformColor == (ColorType)(((int)before + 1) % 3), "Renk değiştiren platform sıradaki renge geçer", $"({before}->{colored.PlatformColor})");
        colored.SetCycling(0f);
        colored.SetColor(before); // sonraki damla testleri bu rengi "yanlış renk" olarak kullanır

        // --- Damla puanı
        int score0 = gm.Score, ammo0 = gm.Ammo;
        SpawnDropOnPlayer(spawner.objects.First(d => d.shapeType == ShapeType.Ucgen), pc.Current, player);
        yield return new WaitForSeconds(0.2f);
        Check(gm.Score == score0 + 6 && gm.Ammo == ammo0 + 1, "Rengi tutan üçgen: +6 puan, +1 boya", $"(skor {score0}->{gm.Score}, boya {ammo0}->{gm.Ammo})");
        Check(FindObjectsByType<PaintBurst>(FindObjectsSortMode.None).Length > 0
              && FindObjectsByType<FloatingText>(FindObjectsSortMode.None).Any(t => t.GetComponent<TMPro.TextMeshPro>().text == "+6"),
              "Damla toplanınca sıçrama ve +6 yazısı çıkar");
        Shot("02b_geri_bildirim");
        // Oyuncu zeminde (zemin üstü y = 0): fare nereyi gösterirse göstersin hiçbir nişan noktası zeminin içinde çizilmez
        SpriteRenderer[] aimDots = GameObject.Find("NisanOnizleme").GetComponentsInChildren<SpriteRenderer>();
        Check(aimDots.Length > 0 && aimDots.Where(d => d.enabled).All(d => d.transform.position.y > -0.1f),
              "Nişan noktaları topun çarpacağı yerde biter", $"(açık nokta {aimDots.Count(d => d.enabled)}/{aimDots.Length})");
        Check(System.Enum.GetValues(typeof(SfxType)).Cast<SfxType>().All(t => { var c = Sfx.GetClip(t); var d = new float[c.samples]; c.GetData(d, 0); return d.Max(Mathf.Abs) > 0.05f; }),
              "Tüm ses efektleri sentezlenir ve sessiz değildir");
        score0 = gm.Score;
        SpawnDropOnPlayer(spawner.objects.First(d => d.shapeType == ShapeType.Kare), colored.PlatformColor, player);
        yield return new WaitForSeconds(0.2f);
        Check(gm.Score == score0 - 2, "Rengi tutmayan kare: -2 puan", $"(skor {score0}->{gm.Score})");
        Check(gm.Combo == 0, "Yanlış damla komboyu sıfırlar", $"(kombo {gm.Combo})");

        // --- Kombo: 3 doğru daire x1 (+2'şer), 4. daire x2 (+4)
        score0 = gm.Score;
        for (int i = 0; i < 4; i++)
        {
            SpawnDropOnPlayer(spawner.objects.First(d => d.shapeType == ShapeType.Daire), pc.Current, player);
            yield return new WaitForSeconds(0.15f);
        }
        Check(gm.Combo == 4 && gm.ComboMultiplier == 2 && gm.Score == score0 + 10, "Kombo: 4. doğru damla x2 puan verir", $"(kombo {gm.Combo}, skor {score0}->{gm.Score})");

        // --- Gökkuşağı damlası: oyuncunun renginden farklı renkte olsa da doğru sayılır (üçgen 3 x 2 x kombo x2 = +12)
        score0 = gm.Score;
        PaintDrop rainbow = Instantiate(spawner.objects.First(d => d.shapeType == ShapeType.Ucgen), player.position, Quaternion.identity);
        rainbow.SetColor((ColorType)(((int)pc.Current + 1) % 3));
        rainbow.SetRainbow();
        yield return new WaitForSeconds(0.2f);
        Check(gm.Combo == 5 && gm.Score == score0 + 12, "Gökkuşağı damlası her renge uyar ve komboyu sürdürür", $"(kombo {gm.Combo}, skor {score0}->{gm.Score})");
        Check(Sfx.MusicPlaying, "Arka plan müziği çalıyor");

        // --- Skor eksiye düşerse can gider
        int lives0 = gm.Lives;
        gm.AddScore(-1000);
        Check(gm.Score == 0 && gm.Lives == lives0 - 1, "Eksi skor: skor 0, -1 can");

        // --- Boya topu platformu boyar
        ColorPlatform target = platforms.First(p => p.PlatformColor != ColorType.Notr && p.paintable && p != colored && p.transform.position.y < 14f);
        ColorType paint = (ColorType)(((int)target.PlatformColor + 1) % 3);
        foreach (SawEnemy s in FindObjectsByType<SawEnemy>(FindObjectsSortMode.None))
            if (Vector2.Distance(s.transform.position, target.transform.position) < 2f) Destroy(s.gameObject); // top önce testereye çarpmasın
        yield return null;
        PaintOrb orb = Instantiate(FindPlayerThrow(player).throwableObject, target.transform.position + Vector3.up * 0.9f, Quaternion.identity); // üst platform en az 1.35 yukarıda
        orb.Launch(paint, Vector2.down * 3f);
        yield return new WaitForSeconds(0.8f);
        Check(target.PlatformColor == paint, "Boya topu platformu boyar", $"({target.PlatformColor} beklenen {paint})");

        // --- Testereye çarpınca can gider ve yeniden doğar
        Teleport(rb, new Vector3(0f, 0.6f, 0f));
        yield return new WaitForSeconds(0.6f);
        lives0 = gm.Lives;
        // Testere oyuncunun üstüne doğar (PlayerMovement girdi yokken yatay hızı her fizik adımında sıfırlar)
        SawEnemy saw = Instantiate(tower.sawPrefab, player.position + Vector3.right * 0.6f, Quaternion.identity);
        saw.SetPatrol(0.01f, 0f);
        for (float t = 0; t < 1f && gm.Lives == lives0; t += Time.deltaTime) yield return null;
        Check(gm.Lives == lives0 - 1, "Testere teması: -1 can", $"({lives0}->{gm.Lives})");
        Check(Vector2.Distance(player.position, new Vector2(0f, 0.6f)) < 0.3f, "Testere sonrası kontrol noktasında yeniden doğar", $"({player.position})");
        Destroy(saw.gameObject);

        // --- Boya topu testereyi yok eder
        // Rastgele kulede topla testere arasına platform girmesin: test alanını temizle
        foreach (ColorPlatform p in FindObjectsByType<ColorPlatform>(FindObjectsSortMode.None))
            if (Mathf.Abs(p.transform.position.x - 5f) < 2.5f && p.transform.position.y < 4f) Destroy(p.gameObject);
        yield return null;
        SawEnemy saw2 = Instantiate(tower.sawPrefab, new Vector3(5f, 0.5f, 0f), Quaternion.identity);
        saw2.SetPatrol(0.01f, 0f); // devriye topun düşüşü sırasında testereyi kaydırmasın
        yield return new WaitForFixedUpdate();
        int score1 = gm.Score;
        PaintOrb orb2 = Instantiate(FindPlayerThrow(player).throwableObject, new Vector3(5f, 2.5f, 0f), Quaternion.identity);
        orb2.Launch(ColorType.Mavi, Vector2.down * 4f);
        yield return new WaitForSeconds(0.8f);
        Check(saw2 == null && gm.Score == score1 + 5, "Boya topu testereyi yok eder (+5)", $"(skor {score1}->{gm.Score})");

        // --- Zıplama pedi
        BouncePad pad = Instantiate(tower.bouncePadPrefab, new Vector3(-5f, 3f, 0f), Quaternion.identity);
        Teleport(rb, new Vector3(-5f, 4.5f, 0f));
        float maxVy = 0f;
        for (float t = 0; t < 1f; t += Time.deltaTime) { maxVy = Mathf.Max(maxVy, rb.linearVelocity.y); yield return null; }
        Check(maxVy > 15f, "Zıplama pedi yukarı fırlatır", $"(max vy {maxVy:F1})");
        Destroy(pad.gameObject);

        // --- Ekran sarma
        Camera cam = Camera.main;
        float half = cam.orthographicSize * cam.aspect;
        Teleport(rb, new Vector3(half + 0.3f, 0.6f, 0f));
        yield return new WaitForFixedUpdate();
        yield return new WaitForFixedUpdate();
        Check(player.position.x < 0f, "Ekran sarma: sağdan çıkan soldan girer", $"(x={player.position.x:F2})");

        // --- Duraklatma
        gm.TogglePause();
        Check(Time.timeScale == 0f && gm.pausePanel.activeSelf, "Esc duraklatır");
        yield return new WaitForSecondsRealtime(0.2f);
        gm.ResumeGame();
        Check(Time.timeScale == 1f && !gm.pausePanel.activeSelf, "Devam eder");

        // --- Kule ortası görüntüsü
        ColorPlatform mid = platforms[platforms.Count / 2];
        pc.SetColor(mid.PlatformColor == ColorType.Notr ? ColorType.Kirmizi : mid.PlatformColor);
        foreach (SawEnemy s in FindObjectsByType<SawEnemy>(FindObjectsSortMode.None))
            if (Mathf.Abs(s.transform.position.y - mid.transform.position.y) < 6f) Destroy(s.gameObject); // can 1'de: testere Game Over yapıp testi kesmesin
        Teleport(rb, mid.transform.position + Vector3.up * 1f);
        spawner.enabled = true;
        spawner.time = 0f;
        yield return new WaitForSecondsRealtime(2.5f); // Game Over timeScale=0 yapsa da bekleme biter
        spawner.enabled = false;
        Shot("03_kule_ortasi");

        // --- Nişan önizlemesi gerçek fizikle örtüşür (kulenin üstündeki boş gökyüzünde)
        PlayerThrow thrower = FindPlayerThrow(player);
        Vector2 origin = new Vector2(0f, goal.transform.position.y + 8f), aim = new Vector2(1f, 1f).normalized;
        PaintOrb probe = Instantiate(thrower.throwableObject, origin, Quaternion.identity);
        probe.Launch(pc.Current, aim * thrower.ThrowForce);
        const int physicsSteps = 15;
        for (int i = 0; i < physicsSteps; i++) yield return new WaitForFixedUpdate();
        Vector2 predicted = thrower.PredictPosition(origin, aim, physicsSteps * Time.fixedDeltaTime);
        float error = probe != null ? Vector2.Distance(probe.transform.position, predicted) : float.PositiveInfinity;
        Check(error < 0.2f, "Nişan önizlemesi topun gerçek yolunu öngörür", $"(hata {error:F3})");
        if (probe != null) Destroy(probe.gameObject);

        // --- Kazanma
        PlayerPrefs.DeleteKey(GameManager.HighScoreKey);
        float goalY = goal.transform.position.y; // prizma toplanınca yok edilir
        Teleport(rb, goal.transform.position);
        yield return new WaitForSecondsRealtime(0.5f);
        Check(gm.State == GameState.Won && gm.winPanel.activeSelf, "Prizmaya dokununca kazanır");
        Check(GameManager.GetHighScore() == gm.Score && gm.Score > 0, "En yüksek skor kaydedilir", $"({GameManager.GetHighScore()})");
        Check(gm.winText.text.Contains("Damla:") && gm.winText.text.Contains("En uzun kombo:"), "Oyun sonu istatistikleri gösterilir", $"({gm.winText.text.Replace('\n', ' ')})");
        Check(GameManager.GetBestHeight() >= goalY - 1f, "Rekor yükseklik kaydedilir", $"({GameManager.GetBestHeight():F1})");
        Shot("04_kazanma", true);

        Finish();
    }

    static PlayerThrow FindPlayerThrow(Transform player) => player.GetComponent<PlayerThrow>();

    static void Teleport(Rigidbody2D rb, Vector3 position)
    {
        rb.linearVelocity = Vector2.zero;
        rb.position = position;
        rb.transform.position = position;
    }

    static void SpawnDropOnPlayer(PaintDrop prefab, ColorType color, Transform player)
    {
        PaintDrop drop = Instantiate(prefab, player.position, Quaternion.identity);
        drop.SetColor(color);
    }

    void Shot(string name, bool includeUi = false)
    {
        Camera cam = Camera.main;
        Directory.CreateDirectory("Screenshots");
        var rt = new RenderTexture(1280, 720, 24);
        var canvases = includeUi ? FindObjectsByType<Canvas>(FindObjectsSortMode.None) : new Canvas[0];
        foreach (Canvas c in canvases) { c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = 1f; }
        Canvas.ForceUpdateCanvases();
        cam.targetTexture = rt;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
        tex.Apply();
        File.WriteAllBytes($"Screenshots/{name}.png", tex.EncodeToPNG());
        cam.targetTexture = null;
        RenderTexture.active = null;
        foreach (Canvas c in canvases) c.renderMode = RenderMode.ScreenSpaceOverlay;
        Destroy(rt);
        Destroy(tex);
        Debug.Log($"[SMOKE] Ekran görüntüsü: Screenshots/{name}.png");
    }

    void Finish()
    {
        int previous = SessionState.GetInt("PrizmaSmokeTest.PrevDifficulty", -1);
        if (previous >= 0) DifficultySettings.Current = (Difficulty)previous;

        string summary = $"[SMOKE] SONUC: {passed} gecti, {failures.Count} kaldi" +
                         (failures.Count > 0 ? " -> " + string.Join(", ", failures) : "");
        if (failures.Count > 0) Debug.LogError(summary); else Debug.Log(summary);
        if (exitWhenDone) EditorApplication.Exit(failures.Count == 0 ? 0 : 1);
        else EditorApplication.isPlaying = false;
    }
}
#endif
