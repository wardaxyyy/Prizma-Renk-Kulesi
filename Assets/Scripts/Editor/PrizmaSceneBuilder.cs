using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

/// <summary>
/// Menü: Prizma > Oyunu Kur
/// Projedeki tüm sahne, prefab, animasyon, fizik materyali ve tile asset'lerini koddan oluşturur.
/// Tag ve katmanları tanımlar, Build Settings'e sahneleri ekler.
/// Kurulumdan sonra her şey normal Unity asset'idir; Inspector'dan düzenlenebilir.
/// Tekrar çalıştırılırsa asset'ler yeniden üretilir; sahnede elle yapılan değişiklikler kaybolur.
/// </summary>
public static class PrizmaSceneBuilder
{
    const string ArtPath = "Assets/Art/Sprites";
    const string PrefabPath = "Assets/Prefabs";
    const string AnimPath = "Assets/Animations";
    const string PhysicsPath = "Assets/Physics";
    const string TilePath = "Assets/Tiles";
    const string ScenePath = "Assets/Scenes";
    const string MenuScene = ScenePath + "/AnaMenu.unity";
    const string GameScene = ScenePath + "/Oyun.unity";
    const string GroundLayerName = "Ground";
    const string EnemyTag = "Enemy";

    static readonly Color BackgroundColor = new Color(0.07f, 0.06f, 0.14f);
    static readonly Color PanelColor = new Color(0.05f, 0.04f, 0.10f, 0.88f);
    static readonly Color ButtonColor = new Color(1f, 1f, 1f, 0.12f);

    // Kurulum boyunca kullanılan asset'ler
    class BuildContext
    {
        public Sprite player, platform, bouncePad, dropCircle, dropSquare, dropTriangle,
            orb, saw, crystal, checkpoint, prism, ground, star;
        public PhysicsMaterial2D slippery;
        public RuntimeAnimatorController playerController;
        public Tile groundTile;
        public ColorPlatform platformPrefab;
        public BouncePad bouncePadPrefab;
        public PaintDrop[] dropPrefabs;
        public PaintOrb orbPrefab;
        public SawEnemy sawPrefab;
        public TimeCrystal crystalPrefab;
        public Checkpoint checkpointPrefab;
        public GoalPrism goalPrefab;
        public int groundLayer;
    }

