using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// One click builds the whole game: pixel-art sprites, prefabs, level, camera, player, scene.
/// Menu:  Mario Game > Build Everything
/// </summary>
public static class GameBuilder
{
    public const string ArtDir = "Assets/Art";
    public const string PrefabDir = "Assets/Prefabs";
    public const string SceneDir = "Assets/Scenes";
    public const string ScenePath = "Assets/Scenes/Level1.unity";

    const int W = 150;   // level width in tiles
    const int H = 16;    // level height in tiles

    // ---------------------------------------------------------------- palette
    static readonly Dictionary<char, Color32> Pal = new Dictionary<char, Color32>
    {
        { 'R', new Color32(216, 40, 40, 255) },
        { 'S', new Color32(255, 206, 160, 255) },
        { 'B', new Color32(110, 60, 20, 255) },
        { 'D', new Color32(130, 70, 25, 255) },
        { 'U', new Color32(40, 70, 220, 255) },
        { 'Y', new Color32(255, 220, 40, 255) },
        { 'W', new Color32(255, 255, 255, 255) },
        { 'K', new Color32(20, 20, 20, 255) },
        { 'T', new Color32(245, 210, 150, 255) },
        { 'G', new Color32(60, 190, 60, 255) },
        { 'g', new Color32(25, 110, 40, 255) },
        { 'A', new Color32(190, 190, 200, 255) },
        { 'O', new Color32(230, 130, 30, 255) },
        { 'L', new Color32(190, 110, 50, 255) },
    };

    // ---------------------------------------------------------------- pixel art
    static readonly string[] HeroRows =
    {
        "................",
        "....RRRRRR......",
        "...RRRRRRRRR....",
        "...DDDSSKS......",
        "..DSDSSSKSSS....",
        "..DSDDSSSKSSS...",
        "...DDSSSSKKKK...",
        "......SSSSSS....",
        "...RRURRRRRR....",
        "..RRRURRURRR....",
        "..RRRUUUUUURRR..",
        "..SSUUYUUYUUSS..",
        "..SSSUUUUUUSSS..",
        "....UUUUUUUU....",
        "...BBBB..BBBB...",
        "..BBBBB..BBBBB..",
    };

    static readonly string[] EnemyRows =
    {
        "................",
        "................",
        "......DDDD......",
        "....DDDDDDDD....",
        "...DDDDDDDDDD...",
        "..DDDDDDDDDDDD..",
        "..DDWWDDDDWWDD..",
        ".DDDWKDDDDKWDDD.",
        ".DDDDDDDDDDDDDD.",
        "..DDDDDDDDDDDD..",
        "....TTTTTTTT....",
        "....TTTTTTTT....",
        "...TTTTTTTTTT...",
        "...BBBB..BBBB...",
        "..BBBBB..BBBBB..",
        "................",
    };

    static readonly string[] MushroomRows =
    {
        "................",
        "................",
        "......RRRR......",
        "....RRRRRRRR....",
        "...RRWWRRRRWWR..",
        "..RRWWWRRRRWWWR.",
        "..RWWWWRRRRWWWWR",
        "..RRWWWRRRRWWWRR",
        ".RRRRRRRRRRRRRR.",
        "....TTTTTTTT....",
        "....TTKTTTTKTT..",
        "....TTKTTTTKTT..",
        "....TTTTTTTTTT..",
        ".....TTTTTTTT...",
        "................",
        "................",
    };

    static readonly string[] FlagTopRows =
    {
        "......YYY.......",
        "..GGGGGAA.......",
        "..GGGGGAA.......",
        "...GGGGAA.......",
        "....GGGAA.......",
        ".....GGAA.......",
        ".......AA.......", ".......AA.......", ".......AA.......", ".......AA.......",
        ".......AA.......", ".......AA.......", ".......AA.......", ".......AA.......",
        ".......AA.......", ".......AA.......",
    };

