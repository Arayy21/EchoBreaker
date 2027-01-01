using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Membangun scene Zona 5 secara otomatis dari aset & scene Zone1 yang sudah ada.
// Menu: Echo Breaker > Build Zone 5 Scene
//
// Yang dibuat:
//  - Prefab di Assets/Prefabs/Zone5: Guardian, Wraith, Vehicle (salinan musuh teruji dari Zone 3), Boss, peluru pemain & bos
//  - Scene Assets/MainScenes/Zone5.unity (salinan Zone1: pemain Kaeleen, kamera, tanah dipakai ulang)
//  - Level: 3 pertempuran, 3 laser lantai, 3 checkpoint, arena bos, latar parallax, HUD
public static class Zone5SceneBuilder
{
    // ------------------------------------------------------------------ Path
    private const string SourceScene = "Assets/MainScenes/Zone1.unity";
    private const string Zone3Scene = "Assets/MainScenes/Zone3.unity";
    private const string TargetScene = "Assets/MainScenes/Zone5.unity";
    private const string PrefabDir = "Assets/Prefabs/Zone5";
    private const string ArtDir = "Assets/Art/Zone5";
    private const string SquarePath = "Assets/Art/Zone5/Square.png";
    private const string EnemyArt = "Assets/Art/Enemy/";
    private const string BackgroundArt = "Assets/Art/UI/Background/Night/";
    private const string WraithProjectilePrefab = "Assets/Prefabs/WraithProjectile.prefab";
    private const string EnemyBulletPrefab = "Assets/Prefabs/EnemyBullet.prefab";
    private const string AudioDir = "Assets/Audio/Zone5/";
    private const string PixelFontPath = "Assets/Art/UI/Fonts/CyberpunkCraftpixPixel.asset";
    // Material sprite yang sama dengan yang dipakai Kaeleen di Zone1
    private const string SpriteMaterialGuid = "a97c105638bdf8b4a8650670310a4cd3";

    // ------------------------------------------------------------------ Palet GDD
    private static readonly Color BaseColor = new Color32(0x12, 0x3C, 0x45, 255);
    private static readonly Color TealColor = new Color32(0x2B, 0xD9, 0xC3, 255);
    private static readonly Color OrangeColor = new Color32(0xFF, 0x91, 0x4D, 255);

    // Tembakan musuh dibuat kemerahan agar tidak tertukar dengan peluru pemain (teal / oranye / ungu)
    private static readonly Color EnemyShotColor = new Color(1f, 0.30f, 0.42f, 1f);
    private static readonly Color BossShotColor = new Color(1f, 0.38f, 0.25f, 1f);

    // ------------------------------------------------------------------ Tata letak level (satuan dunia)
    private const float PlayerStartX = 0f;
    private const float LeftWallX = -14f;
    private const float LevelMinX = -40f;
    private const float LevelMaxX = 380f;

    private const float ArenaLength = 46f;                              // panjang arena tiap pertempuran
    private static readonly float[] EncounterX = { 34f, 165f, 250f };   // trigger pertempuran A, B, C
    private static readonly float[] LaserX = { 108f, 122f, 136f };
    private static readonly float[] CheckpointX = { 92f, 222f, 308f };

    private const float BossTriggerX = 326f;
    private const float BossEntryBarrierX = 314f;
    private const float BossArenaMinX = 316f;
    private const float BossArenaMaxX = 352f;
    private const float BossRightWallX = 353.5f;
    private const float BossCenterX = 343f;

    // Lebar/tinggi laser lantai (tinggi dibuat agar masih bisa dilompati)
    private static readonly Vector2 LaserSize = new Vector2(4f, 1.2f);

    // ------------------------------------------------------------------ Data bantu

    // Musuh teruji dari Zone 3 yang disalin menjadi prefab Zona 5
    private class TeamEnemies
    {
        public GameObject guardian;
        public GameObject wraith;
        public GameObject vehicle;
        public float cameraSize;
    }

    private class BuiltPrefabs
    {
        public GameObject guardian;
        public GameObject wraith;
        public GameObject vehicle;
        public GameObject boss;
        public WeaponProjectile pulse;
        public WeaponProjectile pierce;
        public WeaponProjectile arc;
    }

    private static Sprite squareSprite;
    private static Material spriteMaterial;
    private static TMP_FontAsset pixelFont;

    // ================================================================== Titik masuk