    [MenuItem("Prizma/Oyunu Kur (Sahneler + Prefablar)", priority = 0)]
    public static void BuildAll()
    {
        if (AssetDatabase.FindAssets("t:TMP_Settings", new[] { "Assets" }).Length == 0)
        {
            EditorUtility.DisplayDialog("TextMeshPro gerekli",
                "Önce Window > TextMeshPro > Import TMP Essential Resources ile TMP temel dosyalarını içe aktarın, " +
                "ardından Prizma > Oyunu Kur menüsünü tekrar çalıştırın.", "Tamam");
            return;
        }
        if (!EnsureLegacyInputEnabled()) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        try
        {
            EditorUtility.DisplayProgressBar("Prizma", "Tag ve katmanlar", 0.1f);
            EnsureTagAndLayer();

            foreach (string folder in new[] { PrefabPath, AnimPath, PhysicsPath, TilePath, ScenePath })
                EnsureFolder(folder);

            var a = new BuildContext { groundLayer = LayerMask.NameToLayer(GroundLayerName) };
            if (a.groundLayer < 0) throw new System.Exception("'Ground' katmanı oluşturulamadı.");

            EditorUtility.DisplayProgressBar("Prizma", "Sprite ve materyaller", 0.25f);
            LoadSprites(a);
            a.slippery = CreatePhysicsMaterial("Kaygan", 0f, 0f);
            a.groundTile = CreateTile("ZeminKarosu", a.ground);

            EditorUtility.DisplayProgressBar("Prizma", "Animator", 0.4f);
            a.playerController = CreatePlayerAnimator();

            EditorUtility.DisplayProgressBar("Prizma", "Prefablar", 0.55f);
            CreatePrefabs(a);

            EditorUtility.DisplayProgressBar("Prizma", "Ana menü sahnesi", 0.7f);
            BuildMenuScene();

            EditorUtility.DisplayProgressBar("Prizma", "Oyun sahnesi", 0.85f);
            BuildGameScene(a);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MenuScene, true),
                new EditorBuildSettingsScene(GameScene, true)
            };
            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(MenuScene);
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }

        EditorUtility.DisplayDialog("Prizma",
            "Kurulum tamamlandı.\n\nAssets/Scenes/AnaMenu sahnesi açıldı. Play'e basarak oynayabilirsiniz.", "Tamam");
    }

    // ------------------------------------------------------------------ Proje ayarları

    static void EnsureTagAndLayer()
    {
        var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);

        SerializedProperty tags = tagManager.FindProperty("tags");
        if (!Contains(tags, EnemyTag))
        {
            tags.InsertArrayElementAtIndex(tags.arraySize);
            tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = EnemyTag;
        }

        SerializedProperty layers = tagManager.FindProperty("layers");
        if (!Contains(layers, GroundLayerName))
        {
            for (int i = 6; i < layers.arraySize; i++) // 0-5 Unity'nin yerleşik katmanları
            {
                SerializedProperty layer = layers.GetArrayElementAtIndex(i);
                if (string.IsNullOrEmpty(layer.stringValue))
                {
                    layer.stringValue = GroundLayerName;
                    break;
                }
            }
        }
        tagManager.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>
    /// Oyun, dersteki gibi eski Input Manager'ı (Input.GetAxis vb.) kullanır.
    /// Proje "yalnızca yeni Input System" (1) ayarındaysa bu çağrılar hata verir; ayarı "Both" (2) yapar.
    /// </summary>
    static bool EnsureLegacyInputEnabled()
    {
        Object[] settings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
        if (settings.Length == 0) return true;

        var playerSettings = new SerializedObject(settings[0]);
        SerializedProperty handler = playerSettings.FindProperty("activeInputHandler");
        if (handler == null || handler.intValue != 1) return true; // 0 = Input Manager, 2 = ikisi birden

        handler.intValue = 2;
        playerSettings.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
        EditorUtility.DisplayDialog("Input ayarı güncellendi",
            "Project Settings > Player > Active Input Handling 'Both' yapıldı.\n" +
            "Unity'yi yeniden başlatın, ardından Prizma > Oyunu Kur menüsünü tekrar çalıştırın.", "Tamam");
        return false;
    }

    static bool Contains(SerializedProperty array, string value)
    {
        for (int i = 0; i < array.arraySize; i++)
            if (array.GetArrayElementAtIndex(i).stringValue == value) return true;
        return false;
    }

    static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }

    // ------------------------------------------------------------------ Asset'ler

    static void LoadSprites(BuildContext a)
    {
        a.player = LoadSprite("player");
        a.platform = LoadSprite("platform");
        a.bouncePad = LoadSprite("bounce_pad");
        a.dropCircle = LoadSprite("drop_circle");
        a.dropSquare = LoadSprite("drop_square");
        a.dropTriangle = LoadSprite("drop_triangle");
        a.orb = LoadSprite("paint_orb");
        a.saw = LoadSprite("saw");
        a.crystal = LoadSprite("time_crystal");
        a.checkpoint = LoadSprite("checkpoint");
        a.prism = LoadSprite("prism_goal");
        a.ground = LoadSprite("ground_tile");
        a.star = LoadSprite("star");
    }

    static Sprite LoadSprite(string name)
    {
        string path = $"{ArtPath}/{name}.png";
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) throw new FileNotFoundException("Sprite bulunamadı: " + path);

        if (SpriteImportSettings.NeedsFix(importer))
        {
            SpriteImportSettings.Apply(importer);
            importer.SaveAndReimport();
        }
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null) throw new FileNotFoundException("Sprite yüklenemedi: " + path);
        return sprite;
    }

    static PhysicsMaterial2D CreatePhysicsMaterial(string name, float friction, float bounciness)
    {
        string path = $"{PhysicsPath}/{name}.physicsMaterial2D";
        var material = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(path);
        if (material == null)
        {
            material = new PhysicsMaterial2D(name);
            AssetDatabase.CreateAsset(material, path);
        }
        material.friction = friction;     // 0: oyuncu duvar kenarına yapışıp asılı kalmaz
        material.bounciness = bounciness;
        EditorUtility.SetDirty(material);
        return material;
    }

    static Tile CreateTile(string name, Sprite sprite)
    {
        var tile = ScriptableObject.CreateInstance<Tile>();
        tile.sprite = sprite;
        tile.colliderType = Tile.ColliderType.Grid;
        AssetDatabase.CreateAsset(tile, $"{TilePath}/{name}.asset");
        return tile;
    }

    // ------------------------------------------------------------------ Animator

    static RuntimeAnimatorController CreatePlayerAnimator()
    {
        // Animasyonlar "Body" alt nesnesinin ölçeğini/konumunu değiştirir. Yön çevirme kök nesnenin
        // localScale.x'ini kullandığı için ikisi çakışmaz.
        AnimationClip idle = CreateClip("PlayerIdle", true,
            Curve("m_LocalScale.x", (0f, 1f), (0.5f, 0.95f), (1f, 1f)),
            Curve("m_LocalScale.y", (0f, 1f), (0.5f, 1.06f), (1f, 1f)),
            Curve("m_LocalScale.z", (0f, 1f), (1f, 1f)),
            Curve("m_LocalPosition.y", (0f, 0f), (1f, 0f)));
        AnimationClip run = CreateClip("PlayerRun", true,
            Curve("m_LocalScale.x", (0f, 1.05f), (0.1f, 0.95f), (0.2f, 1.05f)),
            Curve("m_LocalScale.y", (0f, 0.95f), (0.1f, 1.05f), (0.2f, 0.95f)),
            Curve("m_LocalScale.z", (0f, 1f), (0.2f, 1f)),
            Curve("m_LocalPosition.y", (0f, 0f), (0.1f, 0.08f), (0.2f, 0f)));
        AnimationClip jump = CreateClip("PlayerJump", false,
            Curve("m_LocalScale.x", (0f, 0.85f), (0.1f, 0.85f)),
            Curve("m_LocalScale.y", (0f, 1.15f), (0.1f, 1.15f)),
            Curve("m_LocalScale.z", (0f, 1f), (0.1f, 1f)),
            Curve("m_LocalPosition.y", (0f, 0f), (0.1f, 0f)));

        string path = $"{AnimPath}/Player.controller";
        AssetDatabase.DeleteAsset(path);
        AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(path);
        controller.AddParameter("playerSpeed", AnimatorControllerParameterType.Float);
        controller.AddParameter("isGrounded", AnimatorControllerParameterType.Bool);
        // Varsayılan true: oyun yere basarak başlar, ilk karede zıplama animasyonu görünmez
        AnimatorControllerParameter[] parameters = controller.parameters;
        foreach (AnimatorControllerParameter p in parameters)
            if (p.name == "isGrounded") p.defaultBool = true;
        controller.parameters = parameters;

        AnimatorStateMachine sm = controller.layers[0].stateMachine;
        AnimatorState idleState = sm.AddState("PlayerIdle");
        idleState.motion = idle;
        AnimatorState runState = sm.AddState("PlayerRun");
        runState.motion = run;
        AnimatorState jumpState = sm.AddState("PlayerJump");
        jumpState.motion = jump;
        sm.defaultState = idleState;

        Transition(idleState, runState).AddCondition(AnimatorConditionMode.Greater, 0.1f, "playerSpeed");
        Transition(runState, idleState).AddCondition(AnimatorConditionMode.Less, 0.1f, "playerSpeed");
        Transition(jumpState, idleState).AddCondition(AnimatorConditionMode.If, 0f, "isGrounded");

        AnimatorStateTransition toJump = sm.AddAnyStateTransition(jumpState);
        toJump.hasExitTime = false;
        toJump.duration = 0.05f;
        toJump.canTransitionToSelf = false;
        toJump.AddCondition(AnimatorConditionMode.IfNot, 0f, "isGrounded");

        EditorUtility.SetDirty(controller);
        return controller;
    }

    static AnimatorStateTransition Transition(AnimatorState from, AnimatorState to)
    {
        AnimatorStateTransition t = from.AddTransition(to);
        t.hasExitTime = false;
        t.duration = 0.05f;
        return t;
    }

    static (string property, AnimationCurve curve) Curve(string property, params (float time, float value)[] keys)
    {
        var curve = new AnimationCurve();
        foreach (var (time, value) in keys) curve.AddKey(time, value);
        return (property, curve);
    }

    static AnimationClip CreateClip(string name, bool loop, params (string property, AnimationCurve curve)[] curves)
    {
        var clip = new AnimationClip { name = name, frameRate = 30f };
        foreach (var (property, curve) in curves)
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve("Body", typeof(Transform), property), curve);

        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        AssetDatabase.CreateAsset(clip, $"{AnimPath}/{name}.anim");
        return clip;
    }

    // ------------------------------------------------------------------ Prefablar

    static void CreatePrefabs(BuildContext a)
    {
        // Renkli platform: tek yönlü (altından geçilir, üstüne basılır)
        {
            GameObject go = NewSprite("ColorPlatform", a.platform, 0);
            go.layer = a.groundLayer;
            BoxCollider2D box = FitBox(go, a.platform);
            box.usedByEffector = true;
            PlatformEffector2D effector = go.AddComponent<PlatformEffector2D>();
            effector.useOneWay = true;
            effector.surfaceArc = 160f;
            go.AddComponent<ColorPlatform>();
            a.platformPrefab = SavePrefab<ColorPlatform>(go);
        }

        // Zıplama pedi
        {
            GameObject go = NewSprite("BouncePad", a.bouncePad, 0);
            go.layer = a.groundLayer;
            BoxCollider2D box = FitBox(go, a.bouncePad);
            box.usedByEffector = true;
            go.AddComponent<PlatformEffector2D>().useOneWay = true;
            go.AddComponent<BouncePad>();
            a.bouncePadPrefab = SavePrefab<BouncePad>(go);
        }

        // Boya damlaları (ders örneğindeki Circle / Square / Triangle prefablarının karşılığı)
        a.dropPrefabs = new[]
        {
            CreateDrop("Drop_Daire", a.dropCircle, ShapeType.Daire),
            CreateDrop("Drop_Kare", a.dropSquare, ShapeType.Kare),
            CreateDrop("Drop_Ucgen", a.dropTriangle, ShapeType.Ucgen)
        };

        // Boya topu
        {
            GameObject go = NewSprite("PaintOrb", a.orb, 11);
            CircleCollider2D circle = go.AddComponent<CircleCollider2D>();
            circle.radius = 0.2f;
            circle.isTrigger = true;
            Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 1.2f;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            go.AddComponent<PaintOrb>();
            a.orbPrefab = SavePrefab<PaintOrb>(go);
        }

        // Testere: gövde dönmez, "Visual" alt nesnesi döner
        {
            var go = new GameObject("Saw") { tag = EnemyTag };
            Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            go.AddComponent<CircleCollider2D>().radius = 0.42f;
            GameObject visual = NewSprite("Visual", a.saw, 4);
            visual.transform.SetParent(go.transform, false);
            go.AddComponent<SawEnemy>().visual = visual.transform;
            a.sawPrefab = SavePrefab<SawEnemy>(go);
        }

        // Zaman kristali
        {
            GameObject go = NewSprite("TimeCrystal", a.crystal, 6);
            CircleCollider2D circle = go.AddComponent<CircleCollider2D>();
            circle.radius = 0.4f;
            circle.isTrigger = true;
            go.AddComponent<TimeCrystal>();
            a.crystalPrefab = SavePrefab<TimeCrystal>(go);
        }

        // Kontrol noktası
        {
            GameObject go = NewSprite("Checkpoint", a.checkpoint, 3);
            BoxCollider2D box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2(0.8f, 1.2f);
            box.isTrigger = true;
            go.AddComponent<Checkpoint>().flagRenderer = go.GetComponent<SpriteRenderer>();
            a.checkpointPrefab = SavePrefab<Checkpoint>(go);
        }

        // Hedef prizma
        {
            GameObject go = NewSprite("GoalPrism", a.prism, 6);
            go.transform.localScale = Vector3.one * 1.6f;
            CircleCollider2D circle = go.AddComponent<CircleCollider2D>();
            circle.radius = 0.45f;
            circle.isTrigger = true;
            go.AddComponent<GoalPrism>();
            a.goalPrefab = SavePrefab<GoalPrism>(go);
        }
    }

    static PaintDrop CreateDrop(string name, Sprite sprite, ShapeType shape)
    {
        GameObject go = NewSprite(name, sprite, 5);
        CircleCollider2D circle = go.AddComponent<CircleCollider2D>();
        circle.radius = 0.32f;
        circle.isTrigger = true;
        Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic; // sabit hızla düşer, hızı spawner verir
        go.AddComponent<PaintDrop>().shapeType = shape;
        return SavePrefab<PaintDrop>(go);
    }

    static GameObject NewSprite(string name, Sprite sprite, int sortingOrder)
    {
        var go = new GameObject(name);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = sortingOrder;
        return go;
    }

    static BoxCollider2D FitBox(GameObject go, Sprite sprite)
    {
        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        box.size = sprite.bounds.size;
        box.offset = sprite.bounds.center;
        return box;
    }

    static T SavePrefab<T>(GameObject go) where T : Component
    {
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, $"{PrefabPath}/{go.name}.prefab");
        Object.DestroyImmediate(go);
        return prefab.GetComponent<T>();
    }

    // ------------------------------------------------------------------ Ana menü sahnesi

    /// <summary>Yalnızca ana menü sahnesini yeniden üretir (diğer asset'lere dokunmaz).</summary>
    public static void BuildMenuScene()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        CreateCamera(new Vector3(0f, 0f, -10f));
        CreateEventSystem();

        var manager = new GameObject("MenuManager").AddComponent<MenuManager>();
        Transform canvas = CreateCanvas("Canvas").transform;

        CreateText(canvas, "Baslik", "PRİZMA", 150, new Vector2(0f, 300f), new Vector2(1200f, 200f), FontStyles.Bold);
        CreateText(canvas, "AltBaslik", "Renk Kulesi", 52, new Vector2(0f, 190f), new Vector2(1200f, 80f));
        manager.highScoreText = CreateText(canvas, "EnYuksekSkor", "En Yüksek Skor: 0", 36, new Vector2(0f, 110f), new Vector2(1200f, 60f));
        manager.highScoreText.color = new Color(1f, 0.84f, 0.35f);

        CreateButton(canvas, "Oyna", new Vector2(0f, 0f), manager.PlayGame);
        manager.difficultyText = CreateButton(canvas, "Zorluk: Normal", new Vector2(0f, -100f), manager.CycleDifficulty)
            .GetComponentInChildren<TMP_Text>();
        CreateButton(canvas, "Nasıl Oynanır?", new Vector2(0f, -200f), manager.ToggleHelp);
        CreateButton(canvas, "Rekoru Sıfırla", new Vector2(0f, -300f), manager.ResetHighScore);
        CreateButton(canvas, "Çıkış", new Vector2(0f, -400f), manager.QuitGame);
        CreateText(canvas, "Alt", "BM410 Oyun Programlama • Dönem Projesi", 24, new Vector2(0f, -490f), new Vector2(1200f, 40f))
            .color = new Color(1f, 1f, 1f, 0.5f);

        GameObject help = CreatePanel(canvas, "NasilOynanirPaneli");
        CreateText(help.transform, "Baslik", "NASIL OYNANIR?", 64, new Vector2(0f, 360f), new Vector2(1400f, 100f), FontStyles.Bold);
        TextMeshProUGUI body = CreateText(help.transform, "Metin",
            "Kulenin tepesindeki <b>prizmaya</b> süre bitmeden ulaş.\n\n" +
            "<b>A / D</b>  yürü     <b>W / Space</b>  zıpla\n" +
            "<b>Q / E</b> ya da <b>1-2-3</b>  rengini değiştir\n" +
            "<b>Sol tık</b>  boya topu fırlat     <b>Esc</b>  duraklat     <b>M</b>  ses aç/kapa\n\n" +
            "Yalnızca <b>kendi rengindeki</b> ve beyaz platformlara basabilirsin.\n" +
            "Rengini tutan damlayı yakalarsan puan ve boya mermisi kazanırsın, tutmazsa puan kaybedersin.\n" +
            "Art arda doğru damlalar <b>kombo</b> yapar: 4. damladan itibaren x2, 7. damladan itibaren x3.\n" +
            "Boya topu platformu kendi rengine boyar, testereleri yok eder.\n" +
            "Mavi kristaller süre kazandırır, bayraklar kontrol noktasıdır.",
            34, new Vector2(0f, 20f), new Vector2(1500f, 560f));
        body.alignment = TextAlignmentOptions.Center;
        CreateButton(help.transform, "Kapat", new Vector2(0f, -380f), manager.ToggleHelp);
        manager.helpPanel = help;

        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), MenuScene);
    }

    // ------------------------------------------------------------------ Oyun sahnesi

    static void BuildGameScene(BuildContext a)
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        Camera cam = CreateCamera(new Vector3(0f, 3f, -10f));
        CreateEventSystem();

        // Zemin: Tilemap (Hafta 11-12: Tile Palette ile yapılan zeminin koddan hali)
        var grid = new GameObject("Grid", typeof(Grid));
        var floor = new GameObject("Zemin", typeof(Tilemap), typeof(TilemapRenderer), typeof(TilemapCollider2D));
        floor.transform.SetParent(grid.transform, false);
        floor.layer = a.groundLayer;
        floor.GetComponent<TilemapRenderer>().sortingOrder = -1;
        var tilemap = floor.GetComponent<Tilemap>();
        // Toplu SetTiles: Unity 6000.7 editöründe tekil SetTile çağrıları sahneye kaydedilmiyor
        var cells = new System.Collections.Generic.List<Vector3Int>();
        for (int x = -20; x < 20; x++)
            for (int y = -4; y < 0; y++)
                cells.Add(new Vector3Int(x, y, 0));
        var tiles = new TileBase[cells.Count];
        for (int i = 0; i < tiles.Length; i++) tiles[i] = a.groundTile;
        tilemap.SetTiles(cells.ToArray(), tiles);

        GameObject player = CreatePlayer(a);
        cam.gameObject.AddComponent<CameraFollow>().target = player.transform;

        var background = new GameObject("Arkaplan").AddComponent<Starfield>();
        background.starSprite = a.star;

        var tower = new GameObject("Kule").AddComponent<TowerGenerator>();
        tower.platformPrefab = a.platformPrefab;
        tower.bouncePadPrefab = a.bouncePadPrefab;
        tower.sawPrefab = a.sawPrefab;
        tower.crystalPrefab = a.crystalPrefab;
        tower.checkpointPrefab = a.checkpointPrefab;
        tower.goalPrefab = a.goalPrefab;

        new GameObject("DamlaSpawner").AddComponent<DropSpawner>().objects = a.dropPrefabs;

        var gm = new GameObject("GameManager").AddComponent<GameManager>();
        gm.player = player.transform;
        BuildHud(gm);

        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), GameScene);
    }

    static GameObject CreatePlayer(BuildContext a)
    {
        var player = new GameObject("Player") { tag = "Player" };
        player.transform.position = new Vector3(0f, 0.6f, 0f);

        Rigidbody2D rb = player.AddComponent<Rigidbody2D>();
        rb.gravityScale = 3f;
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        CapsuleCollider2D capsule = player.AddComponent<CapsuleCollider2D>();
        capsule.size = new Vector2(0.7f, 0.95f);
        capsule.sharedMaterial = a.slippery;

        GameObject body = NewSprite("Body", a.player, 10);
        body.transform.SetParent(player.transform, false);
        SpriteRenderer bodyRenderer = body.GetComponent<SpriteRenderer>();

        Transform foot = new GameObject("Foot").transform;
        foot.SetParent(player.transform, false);
        foot.localPosition = new Vector3(0f, -0.48f, 0f);

        Transform barrel = new GameObject("Barrel").transform;
        barrel.SetParent(player.transform, false);
        barrel.localPosition = new Vector3(0.45f, 0.1f, 0f);

        player.AddComponent<Animator>().runtimeAnimatorController = a.playerController;

        PlayerColor color = player.AddComponent<PlayerColor>();
        color.bodyRenderer = bodyRenderer;
        color.bodyCollider = capsule;

        PlayerMovement movement = player.AddComponent<PlayerMovement>();
        movement.foot = foot;
        movement.groundMask = 1 << a.groundLayer;

        player.AddComponent<PlayerContact>().bodyRenderer = bodyRenderer;
        player.AddComponent<PlayerWrap>();

        PlayerThrow thrower = player.AddComponent<PlayerThrow>();
        thrower.throwableObject = a.orbPrefab;
        thrower.barrel = barrel;
        return player;
    }

    static void BuildHud(GameManager gm)
    {
        Transform canvas = CreateCanvas("HUD").transform;

        // Sol üst
        gm.scoreText = CreateCornerText(canvas, "Skor", new Vector2(0f, 1f), new Vector2(40f, -30f), TextAlignmentOptions.TopLeft);
        gm.timeText = CreateCornerText(canvas, "Sure", new Vector2(0f, 1f), new Vector2(40f, -80f), TextAlignmentOptions.TopLeft);
        gm.livesText = CreateCornerText(canvas, "Can", new Vector2(0f, 1f), new Vector2(40f, -130f), TextAlignmentOptions.TopLeft);
        // Sağ üst
        gm.colorText = CreateCornerText(canvas, "Renk", new Vector2(1f, 1f), new Vector2(-40f, -30f), TextAlignmentOptions.TopRight);
        gm.ammoText = CreateCornerText(canvas, "Boya", new Vector2(1f, 1f), new Vector2(-40f, -80f), TextAlignmentOptions.TopRight);
        gm.heightText = CreateCornerText(canvas, "Kule", new Vector2(1f, 1f), new Vector2(-40f, -130f), TextAlignmentOptions.TopRight);

        RectTransform hintRect = CreateRect("Ipucu", canvas, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(1800f, 40f));
        TextMeshProUGUI hint = AddText(hintRect, "A/D yürü • W/Space zıpla • Q/E ya da 1-2-3 renk • Sol tık boya at • Esc duraklat • M ses", 24);
        hint.color = new Color(1f, 1f, 1f, 0.55f);

        // Duraklatma paneli
        GameObject pause = CreatePanel(canvas, "DuraklatmaPaneli");
        CreateText(pause.transform, "Baslik", "DURAKLATILDI", 80, new Vector2(0f, 200f), new Vector2(1200f, 120f), FontStyles.Bold);
        CreateButton(pause.transform, "Devam Et", new Vector2(0f, 40f), gm.ResumeGame);
        CreateButton(pause.transform, "Yeniden Başla", new Vector2(0f, -60f), gm.RestartGame);
        CreateButton(pause.transform, "Ana Menü", new Vector2(0f, -160f), gm.LoadMainMenu);
        gm.pausePanel = pause;

        // Oyun sonu paneli
        GameObject over = CreatePanel(canvas, "OyunBittiPaneli");
        CreateText(over.transform, "Baslik", "OYUN BİTTİ", 90, new Vector2(0f, 300f), new Vector2(1200f, 130f), FontStyles.Bold)
            .color = ColorPalette.ToColor(ColorType.Kirmizi);
        gm.gameOverText = CreateText(over.transform, "Ozet", "", 40, new Vector2(0f, 60f), new Vector2(1200f, 320f));
        CreateButton(over.transform, "Tekrar Dene", new Vector2(0f, -200f), gm.RestartGame);
        CreateButton(over.transform, "Ana Menü", new Vector2(0f, -300f), gm.LoadMainMenu);
        gm.gameOverPanel = over;

        // Kazanma paneli
        GameObject win = CreatePanel(canvas, "KazanmaPaneli");
        CreateText(win.transform, "Baslik", "KULE FETHEDİLDİ!", 90, new Vector2(0f, 300f), new Vector2(1400f, 130f), FontStyles.Bold)
            .color = ColorPalette.ToColor(ColorType.Yesil);
        gm.winText = CreateText(win.transform, "Ozet", "", 40, new Vector2(0f, 60f), new Vector2(1200f, 320f));
        CreateButton(win.transform, "Tekrar Oyna", new Vector2(0f, -200f), gm.RestartGame);
        CreateButton(win.transform, "Ana Menü", new Vector2(0f, -300f), gm.LoadMainMenu);
        gm.winPanel = win;
    }

    // ------------------------------------------------------------------ Sahne / UI yardımcıları

    static Camera CreateCamera(Vector3 position)
    {
        var go = new GameObject("Main Camera") { tag = "MainCamera" };
        go.transform.position = position;
        Camera cam = go.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 7f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = BackgroundColor;
        go.AddComponent<AudioListener>();
        return cam;
    }

    static void CreateEventSystem()
    {
        new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
    }

    static Canvas CreateCanvas(string name)
    {
        var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        return canvas;
    }

    static RectTransform CreateRect(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
        return rt;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    static TextMeshProUGUI AddText(RectTransform rt, string text, float size)
    {
        var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.color = Color.white;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
        return tmp;
    }

    static TextMeshProUGUI CreateText(Transform parent, string name, string text, float size, Vector2 position, Vector2 box,
        FontStyles style = FontStyles.Normal)
    {
        RectTransform rt = CreateRect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, box);
        TextMeshProUGUI tmp = AddText(rt, text, size);
        tmp.fontStyle = style;
        return tmp;
    }

    static TextMeshProUGUI CreateCornerText(Transform parent, string name, Vector2 corner, Vector2 position, TextAlignmentOptions alignment)
    {
        RectTransform rt = CreateRect(name, parent, corner, corner, position, new Vector2(520f, 50f));
        TextMeshProUGUI tmp = AddText(rt, name, 38);
        tmp.alignment = alignment;
        tmp.fontStyle = FontStyles.Bold;
        return tmp;
    }

    static GameObject CreatePanel(Transform parent, string name)
    {
        RectTransform rt = CreateRect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        Stretch(rt);
        rt.gameObject.AddComponent<Image>().color = PanelColor; // arkadaki oyuna tıklanmasını da engeller
        return rt.gameObject;
    }

    static Button CreateButton(Transform parent, string label, Vector2 position, UnityAction onClick)
    {
        RectTransform rt = CreateRect(label, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, new Vector2(420f, 80f));
        Image image = rt.gameObject.AddComponent<Image>();
        image.color = ButtonColor;
        Button button = rt.gameObject.AddComponent<Button>();
        button.targetGraphic = image;

        RectTransform textRect = CreateRect("Text", rt, Vector2.zero, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        Stretch(textRect);
        AddText(textRect, label, 38);

        // Inspector'daki OnClick listesine kalıcı (serialize edilen) bağlantı ekler
        UnityEditor.Events.UnityEventTools.AddPersistentListener(button.onClick, onClick);
        return button;
    }
}