    static readonly string[] PoleRows =
    {
        ".......AA.......", ".......AA.......", ".......AA.......", ".......AA.......",
        ".......AA.......", ".......AA.......", ".......AA.......", ".......AA.......",
        ".......AA.......", ".......AA.......", ".......AA.......", ".......AA.......",
        ".......AA.......", ".......AA.......", ".......AA.......", ".......AA.......",
    };

    static readonly string[] QMask =
    {
        ".KKK.",
        "K...K",
        "....K",
        "..KK.",
        "..K..",
        ".....",
        "..K..",
    };

    class Sprites
    {
        public Sprite hero, heroWalk, heroJump, enemy, grass, dirt, brick, question, used, hard, pipe;
        public Sprite coin, mushroom, pole, flagTop, cloud, debris;
    }

    // ================================================================ MENU
    [MenuItem("Mario Game/Build Everything (art + prefabs + level)")]
    public static void BuildEverything()
    {
        Directory.CreateDirectory(ArtDir);
        Directory.CreateDirectory(PrefabDir);
        Directory.CreateDirectory(SceneDir);
        AssetDatabase.Refresh();

        EditorUtility.DisplayProgressBar("Building game", "Drawing sprites...", 0.2f);
        Sprites sp = MakeSprites();

        EditorUtility.DisplayProgressBar("Building game", "Creating prefabs...", 0.5f);
        GameObject mushroomPrefab = MakeMushroomPrefab(sp);

        EditorUtility.DisplayProgressBar("Building game", "Building level...", 0.7f);
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        BuildScene(sp, mushroomPrefab);

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        EditorUtility.ClearProgressBar();

        EditorUtility.DisplayDialog("Mario-style game ready!",
            "Everything was generated.\n\nPress the PLAY button.\n\n" +
            "Arrows / A D = move     Space / W / Z = jump\nShift / X = run     Enter = restart",
            "Let's play!");
    }

    [MenuItem("Mario Game/Open Level 1")]
    public static void OpenLevel()
    {
        if (File.Exists(ScenePath)) EditorSceneManager.OpenScene(ScenePath);
        else BuildEverything();
    }

