# Ders Mekanikleri ve Projedeki Karşılıkları

Bu belge, BM410 ders reposunda (Hafta 1-12) işlenen her mekaniğin bu projede **nerede** ve **nasıl** kullanıldığını
listeler. Dersteki örnekten **neyin farklı yapıldığını ve nedenini** de açıklar. Belgenin sonunda sunumda
sorulabilecek sorular ve kısa cevaplar var.

---

## 1. C# temelleri (Hafta 1-3)

| Konu | Projede |
|---|---|
| `enum` | `ColorType` (Kirmizi, Yesil, Mavi, Notr), `ShapeType` (Daire=1, Kare=2, Üçgen=3), `GameState` |
| enum ↔ int dönüşümü | `(int)shapeType * multiplier` (PaintDrop), `(ColorType)next` (PlayerColor.Cycle) |
| `static` sınıf / metot | `ColorPalette.ToColor`, `ColorPalette.RandomPlayable`, `GameManager.GetHighScore` |
| Property (`get; private set;`) | `GameManager.Score/Lives/Ammo/TimeLeft`, `PlayerColor.Current`, `PaintDrop.DropColor` |
| Expression-bodied üye (`=>`) | `GameManager.IsPlaying`, `GameManager.Progress` |
| `interface` | `IPaintable` → `ColorPlatform` ve `SawEnemy` uygular |
| `abstract class` / `override` | `Collectible` → `PaintDrop`, `TimeCrystal`, `Checkpoint`, `GoalPrism` |
| `virtual` property | `Collectible.DestroyOnCollect`, `Checkpoint` bunu `false` ile ezer |
| `event` / `Action<T>` | `PlayerColor.ColorChanged` |
| `switch` | `ColorPalette.ToColor` / `ToTurkish` |
| `const` | `GameManager.HighScoreKey`, `ColorPalette.PlayableColorCount` |

## 2. MonoBehaviour yaşam döngüsü (Hafta 4: `Ornek1`, `Sinav1`)

| Metot | Ne zaman çalışır | Projede ne için kullanıldı |
|---|---|---|
| `Awake` | Nesne oluşunca, ilk iş olarak | `GetComponent` ile referans alma; `GameManager.Instance` ve `PlayerColor.Instance` atama |
| `OnEnable` / `OnDisable` | Nesne açılınca / kapanınca | Event aboneliği (`ColorPlatform`, `GameManager`). Yok edilen nesne event'te asılı kalmaz. |
| `Start` | İlk `Update`'ten önce, bir kez | Kurulum: `TowerGenerator.Generate`, `PlayerColor.SetColor(startColor)`, panelleri kapatma |
| `Update` | Her karede | Girdi okuma, sayaçlar (`DropSpawner.time`, `GameManager.TimeLeft`), görsel döndürme |
| `FixedUpdate` | Sabit fizik adımında (varsayılan 0,02 sn) | Rigidbody işlemleri: `linearVelocity`, `AddForce`, `MovePosition`, ekran sarma |
| `LateUpdate` | Tüm `Update`'lerden sonra | `CameraFollow` (oyuncu hareket ettikten sonra kamera), `Starfield` parallax |
| `OnDestroy` | Nesne yok edilirken | Singleton referansını temizleme |
| `OnDrawGizmosSelected` | Sahne görünümünde | Ayak (ground check) dairesini çizme |

**`Awake` ile `Start` farkı neden önemli?** `TowerGenerator.Start` içinde `GameManager.Instance` kullanılıyor.
Bütün `Awake`'ler bütün `Start`'lardan önce çalışır. Bu yüzden `Instance` o anda kesinlikle atanmış olur.

**Script çalışma sırası:** `Starfield` sınıfında `[DefaultExecutionOrder(100)]` var. Böylece `LateUpdate` metodu
`CameraFollow`'dan sonra çalışır ve yıldızlar titremez.

## 3. Inspector ve bileşenler (Hafta 4)

