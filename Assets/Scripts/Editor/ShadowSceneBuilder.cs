using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

// Menu: Shadow Platformer > Build Scene
// Creates Assets/Scenes/ShadowPlatformer.unity with everything wired up:
// white camera, Ground tilemap + colliders on a "Ground" layer, Level (receiver + level),
// Player, SpawnPoint and Goal. Safe to run again (it rebuilds the scene and reuses assets).
public static class ShadowSceneBuilder
{
    const string ArtDir    = "Assets/ShadowPlatformer";
    const string ScenePath = "Assets/Scenes/ShadowPlatformer.unity";
    const string LayerName = "Ground";
    const int GridW = 64, GridH = 36;

    [MenuItem("Shadow Platformer/Build Scene")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        int groundLayer = EnsureLayer(LayerName);
        if (groundLayer < 0)
        {
            EditorUtility.DisplayDialog("Shadow Platformer", "No free user layer for 'Ground'.", "OK");
            return;
        }

        Directory.CreateDirectory(ArtDir);
        Sprite square = MakeSprite("Square", (x, y) => Color.white);
        Sprite playerSprite = MakeSprite("Player", PlayerPixel);
        Sprite goalSprite = MakeSprite("Goal", GoalPixel);
        Tile tile = MakeTile(square);

        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        var defaultLight = GameObject.Find("Directional Light");
        if (defaultLight != null) Object.DestroyImmediate(defaultLight);

        // Camera: white background, orthographic, fitted to the grid
        var cam = Camera.main;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.white;
        cam.orthographic = true;
        cam.orthographicSize = GridH / 2f;
        cam.transform.position = new Vector3(GridW / 2f, GridH / 2f, -10f);

        // Grid + Ground tilemap
        var gridGo = new GameObject("Grid", typeof(Grid));
        var groundGo = new GameObject("Ground");
        groundGo.transform.SetParent(gridGo.transform, false);
        groundGo.layer = groundLayer;
        var tilemap = groundGo.AddComponent<Tilemap>();
        groundGo.AddComponent<TilemapRenderer>();
        var rb = groundGo.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Static;
        var composite = groundGo.AddComponent<CompositeCollider2D>();
        composite.geometryType = CompositeCollider2D.GeometryType.Polygons;
        var tmc = groundGo.AddComponent<TilemapCollider2D>();
        tmc.compositeOperation = Collider2D.CompositeOperation.Merge;

        // Level
        var levelGo = new GameObject("Level");
        var receiver = levelGo.AddComponent<ShadowGridReceiver>();
        var level = levelGo.AddComponent<ShadowLevel>();
        level.receiver = receiver;
        level.tilemap = tilemap;
        level.solidTile = tile;

        // Spawn point (top-left)
        var spawn = new GameObject("SpawnPoint").transform;
        spawn.position = new Vector3(4f, GridH - 4f, 0f);

        // Player
        var playerGo = new GameObject("Player");
        playerGo.transform.position = spawn.position;
        var psr = playerGo.AddComponent<SpriteRenderer>();
        psr.sprite = playerSprite;
        psr.sortingOrder = 10;
        var prb = playerGo.AddComponent<Rigidbody2D>();
        prb.gravityScale = 3f;
        var box = playerGo.AddComponent<BoxCollider2D>();
        box.size = new Vector2(0.8f, 0.9f);
        var player = playerGo.AddComponent<ShadowPlayer>();
        player.level = level;
        player.spawnPoint = spawn;
        player.groundMask = 1 << groundLayer;

        // Goal (top-right)
        var goalGo = new GameObject("Goal");
        goalGo.transform.position = new Vector3(GridW - 4f, GridH - 8f, 0f);
        var gsr = goalGo.AddComponent<SpriteRenderer>();
        gsr.sprite = goalSprite;
        gsr.sortingOrder = 5;
        var gcol = goalGo.AddComponent<BoxCollider2D>();
        gcol.isTrigger = true;
        goalGo.AddComponent<Goal>();

        Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
        EditorSceneManager.SaveScene(scene, ScenePath);

        var scenes = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
        scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();

        Selection.activeGameObject = levelGo;
        Debug.Log($"Shadow Platformer scene built: {ScenePath}. Start TouchDesigner (or fake_shadow_sender.py) and press Play.");
    }

    // ---------- helpers ----------

    static int EnsureLayer(string name)
    {
        int existing = LayerMask.NameToLayer(name);
        if (existing >= 0) return existing;

        var tagManager = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
        var layers = tagManager.FindProperty("layers");
        for (int i = 6; i < layers.arraySize; i++)
        {
            var p = layers.GetArrayElementAtIndex(i);
            if (string.IsNullOrEmpty(p.stringValue))
            {
                p.stringValue = name;
                tagManager.ApplyModifiedProperties();
                return i;
            }
        }
        return -1;
    }

    static Sprite MakeSprite(string name, System.Func<int, int, Color> pixel)
    {
        string path = $"{ArtDir}/{name}.png";
        if (!File.Exists(path))
        {
            var tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
            for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
                tex.SetPixel(x, y, pixel(x, y));
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
        }

        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 16;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.alphaIsTransparency = true;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static Tile MakeTile(Sprite sprite)
    {
        string path = $"{ArtDir}/ShadowTile.asset";
        var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
        if (tile == null)
        {
            tile = ScriptableObject.CreateInstance<Tile>();
            AssetDatabase.CreateAsset(tile, path);
        }
        tile.sprite = sprite;
        tile.color = new Color(0.88f, 0.94f, 1f);   // very pale blue: the webcam must NOT see it as shadow
        tile.colliderType = Tile.ColliderType.Grid;
        EditorUtility.SetDirty(tile);
        AssetDatabase.SaveAssets();
        return tile;
    }

    // Bright orange little guy with white eyes (no dark pixels, so the webcam ignores him).
    static Color PlayerPixel(int x, int y)
    {
        var clear = new Color(0, 0, 0, 0);
        var body = new Color(1f, 0.5f, 0.1f);
        var light = new Color(1f, 0.75f, 0.35f);
        if (x < 2 || x > 13 || y > 14) return clear;
        if (y < 3 && (x == 5 || x == 6 || x == 9 || x == 10)) return body;   // feet
        if (y < 3) return clear;
        if (y >= 9 && y <= 11 && (x == 5 || x == 6 || x == 9 || x == 10)) return Color.white; // eyes
        if (y > 12) return light;
        return body;
    }

    // Gold flag on a pale pole.
    static Color GoalPixel(int x, int y)
    {
        var clear = new Color(0, 0, 0, 0);
        if (x == 3 || x == 4) return new Color(0.85f, 0.85f, 0.9f);           // pole
        if (x > 4 && x < 14 && y >= 8 && y < 15) return new Color(1f, 0.8f, 0.1f); // flag
        return clear;
    }
}