    // ================================================================ SPRITES
    static Sprites MakeSprites()
    {
        var s = new Sprites();

        s.hero = FromRows("hero", HeroRows);
        var walk = (string[])HeroRows.Clone();
        walk[14] = "....BBBB..BBB...";
        walk[15] = "...BBBBB...BBBB.";
        s.heroWalk = FromRows("hero_walk", walk);
        var jump = (string[])HeroRows.Clone();
        jump[14] = "...BBBB...BBBB..";
        jump[15] = "..BBBB.....BBBB.";
        s.heroJump = FromRows("hero_jump", jump);

        s.enemy = FromRows("enemy", EnemyRows);
        s.mushroom = FromRows("mushroom", MushroomRows);
        s.pole = FromRows("flag_pole", PoleRows);
        s.flagTop = FromRows("flag_top", FlagTopRows);

        // ground with grass on top
        s.grass = Procedural("tile_grass", 16, 16, (x, y) =>
        {
            if (y == 0) return new Color32(120, 225, 90, 255);
            if (y < 3) return new Color32(60, 170, 50, 255);
            return Dirt(x, y);
        });
        s.dirt = Procedural("tile_dirt", 16, 16, Dirt);

        s.brick = Procedural("tile_brick", 16, 16, (x, y) =>
        {
            bool mortar = (y % 4 == 3) || ((x + ((y / 4) % 2 == 0 ? 0 : 4)) % 8 == 0);
            return mortar ? new Color32(90, 40, 20, 255) : new Color32(200, 90, 40, 255);
        });

        s.question = Procedural("tile_question", 16, 16, (x, y) =>
        {
            if (x == 0 || x == 15 || y == 0 || y == 15) return new Color32(120, 60, 10, 255);
            if ((x == 2 || x == 13) && (y == 2 || y == 13)) return new Color32(150, 90, 20, 255);
            int mx = x - 5, my = y - 4;
            if (mx >= 0 && mx < 5 && my >= 0 && my < 7 && QMask[my][mx] == 'K') return new Color32(110, 50, 0, 255);
            if (y == 1) return new Color32(255, 235, 130, 255);
            return new Color32(250, 190, 30, 255);
        });

        s.used = Procedural("tile_used", 16, 16, (x, y) =>
        {
            if (x == 0 || x == 15 || y == 0 || y == 15) return new Color32(70, 40, 20, 255);
            if ((x == 2 || x == 13) && (y == 2 || y == 13)) return new Color32(100, 60, 30, 255);
            return new Color32(140, 90, 50, 255);
        });

        s.hard = Procedural("tile_hard", 16, 16, (x, y) =>
        {
            if (x < 2 || y < 2) return new Color32(205, 200, 190, 255);
            if (x > 13 || y > 13) return new Color32(90, 85, 80, 255);
            return new Color32(150, 140, 130, 255);
        });

        s.pipe = Procedural("tile_pipe", 16, 16, (x, y) =>
        {
            if (x == 0 || x == 15 || y == 0 || y == 15) return new Color32(10, 70, 20, 255);
            if (x >= 3 && x <= 4) return new Color32(140, 230, 140, 255);
            if (x >= 11 && x <= 13) return new Color32(20, 120, 40, 255);
            return new Color32(40, 170, 60, 255);
        });

        s.coin = Procedural("coin", 16, 16, (x, y) =>
        {
            float dx = (x - 7.5f) / 4.2f, dy = (y - 7.5f) / 6.8f;
            float d = dx * dx + dy * dy;
            if (d > 1f) return new Color32(0, 0, 0, 0);
            if (d > 0.7f) return new Color32(200, 130, 0, 255);
            if (Mathf.Abs(x - 7.5f) < 1.2f) return new Color32(255, 245, 160, 255);
            return new Color32(255, 200, 20, 255);
        });

        s.debris = Procedural("debris", 8, 8, (x, y) =>
        {
            bool mortar = (x == 0 || y == 0 || x == 7 || y == 7);
            return mortar ? new Color32(90, 40, 20, 255) : new Color32(200, 90, 40, 255);
        });

        s.cloud = Procedural("cloud", 48, 24, (x, y) =>
        {
            int yb = 23 - y; // bottom-up
            bool inside = Circle(x, yb, 12, 8, 8) || Circle(x, yb, 24, 12, 11) || Circle(x, yb, 37, 8, 8)
                          || (yb <= 8 && x >= 8 && x <= 40);
            if (!inside) return new Color32(0, 0, 0, 0);
            return yb < 3 ? new Color32(215, 230, 250, 255) : new Color32(255, 255, 255, 255);
        });

        return s;
    }

    static bool Circle(int x, int y, int cx, int cy, int r)
    {
        int dx = x - cx, dy = y - cy;
        return dx * dx + dy * dy <= r * r;
    }

    static Color32 Dirt(int x, int y)
    {
        if ((x * 7 + y * 13) % 11 == 0) return new Color32(120, 65, 25, 255);
        return new Color32(170, 100, 40, 255);
    }

    static Sprite FromRows(string name, string[] rows)
    {
        int h = rows.Length, w = rows[0].Length;
        return Procedural(name, w, h, (x, y) =>
        {
            char ch = x < rows[y].Length ? rows[y][x] : '.';
            Color32 c;
            return Pal.TryGetValue(ch, out c) ? c : new Color32(0, 0, 0, 0);
        });
    }

    /// <param name="f">(x, yFromTop) -> colour</param>
    static Sprite Procedural(string name, int w, int h, System.Func<int, int, Color32> f)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                px[(h - 1 - y) * w + x] = f(x, y);
        tex.SetPixels32(px);
        tex.Apply();

        string path = ArtDir + "/" + name + ".png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