| Dersteki | Projede |
|---|---|
| `[SerializeField] int speed` | Ayar değerleri private + `[SerializeField]` (örn. `GameManager.startTime`) |
| `[HideInInspector] public` | Gerek kalmadı: dışarıdan okunacak değerler `public get; private set;` property |
| `[field: SerializeField]` | – |
| `GetComponent<T>()` | Her script `Awake` içinde |
| `AddComponent<T>()` | `Starfield` (çalışma anında `SpriteRenderer`), `PrizmaSceneBuilder` (editörde) |
| `GameObject.Find` | Bilerek kullanılmadı: yavaştır ve isim değişince kırılır. Referanslar Inspector'dan bağlanıyor. |
| Ek olarak | `[Header]`, `[Tooltip]`, `[Range]`, `[RequireComponent]`, `[DefaultExecutionOrder]` |

## 4. Girdi (Hafta 5: `PlayerMovement` yorum satırları)

| API | Projede |
|---|---|
| `Input.GetAxisRaw("Horizontal")` | `PlayerMovement.Update`. Dersteki platformer `GetAxis` kullanıyordu; `GetAxisRaw` yumuşatma yapmadığı için tuş bırakılınca karakter hemen durur. |
| `Input.GetKeyDown(KeyCode.X)` | Renk değiştirme (Q/E/1/2/3), zıplama (W/↑), duraklatma (Esc) |
| `Input.GetButtonDown("Jump")` | Space ile zıplama (Input Manager'daki "Jump" ekseni) |
| `Input.GetMouseButtonDown(0)` | `PlayerThrow`: sol tık ile fırlatma |
| `Input.mousePosition` + `Camera.ScreenToWorldPoint` | Fırlatma yönünü bulma |

**Girdi neden Update'te, fizik neden FixedUpdate'te?** `GetKeyDown` yalnızca basılan karede `true` döner.
`FixedUpdate` her karede çalışmayabilir; bu yüzden `GetKeyDown` orada okunursa basışlar kaçabilir. Projede basış
zamanı `Update` içinde kaydediliyor (`lastJumpPressTime`) ve `FixedUpdate` içinde kullanılıyor. Bu yöntemin bir
faydası daha var: yere inmeden hemen önce basılan zıplama da çalışır (**jump buffer**).

## 5. Çarpışma ve trigger (Hafta 5-7: `CollisionTest`, `Sinav3`)

| Olay | Projede | Neden collision / neden trigger |
|---|---|---|
| `OnCollisionEnter2D` | `PlayerContact` (testere), `BouncePad` | Fiziksel temas gerekiyor: testere katı, ped oyuncuyu taşır |
| `OnTriggerEnter2D` | `Collectible` (damla, kristal, bayrak, prizma), `PaintOrb` | Nesneler oyuncuyu itmemeli, içinden geçilerek alınmalı |
| `CompareTag("Enemy"/"Player")` | `PlayerContact`, `BouncePad`, `Collectible`, `PaintOrb` | `tag == "..."` karşılaştırmasından hızlıdır ve bellek ayırmaz |
| `TryGetComponent(out T)` | `PaintOrb` (`IPaintable`), `PlayerMovement` (`ColorPlatform`) | Dersteki `ShapeScoreControl` örneğiyle aynı. Arayüzle de çalışır. |

**Hangi Rigidbody türü nerede?**
- **Dynamic:** oyuncu, boya topu. Yerçekimi ve kuvvetlerden etkilenir.
- **Kinematic:** testere (`MovePosition` ile sürülür), boya damlası (sabit `linearVelocity`). Fizik onları itemez,
  ama dinamik oyuncuyla çarpışma ve trigger olayları üretirler.
- **Rigidbody yok (static collider):** platformlar, kristal, bayrak, zemin.

## 6. Spawner (Hafta 5-7: `Spawner`)

Dersteki örnek: `time -= Time.deltaTime`; süre bitince rastgele prefab, rastgele konum ve rastgele renkle
`Instantiate` edilir, sonra süre `Random.Range` ile yeniden kurulur.

`DropSpawner` aynı yapıyı kullanır. Farklar:
- Konum sabit aralık (`-2.5..2.5`) yerine **kameraya göre** hesaplanır:
  `cam.orthographicSize * cam.aspect` ekranın yarı genişliğidir.
- Renk `SpriteRenderer.color` yerine `ColorType` olarak atanır (`drop.SetColor`). Mantık enum ile yürür.
- Zorluk: `Mathf.Lerp` ile oyuncu yükseldikçe aralık kısalır ve düşüş hızı artar.

`TowerGenerator` de bir spawner'dır, ama zamana göre değil oyun başında, kurallarla üretir (bkz. TASARIM.md).

## 7. Renk ve şekil skoru (Hafta 6-7: `ShapeScoreControl`)

Dersteki: `scoreValue = (int)shapeType * GetScoreFromColor(color)`, `Start` içinde **bir kez** hesaplanır.

Projede (`PaintDrop.GetScoreFor`): `(int)shapeType * (oyuncuRengi == damlaRengi ? 2 : -1)`.
Puan, damla **yakalandığı anda** oyuncunun o anki rengine göre hesaplanır. Aynı damla, oyuncunun hangi renkte
olduğuna göre +6 ya da −3 değerinde olabilir. Oyunun ana karar anı bu formülden çıkar.

## 8. Ekran sarma (Hafta 7: `PlayerMirror`)

Dersteki: sınır sabit `±2.81`, `rb2D.position` ile karşı kenara ışınlama.
Projede (`PlayerWrap`): aynı yöntem `FixedUpdate` içinde uygulanıyor. Sınır `cam.orthographicSize * cam.aspect`
ile hesaplanır; her ekran oranında doğru çalışır.

## 9. Singleton, UI, PlayerPrefs, timeScale (Hafta 9: `PlayerScoreControl`, `SubPlayerScore`)

| Dersteki | Projede (`GameManager`) |
|---|---|
| `public static PlayerScoreControl Instance { get; private set; }` + `Awake` içinde çift kopya kontrolü | Aynı desen. `OnDestroy` içinde `Instance = null` de yapılır. |
| `SubPlayerScore` → `PlayerScoreControl.Instance.AddScore(...)` | `PaintDrop`, `SawEnemy`, `Checkpoint`, `TimeCrystal` → `GameManager.Instance.AddScore/AddTime/...` |
| `TMP_Text scoreText`, `timeText` | Skor, süre, can, boya, renk, kule yüzdesi |
| `time -= Time.deltaTime`, 0 olunca panel + `Time.timeScale = 0` | Aynı. Ek olarak `Esc` ile duraklatma; kazanma ve kaybetme panelleri ayrı. |
| `PlayerPrefs.SetInt("skor", ...)` | `PlayerPrefs` ile **en yüksek skor** (`"EnYuksekSkor"`). Menüde gösterilir, sıfırlanabilir. |
| `Awake` içinde `Time.timeScale = 1f` | Aynı. Duraklatılmış oyundan yeniden başlatınca oyun donuk kalmaz. |

## 10. Sahne yönetimi ve butonlar (Hafta 9: `LevelManager`, `ButonClicked`)

- `SceneManager.LoadScene(1)` → `MenuManager.PlayGame`
- `SceneManager.LoadScene(0)` → `GameManager.LoadMainMenu`
- `Application.Quit()` → `MenuManager.QuitGame` (editörde `EditorApplication.isPlaying = false`)
- Yeniden başlatma: `SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex)`
- Butonların `OnClick` bağlantıları Inspector'da görünür. Kurulum aracı bunları
  `UnityEventTools.AddPersistentListener` ile ekler; derste elle sürüklenip bırakılan bağlantının aynısıdır.

## 11. Platformer hareketi (Hafta 10-12: `PlayerMovement`)

| Dersteki | Projede | Fark / neden |
|---|---|---|
| `linearVelocity = new Vector2(moveX * moveSpeed, linearVelocity.y)` | Aynı | – |
| `AddForce(new Vector2(0, jumpSpeed))` (Force modu) | `AddForce(Vector2.up * jumpForce, ForceMode2D.Impulse)` | **Force** kuvveti zamana yayar; tek bir FixedUpdate'te uygulanınca etkisi `F × 0,02` olur ve FixedUpdate süresine bağlıdır. **Impulse** hızı anında `F / kütle` kadar değiştirir. Zıplama yüksekliği hesaplanabilir olur (bkz. TASARIM.md). |
| `Physics2D.OverlapCircle(foot, radius, groundMask)` | `OverlapCircle(foot, radius, ContactFilter2D, List<Collider2D>)` | Ayağın altındaki **tüm** collider'lar alınır. Oyuncunun içinden geçebildiği renkli platform zemin sayılmaz. Liste tekrar kullanılır, her karede bellek ayrılmaz. |
| `LayerMask groundMask` | Aynı (`Ground` katmanı) | – |
| `nextJumpTime` + `Time.timeSinceLevelLoad` | Aynı (`jumpFreq`) | Ek olarak **coyote time**: platformdan düştükten sonraki 0,1 sn içinde de zıplanabilir. |
| `FlipFace()` → `localScale.x *= -1` | Aynı | Animasyonlar alt nesne `Body` üzerinde çalışır; yön çevirme kökte yapıldığı için ikisi çakışmaz. |
| `Animator.SetFloat("playerSpeed")`, `SetBool("isGrounded")` | Aynı parametre adları | Idle ↔ Run (`playerSpeed > 0.1`), Any State → Jump (`!isGrounded`), Jump → Idle (`isGrounded`) |

## 12. Fizik materyali ve Tilemap (Hafta 11-12)

- `ZeroFric.physicsMaterial2D` karşılığı **`Kaygan.physicsMaterial2D`** (friction 0): oyuncunun capsule
  collider'ında. Sürtünme olsaydı, havadayken platform kenarına doğru yürüyen oyuncu kenara yapışıp asılı kalırdı.
- Zıplama pedinde `bounciness` yerine kod kullanıldı (`BouncePad`). Bounciness'ta sıçrama yüksekliği düşüş hızına
  bağlıdır; pedin her seferinde aynı yüksekliğe fırlatması isteniyordu.
- Zemin bir **Tilemap**: `Grid` → `Tilemap` + `TilemapRenderer` + `TilemapCollider2D`, `Ground` katmanında.
- Platformlar **`PlatformEffector2D`** (tek yönlü) kullanır: altından geçilir, üstüne basılır.

## 13. Düşman, yeniden doğma ve fırlatma (Hafta 12: `PlayerContact`, `PlayerThrow`)

- Dersteki `PlayerContact`: `Enemy` etiketine çarpınca hız sıfırlanır, oyuncu `spawnPoint`'e taşınır.
  Projede aynı mantık var. Fark: doğma noktası `Checkpoint` ile güncellenir, can düşer, 1,2 sn dokunulmazlık
  verilir (sprite yanıp söner).
- Dersteki `PlayerThrow`: sol tıkta `barrel` konumunda `Instantiate`. Projede aynı yapı var. Ek olarak:
  fare yönü hesaplanır, `AddForce(Impulse)` ile fırlatılır, mermi sınırlıdır ve atışlar arasında bekleme vardır.
  Top, `IPaintable` sayesinde platformu boyar veya testereyi yok eder.
- Dersteki `Saw` animasyonla hareket ediyordu. Projede `SawEnemy` kinematic gövdeyle `MovePosition` +
  `Mathf.PingPong` kullanır. Böylece konum kodla ayarlanabilir ve `TowerGenerator` her testereye farklı hız verebilir.

## 14. Geri bildirim: ses, müzik, parçacık, puan yazısı, kamera sarsıntısı, kombo (ders dışı ek)

- **`Sfx`** static sınıftır (MonoBehaviour değil). İlk çağrıda `DontDestroyOnLoad` bir `AudioSource` oluşturur ve
  `PlayOneShot` ile çalar. Sesler dosyadan gelmez: `AudioClip.Create` + `SetData` ile 44,1 kHz örnek dizisi
  doldurulur. Kare dalga `Mathf.Sign(Mathf.Sin(2πft))`, sönüm zarfı ise `(1 - t / süre)` çarpanıdır. Üretilen klip
  `Dictionary` içinde önbelleğe alınır.
- **`PaintBurst`**: `Spawn` her parçacık için bir `SpriteRenderer` oluşturur. `Update` içinde hıza
  `Physics2D.gravity * Time.deltaTime` eklenir (Euler integrasyonu), alfa ömre göre azalır, ömür bitince `Destroy`.
- **`FloatingText`**: dünya uzayında `TextMeshPro` (UI değil, `TMP_Text`'in 3B sürümü). Yükselir ve solar.
- **Kamera sarsıntısı**: `CameraFollow.Shake` yatay konuma rastgele ofset ekler. Ofset kalan süreyle orantılı küçülür.
  `Time.unscaledTime` kullanılır; oyun bitip `timeScale = 0` olsa da sarsıntı söner.
- **Müzik**: `Sfx.StartMusic` 8 saniyelik döngüyü bir kez sentezler ve `loop = true` bir `AudioSource`'ta çalar.
  Kaynak `DontDestroyOnLoad` nesnede olduğu için menüden oyuna geçince müzik kesilmez. `M` tuşu
  `AudioListener.volume` değerini 0/1 yapar, tercih `PlayerPrefs`'te (`SesKapali`) saklanır.
- **Kombo**: `GameManager.RegisterDrop(bool)` doğru damlada `Combo`'yu artırır, yanlışta sıfırlar.
  `ComboMultiplier = 1 + Min(2, (Combo - 1) / 3)`: tam sayı bölme sayesinde 1-3 → x1, 4-6 → x2, 7+ → x3.
  Çarpan yalnızca kazanca uygulanır; ceza her zaman şekil puanı kadardır.

## 15. Renk değiştiren platform ve gökkuşağı damlası (ders dışı ek)

- **`ColorPlatform.SetCycling(aralık)`**: `Update` içinde geri sayım (`Time.deltaTime`) biter, platform
  `(renk + 1) % 3` ile sıradaki renge geçer. `SetColor` mevcut `Refresh` yolunu kullanır; `IgnoreCollision` ve
  saydamlık oyuncunun rengine göre hemen güncellenir. Son 0,6 saniyede alfa `Mathf.Repeat(Time.time * 8, 1)` ile
  yanıp söner.
- `TowerGenerator` renk değiştiren platform olasılığını `maxCyclingChance * ilerleme` ile artırır. Kule geçilebilir
  kalır: oyuncu rengini her an değiştirebilir, dikey boşluklar değişmez.
- **Gökkuşağı damlası**: `PaintDrop.IsRainbow` doğruysa `Matches()` her renk için `true` döner. Puan formülü
  (`(int)ShapeType × çarpan`) aynı kalır. Görüntü `Color.HSVToRGB(Mathf.Repeat(Time.time * 0.8, 1), ...)` ile renk
  çarkında döner.

## 16. Oyun sonu istatistikleri ve rekor çizgisi (ders dışı ek)

- `GameManager.RegisterDrop` yakalanan ve doğru damla sayısını, en uzun komboyu tutar. `EndGame` özete
  `<size=75%>` zengin metinle tek satırlık istatistik ekler: doğru damla oranı, en uzun kombo, kule yüzdesi.
- Oyuncunun ulaştığı en yüksek `y` her karede izlenir. Oyun bitince öncekinden yüksekse
  `PlayerPrefs.SetFloat("EnYuksekKule")` ile saklanır (skor için `SetInt` kullanılıyordu, aynı API).
- Sonraki oyunda `RecordLine.Spawn` o yüksekliğe ekran genişliğinde altın bir çizgi ve dünya uzayında
  `TextMeshPro` "REKOR" etiketi çizer. Oyuncu çizgiyi geçince ses ve "Rekor yükseklik!" yazısı çıkar (bir kez).

## 17. Zorluk ayarı (ders dışı ek)

- `DifficultySettings` static sınıfı seçimi `PlayerPrefs` (`Zorluk`) içinde `int` olarak tutar. Her zorluk bir
  `Preset` struct'ıdır: süre çarpanı, ek can, tehlike çarpanı.
- `GameManager.Awake` süre ve canı, `TowerGenerator` testere ve renk değiştiren platform olasılığını bu
  değerlerle hesaplar. Ana menüdeki buton `MenuManager.CycleDifficulty` ile Kolay → Normal → Zor arasında döner.
- Menü butonu `PrizmaSceneBuilder` ile kurulur; `PrizmaCI.BuildMenu` yalnızca menü sahnesini yeniden üretir.

## 18. Nişan önizlemesi ve zorluğa göre rekor (ders dışı ek)

- `PlayerThrow.PredictPosition` eğik atış formülünü uygular: `v0 = yön × throwForce / kütle` (Impulse hızı tek
  seferde değiştirir), `g = Physics2D.gravity × gravityScale`. Her karede 10 nokta `t = 0,06 · i` anlarındaki
  konumlara taşınır. Ardışık noktalar arasında `Physics2D.Linecast` (trigger'lar hariç) atılır; ilk katı
  collider'dan sonraki noktalar gizlenir, yani yol topun patlayacağı yerde biter.
- Rekor anahtarı zorluğa göre değişir: Normal için eski `EnYuksekSkor`, diğerleri için `EnYuksekSkor_Kolay` /
  `EnYuksekSkor_Zor`. Böylece önceki sürümde yapılan rekor kaybolmaz.

---

## Sunumda gelebilecek sorular

**S: Oyunun özgün tarafı ne?**
C: Oyuncunun rengi hem hangi platformlara basabileceğini hem de hangi damladan puan kazanacağını belirler. İki hedef
çoğu zaman farklı renk ister; oyuncu sürekli bu kararı verir. Boya topuyla platformun rengini değiştirip yol
açmak da mümkün. Kule her oyunda yeniden üretilir ve tüm görseller koddan çizilir.

**S: Platformlar renge göre nasıl geçilebilir oluyor?**
C: `ColorPlatform.Refresh` içinde `Physics2D.IgnoreCollision(oyuncuCollider, platformCollider, !solid)`. Bu çağrı
yalnızca o **iki collider arasındaki** çarpışmayı kapatır; damlalar ve boya topu platformu görmeye devam eder.
Platform yarı saydam yapılır (`color.a = 0.25`).

**S: Oyuncu rengini değiştirince platformlar nasıl haberdar oluyor?**
C: `PlayerColor`, static `ColorChanged` event'ini yayınlar. Her platform `OnEnable` içinde abone olur, `OnDisable`
içinde aboneliği bırakır. Abonelik bırakılmasaydı yok edilen platformlar event listesinde kalır ve
`MissingReferenceException` hatası oluşurdu.

**S: Ground check renkli platformda neden ayrıca kontrol ediliyor?**
C: `IgnoreCollision` yalnızca fiziksel teması kapatır. `OverlapCircle` sorgusu hâlâ o collider'ı bulur.
Kontrol olmasaydı oyuncu, içinden düştüğü platformun üstündeymiş gibi zıplayabilirdi.

**S: Update ile FixedUpdate farkı?**
C: Update kare hızına bağlıdır, FixedUpdate sabit aralıkla (0,02 sn) çalışır. Rigidbody'ye dokunan kod
FixedUpdate'te, girdi okuma Update'te olmalıdır.

**S: Neden LateUpdate'te kamera?**
C: Oyuncu Update ve FixedUpdate'te hareket eder. Kamera bu hareket bittikten sonra konumlanırsa görüntü titremez.

**S: Collision ile trigger farkı?**
C: Collision fiziksel tepki üretir (itme, durma). Trigger yalnızca bildirim üretir, nesneler iç içe geçebilir.
Toplanabilirler trigger'dır; testere ve zıplama pedi collision'dır.

**S: Singleton nedir, neden kullandınız?**
C: Sahnede tek örneği olan ve her yerden `GameManager.Instance` ile erişilen sınıftır. Skoru değiştiren çok sayıda
nesne var (damla, testere, bayrak, kristal); hepsine Inspector'dan referans vermek yerine tek erişim noktası
kullanılıyor. `Awake` içinde ikinci kopya yok edilir.

**S: Time.timeScale = 0 yapınca neler durur?**
C: `Time.deltaTime` 0 olur ve `FixedUpdate` çalışmaz; fizik ve sayaçlar durur. `Update` çalışmaya devam eder.
Bu yüzden `Esc` duraklatmayı kapatabilir. UI butonları ölçeklenmemiş zaman kullandığı için tıklanabilir kalır.

**S: Kule her seferinde geçilebilir mi?**
C: Evet. Zıplama yüksekliği `v² / (2g)` = 12² / (2 × 9,81 × 3) ≈ **2,45** birimdir. Platformlar arası dikey boşluk
en fazla **2,1** birim. Oyuncu rengini her an değiştirebildiği için her renkli platform ulaşılabilirdir. Kontrol
noktası platformları nötrdür ve boyanamaz.

**S: Neden Force değil Impulse?**
C: Impulse hızı anında `kuvvet / kütle` kadar değiştirir: 12 birim impulse = 12 birim/sn kalkış hızı. Force modunda
aynı etki için kuvvetin `1 / fixedDeltaTime` ile çarpılması gerekir ve sonuç fizik adım süresine bağlı kalır.

**S: Abstract sınıf ile interface'i nerede, neden kullandınız?**
C: `Collectible` abstract sınıftır, çünkü alt sınıflar **ortak kod** paylaşır (trigger, etiket, çift toplama
kontrolü). `IPaintable` bir arayüzdür, çünkü platform ve testerenin ortak kodu yoktur; yalnızca "boyanabilir"
olmaları ortaktır.

**S: Sahneler nasıl oluşturuldu?**
C: `Prizma → Oyunu Kur` editör aracı (`PrizmaSceneBuilder`) sahneleri, prefabları, Animator'ı, tag ve katmanı
koddan kurar. Sonuç normal Unity asset'idir; Inspector'dan düzenlenebilir. Avantajı: kurulum tekrarlanabilir ve
elle yapılan bağlantı hataları oluşmaz.

**S: Ses dosyası olmadan sesler nereden geliyor?**
C: `Sfx` her efekti koddan sentezler: örnek dizisi `float[]` içinde hesaplanır ve `AudioClip.Create` +
`SetData` ile klibe yazılır. Frekans kayan seslerde faz biriktirilir (`phase += f / örnekleme hızı`).
Böylece frekans değişirken dalga kopmaz ve tık sesi oluşmaz.

**S: Renk değiştiren platform kuleyi geçilmez yapabilir mi?**
C: Hayır. Platform yalnızca rengini değiştirir, konumu ve boşluklar aynı kalır. Oyuncu Q/E veya 1-2-3 ile
rengini anında uydurabilir. Değişimden 0,6 saniye önce yanıp sönme uyarısı verilir. Platformlar ilk 9
basamakta hiç çıkmaz; olasılık yükseklikle artar.

**S: Nişan noktaları gerçek yolla neden birebir aynı değil?**
C: Formül sürekli zamanlıdır, Unity fiziği ise 0,02 sn'lik adımlarla (yarı örtük Euler) ilerler. 15 adımda fark
`½·g·Δt²·N` ≈ 3-4 cm'dir. Duman testi bu farkın 0,2 birimin altında kaldığını doğrular.

**S: Kombo neden yalnızca kazancı katlıyor?**
C: Ceza da katlansaydı uzun bir komboyu bozan tek hata, kombonun kazandırdığından fazlasını götürebilirdi.
Oyuncu risk almaktan kaçınırdı. Kombo, "rengini doğru seç" kararını ödüllendirmek için var.

**S: Parçacıklar için neden ParticleSystem kullanmadınız?**
C: Projede ParticleSystem modülü yok. Sıçrama için 8-16 kare yeterli. Her parçacık kendi hızını tutar, yerçekimi
`Update` içinde elle uygulanır. Bu da dersteki `Time.deltaTime` ile kare hızından bağımsız hareketin bir örneği.

**S: PlayerPrefs nerede saklanır?**
C: Windows'ta kayıt defterinde (`HKCU\Software\<Şirket>\<Ürün>`). Küçük ayar ve skor verisi içindir; şifrelenmez.