    [MenuItem("Echo Breaker/Build Zone 5 Scene")]
    public static void Build()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Zona 5", "Hentikan Play Mode dulu, lalu jalankan lagi.", "OK");
            return;
        }

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(SourceScene) == null)
        {
            EditorUtility.DisplayDialog("Zona 5", "Scene sumber tidak ditemukan:\n" + SourceScene, "OK");
            return;
        }

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(Zone3Scene) == null)
        {
            EditorUtility.DisplayDialog(
                "Zona 5",
                "Zone3.unity tidak ditemukan:\n" + Zone3Scene +
                "\n\nZona 5 memakai ulang musuh (Guardian, Wraith, Kendaraan) dan pengaturan pemain dari Zone 3.",
                "OK");
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(TargetScene) != null)
        {
            bool overwrite = EditorUtility.DisplayDialog(
                "Zona 5",
                "Zone5.unity sudah ada. Timpa dengan hasil build baru?",
                "Timpa", "Batal");
            if (!overwrite) return;
            AssetDatabase.DeleteAsset(TargetScene);
        }

        bool success = false;

        try
        {
            EditorUtility.DisplayProgressBar("Zona 5", "Menyiapkan folder & aset dasar...", 0.05f);
            PrepareFolders();
            squareSprite = GetSquareSprite();
            spriteMaterial = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(SpriteMaterialGuid));
            pixelFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(PixelFontPath);

            EditorUtility.DisplayProgressBar("Zona 5", "Menyalin scene Zone1...", 0.15f);
            if (!AssetDatabase.CopyAsset(SourceScene, TargetScene))
            {
                EditorUtility.DisplayDialog("Zona 5", "Gagal menyalin scene Zone1.", "OK");
                return;
            }
            AssetDatabase.Refresh();

            UnityEngine.SceneManagement.Scene scene =
                EditorSceneManager.OpenScene(TargetScene, OpenSceneMode.Single);

            GameObject player = FindPlayerIn(scene);
            if (player == null)
            {
                EditorUtility.DisplayDialog("Zona 5", "Objek Player (Kaeleen) tidak ditemukan di Zone1.", "OK");
                return;
            }

            // Zone 3 dibuka sementara: ambil musuh yang sudah teruji + pengaturan pemain/kamera, lalu ditutup lagi
            EditorUtility.DisplayProgressBar("Zona 5", "Mengambil musuh & pengaturan dari Zone 3...", 0.3f);
            TeamEnemies team = null;
            UnityEngine.SceneManagement.Scene zone3 = EditorSceneManager.OpenScene(Zone3Scene, OpenSceneMode.Additive);
            try
            {
                team = ExtractFromZone3(zone3, scene, player);
            }
            finally
            {
                EditorSceneManager.CloseScene(zone3, true);
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(scene);
            }

            if (team == null) return;

            float playerScale = player.transform.localScale.y;

            EditorUtility.DisplayProgressBar("Zona 5", "Membuat prefab senjata & bos...", 0.5f);
            BuiltPrefabs prefabs = BuildPrefabs(playerScale, team);

            EditorUtility.DisplayProgressBar("Zona 5", "Menyusun level...", 0.7f);
            BuildLevel(prefabs, player, team);

            EditorUtility.DisplayProgressBar("Zona 5", "Menyimpan scene...", 0.9f);
            EnsureScenesInBuild(SourceScene, Zone3Scene, TargetScene);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            success = true;
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }

        if (!success) return;

        Debug.Log("[Zona 5] Selesai. Scene: " + TargetScene + " | Prefab: " + PrefabDir);
        EditorUtility.DisplayDialog(
            "Zona 5",
            "Scene Zone5 berhasil dibuat dan ditambahkan ke Build Settings (Zone1 -> Zone3 -> Zone5).\n\nTekan Play untuk mencoba.\n" +
            "Kontrol: A/D gerak, Space lompat, J / klik kiri tembak, 1-2-3 ganti senjata, Shift / L dodge.",
            "OK");
    }

    // ================================================================== Ambil dari Zone 3

    private static GameObject FindPlayerIn(UnityEngine.SceneManagement.Scene scene)
    {
        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            if (roots[i].CompareTag("Player")) return roots[i];
        }
        return null;
    }

    private static T FindInScene<T>(UnityEngine.SceneManagement.Scene scene) where T : Component
    {
        T[] all = Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i].gameObject.scene == scene) return all[i];
        }
        return null;
    }

    // Salin semua nilai sederhana (angka, bool, string, warna, enum, vektor) dari satu komponen ke komponen lain.
    // Referensi objek dilewati karena menunjuk objek di scene lain.
    private static void CopyScalarSettings(Component source, Component target, params string[] skip)
    {
        if (source == null || target == null) return;

        SerializedObject from = new SerializedObject(source);
        SerializedObject to = new SerializedObject(target);
        SerializedProperty it = from.GetIterator();

        bool enterChildren = true;
        while (it.NextVisible(enterChildren))
        {
            enterChildren = false;
            if (it.name.StartsWith("m_") || System.Array.IndexOf(skip, it.name) >= 0) continue;

            SerializedProperty dest = to.FindProperty(it.name);
            if (dest == null || dest.propertyType != it.propertyType) continue;

            switch (it.propertyType)
            {
                case SerializedPropertyType.Integer: dest.intValue = it.intValue; break;
                case SerializedPropertyType.Boolean: dest.boolValue = it.boolValue; break;
                case SerializedPropertyType.Float: dest.floatValue = it.floatValue; break;
                case SerializedPropertyType.String: dest.stringValue = it.stringValue; break;
                case SerializedPropertyType.Color: dest.colorValue = it.colorValue; break;
                case SerializedPropertyType.Vector2: dest.vector2Value = it.vector2Value; break;
                case SerializedPropertyType.Vector3: dest.vector3Value = it.vector3Value; break;
                case SerializedPropertyType.Enum: dest.enumValueIndex = it.enumValueIndex; break;
            }
        }

        to.ApplyModifiedPropertiesWithoutUndo();
    }

    private static TeamEnemies ExtractFromZone3(UnityEngine.SceneManagement.Scene zone3,
                                                UnityEngine.SceneManagement.Scene zone5, GameObject player5)
    {
        GuardianAI guardianSrc = FindInScene<GuardianAI>(zone3);
        WraithAI wraithSrc = FindInScene<WraithAI>(zone3);
        EnemyVehicleAI vehicleSrc = FindInScene<EnemyVehicleAI>(zone3);

        if (guardianSrc == null || wraithSrc == null || vehicleSrc == null)
        {
            EditorUtility.DisplayDialog(
                "Zona 5",
                "Musuh Zone 3 tidak lengkap. Dibutuhkan satu GuardianAI, WraithAI, dan EnemyVehicleAI di Zone3.unity.\n" +
                "Ditemukan: Guardian=" + (guardianSrc != null) + ", Wraith=" + (wraithSrc != null) + ", Kendaraan=" + (vehicleSrc != null),
                "OK");
            return null;
        }

        TeamEnemies team = new TeamEnemies();

        // ---- Ukuran kamera Zone 3 (Zona 5 memakai tampilan yang sama)
        Camera[] cameras = Object.FindObjectsByType<Camera>(FindObjectsSortMode.None);
        Camera cam3 = null;
        for (int i = 0; i < cameras.Length; i++)
        {
            if (cameras[i].gameObject.scene == zone3 && cameras[i].orthographic) cam3 = cameras[i];
        }
        team.cameraSize = cam3 != null ? cam3.orthographicSize : 0f;

        // ---- Pengaturan pemain Zone 3 (kecepatan, lompat, multi-jump, HP, dll.) disalin ke Zona 5
        GameObject player3 = FindPlayerIn(zone3);
        if (player3 != null)
        {
            CopyScalarSettings(player3.GetComponent<PlayerMovement>(), player5.GetComponent<PlayerMovement>());
            CopyScalarSettings(player3.GetComponent<PlayerHealth>(), player5.GetComponent<PlayerHealth>());
        }

        if (cam3 != null)
        {
            CameraFollow follow3 = cam3.GetComponent<CameraFollow>();
            CameraFollow follow5 = FindInScene<CameraFollow>(zone5);
            // batas kamera diatur sendiri oleh builder
            CopyScalarSettings(follow3, follow5, "useBounds", "minX", "maxX", "minY", "maxY");
        }

        // ---- Musuh teruji -> prefab Zona 5
        team.guardian = SaveTeamPrefab(guardianSrc.gameObject, "Zone5_Guardian", TeamEnemyKind.Guardian, WeaponMode.Pierce, 40);
        team.wraith = SaveTeamPrefab(wraithSrc.gameObject, "Zone5_Wraith", TeamEnemyKind.Wraith, WeaponMode.Arc, 30);
        team.vehicle = SaveTeamPrefab(vehicleSrc.gameObject, "Zone5_Vehicle", TeamEnemyKind.Vehicle, WeaponMode.Pulse, 15);

        return team;
    }

    // Menyalin objek musuh dari scene Zone 3 menjadi prefab, lalu menambahkan komponen/penyesuaian Zona 5.
    // Skrip AI aslinya tidak disentuh.
    private static GameObject SaveTeamPrefab(GameObject source, string prefabName, TeamEnemyKind kind, WeaponMode weakness, int reward)
    {
        string path = PrefabDir + "/" + prefabName + ".prefab";
        GameObject saved = PrefabUtility.SaveAsPrefabAsset(source, path);
        if (saved == null)
        {
            Debug.LogError("[Zona 5] Gagal membuat prefab dari " + source.name);
            return null;
        }

        GameObject root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            // Tag Enemy: sama seperti musuh Zone 1 (dipakai FinishGate & DeathZone)
            try { root.tag = "Enemy"; }
            catch (UnityException) { Debug.LogWarning("[Zona 5] Tag 'Enemy' belum ada di Tag Manager."); }

            TeamEnemyHook hook = root.GetComponent<TeamEnemyHook>();
            if (hook == null) hook = root.AddComponent<TeamEnemyHook>();
            hook.kind = kind;
            hook.weakness = weakness;
            hook.reward = reward;

            if (kind == TeamEnemyKind.Wraith)
            {
                // Di Zone 3 referensinya menunjuk objek di scene (hilang saat dijadikan prefab): arahkan ke aset prefab
                WraithAI ai = root.GetComponent<WraithAI>();
                WraithProjectile projectile = AssetDatabase.LoadAssetAtPath<WraithProjectile>(WraithProjectilePrefab);
                if (ai != null && projectile != null) ai.projectilePrefab = projectile;
                else Debug.LogWarning("[Zona 5] Wraith: WraithProjectile.prefab tidak ditemukan, Wraith tidak bisa menembak.");
            }
            else if (kind == TeamEnemyKind.Vehicle)
            {
                // Di Zone 3 Kendaraan memakai prefab MuzzleFlash sebagai peluru (tidak melukai); di Zona 5 pakai EnemyBullet
                EnemyVehicleAI ai = root.GetComponent<EnemyVehicleAI>();
                GameObject bullet = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyBulletPrefab);
                if (ai != null && bullet != null)
                {
                    SerializedObject so = new SerializedObject(ai);
                    SerializedProperty prop = so.FindProperty("projectilePrefab");
                    if (prop != null)
                    {
                        prop.objectReferenceValue = bullet;
                        so.ApplyModifiedPropertiesWithoutUndo();
                    }
                }
            }

            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(root);
        }

        return AssetDatabase.LoadAssetAtPath<GameObject>(path);
    }

    // ================================================================== Aset dasar

    private static void PrepareFolders()
    {
        Directory.CreateDirectory(PrefabDir);
        Directory.CreateDirectory(ArtDir);
        AssetDatabase.Refresh();
    }

    // Sprite kotak putih (PPU 4 -> tepat 1x1 unit) untuk dekorasi & peringatan
    private static Sprite GetSquareSprite()
    {
        if (!File.Exists(SquarePath))
        {
            Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[16];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = Color.white;
            tex.SetPixels(pixels);
            tex.Apply();
            File.WriteAllBytes(SquarePath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(SquarePath);
        }

        TextureImporter importer = AssetImporter.GetAtPath(SquarePath) as TextureImporter;
        if (importer != null && (importer.textureType != TextureImporterType.Sprite || importer.spritePixelsPerUnit != 4f))
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 4f;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        return AssetDatabase.LoadAssetAtPath<Sprite>(SquarePath);
    }

    // Satu sprite per sel sprite-sheet (potongan efek kecil di sel yang sama dibuang)
    private static Sprite[] LoadFrames(string path)
    {
        List<Sprite> sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToList();
        if (sprites.Count == 0)
        {
            Debug.LogWarning("[Zona 5] Sprite tidak ditemukan: " + path);
            return new Sprite[0];
        }

        float cell = sprites[0].texture.height;

        return sprites
            .GroupBy(s => Mathf.FloorToInt((s.rect.x + s.rect.width * 0.5f) / cell))
            .OrderBy(g => g.Key)
            .Select(g => g.OrderByDescending(s => s.rect.width * s.rect.height).First())
            .ToArray();
    }

    private static SpriteClip MakeClip(string clipName, string path, float fps, bool loop)
    {
        SpriteClip clip = new SpriteClip();
        clip.name = clipName;
        clip.frames = LoadFrames(path);
        clip.fps = fps;
        clip.loop = loop;
        return clip;
    }

    // ================================================================== Prefab

    private static BuiltPrefabs BuildPrefabs(float playerScale, TeamEnemies team)
    {
        BuiltPrefabs result = new BuiltPrefabs();
        result.guardian = team.guardian;
        result.wraith = team.wraith;
        result.vehicle = team.vehicle;

        // --- peluru pemain per mode senjata
        result.pulse = MakeWeaponPrefab("Zone5_PulseShot", WeaponMode.Pulse, new Vector2(1.4f, 0.5f), new Vector2(2.2f, 1.0f),
                                        new Vector2(1.4f, 0.8f), 1f, 0f, 26f, 1.1f, 1, false, false);
        result.pierce = MakeWeaponPrefab("Zone5_PierceShot", WeaponMode.Pierce, new Vector2(4.2f, 0.45f), new Vector2(5.4f, 1.0f),
                                         new Vector2(4.2f, 0.9f), 3f, 0.7f, 32f, 1.3f, 3, false, false);
        result.arc = MakeWeaponPrefab("Zone5_ArcShot", WeaponMode.Arc, new Vector2(0.85f, 0.85f), new Vector2(1.7f, 1.7f),
                                      new Vector2(1.1f, 1.1f), 2f, 0.2f, 20f, 2.6f, 1, true, true);

        // --- peluru & gelombang bos
        EnemyProjectile bossShot = MakeShotPrefab(
            "Zone5_BossProjectile", EnemyArt + "Enemy2/Projectile.png", BossShotColor, playerScale * 0.9f);
        EnemyProjectile bossWave = MakeWavePrefab("Zone5_BossWave", new Vector2(1.6f, 1.4f));

        // --- bos: versi besar truk Kendaraan dari Zone 3
        result.boss = MakeBossPrefab(playerScale, bossShot, bossWave, result.vehicle);

        return result;
    }

    // Peluru pemain: inti terang + halo transparan, dibuat dari kotak (tanpa aset tambahan)
    private static WeaponProjectile MakeWeaponPrefab(string prefabName, WeaponMode mode, Vector2 coreSize, Vector2 haloSize,
                                                     Vector2 colliderSize, float damage, float penetration, float speed,
                                                     float lifeTime, int maxHits, bool homing, bool diamond)
    {
        Color color = WeaponModeInfo.ColorOf(mode);
        GameObject root = new GameObject(prefabName);

        GameObject halo = new GameObject("Halo");
        halo.transform.SetParent(root.transform, false);
        halo.transform.localScale = new Vector3(haloSize.x, haloSize.y, 1f);
        SpriteRenderer haloSr = halo.AddComponent<SpriteRenderer>();
        haloSr.sprite = squareSprite;
        haloSr.color = new Color(color.r, color.g, color.b, 0.35f);
        haloSr.sortingOrder = 5;

        GameObject core = new GameObject("Core");
        core.transform.SetParent(root.transform, false);
        core.transform.localScale = new Vector3(coreSize.x, coreSize.y, 1f);
        if (diamond) core.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        SpriteRenderer coreSr = core.AddComponent<SpriteRenderer>();
        coreSr.sprite = squareSprite;
        coreSr.color = Color.Lerp(color, Color.white, 0.55f);
        coreSr.sortingOrder = 6;

        Rigidbody2D rb = root.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;

        BoxCollider2D box = root.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = colliderSize;

        WeaponProjectile shot = root.AddComponent<WeaponProjectile>();
        shot.mode = mode;
        shot.damage = damage;
        shot.armorPenetration = penetration;
        shot.speed = speed;
        shot.lifeTime = lifeTime;
        shot.maxHits = maxHits;
        shot.homing = homing;

        return SavePrefab(root, prefabName).GetComponent<WeaponProjectile>();
    }

    private static EnemyProjectile MakeShotPrefab(string prefabName, string spritePath, Color tint, float scale)
    {
        GameObject root = new GameObject(prefabName);
        root.transform.localScale = new Vector3(scale, scale, 1f);

        Sprite[] frames = LoadFrames(spritePath);
        SpriteRenderer sr = root.AddComponent<SpriteRenderer>();
        sr.sprite = frames.Length > 0 ? frames[0] : squareSprite;
        sr.color = tint;
        sr.sortingOrder = 4;
        if (spriteMaterial != null) sr.sharedMaterial = spriteMaterial;

        Rigidbody2D rb = root.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;

        CircleCollider2D circle = root.AddComponent<CircleCollider2D>();
        circle.isTrigger = true;
        circle.radius = 0.05f;

        EnemyProjectile shot = root.AddComponent<EnemyProjectile>();
        shot.damage = 1;
        shot.speed = 11f;
        shot.lifeTime = 5f;
        shot.destroyOnGround = true;
        shot.rotateToDirection = true;

        return SavePrefab(root, prefabName).GetComponent<EnemyProjectile>();
    }

    private static EnemyProjectile MakeWavePrefab(string prefabName, Vector2 size)
    {
        GameObject root = new GameObject(prefabName);
        root.transform.localScale = new Vector3(size.x, size.y, 1f);

        SpriteRenderer sr = root.AddComponent<SpriteRenderer>();
        sr.sprite = squareSprite;
        sr.color = OrangeColor;
        sr.sortingOrder = 4;

        Rigidbody2D rb = root.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.gravityScale = 0f;

        BoxCollider2D box = root.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = Vector2.one;

        EnemyProjectile wave = root.AddComponent<EnemyProjectile>();
        wave.damage = 2;
        wave.speed = 22f;
        wave.lifeTime = 4f;
        wave.destroyOnGround = false;
        wave.rotateToDirection = false;

        return SavePrefab(root, prefabName).GetComponent<EnemyProjectile>();
    }

    // Bos: truk tempur Oracle (sprite Enemy1). Titik kelemahan = inti di bagian depan truk.
    // Koordinat collider dihitung dari piksel sprite (sel 96 px, jangkar = tengah-bawah sel).
    private static GameObject MakeBossPrefab(float playerScale, EnemyProjectile shot, EnemyProjectile wave, GameObject summon)
    {
        string dir = EnemyArt + "Enemy1/";
        float s = playerScale * 0.8f;

        GameObject root = new GameObject("Zone5_Boss");
        root.transform.localScale = new Vector3(-s, s, 1f);   // depan truk menghadap kiri

        GameObject visual = new GameObject("Visual");
        visual.transform.SetParent(root.transform, false);
        SpriteRenderer sr = visual.AddComponent<SpriteRenderer>();
        sr.sortingOrder = -1;
        if (spriteMaterial != null) sr.sharedMaterial = spriteMaterial;

        SpriteFrameAnimator anim = root.AddComponent<SpriteFrameAnimator>();
        anim.target = sr;
        anim.visual = visual.transform;
        anim.clips = new SpriteClip[]
        {
            MakeClip("idle", dir + "Idle.png", 8f, true),
            MakeClip("attack1", dir + "Attack1.png", 12f, false),
            MakeClip("attack2", dir + "Attack2.png", 12f, false),
            MakeClip("special", dir + "Special.png", 10f, false),
            MakeClip("death", dir + "Death.png", 8f, false)
        };
        if (anim.clips[0].frames.Length > 0)
        {
            sr.sprite = anim.clips[0].frames[0];
            anim.Align(sr.sprite);
        }

        Zone5Boss boss = root.AddComponent<Zone5Boss>();

        // Collider badan (bukan titik lemah) dan inti (titik lemah). Tidak saling tumpang tindih.
        MakeHurtbox(root.transform, boss, "Body_Rear", new Vector2(-18f, 18f), new Vector2(60f, 36f), false);
        MakeHurtbox(root.transform, boss, "Body_Turret", new Vector2(11f, 55f), new Vector2(26f, 38f), false);
        Collider2D core = MakeHurtbox(root.transform, boss, "Core", new Vector2(28f, 20f), new Vector2(32f, 32f), true);

        GameObject muzzle = new GameObject("Muzzle");
        muzzle.transform.SetParent(root.transform, false);
        muzzle.transform.localPosition = new Vector3(0.29f, 0.62f, 0f);

        GameObject marker = new GameObject("CoreMarker");
        marker.transform.SetParent(root.transform, false);
        marker.transform.localPosition = new Vector3(0.28f, 0.24f, 0f);
        marker.transform.localScale = new Vector3(0.14f, 0.14f, 1f);
        SpriteRenderer markerSr = marker.AddComponent<SpriteRenderer>();
        markerSr.sprite = squareSprite;
        markerSr.color = new Color(TealColor.r, TealColor.g, TealColor.b, 0.35f);
        markerSr.sortingOrder = 1;

        Sprite[] hurt = LoadFrames(dir + "Hurt.png");

        boss.bossName = "ORACLE ENFORCER";
        boss.projectilePrefab = shot;
        boss.wavePrefab = wave;
        boss.summonPrefab = summon;
        boss.muzzle = muzzle.transform;
        boss.coreCollider = core;
        boss.anim = anim;
        boss.coreMarker = markerSr;
        boss.hurtFlashSprite = hurt.Length > 1 ? hurt[1] : null;

        return SavePrefab(root, "Zone5_Boss");
    }

    private static Collider2D MakeHurtbox(Transform parent, Zone5Boss boss, string objName, Vector2 centerPx, Vector2 sizePx, bool isCore)
    {
        GameObject go = new GameObject(objName);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(centerPx.x / 100f, centerPx.y / 100f, 0f);

        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        box.size = sizePx / 100f;

        BossHurtbox hurtbox = go.AddComponent<BossHurtbox>();
        hurtbox.boss = boss;
        hurtbox.isCore = isCore;
        return box;
    }

    private static GameObject SavePrefab(GameObject root, string prefabName)
    {
        string path = PrefabDir + "/" + prefabName + ".prefab";
        GameObject asset = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return asset;
    }

    // ================================================================== Level

    // Objek Zone 1 yang dipertahankan sebagai dasar Zona 5. Selain ini (Canvas lama, FinishGate, koin,
    // musik BGM_Player, RightWall, Ground (1), latar Zone 1, dll.) dibuang agar tidak mengganggu Zona 5.
    private static readonly string[] KeepRoots = { "Kaeleen", "Main Camera", "EventSystem", "Ground", "LeftWall", "DeathZone" };

    private static void CleanBaseScene()
    {
        UnityEngine.SceneManagement.Scene active = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        GameObject[] roots = active.GetRootGameObjects();

        for (int i = 0; i < roots.Length; i++)
        {
            if (System.Array.IndexOf(KeepRoots, roots[i].name) >= 0) continue;
            Object.DestroyImmediate(roots[i]);
        }
    }

    private static void BuildLevel(BuiltPrefabs prefabs, GameObject player, TeamEnemies team)
    {
        CleanBaseScene();

        GameObject ground = GameObject.Find("Ground");
        GameObject leftWall = GameObject.Find("LeftWall");
        GameObject deathZone = GameObject.Find("DeathZone");
        Camera cam = Camera.main;
        if (ground == null || cam == null)
        {
            Debug.LogError("[Zona 5] Ground atau Main Camera tidak ditemukan di Zone1.");
            return;
        }

        // ---- Kamera: ukuran sama dengan Zone 3; arena bos menjauh (Zone5CameraZoom)
        if (team.cameraSize > 0f) cam.orthographicSize = team.cameraSize;
        float normalCameraSize = cam.orthographicSize;
        float halfView = normalCameraSize * 16f / 9f;            // setengah lebar layar (rasio 16:9)
        Zone5CameraZoom cameraZoom = cam.gameObject.GetComponent<Zone5CameraZoom>();
        if (cameraZoom == null) cameraZoom = cam.gameObject.AddComponent<Zone5CameraZoom>();

        // ---- Tanah: pakai sprite ground Zone 1 (tiled), hanya diperpanjang
        float width = LevelMaxX - LevelMinX;
        Vector3 gp = ground.transform.position;
        Vector3 gs = ground.transform.localScale;
        SpriteRenderer groundSr = ground.GetComponent<SpriteRenderer>();
        BoxCollider2D groundBox = ground.GetComponent<BoxCollider2D>();

        // Permukaan tanah dihitung dari collider aslinya agar sama persis dengan Zone 1
        float groundTop = gp.y + gs.y * (groundBox.offset.y + groundBox.size.y * 0.5f);

        gp.x = (LevelMinX + LevelMaxX) * 0.5f;
        ground.transform.position = gp;

        if (groundSr.drawMode == SpriteDrawMode.Simple)
        {
            // Zone1 lama: satu sprite diskalakan
            groundSr.sprite = squareSprite;
            groundSr.color = BaseColor;
            gs.x = width;
            ground.transform.localScale = gs;
            groundBox.size = Vector2.one;
            groundBox.offset = Vector2.zero;
            groundTop = gp.y + gs.y * 0.5f;
        }
        else
        {
            // Zone1 baru: sprite tiled dengan 'size' -> cukup perpanjang size & collider
            groundSr.size = new Vector2(width, groundSr.size.y);
            groundBox.size = new Vector2(width, groundBox.size.y);
            groundBox.offset = new Vector2(0f, groundBox.offset.y);
        }
        groundSr.sortingOrder = -2;

        // ---- Pemain
        CapsuleCollider2D playerCol = player.GetComponent<CapsuleCollider2D>();
        Vector3 ps = player.transform.localScale;
        ps.x = Mathf.Abs(ps.x);
        player.transform.localScale = ps;
        float bottomLocal = (playerCol.offset.y - playerCol.size.y * 0.5f) * ps.y;
        player.transform.position = new Vector3(PlayerStartX, groundTop - bottomLocal + 0.15f, 0f);

        // ---- Senjata (Phase Shift) & Dodge
        SetupPlayerCombat(player, prefabs);

        // ---- Dinding kiri & zona jatuh
        if (leftWall != null)
        {
            Vector3 lw = leftWall.transform.position;
            lw.x = LeftWallX;
            leftWall.transform.position = lw;
        }
        if (deathZone != null)
        {
            Vector3 dz = deathZone.transform.position;
            dz.x = (LevelMinX + LevelMaxX) * 0.5f;
            deathZone.transform.position = dz;
            BoxCollider2D dzBox = deathZone.GetComponent<BoxCollider2D>();
            if (dzBox != null) dzBox.size = new Vector2(width + 400f, dzBox.size.y);
        }

        // ---- Kamera
        cam.transform.position = new Vector3(PlayerStartX + 2f, player.transform.position.y + 1.5f, -10f);
        ConfigureCameraBounds(cam);

        // ---- Latar belakang
        BuildBackground(cam);

        // ---- Wadah hierarki
        Transform level = new GameObject("Level").transform;
        Transform decor = NewChild(level, "Decor");
        Transform encountersRoot = NewChild(level, "Encounters");
        Transform checkpointsRoot = NewChild(level, "Checkpoints");
        Transform hazardsRoot = NewChild(level, "Hazards");
        Transform arenaRoot = NewChild(level, "BossArena");

        // ---- Pertempuran (musuh Zone 3 yang sudah teruji: Guardian, Wraith, Kendaraan)
        // Musuh muncul tepat di luar layar kanan: jarak dihitung dari lebar layar (halfView) supaya
        // tetap benar walau ukuran kamera berubah.
        float edge = halfView + 6f;
        List<Zone5Encounter> encounters = new List<Zone5Encounter>();
        encounters.Add(MakeEncounter(encountersRoot, "Encounter_A", 0, EncounterX[0], groundTop, new[]
        {
            Spawn(prefabs.vehicle, edge, 3f), Spawn(prefabs.vehicle, edge + 5f, 3f), Spawn(prefabs.wraith, edge + 10f, 9f)
        }));
        encounters.Add(MakeEncounter(encountersRoot, "Encounter_B", 1, EncounterX[1], groundTop, new[]
        {
            Spawn(prefabs.guardian, edge, 4f), Spawn(prefabs.vehicle, edge + 6f, 3f),
            Spawn(prefabs.guardian, edge + 14f, 4f), Spawn(prefabs.vehicle, edge + 20f, 3f)
        }));
        encounters.Add(MakeEncounter(encountersRoot, "Encounter_C", 2, EncounterX[2], groundTop, new[]
        {
            Spawn(prefabs.wraith, edge, 9f), Spawn(prefabs.guardian, edge + 5f, 4f), Spawn(prefabs.wraith, edge + 11f, 10f),
            Spawn(prefabs.vehicle, edge + 16f, 3f), Spawn(prefabs.vehicle, edge + 22f, 3f)
        }));

        // ---- Laser lantai
        for (int i = 0; i < LaserX.Length; i++)
        {
            MakeLaser(hazardsRoot, "LaserTrap_" + (i + 1), LaserX[i], groundTop, i * 1.2f);
        }

        // ---- Checkpoint
        List<Zone5Checkpoint> checkpoints = new List<Zone5Checkpoint>();
        for (int i = 0; i < CheckpointX.Length; i++)
        {
            checkpoints.Add(MakeCheckpoint(checkpointsRoot, "Checkpoint_" + i, i, CheckpointX[i], groundTop));
        }

        // ---- Arena bos
        GameObject bossGo = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.boss);
        bossGo.transform.SetParent(arenaRoot, true);
        bossGo.transform.position = new Vector3(BossCenterX, groundTop, 0f);
        Zone5Boss boss = bossGo.GetComponent<Zone5Boss>();

        GameObject entryBarrier = MakeBarrier(arenaRoot, "ArenaEntryBarrier", BossEntryBarrierX, groundTop);

        GameObject rightWall = new GameObject("ArenaRightWall");
        rightWall.transform.SetParent(arenaRoot, false);
        rightWall.transform.position = new Vector3(BossRightWallX, groundTop + 15f, 0f);
        BoxCollider2D rightBox = rightWall.AddComponent<BoxCollider2D>();
        rightBox.size = new Vector2(1f, 30f);

        GameObject bossTrigger = new GameObject("BossArenaTrigger");
        bossTrigger.transform.SetParent(arenaRoot, false);
        bossTrigger.transform.position = new Vector3(BossTriggerX, groundTop + 15f, 0f);
        BoxCollider2D triggerBox = bossTrigger.AddComponent<BoxCollider2D>();
        triggerBox.isTrigger = true;
        triggerBox.size = new Vector2(2f, 30f);
        Zone5BossArena arena = bossTrigger.AddComponent<Zone5BossArena>();
        arena.boss = boss;
        arena.entryBarrier = entryBarrier;
        arena.arenaMinX = BossArenaMinX;
        arena.arenaMaxX = BossArenaMaxX;
        arena.cameraZoom = cameraZoom;
        arena.zoomSize = normalCameraSize * 1.6f;      // kamera menjauh agar truk bos terlihat utuh
        arena.zoomSeconds = 1.4f;

        // ---- HUD & EventSystem
        Zone5Hud hud = BuildHud();
        if (Object.FindFirstObjectByType<EventSystem>() == null)
        {
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        }

        // ---- Manager
        GameObject managerGo = new GameObject("Zone5Manager");
        Zone5Manager manager = managerGo.AddComponent<Zone5Manager>();
        manager.hud = hud;
        manager.boss = boss;
        manager.encounters = encounters.ToArray();
        manager.checkpoints = checkpoints.ToArray();
        manager.groundY = groundTop;
        manager.playerMaxHealth = 0;                  // 0 = pakai HP pemain dari scene (sama dengan Zone 3)
        manager.zoneTitle = "ZONA 5";
        manager.mainMenuScene = "MainMenu";

        // ---- Audio
        BuildAudio();

        Selection.activeGameObject = managerGo;
    }

    // ================================================================== Senjata, Dodge, Audio

    private static void SetupPlayerCombat(GameObject player, BuiltPrefabs prefabs)
    {
        Transform firePoint = null;
        GameObject muzzleFlash = null;

        // PlayerShoot lama dinonaktifkan; FirePoint & MuzzleFlash miliknya dipakai ulang
        PlayerShoot oldShoot = player.GetComponent<PlayerShoot>();
        if (oldShoot != null)
        {
            SerializedObject so = new SerializedObject(oldShoot);
            SerializedProperty fp = so.FindProperty("firePoint");
            SerializedProperty mf = so.FindProperty("muzzleFlashPrefab");
            if (fp != null) firePoint = fp.objectReferenceValue as Transform;
            if (mf != null) muzzleFlash = mf.objectReferenceValue as GameObject;
            oldShoot.enabled = false;
        }

        if (firePoint == null)
        {
            firePoint = player.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == "FirePoint");
        }

        PlayerWeapon weapon = player.GetComponent<PlayerWeapon>();
        if (weapon == null) weapon = player.AddComponent<PlayerWeapon>();

        weapon.firePoint = firePoint;
        weapon.muzzleFlashPrefab = muzzleFlash;
        weapon.weapons = new WeaponConfig[]
        {
            MakeWeaponConfig(WeaponMode.Pulse, prefabs.pulse, 0.18f, 0f, Sfx.PulseShot),
            MakeWeaponConfig(WeaponMode.Pierce, prefabs.pierce, 0.55f, 0f, Sfx.PierceShot),
            MakeWeaponConfig(WeaponMode.Arc, prefabs.arc, 0.36f, 22f, Sfx.ArcShot)
        };

        if (player.GetComponent<PlayerDodge>() == null) player.AddComponent<PlayerDodge>();

        if (firePoint == null) Debug.LogWarning("[Zona 5] FirePoint pemain tidak ditemukan; senjata tidak bisa menembak.");
    }

    private static WeaponConfig MakeWeaponConfig(WeaponMode mode, WeaponProjectile projectile, float cooldown, float angle, Sfx sfx)
    {
        WeaponConfig config = new WeaponConfig();
        config.mode = mode;
        config.projectile = projectile;
        config.cooldown = cooldown;
        config.launchAngle = angle;
        config.shotSfx = sfx;
        return config;
    }

    private static SfxEntry MakeSfx(Sfx id, string fileName, float volume)
    {
        SfxEntry entry = new SfxEntry();
        entry.id = id;
        entry.volume = volume;
        entry.clip = LoadClip(fileName);
        return entry;
    }

    private static AudioClip LoadClip(string fileName)
    {
        AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioDir + fileName + ".wav");
        if (clip == null)
        {
            Debug.LogWarning("[Zona 5] Audio tidak ditemukan: " + AudioDir + fileName + ".wav (salin folder Assets/Audio/Zone5 dari zip).");
        }
        return clip;
    }

    // Musik di-stream (hemat memori) dan dikompres Vorbis
    private static void ConfigureMusicImport(string fileName)
    {
        string path = AudioDir + fileName + ".wav";
        AudioImporter importer = AssetImporter.GetAtPath(path) as AudioImporter;
        if (importer == null) return;

        AudioImporterSampleSettings settings = importer.defaultSampleSettings;
        if (settings.loadType == AudioClipLoadType.Streaming) return;

        settings.loadType = AudioClipLoadType.Streaming;
        settings.compressionFormat = AudioCompressionFormat.Vorbis;
        settings.quality = 0.7f;
        importer.defaultSampleSettings = settings;
        importer.SaveAndReimport();
    }

    private static void BuildAudio()
    {
        ConfigureMusicImport("music_zone5");
        ConfigureMusicImport("music_boss");

        GameObject go = new GameObject("Zone5Audio");
        Zone5Audio audio = go.AddComponent<Zone5Audio>();

        audio.effects = new SfxEntry[]
        {
            MakeSfx(Sfx.PulseShot, "sfx_pulse_shot", 0.5f),
            MakeSfx(Sfx.PierceShot, "sfx_pierce_shot", 0.8f),
            MakeSfx(Sfx.ArcShot, "sfx_arc_shot", 0.6f),
            MakeSfx(Sfx.Hit, "sfx_hit", 0.45f),
            MakeSfx(Sfx.WeakHit, "sfx_weak_hit", 0.7f),
            MakeSfx(Sfx.EnemyDeath, "sfx_enemy_death", 0.8f),
            MakeSfx(Sfx.PlayerHurt, "sfx_player_hurt", 0.9f),
            MakeSfx(Sfx.Dodge, "sfx_dodge", 0.7f),
            MakeSfx(Sfx.DodgeAvoid, "sfx_dodge_avoid", 0.6f),
            MakeSfx(Sfx.PhaseShift, "sfx_phase_shift", 0.6f),
            MakeSfx(Sfx.EnemyShot, "sfx_enemy_shot", 0.5f),
            MakeSfx(Sfx.LaserOn, "sfx_laser_on", 0.5f),
            MakeSfx(Sfx.Alarm, "sfx_alarm", 0.7f),
            MakeSfx(Sfx.BossStrike, "sfx_boss_strike", 1f),
            MakeSfx(Sfx.CoreOpen, "sfx_core_open", 0.7f),
            MakeSfx(Sfx.BossPhase, "sfx_boss_phase", 0.9f),
            MakeSfx(Sfx.Checkpoint, "sfx_checkpoint", 0.8f),
            MakeSfx(Sfx.GameOver, "sfx_game_over", 0.9f),
            MakeSfx(Sfx.ZoneClear, "sfx_zone_clear", 0.9f),
            MakeSfx(Sfx.UiClick, "sfx_ui_click", 1f)
        };

        audio.zoneMusic = LoadClip("music_zone5");
        audio.bossMusic = LoadClip("music_boss");
    }

    private static Transform NewChild(Transform parent, string objName)
    {
        GameObject go = new GameObject(objName);
        go.transform.SetParent(parent, false);
        return go.transform;
    }

    private static EnemySpawn Spawn(GameObject prefab, float xOffset, float yOffset)
    {
        EnemySpawn spawn = new EnemySpawn();
        spawn.prefab = prefab;
        spawn.xOffset = xOffset;
        spawn.yOffset = yOffset;
        return spawn;
    }

    private static void ConfigureCameraBounds(Camera cam)
    {
        CameraFollow follow = cam.GetComponent<CameraFollow>();
        if (follow == null) return;

        float halfWidth = cam.orthographicSize * 16f / 9f;

        SerializedObject so = new SerializedObject(follow);
        so.FindProperty("useBounds").boolValue = true;
        so.FindProperty("minX").floatValue = LevelMinX + halfWidth;
        so.FindProperty("maxX").floatValue = BossArenaMaxX - halfWidth + 6f;
        so.FindProperty("minY").floatValue = -1000f;
        so.FindProperty("maxY").floatValue = 1000f;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // ------------------------------------------------------------------ Latar parallax

    private static void BuildBackground(Camera cam)
    {
        Color[] tints =
        {
            new Color(0.30f, 0.70f, 0.80f, 1f),
            new Color(0.45f, 0.95f, 0.95f, 1f),
            new Color(0.35f, 0.80f, 0.85f, 1f),
            new Color(0.25f, 0.60f, 0.70f, 1f),
            new Color(0.20f, 0.50f, 0.60f, 1f)
        };
        float[] speeds = { 0f, 0.05f, 0.15f, 0.30f, 0.50f };

        Transform root = new GameObject("Background").transform;
        float targetHeight = cam.orthographicSize * 2f * 1.15f;

        for (int i = 1; i <= 5; i++)
        {
            Sprite sprite = AssetDatabase.LoadAllAssetsAtPath(BackgroundArt + i + ".png").OfType<Sprite>().FirstOrDefault();
            if (sprite == null) continue;

            float k = targetHeight / sprite.bounds.size.y;
            float tileWidth = sprite.bounds.size.x * k;

            GameObject layer = new GameObject("Layer_" + i);
            layer.transform.SetParent(root, false);
            layer.transform.position = new Vector3(cam.transform.position.x, cam.transform.position.y, 5f);

            for (int c = 0; c < 3; c++)
            {
                GameObject tile = new GameObject("Tile_" + c);
                tile.transform.SetParent(layer.transform, false);
                tile.transform.localPosition = new Vector3((c - 1) * tileWidth, 0f, 0f);
                tile.transform.localScale = new Vector3(k, k, 1f);

                SpriteRenderer sr = tile.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.color = tints[i - 1];
                sr.sortingOrder = -10 + i;
                if (spriteMaterial != null) sr.sharedMaterial = spriteMaterial;
            }

            Zone5Parallax parallax = layer.AddComponent<Zone5Parallax>();
            parallax.speed = speeds[i - 1];
            parallax.tileWidth = tileWidth;
        }
    }

    // ------------------------------------------------------------------ Objek level

    private static GameObject MakeBox(string objName, Transform parent, Vector2 center, Vector2 size, Color color, int sortingOrder)
    {
        GameObject go = new GameObject(objName);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(center.x, center.y, 0f);
        go.transform.localScale = new Vector3(size.x, size.y, 1f);

        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = squareSprite;
        sr.color = color;
        sr.sortingOrder = sortingOrder;
        if (spriteMaterial != null) sr.sharedMaterial = spriteMaterial;
        return go;
    }

    // Dinding energi: padat (menahan pemain & musuh), nonaktif sampai dibutuhkan
    private static GameObject MakeBarrier(Transform parent, string objName, float x, float groundTop)
    {
        GameObject go = MakeBox(objName, parent, new Vector2(x, groundTop + 15f), new Vector2(0.8f, 30f),
                                new Color(TealColor.r, TealColor.g, TealColor.b, 0.35f), 3);
        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        box.size = Vector2.one;
        go.SetActive(false);
        return go;
    }

    private static Zone5Encounter MakeEncounter(Transform parent, string objName, int order, float x, float groundTop, EnemySpawn[] spawns)
    {
        GameObject go = new GameObject(objName);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(x, groundTop + 15f, 0f);

        BoxCollider2D trigger = go.AddComponent<BoxCollider2D>();
        trigger.isTrigger = true;
        trigger.size = new Vector2(2f, 30f);

        Zone5Encounter encounter = go.AddComponent<Zone5Encounter>();
        encounter.order = order;
        encounter.label = objName;
        encounter.spawns = spawns;
        encounter.advanceBarrier = MakeBarrier(parent, "Barrier_" + objName, x + ArenaLength, groundTop);
        return encounter;
    }

    private static void MakeLaser(Transform parent, string objName, float x, float groundTop, float startDelay)
    {
        Color warn = new Color(OrangeColor.r, OrangeColor.g, OrangeColor.b, 0.5f);

        // Balok laser
        GameObject beam = MakeBox(objName, parent, new Vector2(x, groundTop + LaserSize.y * 0.5f), LaserSize, warn, 2);
        BoxCollider2D box = beam.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = Vector2.one;

        LaserTrap trap = beam.AddComponent<LaserTrap>();
        trap.startDelay = startDelay;
        trap.damage = 1;

        // Tiang pemancar di kedua ujung
        Color pole = new Color(0.20f, 0.50f, 0.55f, 1f);
        float offset = LaserSize.x * 0.5f + 0.9f;
        MakeBox(objName + "_PylonL", parent, new Vector2(x - offset, groundTop + 1.5f), new Vector2(1.2f, 3f), pole, 1);
        MakeBox(objName + "_PylonR", parent, new Vector2(x + offset, groundTop + 1.5f), new Vector2(1.2f, 3f), pole, 1);
    }

    private static Zone5Checkpoint MakeCheckpoint(Transform parent, string objName, int index, float x, float groundTop)
    {
        GameObject root = new GameObject(objName);
        root.transform.SetParent(parent, false);
        root.transform.position = new Vector3(x, groundTop, 0f);

        BoxCollider2D trigger = root.AddComponent<BoxCollider2D>();
        trigger.isTrigger = true;
        trigger.offset = new Vector2(0f, 15f);
        trigger.size = new Vector2(3f, 30f);

        MakeBox(objName + "_Pole", root.transform, new Vector2(x, groundTop + 3.5f), new Vector2(0.8f, 7f),
                new Color(0.20f, 0.50f, 0.55f, 1f), 1);
        GameObject lamp = MakeBox(objName + "_Lamp", root.transform, new Vector2(x, groundTop + 7.6f),
                new Vector2(2.4f, 1.4f), BaseColor, 1);

        Zone5Checkpoint checkpoint = root.AddComponent<Zone5Checkpoint>();
        checkpoint.index = index;
        checkpoint.lamp = lamp.GetComponent<SpriteRenderer>();
        return checkpoint;
    }

    // ================================================================== HUD

    private static RectTransform NewRect(string objName, Transform parent)
    {
        GameObject go = new GameObject(objName, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    private static void SetRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 position, Vector2 size)
    {
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
    }

    private static Image NewImage(string objName, Transform parent, Color color)
    {
        RectTransform rt = NewRect(objName, parent);
        Image img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        return img;
    }

    private static TextMeshProUGUI NewText(string objName, Transform parent, string text, float size, Color color, TextAlignmentOptions align)
    {
        RectTransform rt = NewRect(objName, parent);
        TextMeshProUGUI t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        if (pixelFont != null) t.font = pixelFont;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.raycastTarget = false;
        return t;
    }

    private static Button NewButton(string objName, Transform parent, string label, Vector2 position, Vector2 size)
    {
        Image bg = NewImage(objName, parent, new Color(BaseColor.r, BaseColor.g, BaseColor.b, 0.95f));
        SetRect(bg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, size);
        Button button = bg.gameObject.AddComponent<Button>();
        button.targetGraphic = bg;

        TextMeshProUGUI text = NewText("Label", bg.transform, label, 30f, TealColor, TextAlignmentOptions.Center);
        SetRect(text.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        return button;
    }

    // Bar berbasis anchor: lebar "fill" diubah lewat anchorMax.x (lihat Zone5Hud)
    private static RectTransform NewBar(string objName, Transform parent, Vector2 position, Vector2 size, Color fillColor,
                                        Vector2 anchor, Vector2 pivot, out Image background)
    {
        background = NewImage(objName, parent, new Color(BaseColor.r, BaseColor.g, BaseColor.b, 0.85f));
        SetRect(background.rectTransform, anchor, anchor, pivot, position, size);

        Image fill = NewImage("Fill", background.transform, fillColor);
        // Inset 4 px di semua sisi; lebar diubah lewat anchorMax.x saat permainan berjalan
        SetRect(fill.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-8f, -8f));
        return fill.rectTransform;
    }

    private static Zone5Hud BuildHud()
    {
        GameObject canvasGo = new GameObject("HUD_Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        Zone5Hud hud = canvasGo.AddComponent<Zone5Hud>();
        Transform root = canvasGo.transform;
        Vector2 topLeft = new Vector2(0f, 1f);
        Vector2 topRight = new Vector2(1f, 1f);
        Vector2 topCenter = new Vector2(0.5f, 1f);
        Vector2 middle = new Vector2(0.5f, 0.5f);

        // ---- Pemain (kiri atas)
        TextMeshProUGUI nameText = NewText("PlayerName", root, "KAELEEN", 30f, TealColor, TextAlignmentOptions.Left);
        SetRect(nameText.rectTransform, topLeft, topLeft, topLeft, new Vector2(40f, -24f), new Vector2(400f, 40f));

        Image hpBg;
        hud.hpFill = NewBar("HealthBar", root, new Vector2(40f, -70f), new Vector2(480f, 38f), TealColor, topLeft, topLeft, out hpBg);
        hud.hpText = NewText("HealthText", hpBg.transform, "8 / 8", 24f, Color.white, TextAlignmentOptions.Center);
        SetRect(hud.hpText.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);

        // ---- Echo Fragments (kanan atas)
        hud.fragmentText = NewText("Fragments", root, "ECHO FRAGMENTS  0", 30f, OrangeColor, TextAlignmentOptions.Right);
        SetRect(hud.fragmentText.rectTransform, topRight, topRight, topRight, new Vector2(-40f, -30f), new Vector2(700f, 44f));

        // ---- Tujuan misi (tengah atas)
        hud.objectiveText = NewText("Objective", root, "ZONA 5 - Maju ke kanan", 30f, Color.white, TextAlignmentOptions.Center);
        SetRect(hud.objectiveText.rectTransform, topCenter, topCenter, topCenter, new Vector2(0f, -140f), new Vector2(1400f, 44f));

        // ---- Pesan besar di tengah
        hud.messageText = NewText("Message", root, "", 64f, TealColor, TextAlignmentOptions.Center);
        SetRect(hud.messageText.rectTransform, middle, middle, middle, new Vector2(0f, 220f), new Vector2(1700f, 120f));

        // ---- Panah GO
        TextMeshProUGUI arrow = NewText("GoArrow", root, "GO >>", 80f, OrangeColor, TextAlignmentOptions.Right);
        SetRect(arrow.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-60f, 0f), new Vector2(400f, 120f));
        hud.goArrow = arrow.gameObject;

        // ---- Bar bos (bawah tengah)
        RectTransform bossPanel = NewRect("BossPanel", root);
        SetRect(bossPanel, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(900f, 110f));
        hud.bossPanel = bossPanel.gameObject;

        hud.bossNameText = NewText("BossName", bossPanel, "ORACLE ENFORCER", 32f, OrangeColor, TextAlignmentOptions.Left);
        SetRect(hud.bossNameText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(420f, 44f));
        hud.bossPhaseText = NewText("BossPhase", bossPanel, "FASE 1 / 3", 28f, Color.white, TextAlignmentOptions.Right);
        SetRect(hud.bossPhaseText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(250f, 44f));
        hud.bossWeaknessText = NewText("BossWeakness", bossPanel, "KELEMAHAN: PULSE", 28f, TealColor, TextAlignmentOptions.Center);
        SetRect(hud.bossWeaknessText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(420f, 44f));

        Image bossBg;
        hud.bossFill = NewBar("BossHealthBar", bossPanel, Vector2.zero, new Vector2(900f, 40f), OrangeColor,
                              new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), out bossBg);

        // ---- Mode senjata (kiri bawah): slot 1/2/3 = Pulse/Pierce/Arc
        Vector2 bottomLeft = new Vector2(0f, 0f);
        string[] slotNames = { "1  PULSE", "2  PIERCE", "3  ARC" };
        hud.weaponSlotBg = new Image[3];
        hud.weaponSlotText = new TMP_Text[3];
        for (int i = 0; i < 3; i++)
        {
            Image slot = NewImage("WeaponSlot_" + (i + 1), root, new Color(BaseColor.r, BaseColor.g, BaseColor.b, 0.8f));
            SetRect(slot.rectTransform, bottomLeft, bottomLeft, bottomLeft, new Vector2(40f + i * 155f, 40f), new Vector2(150f, 58f));

            Image stripe = NewImage("Stripe", slot.transform, WeaponModeInfo.ColorOf((WeaponMode)i));
            SetRect(stripe.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(10f, 0f));

            TextMeshProUGUI label = NewText("Label", slot.transform, slotNames[i], 24f, Color.white, TextAlignmentOptions.Center);
            SetRect(label.rectTransform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), new Vector2(5f, 0f), new Vector2(-10f, 0f));

            hud.weaponSlotBg[i] = slot;
            hud.weaponSlotText[i] = label;
        }

        // ---- Cooldown Dodge
        Image dodgeBg;
        hud.dodgeFill = NewBar("DodgeBar", root, new Vector2(40f, 108f), new Vector2(305f, 20f), TealColor, bottomLeft, bottomLeft, out dodgeBg);
        TextMeshProUGUI dodgeLabel = NewText("DodgeLabel", root, "DODGE [SHIFT]", 18f, Color.white, TextAlignmentOptions.Left);
        SetRect(dodgeLabel.rectTransform, bottomLeft, bottomLeft, bottomLeft, new Vector2(355f, 104f), new Vector2(150f, 30f));

        // ---- Petunjuk kontrol (hilang sendiri setelah beberapa detik)
        hud.controlsText = NewText("Controls", root,
            "A/D gerak | SPACE lompat | J / KLIK KIRI tembak (tahan) | 1 2 3 / Q E / RODA MOUSE ganti senjata | SHIFT / K / KLIK KANAN dodge",
            22f, new Color(1f, 1f, 1f, 0.85f), TextAlignmentOptions.Left);
        SetRect(hud.controlsText.rectTransform, bottomLeft, bottomLeft, bottomLeft, new Vector2(40f, 150f), new Vector2(1700f, 32f));

        // ---- Game Over
        Image over = NewImage("GameOverPanel", root, new Color(0f, 0f, 0f, 0.78f));
        SetRect(over.rectTransform, Vector2.zero, Vector2.one, middle, Vector2.zero, Vector2.zero);
        hud.gameOverPanel = over.gameObject;

        TextMeshProUGUI overTitle = NewText("Title", over.transform, "GAME OVER", 100f, OrangeColor, TextAlignmentOptions.Center);
        SetRect(overTitle.rectTransform, middle, middle, middle, new Vector2(0f, 200f), new Vector2(1400f, 140f));
        hud.gameOverText = NewText("Reason", over.transform, "", 36f, Color.white, TextAlignmentOptions.Center);
        SetRect(hud.gameOverText.rectTransform, middle, middle, middle, new Vector2(0f, 40f), new Vector2(1400f, 160f));
        hud.retryButton = NewButton("RetryButton", over.transform, "ULANGI (R)", new Vector2(-250f, -160f), new Vector2(440f, 84f));
        hud.gameOverMenuButton = NewButton("MenuButton", over.transform, "MENU UTAMA", new Vector2(250f, -160f), new Vector2(440f, 84f));

        // ---- Zone Clear
        Image clear = NewImage("ZoneClearPanel", root, new Color(0f, 0f, 0f, 0.72f));
        SetRect(clear.rectTransform, Vector2.zero, Vector2.one, middle, Vector2.zero, Vector2.zero);
        hud.clearPanel = clear.gameObject;

        TextMeshProUGUI clearTitle = NewText("Title", clear.transform, "MISI BERHASIL", 100f, TealColor, TextAlignmentOptions.Center);
        SetRect(clearTitle.rectTransform, middle, middle, middle, new Vector2(0f, 220f), new Vector2(1500f, 140f));
        hud.clearText = NewText("Summary", clear.transform, "", 40f, Color.white, TextAlignmentOptions.Center);
        SetRect(hud.clearText.rectTransform, middle, middle, middle, new Vector2(0f, 60f), new Vector2(1500f, 240f));
        hud.clearNextButton = NewButton("NextZoneButton", clear.transform, "MISI BERIKUTNYA", new Vector2(0f, -120f), new Vector2(520f, 84f));
        hud.clearRetryButton = NewButton("ReplayButton", clear.transform, "MAIN LAGI (R)", new Vector2(-250f, -230f), new Vector2(440f, 84f));
        hud.clearMenuButton = NewButton("ClearMenuButton", clear.transform, "MENU UTAMA", new Vector2(250f, -230f), new Vector2(440f, 84f));

        // Elemen yang tersembunyi saat awal permainan
        hud.goArrow.SetActive(false);
        hud.controlsText.gameObject.SetActive(false);
        hud.bossPanel.SetActive(false);
        hud.messageText.gameObject.SetActive(false);
        hud.gameOverPanel.SetActive(false);
        hud.clearPanel.SetActive(false);

        return hud;
    }

    // ================================================================== Build Settings

    // Pastikan scene-scene zona ada (dan aktif) di Build Settings. Urutan yang sudah ada tidak diubah.
    // Dibutuhkan agar pindah zona (ZoneRoute / FinishGate / tombol Lanjut) bisa memuat scene berdasarkan nama.
    private static void EnsureScenesInBuild(params string[] scenePaths)
    {
        List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes.ToList();

        for (int i = 0; i < scenePaths.Length; i++)
        {
            string path = scenePaths[i];
            int index = scenes.FindIndex(sc => sc.path == path);

            if (index < 0) scenes.Add(new EditorBuildSettingsScene(path, true));
            else if (!scenes[index].enabled) scenes[index] = new EditorBuildSettingsScene(path, true);
        }

        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