        var ti = (TextureImporter)AssetImporter.GetAtPath(path);
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.spritePixelsPerUnit = 16;
        ti.filterMode = FilterMode.Point;
        ti.mipmapEnabled = false;
        ti.alphaIsTransparency = true;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    // ================================================================ PREFABS
    static GameObject MakeMushroomPrefab(Sprites sp)
    {
        var go = new GameObject("Mushroom");
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sp.mushroom;
        sr.sortingOrder = 1; // behind the block so it "pops out"
        var rb = go.AddComponent<Rigidbody2D>();
        rb.gravityScale = 3f;
        rb.freezeRotation = true;
        var bc = go.AddComponent<BoxCollider2D>();
        bc.size = new Vector2(0.8f, 0.8f);
        bc.offset = new Vector2(0f, -0.05f);
        go.AddComponent<PowerUpMushroom>();
        var prefab = PrefabUtility.SaveAsPrefabAsset(go, PrefabDir + "/Mushroom.prefab");
        Object.DestroyImmediate(go);
        return prefab;
    }

    // ================================================================ LEVEL MAP
    // Legend:  # ground   S stair block   P pipe   B brick   ? coin block   M mushroom block
    //          c coin     e enemy         F pole   T flag top @ player start
    static char[,] BuildMap()
    {
        var m = new char[W, H];
        for (int x = 0; x < W; x++) for (int y = 0; y < H; y++) m[x, y] = ' ';

        // ground with 3 pits
        int[][] pits = { new[] { 38, 40 }, new[] { 72, 75 }, new[] { 108, 110 } };
        for (int x = 0; x < W; x++)
        {
            bool pit = false;
            foreach (var p in pits) if (x >= p[0] && x <= p[1]) pit = true;
            if (!pit) { m[x, 0] = '#'; m[x, 1] = '#'; }
        }

        // blocks
        m[12, 4] = '?';
        m[18, 4] = 'B'; m[19, 4] = '?'; m[20, 4] = 'B'; m[21, 4] = 'M'; m[22, 4] = 'B';
        m[20, 7] = '?';
        for (int x = 58; x <= 64; x++) m[x, 4] = (x == 60) ? '?' : 'B';
        for (int x = 61; x <= 65; x++) m[x, 7] = 'B';
        m[63, 7] = 'M';
        m[73, 4] = 'B'; m[74, 4] = 'B';
        for (int x = 100; x <= 104; x++) m[x, 4] = (x % 2 == 0) ? '?' : 'B';
        m[102, 4] = 'M';
        for (int x = 114; x <= 120; x++) m[x, 4] = (x == 117) ? '?' : 'B';

        // pipes (x, height)
        Pipe(m, 30, 2); Pipe(m, 52, 3); Pipe(m, 88, 2); Pipe(m, 96, 3);

        // stairs
        for (int i = 0; i < 6; i++) for (int j = 0; j <= i; j++) m[128 + i, 2 + j] = 'S';

        // flag pole
        for (int y = 2; y <= 9; y++) m[140, y] = 'F';
        m[140, 10] = 'T';

        // enemies
        foreach (int ex in new[] { 26, 35, 45, 58, 66, 80, 84, 93, 101, 118, 122 }) Put(m, ex, 2, 'e');

        // coins
        for (int x = 8; x <= 11; x++) Put(m, x, 2, 'c');
        for (int x = 18; x <= 22; x++) Put(m, x, 5, 'c');
        Put(m, 38, 5, 'c'); Put(m, 39, 6, 'c'); Put(m, 40, 5, 'c');
        for (int x = 61; x <= 65; x++) Put(m, x, 8, 'c');
        Put(m, 72, 6, 'c'); Put(m, 73, 7, 'c'); Put(m, 74, 7, 'c'); Put(m, 75, 6, 'c');
        for (int x = 100; x <= 104; x++) Put(m, x, 5, 'c');
        Put(m, 108, 5, 'c'); Put(m, 109, 6, 'c'); Put(m, 110, 5, 'c');
        for (int x = 114; x <= 120; x++) Put(m, x, 5, 'c');
        for (int i = 0; i < 4; i++) Put(m, 123 + i, 2, 'c');

        m[3, 2] = '@';
        return m;
    }

