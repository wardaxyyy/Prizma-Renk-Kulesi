# PRİZMA: Renk Kulesi

> BM410 Oyun Programlama dersi dönem projesi. Unity 6 ile geliştirilmiş 2D, renk tabanlı dikey platform oyunu.

Oyuncu, rengini istediği an değiştirebilen küçük bir prizma yaratığıdır. Kulenin tepesindeki **gökkuşağı prizmasına**
süre bitmeden ulaşmalıdır. Kuledeki platformlar kırmızı, yeşil ya da mavidir. Oyuncu yalnızca **kendi rengindeki**
(ve beyaz) platformlara basabilir; diğerlerinin içinden düşer. Bu sırada gökten renkli boya damlaları yağar. Rengini
tutan damlayı yakalamak puan ve boya mermisi kazandırır, tutmayanı yakalamak puan kaybettirir. Yani oyuncu her an
şunu seçer: *"Basacağım platformun rengine mi geçeyim, yakalayacağım damlanın rengine mi?"*

Mermiler fareyle fırlatılan **boya toplarıdır**. Bir boya topu, çarptığı platformu oyuncunun rengine boyar ve yol
açar. Testereye çarparsa testereyi yok eder.

---

## İçindekiler
- [Özgün yönler](#özgün-yönler)
- [Kontroller](#kontroller)
- [Kurallar ve puanlama](#kurallar-ve-puanlama)
- [Kurulum ve çalıştırma](#kurulum-ve-çalıştırma)
- [Proje yapısı](#proje-yapısı)
- [Mimari](#mimari)
- [Ders mekaniklerinin projedeki karşılığı](#ders-mekaniklerinin-projedeki-karşılığı)
- [Görseller](#görseller)
- [Sorun giderme](#sorun-giderme)
- [Geliştirme süreci](#geliştirme-süreci)

## Özgün yönler

| Fikir | Nasıl çalışır |
|---|---|
| **Renge göre katılaşan platformlar** | Platform, oyuncunun rengi kendi rengini tutmuyorsa `Physics2D.IgnoreCollision` ile oyuncu için "hayalet" olur ve yarı saydam görünür. Renk değiştiği an bütün kule yeniden hesaplanır. |
| **Platformla damla arasında seçim** | Damla puanı yakalandığı anda, oyuncunun **o anki** rengine göre hesaplanır. Platform için seçilen renk, damla için yanlış renk olabilir. |
| **Renk değiştiren platformlar** | Kulenin üst kısmında bazı platformlar 2,5-4 sn'de bir sıradaki renge geçer. Geçişten 0,6 sn önce yanıp söner; oyuncu kendi rengini zamanında uydurmazsa platform altından kaybolur. Olasılık yükseklikle artar. |
| **Gökkuşağı damlası** | %6 olasılıkla düşen, rengi sürekli değişen damla. Oyuncunun her rengine uyar: puan, boya ve kombo "doğru damla" gibi işler. |
| **Nişan önizlemesi** | Fare yönünde, topun düşeceği yol oyuncunun renginde solan noktalarla çizilir ve topun ilk çarpacağı yerde biter. Konumlar eğik atış formülü `p(t) = p0 + v0·t + ½·g·t²` ile hesaplanır; duman testi formülü gerçek fizik simülasyonuyla karşılaştırır. |
| **Rekor çizgisi** | Kulede önceki oyunlarda ulaşılan en yüksek nokta yarı saydam altın bir çizgiyle gösterilir. Geçince "Rekor yükseklik!" yazısı çıkar. |
| **Dünyayı boyamak** | Boya topu `IPaintable` arayüzüyle çalışır. Platform yeniden boyanır (kendi yolunu açarsın), testere yok olur. |
| **Her oyunda yeni kule** | `TowerGenerator` kuleyi her oyunda prosedürel olarak üretir ve kuleyi geçilebilir tutan kurallar uygular. |
| **Kodla sentezlenen ses** | Projede ses dosyası yok. `Sfx` 12 efekti (zıplama, renk, doğru/yanlış damla, atış, sıçrama, hasar, süre uyarısı, kazanma...) ve Am-F-C-G arpejli arka plan müziğini kare/sinüs/üçgen dalga ve gürültüden örnek örnek üretir. |
| **Anlık geri bildirim** | Damla toplanınca damla renginde boya parçacıkları saçılır ve `+6` / `-2` yazısı yükselir. Hasar alınca kamera sarsılır. Oyuncu rengin tutup tutmadığını HUD'a bakmadan anlar. |
| **Hazır asset yok** | Tüm sprite'lar `Tools/SpriteGenerator` içindeki betikle **koddan** üretilir. Sahneler, prefablar ve Animator da editör aracıyla koddan kurulur. |

## Kontroller

| Tuş | Eylem |
|---|---|
| `A` / `D` veya ← / → | Yürü |
| `W`, `Space` veya ↑ | Zıpla |
| `Q` / `E` | Rengi önceki / sonraki renge çevir |
| `1` `2` `3` | Doğrudan kırmızı / yeşil / mavi |
| Sol tık | Fare yönüne boya topu fırlat |
| `Esc` | Duraklat / devam et |
| `M` | Sesi aç / kapat (tercih saklanır) |

## Kurallar ve puanlama

- **Başlangıç (Normal):** 100 sn süre, 3 can, 5 boya mermisi (en fazla 10).
- **Zorluk** (ana menüdeki butonla seçilir, saklanır):

  | | Süre | Can | Testere ve renk değiştiren platform |
  |---|---|---|---|
  | Kolay | 130 sn | 5 | yarı olasılık |
  | Normal | 100 sn | 3 | normal |
  | Zor | 80 sn | 2 | 1,5 kat olasılık |

- **Boya damlası:** `puan = şekil çarpanı × (renk tutarsa +2, tutmazsa −1)`. Şekil çarpanı: Daire 1, Kare 2, Üçgen 3.
  Rengi tutan damla ayrıca **+1 boya** verir.
- **Kombo:** art arda yakalanan doğru damlalar kazancı katlar: 1-3. damla x1, 4-6. damla **x2**, 7. damladan
  itibaren **x3**. Yanlış damla ya da can kaybı komboyu sıfırlar. Ceza puanları katlanmaz.
- **Gökkuşağı damlası:** her renge uyar, komboyu sürdürür.
- **Renk değiştiren platform:** parlayarak nabız atar, renk değişmeden önce yanıp söner. Boyanırsa yeni renginde
  tam bir tur kalır.
- **Oyun sonu istatistikleri:** doğru damla oranı, en uzun kombo ve ulaşılan kule yüzdesi.
- **Son 10 saniye:** her saniye uyarı sesi çalar.
- **Skor eksiye düşerse** skor 0'a çekilir ve **1 can** gider. (Ders örneğindeki "skor < 0 ise oyun biter"
  kuralının yumuşatılmış hali.)
- **Testere:** çarparsan 1 can gider, son kontrol noktasında yeniden doğarsın. Boya topuyla vurursan +5 puan.
- **Zaman kristali:** +8 sn. **Kontrol noktası bayrağı:** +5 puan, yeniden doğma noktası olur.
- **Zıplama pedi (sarı):** yukarı fırlatır.
- **Kazanma:** prizmaya dokun. Kalan her saniye **+10 puan** bonus verir.
- **Kaybetme:** süre biter ya da can kalmaz.
- En yüksek skor (her zorluk için ayrı) ve en yüksek kule noktası `PlayerPrefs` ile saklanır. "Rekoru Sıfırla" hepsini siler.
- **Zorluk eğrisi:** yükseldikçe damlalar sıklaşır ve hızlanır, testere çıkma olasılığı artar.

## Kurulum ve çalıştırma

**Gereken:** Unity **6000.7.1f1** ve Unity Hub. Proje 6000.5.9f1 (ders reposunun sürümü) ile başladı ve 6000.7.1f1'de
test edildi. Daha eski bir Unity 6 sürümüyle açarken Unity sürüm uyarısı verebilir.

1. Repoyu klonlayın ve klasörü Unity Hub'da **Add project from disk** ile açın.
   İlk açılışta Unity paketleri indirir ve `Library/` klasörünü oluşturur; birkaç dakika sürebilir.
2. `Assets/Scenes/AnaMenu` sahnesini açıp **Play**'e basın.

Sahneler, prefablar ve TMP Essentials repoda hazır gelir. Bunları sıfırdan üretmek isterseniz üst menüden
**Prizma → Oyunu Kur (Sahneler + Prefablar)** seçin. Bu araç şunları oluşturur: `Enemy` tag'i, `Ground` katmanı,
prefablar, Animator, fizik materyali, zemin tile'ı, `AnaMenu` ve `Oyun` sahneleri ve Build Settings.

> Kurulumdan sonra oluşan sahneler, prefablar ve `.meta` dosyaları normal Unity asset'leridir.
> Inspector'dan düzenleyebilir ve repoya commitleyebilirsiniz. Kurulum aracını yeniden çalıştırmak bu asset'leri
> sıfırdan üretir; sahnede elle yapılan değişiklikler kaybolur.

**Build almak için:** File → Build Profiles → Windows → Build. Sahne sırası kurulum aracında ayarlanır:
0 = AnaMenu, 1 = Oyun. Komut satırından (Unity kapalıyken):

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe" -batchmode -quit -projectPath . -executeMethod PrizmaCI.BuildWindows -logFile build.log
```

Çıktı: `Builds/Windows/PrizmaRenkKulesi.exe` (yaklaşık 93 MB, klasörün tamamıyla birlikte dağıtılır).

## Otomatik test

`Prizma → Duman Testini Çalıştır` menüsü `Oyun` sahnesini Play modunda açar ve 36 kontrol çalıştırır:
zemine iniş, zıplama yüksekliği, renk kuralı, damla puanları, eksi skor cezası, boya topu, testere, zıplama pedi,
ekran sarma, duraklatma, kazanma, parçacık/puan yazısı, kombo, renk değiştiren platform, gökkuşağı damlası, oyun sonu istatistikleri, rekor yükseklik, ses sentezi ve müzik. Sonuçlar Console'a `[SMOKE]` önekiyle yazılır.
Komut satırından (Unity kapalıyken) çalıştırmak için:

```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor\Unity.exe" -batchmode -projectPath . -executeMethod PrizmaSmokeTest.RunFromCommandLine -logFile smoke.log
```

Çıkış kodu 0 ise tüm kontroller geçmiştir.

## Proje yapısı

```
Assets/
├── Art/Sprites/            # Koddan üretilen PNG'ler (16 piksel = 1 birim)
└── Scripts/
    ├── Core/               # ColorType + ColorPalette, IPaintable, GameManager
    ├── Player/             # PlayerMovement, PlayerColor, PlayerContact, PlayerWrap
    ├── Combat/             # PlayerThrow, PaintOrb, SawEnemy
    ├── Collectibles/       # Collectible (abstract), PaintDrop, TimeCrystal, Checkpoint, GoalPrism
    ├── World/              # ColorPlatform, BouncePad, TowerGenerator, DropSpawner, CameraFollow, Starfield
    ├── Feedback/           # Sfx (sentez ses), PaintBurst (parçacık), FloatingText (puan yazısı)
    ├── UI/                 # MenuManager
    └── Editor/             # PrizmaSceneBuilder (kurulum menüsü), SpriteImportSettings
docs/
├── MEKANIKLER.md           # Ders mekanikleri → proje eşlemesi ve sunum için soru-cevap
└── TASARIM.md              # Oyun tasarım dokümanı (kurallar, sayısal ayarlar, kule üretim kuralları)
Tools/SpriteGenerator/      # generate-sprites.mjs (Node.js, bağımlılıksız)
```

## Mimari

```mermaid
flowchart LR
    subgraph Oyuncu
        PC[PlayerColor] -- "ColorChanged (static event)" --> CP
        PM[PlayerMovement]
        PT[PlayerThrow]
        PCo[PlayerContact]
    end
    PC -- ColorChanged --> GM[GameManager<br/>singleton]
    CP[ColorPlatform] -.IgnoreCollision.- PM
    PT -- Instantiate --> PO[PaintOrb]
    PO -- "IPaintable.Paint()" --> CP
    PO -- "IPaintable.Paint()" --> SE[SawEnemy]
    SE -- "OnCollisionEnter2D (Enemy)" --> PCo
    PCo -- LoseLife --> GM
    DS[DropSpawner] -- Instantiate --> PD[PaintDrop]
    PD -- "AddScore / AddAmmo" --> GM
    TG[TowerGenerator] -- Instantiate --> CP & SE & TC[TimeCrystal] & CK[Checkpoint] & GP[GoalPrism]
    TC -- AddTime --> GM
    GP -- Win --> GM
```

- **Gevşek bağlılık:** `PlayerColor`, rengi kimin dinlediğini bilmez. Platformlar ve HUD `ColorChanged` event'ine
  `OnEnable`/`OnDisable` içinde abone olur.
- **Kalıtım:** toplanabilir her nesne `Collectible` abstract sınıfından türer. Trigger, `Player` etiketi ve çift
  toplama kontrolü tek yerdedir; alt sınıflar yalnızca `OnCollected` metodunu yazar.
- **Arayüz:** `PaintOrb` yalnızca `IPaintable` arar. Yeni bir boyanabilir nesne eklemek için `PaintOrb` değişmez.
- **Tek sorumluluk:** her script tek bir iş yapar (hareket, renk, temas, sarma, fırlatma).

## Ders mekaniklerinin projedeki karşılığı

Ayrıntılı eşleme ve sunumda gelebilecek sorular için: **[docs/MEKANIKLER.md](docs/MEKANIKLER.md)**

| Ders (hafta) | Dersteki kod | Bu projede |
|---|---|---|
| 1-3 C# temelleri | değişkenler, enum, sınıf, interface, abstract | `ColorType`, `ShapeType`, `GameState` enum'ları; `IPaintable`; `Collectible` abstract sınıfı; property ve event |
| 4 MonoBehaviour yaşam döngüsü | `Ornek1` (Awake/Start/Update/FixedUpdate/LateUpdate) | Awake'te referanslar, Start'ta kurulum, Update'te girdi, FixedUpdate'te fizik, LateUpdate'te kamera |
| 4 Inspector öznitelikleri | `[SerializeField]`, `[HideInInspector]`, `GetComponent` | `[SerializeField]`, `[Header]`, `[Tooltip]`, `[Range]`, `[RequireComponent]` |
| 5 Girdi | `GetAxisRaw`, `GetKey(Down/Up)`, `GetMouseButtonDown` | `PlayerMovement`, `PlayerColor`, `PlayerThrow` |
| 5-7 Çarpışma | `OnCollisionEnter2D` / `OnTriggerEnter2D`, `CompareTag`, `TryGetComponent` | `PlayerContact`, `BouncePad`, `Collectible`, `PaintOrb` |
| 5-7 Spawner | `Instantiate` + rastgele konum/renk + `Time.deltaTime` sayacı | `DropSpawner`, `TowerGenerator` |
| 6-7 Renk/şekil skoru | `ShapeScoreControl`: `(int)ShapeType × renk puanı` | `PaintDrop.GetScoreFor` |
| 7 Ekran sarma | `PlayerMirror` | `PlayerWrap` |
| 9 Singleton, UI, PlayerPrefs | `PlayerScoreControl.Instance`, `TMP_Text`, `timeScale`, panel | `GameManager` |
| 9 Sahne yönetimi | `LevelManager`, `ButonClicked` | `MenuManager`, `GameManager.RestartGame/LoadMainMenu` |
| 10-12 Platformer | zıplama, `OverlapCircle` + `LayerMask`, `FlipFace`, Animator | `PlayerMovement` |
| 11-12 Fizik materyali, Tilemap | `ZeroFric`, Tile Palette | `Kaygan.physicsMaterial2D`, `Zemin` Tilemap |
| 12 Düşman ve yeniden doğma | `PlayerContact` (Enemy → spawnPoint) | `PlayerContact` + `Checkpoint` |
| 12 Fırlatma | `PlayerThrow` (`Instantiate` at barrel) | `PlayerThrow` + `PaintOrb` |

## Görseller

`node Tools/SpriteGenerator/generate-sprites.mjs` komutu `Assets/Art/Sprites` içindeki 13 PNG'yi yeniden üretir.
Renk alan nesneler (oyuncu, platform, damla, boya topu, bayrak) beyaz çizilir ve oyunda `SpriteRenderer.color` ile
boyanır. `SpriteImportSettings` (AssetPostprocessor) bu klasördeki PNG'leri otomatik olarak 16 PPU, Point filtre ve
sıkıştırmasız sprite olarak içe aktarır.

## Sorun giderme

| Belirti | Çözüm |
|---|---|
| Menü "TextMeshPro gerekli" diyor | Window → TextMeshPro → Import TMP Essential Resources |
| `InvalidOperationException: You are trying to read Input using the UnityEngine.Input class` | Project Settings → Player → Active Input Handling → **Both**, sonra Unity'yi yeniden başlatın. Kurulum aracı bu ayarı kendisi düzeltir. |
| Oyun sahnesinde yazılar görünmüyor | TMP Essentials'ı içe aktarıp kurulumu tekrar çalıştırın. |
| Butona basınca sahne açılmıyor | Kurulum aracı Build Settings'i ayarlar; aracı tekrar çalıştırın. |

## Geliştirme süreci

Proje [Conventional Commits](https://www.conventionalcommits.org/) düzeniyle, her commit kendi başına derlenecek
şekilde adım adım geliştirildi:

1. `chore` proje iskeleti → 2. `feat(art)` sprite üretici → 3. `feat(core)` renk sistemi ve GameManager →
4. `feat(world)` renkli platformlar → 5. `feat(player)` hareket ve temas → 6. `feat(collectibles)` damlalar ve spawner →
7. `feat(combat)` boya topu ve testere → 8. `feat(world)` prosedürel kule → 9. `feat(ui)` menü →
10. `feat(editor)` kurulum aracı → 11. `docs` dokümantasyon

Geçmişin tamamı için: `git log --oneline`