    static void Pipe(char[,] m, int x, int height)
    {
        for (int i = 0; i < 2; i++) for (int y = 2; y < 2 + height; y++) m[x + i, y] = 'P';
    }

    static void Put(char[,] m, int x, int y, char c)
    {
        if (x >= 0 && x < W && y >= 0 && y < H && m[x, y] == ' ') m[x, y] = c;
    }

    static bool IsSolid(char c) { return c == '#' || c == 'S' || c == 'P'; }
    static bool IsBlockLike(char c) { return IsSolid(c) || c == 'B' || c == '?' || c == 'M'; }

    // ================================================================ SCENE
    static void BuildScene(Sprites sp, GameObject mushroomPrefab)
    {
        char[,] m = BuildMap();

        var level = new GameObject("Level").transform;
        var objects = new GameObject("Objects").transform;
        var bg = new GameObject("Background").transform;

        // ----- tiles + interactive things
        Vector3 playerPos = new Vector3(3.5f, 2.55f, 0f);
        float flagX = 140.5f;

        for (int x = 0; x < W; x++)
            for (int y = 0; y < H; y++)
            {
                char ch = m[x, y];
                if (ch == ' ') continue;
                Vector3 pos = new Vector3(x + 0.5f, y + 0.5f, 0f);

                switch (ch)
                {
                    case '#':
                        bool top = !(y + 1 < H && IsBlockLike(m[x, y + 1]));
                        Visual("Ground", top ? sp.grass : sp.dirt, pos, level, 0);
                        break;
                    case 'S': Visual("Stair", sp.hard, pos, level, 0); break;
                    case 'P': Visual("Pipe", sp.pipe, pos, level, 0); break;
                    case 'B':
                        {
                            var g = Solid("Brick", sp.brick, pos, objects, 2);
                            g.AddComponent<Brick>().debrisSprite = sp.debris;
                            break;
                        }
                    case '?':
                    case 'M':
                        {
                            var g = Solid(ch == '?' ? "QuestionBlock" : "MushroomBlock", sp.question, pos, objects, 2);
                            var qb = g.AddComponent<QuestionBlock>();
                            qb.content = ch == '?' ? QuestionBlock.Content.Coin : QuestionBlock.Content.Mushroom;
                            qb.usedSprite = sp.used;
                            qb.coinSprite = sp.coin;
                            qb.mushroomPrefab = mushroomPrefab;
                            break;
                        }
                    case 'F': Visual("Pole", sp.pole, pos, level, 1); break;
                    case 'T': Visual("PoleTop", sp.flagTop, pos, level, 1); flagX = pos.x; break;
                    case 'c':
                        {
                            var g = Visual("Coin", sp.coin, pos, objects, 3);
                            var cc = g.AddComponent<CircleCollider2D>();
                            cc.radius = 0.35f;
                            cc.isTrigger = true;
                            g.AddComponent<Coin>();
                            break;
                        }
                    case 'e':
                        {
                            var g = Visual("Enemy", sp.enemy, pos + new Vector3(0f, 0.07f, 0f), objects, 5);
                            var rb = g.AddComponent<Rigidbody2D>();
                            rb.gravityScale = 3f;
                            rb.freezeRotation = true;
                            var bc = g.AddComponent<BoxCollider2D>();
                            bc.size = new Vector2(0.8f, 0.8f);
                            bc.offset = new Vector2(0f, -0.05f);
                            g.AddComponent<Enemy>();
                            break;
                        }
                    case '@': playerPos = new Vector3(x + 0.5f, y + 0.55f, 0f); break;
                }
            }

        // ----- merged colliders for ground / stairs / pipes (no snagging on seams)
        var colHolder = new GameObject("SolidColliders");
        for (int y = 0; y < H; y++)
        {
            int x = 0;
            while (x < W)
            {
                if (!IsSolid(m[x, y])) { x++; continue; }
                int x0 = x;
                while (x < W && IsSolid(m[x, y])) x++;
                var bc = colHolder.AddComponent<BoxCollider2D>();
                bc.size = new Vector2(x - x0, 1f);
                bc.offset = new Vector2(x0 + (x - x0) / 2f, y + 0.5f);
            }
        }

        // ----- invisible walls at both ends of the level
        var walls = new GameObject("Walls");
        var left = walls.AddComponent<BoxCollider2D>();
        left.size = new Vector2(1f, 60f); left.offset = new Vector2(-0.5f, 10f);
        var right = walls.AddComponent<BoxCollider2D>();
        right.size = new Vector2(1f, 60f); right.offset = new Vector2(W + 0.5f, 10f);

        // ----- goal trigger
        var goal = new GameObject("GoalFlag");
        goal.transform.position = new Vector3(flagX, 6.5f, 0f);
        var gb = goal.AddComponent<BoxCollider2D>();
        gb.size = new Vector2(0.8f, 9f);
        gb.isTrigger = true;
        goal.AddComponent<GoalFlag>();

        // ----- decoration: clouds
        float[,] clouds = { { 10, 11 }, { 35, 12 }, { 58, 10.5f }, { 85, 11.5f }, { 112, 10.5f }, { 138, 12 }, { 22, 9.5f }, { 98, 9.8f } };
        for (int i = 0; i < clouds.GetLength(0); i++)
            Visual("Cloud", sp.cloud, new Vector3(clouds[i, 0], clouds[i, 1], 0f), bg, -10);

        // ----- player
        var pgo = new GameObject("Player");
        pgo.transform.position = playerPos;
        var psr = pgo.AddComponent<SpriteRenderer>();
        psr.sprite = sp.hero;
        psr.sortingOrder = 10;
        var prb = pgo.AddComponent<Rigidbody2D>();
        prb.gravityScale = 3f;
        prb.freezeRotation = true;
        var pbc = pgo.AddComponent<BoxCollider2D>();
        pbc.size = new Vector2(0.65f, 0.88f);
        pbc.offset = new Vector2(0f, -0.05f);
        var pc = pgo.AddComponent<PlayerController>();
        pc.idleSprite = sp.hero;
        pc.walkSprite = sp.heroWalk;
        pc.jumpSprite = sp.heroJump;

        // ----- camera
        var cgo = new GameObject("Main Camera");
        cgo.tag = "MainCamera";
        var cam = cgo.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 7f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color32(92, 148, 252, 255);
        cgo.AddComponent<AudioListener>();
        cgo.transform.position = new Vector3(12f, 7f, -10f);
        var cf = cgo.AddComponent<CameraFollow>();
        cf.target = pgo.transform;
        cf.levelWidth = W;

        // ----- game manager
        var gm = new GameObject("GameManager");
        gm.AddComponent<GameManager>().player = pc;
    }

    static GameObject Visual(string name, Sprite s, Vector3 pos, Transform parent, int order)
    {
        var g = new GameObject(name);
        g.transform.SetParent(parent, false);
        g.transform.position = pos;
        var r = g.AddComponent<SpriteRenderer>();
        r.sprite = s;
        r.sortingOrder = order;
        return g;
    }

    static GameObject Solid(string name, Sprite s, Vector3 pos, Transform parent, int order)
    {
        var g = Visual(name, s, pos, parent, order);
        var bc = g.AddComponent<BoxCollider2D>();
        bc.size = Vector2.one;
        return g;
    }
}

/// <summary>Offers to build the game automatically the first time the project opens.</summary>
[InitializeOnLoad]
public static class MarioAutoSetup
{
    static MarioAutoSetup()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
            if (File.Exists(GameBuilder.ScenePath)) return;
            if (SessionState.GetBool("MarioAutoSetupAsked", false)) return;
            SessionState.SetBool("MarioAutoSetupAsked", true);

            if (EditorUtility.DisplayDialog("Mario-style game",
                "Generate all sprites, prefabs, the level and the scene now?\n(You can also do it later from the menu: Mario Game > Build Everything)",
                "Build it!", "Not now"))
            {
                GameBuilder.BuildEverything();
            }
        };
    }
}
