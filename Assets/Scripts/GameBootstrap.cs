using System.Collections.Generic;
using UnityEngine;

/// <summary>Dados da partida que atravessam a troca de cenas (menu -> jogo).</summary>
public static class GameSession
{
    public static readonly string[] Characters = { "Policial", "Ninja", "Ninja Frog", "Mask Dude" };
    public static readonly string[] CharacterNames = { "Sargento Limão", "Mestre Mirtilo", "Mr. Sapoloko", "Tiki Manga" };
    public static int StartLevel;
    public static float LevelTime;
    public static bool HardMode { get { return SaveSystem.Data.hardMode; } }
    public static int LevelDeaths;
    public static int Deaths;
    public static float PlayTime;

    public static void StartNewRun(int level = 0) { StartLevel = level; Deaths = 0; PlayTime = 0f; }
    public static string CharacterFolder { get { return "PixelAdventure/Main Characters/" + Characters[Mathf.Clamp(SaveSystem.Data.character, 0, Characters.Length - 1)] + "/"; } }
}

/// <summary>Monta a cena de gameplay por código a partir dos mapas de LevelData.</summary>
public sealed class GameBootstrap : MonoBehaviour
{
    private static readonly string[] FruitSprites = { "Apple", "Bananas", "Cherries", "Kiwi", "Melon", "Orange", "Pineapple", "Strawberry" };

    private GameManager manager;
    private CameraFollow cameraFollow;
    private Transform levelRoot;
    private Scenery scenery;
    private PhysicsMaterial2D slippery;

    public int LevelCount { get { return LevelData.Levels.Length; } }
    public LevelDefinition CurrentDefinition { get; private set; }
    public PlayerController Player { get; private set; }

    private void Awake()
    {
        Time.timeScale = 1f;
        Application.targetFrameRate = 60;
        slippery = new PhysicsMaterial2D("Sem atrito") { friction = 0f, bounciness = 0f };
        cameraFollow = CreateCamera();
        UiKit.EnsureEventSystem();
        manager = new GameObject("Game Manager").AddComponent<GameManager>();
        manager.Initialize(this);
        LoadLevel(Mathf.Clamp(GameSession.StartLevel, 0, LevelCount - 1));

        IReadOnlyList<string> results = GameplaySelfTests.Run();
        Debug.Log("[Fruit Rush] Validação interna: " + results.Count + " testes aprovados");
    }

    public void LoadLevel(int index)
    {
        if (index < 0 || index >= LevelCount) return;
        if (levelRoot != null) Destroy(levelRoot.gameObject);
        if (scenery != null) Destroy(scenery.gameObject);

        LevelDefinition level = LevelData.Levels[index];
        CurrentDefinition = level;
        levelRoot = new GameObject("Fase " + (index + 1)).transform;

        BuildTerrain(level);
        BuildOneWayPlatforms(level);

        Vector2 spawn = Vector2.zero;
        int fruitIndex = 0;
        for (int row = 0; row < level.Height; row++)
        {
            for (int col = 0; col < level.Width; col++)
            {
                char cell = level.rows[row][col];
                Vector2 center = level.CellCenter(row, col);
                Vector2 floor = new Vector2(center.x, center.y - LevelData.Cell * .5f);
                switch (cell)
                {
                    case '^': CreateSpike(center); break;
                    case 'o': CreateFruit(center, fruitIndex++); break;
                    case 'T': CreateTrampoline(floor); break;
                    case 'C': if (!GameSession.HardMode) CreateCheckpoint(floor); break;
                    case 'G': CreateGoal(floor); break;
                    case 'P': spawn = floor + Vector2.up * .55f; break;
                    case 'K': CreateSpikeHead(level, row, col); break;
                    case 'f': CreateFireTrap(center); break;
                    case 'F':
                        // cada par de células 'FF' vira uma plataforma de 1 unidade
                        if (CountRun(level.rows[row], col) % 2 == 0 && col + 1 < level.Width && level.rows[row][col + 1] == 'F')
                            CreateFallingPlatform(center + new Vector2(.25f, .25f - .155f));
                        break;
                }
            }
        }
        foreach (MoverData mover in level.movers) CreateMovingPlatform(level, mover);
        foreach (SawData saw in level.saws) CreateSaw(level, saw);

        Player = CreatePlayer(spawn);
        float killHeight = -1.5f;
        Player.SetKillHeight(killHeight);

        scenery = Scenery.Create(cameraFollow.GetComponent<Camera>(), level, levelRoot, manager.Hud);
        cameraFollow.Configure(Player.transform, level.Width * LevelData.Cell, level.Height * LevelData.Cell);
        cameraFollow.SnapToTarget();
        manager.BeginLevel(index, level.name, level.Count('o'));
    }

    public void RestartCurrentLevel() { LoadLevel(manager.CurrentLevel); }

    public void AdvanceLevel()
    {
        int next = PlatformerRules.NextLevelIndex(manager.CurrentLevel, LevelCount);
        if (next < LevelCount) LoadLevel(next);
        else manager.FinishAdventure();
    }

    // ------------------------------------------------------------------ câmera

    private static CameraFollow CreateCamera()
    {
        Camera camera = Camera.main;
        if (camera == null)
        {
            GameObject cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            camera = cameraObject.AddComponent<Camera>();
            cameraObject.AddComponent<AudioListener>();
        }
        camera.orthographic = true;
        camera.orthographicSize = 5.5f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = UiKit.Ink;
        CameraFollow follow = camera.GetComponent<CameraFollow>();
        return follow != null ? follow : camera.gameObject.AddComponent<CameraFollow>();
    }

    // ------------------------------------------------------------------ terreno

    /// <summary>Desenha cada bloco com a peça certa do tileset (borda, quina, meio) e cria colisores mesclados em retângulos.</summary>
    private void BuildTerrain(LevelDefinition level)
    {
        Transform terrain = new GameObject("Terreno").transform;
        terrain.SetParent(levelRoot, false);
        Vector2Int tileBlock = Scenery.TerrainBlock(level.theme);
        Color tint = Scenery.TerrainTint(level.theme);

        for (int row = 0; row < level.Height; row++)
        {
            for (int col = 0; col < level.Width; col++)
            {
                if (level.rows[row][col] != '#') continue; // células 'f' são desenhadas pela armadilha de fogo
                bool top = !level.SolidAt(row - 1, col);
                bool bottom = !level.SolidAt(row + 1, col);
                bool left = !level.SolidAt(row, col - 1);
                bool right = !level.SolidAt(row, col + 1);
                int tileCol = tileBlock.x + 1 + (left && !right ? -1 : 0) + (right && !left ? 1 : 0);
                int tileRow = tileBlock.y + (top ? 0 : bottom ? 2 : 1);

                GameObject block = new GameObject("Bloco");
                block.transform.SetParent(terrain, false);
                block.transform.position = level.CellCenter(row, col);
                SpriteRenderer renderer = block.AddComponent<SpriteRenderer>();
                renderer.sprite = PixelArtLibrary.TerrainTile(tileCol, tileRow);
                renderer.sortingOrder = 0;
                renderer.color = tint;
            }
        }

        // Colisores: junta células em retângulos grandes (menos objetos e sem "degraus" invisíveis)
        bool[,] used = new bool[level.Height, level.Width];
        for (int row = 0; row < level.Height; row++)
        {
            for (int col = 0; col < level.Width; col++)
            {
                if (used[row, col] || !LevelDefinition.IsSolid(level.rows[row][col])) continue;
                int width = 0;
                while (col + width < level.Width && LevelDefinition.IsSolid(level.rows[row][col + width]) && !used[row, col + width]) width++;
                int height = 1;
                while (row + height < level.Height && RowSpanSolid(level, used, row + height, col, width)) height++;
                for (int r = row; r < row + height; r++) for (int c = col; c < col + width; c++) used[r, c] = true;

                GameObject solid = new GameObject("Colisor");
                solid.transform.SetParent(terrain, false);
                Vector2 topLeft = level.CellCenter(row, col) + new Vector2(-.25f, .25f);
                Vector2 size = new Vector2(width * LevelData.Cell, height * LevelData.Cell);
                solid.transform.position = topLeft + new Vector2(size.x * .5f, -size.y * .5f);
                BoxCollider2D box = solid.AddComponent<BoxCollider2D>();
                box.size = size;
                box.sharedMaterial = slippery;
                solid.AddComponent<GroundMarker>();
            }
        }
    }

    private static bool RowSpanSolid(LevelDefinition level, bool[,] used, int row, int col, int width)
    {
        for (int c = col; c < col + width; c++) if (!LevelDefinition.IsSolid(level.rows[row][c]) || used[row, c]) return false;
        return true;
    }

    private void BuildOneWayPlatforms(LevelDefinition level)
    {
        Sprite sprite = PixelArtLibrary.First("PixelAdventure/Traps/Platforms/Brown Off");
        for (int row = 0; row < level.Height; row++)
        {
            for (int col = 0; col < level.Width; col++)
            {
                if (level.rows[row][col] != '=') continue;
                int width = 0;
                while (col + width < level.Width && level.rows[row][col + width] == '=') width++;
                Vector2 left = level.CellCenter(row, col) + new Vector2(-.25f, .25f);
                float worldWidth = width * LevelData.Cell;
                GameObject platform = CreateTiledStrip("Plataforma de passagem", sprite, new Vector2(left.x + worldWidth * .5f, left.y - .125f), worldWidth, .25f, 2);
                BoxCollider2D box = platform.AddComponent<BoxCollider2D>();
                box.size = new Vector2(worldWidth, .2f) / platform.transform.localScale.x;
                box.offset = new Vector2(0f, .02f) / platform.transform.localScale.x;
                box.usedByEffector = true;
                box.sharedMaterial = slippery;
                PlatformEffector2D effector = platform.AddComponent<PlatformEffector2D>();
                effector.useOneWay = true;
                effector.surfaceArc = 150f;
                platform.AddComponent<GroundMarker>();
                col += width - 1;
            }
        }
    }

    /// <summary>Faixa horizontal repetindo o sprite (plataformas de madeira/metal).</summary>
    private GameObject CreateTiledStrip(string label, Sprite sprite, Vector2 center, float worldWidth, float worldHeight, int order)
    {
        GameObject strip = new GameObject(label);
        strip.transform.SetParent(levelRoot, false);
        strip.transform.position = center;
        SpriteRenderer renderer = strip.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = order;
        renderer.drawMode = SpriteDrawMode.Tiled;
        float scale = sprite != null ? worldHeight / sprite.bounds.size.y : 1f;
        strip.transform.localScale = new Vector3(scale, scale, 1f);
        renderer.size = new Vector2(worldWidth / scale, worldHeight / scale);
        return strip;
    }

    // ------------------------------------------------------------------ objetos

    private GameObject CreateSprite(string label, Sprite sprite, Vector2 position, float worldHeight, int order)
    {
        GameObject gameObject = new GameObject(label);
        gameObject.transform.SetParent(levelRoot, false);
        gameObject.transform.position = position;
        SpriteRenderer renderer = gameObject.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sortingOrder = order;
        float scale = sprite != null ? worldHeight / sprite.bounds.size.y : 1f;
        gameObject.transform.localScale = new Vector3(scale, scale, 1f);
        return gameObject;
    }

    private PlayerController CreatePlayer(Vector2 position)
    {
        string folder = GameSession.CharacterFolder;
        Sprite[] idle = PixelArtLibrary.All(folder + "Idle (32x32)");
        GameObject player = CreateSprite("Jogador", idle.Length > 0 ? idle[0] : null, position, 1f, 10);
        PixelSpriteAnimator animator = player.AddComponent<PixelSpriteAnimator>();
        animator.Initialize(idle, 20f);
        Rigidbody2D body = player.AddComponent<Rigidbody2D>();
        body.gravityScale = 2.5f;
        body.freezeRotation = true;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        // O sprite de 32px tem o personagem ocupando o centro: colisor menor que o desenho
        CapsuleCollider2D collider = player.AddComponent<CapsuleCollider2D>();
        float unit = 1f / player.transform.localScale.x;
        collider.size = new Vector2(.5f, .78f) * unit;
        collider.offset = new Vector2(0f, -.1f) * unit;
        collider.sharedMaterial = slippery;
        PlayerController controller = player.AddComponent<PlayerController>();
        controller.Initialize(manager, position, animator, new PlayerAnimations
        {
            idle = idle,
            run = PixelArtLibrary.All(folder + "Run (32x32)"),
            jump = PixelArtLibrary.All(folder + "Jump (32x32)"),
            fall = PixelArtLibrary.All(folder + "Fall (32x32)"),
            doubleJump = PixelArtLibrary.All(folder + "Double Jump (32x32)"),
            hit = PixelArtLibrary.All(folder + "Hit (32x32)"),
        });
        return controller;
    }

    private static int CountRun(string row, int col)
    {
        int n = 0;
        while (col - n - 1 >= 0 && row[col - n - 1] == 'F') n++;
        return n; // quantas células 'F' existem antes desta na mesma faixa
    }

    private void CreateFallingPlatform(Vector2 position)
    {
        Sprite[] frames = PixelArtLibrary.All("PixelAdventure/Traps/Falling Platforms/On (32x10)");
        GameObject platform = CreateSprite("Plataforma que cai", frames.Length > 0 ? frames[0] : null, position, .31f, 2);
        platform.AddComponent<PixelSpriteAnimator>().Initialize(frames, 12f);
        Rigidbody2D body = platform.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        BoxCollider2D box = platform.AddComponent<BoxCollider2D>();
        float unit = 1f / platform.transform.localScale.x;
        box.size = new Vector2(1f, .2f) * unit;
        box.offset = new Vector2(0f, .03f) * unit;
        box.sharedMaterial = slippery;
        platform.AddComponent<GroundMarker>();
        platform.AddComponent<FallingPlatform>().Initialize(GameSession.HardMode ? .3f : .5f, PixelArtLibrary.First("PixelAdventure/Traps/Falling Platforms/Off"));
    }

    private void CreateSpikeHead(LevelDefinition level, int row, int col)
    {
        Vector2 start = level.CellCenter(row, col);
        int floorRow = row + 1;
        while (floorRow < level.Height && !level.SolidAt(floorRow, col)) floorRow++;
        float floorY = level.CellCenter(floorRow, col).y + LevelData.Cell * .5f;
        const float size = 1.3f;
        GameObject head = CreateSprite("Bloco esmagador", PixelArtLibrary.First("PixelAdventure/Traps/Spike Head/Idle"), start, size, 6);
        head.AddComponent<PixelSpriteAnimator>();
        Rigidbody2D body = head.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        BoxCollider2D box = head.AddComponent<BoxCollider2D>();
        box.size = new Vector2(1.05f, 1.05f) / head.transform.localScale.x;
        box.isTrigger = true;
        head.AddComponent<Hazard>();
        head.AddComponent<SpikeHead>().Initialize(start, floorY + size * .5f - .1f, GameSession.HardMode ? 1.4f : 1f,
            PixelArtLibrary.All("PixelAdventure/Traps/Spike Head/Blink (54x52)"),
            PixelArtLibrary.All("PixelAdventure/Traps/Spike Head/Bottom Hit (54x52)"));
        DrawTrack(start, new Vector2(start.x, floorY + .2f));
    }

    private void CreateFireTrap(Vector2 cellCenter)
    {
        Sprite off = PixelArtLibrary.First("PixelAdventure/Traps/Fire/Off");
        // sprite 16x32: metade de baixo é a base (ocupa a célula do chão), metade de cima é a chama
        GameObject fire = CreateSprite("Armadilha de fogo", off, cellCenter + Vector2.up * .25f, 1f, 4);
        fire.AddComponent<PixelSpriteAnimator>();
        BoxCollider2D flame = fire.AddComponent<BoxCollider2D>();
        float unit = 1f / fire.transform.localScale.x;
        flame.size = new Vector2(.36f, .4f) * unit;
        flame.offset = new Vector2(0f, .22f) * unit;
        flame.isTrigger = true;
        flame.enabled = false;
        fire.AddComponent<Hazard>();
        float speed = GameSession.HardMode ? 1.35f : 1f;
        fire.AddComponent<FireTrap>().Initialize(flame, off,
            PixelArtLibrary.All("PixelAdventure/Traps/Fire/Hit (16x32)"),
            PixelArtLibrary.All("PixelAdventure/Traps/Fire/On (16x32)"),
            (cellCenter.x * 0.37f) % 2.6f, speed);
    }

    private void CreateSpike(Vector2 center)
    {
        GameObject spike = CreateSprite("Espinhos", PixelArtLibrary.First("PixelAdventure/Traps/Spikes/Idle"), center, LevelData.Cell, 4);
        float unit = 1f / spike.transform.localScale.x;
        BoxCollider2D collider = spike.AddComponent<BoxCollider2D>();
        collider.size = new Vector2(.36f, .2f) * unit;          // só a metade de baixo (as pontas), com folga
        collider.offset = new Vector2(0f, -.13f) * unit;
        collider.isTrigger = true;
        spike.AddComponent<Hazard>();
    }

    private void CreateFruit(Vector2 center, int index)
    {
        Sprite[] frames = PixelArtLibrary.All("PixelAdventure/Items/Fruits/" + FruitSprites[index % FruitSprites.Length]);
        GameObject fruit = CreateSprite("Fruta", frames.Length > 0 ? frames[0] : null, center, 1.1f, 6);
        fruit.AddComponent<PixelSpriteAnimator>().Initialize(frames, 20f);
        CircleCollider2D collider = fruit.AddComponent<CircleCollider2D>();
        collider.radius = .28f / fruit.transform.localScale.x;
        collider.isTrigger = true;
        fruit.AddComponent<Collectible>().Initialize(manager);
    }

    private void CreateTrampoline(Vector2 floor)
    {
        Sprite idle = PixelArtLibrary.First("PixelAdventure/Traps/Trampoline/Idle");
        GameObject trampoline = CreateSprite("Trampolim", idle, floor + Vector2.up * .45f, .9f, 4);
        trampoline.AddComponent<PixelSpriteAnimator>();
        float unit = 1f / trampoline.transform.localScale.x;
        BoxCollider2D collider = trampoline.AddComponent<BoxCollider2D>();
        collider.size = new Vector2(.7f, .3f) * unit;
        collider.offset = new Vector2(0f, -.22f) * unit;
        collider.isTrigger = true;
        trampoline.AddComponent<Trampoline>().Initialize(idle, PixelArtLibrary.All("PixelAdventure/Traps/Trampoline/Jump (28x28)"));
    }

    private void CreateCheckpoint(Vector2 floor)
    {
        Sprite noFlag = PixelArtLibrary.First("PixelAdventure/Items/Checkpoints/Checkpoint/Checkpoint (No Flag)");
        GameObject checkpoint = CreateSprite("Checkpoint", noFlag, floor + Vector2.up * .8f, 1.6f, 3);
        checkpoint.AddComponent<PixelSpriteAnimator>();
        float unit = 1f / checkpoint.transform.localScale.x;
        BoxCollider2D collider = checkpoint.AddComponent<BoxCollider2D>();
        collider.size = new Vector2(.6f, 1.4f) * unit;
        collider.isTrigger = true;
        checkpoint.AddComponent<Checkpoint>().Initialize(manager, floor + Vector2.up * .55f,
            PixelArtLibrary.All("PixelAdventure/Items/Checkpoints/Checkpoint/Checkpoint (Flag Out) (64x64)"),
            PixelArtLibrary.All("PixelAdventure/Items/Checkpoints/Checkpoint/Checkpoint (Flag Idle)(64x64)"));
    }

    private void CreateGoal(Vector2 floor)
    {
        GameObject goal = CreateSprite("Bandeira Final", PixelArtLibrary.First("PixelAdventure/Items/Checkpoints/End/End (Idle)"), floor + Vector2.up * .8f, 1.6f, 3);
        goal.AddComponent<PixelSpriteAnimator>();
        float unit = 1f / goal.transform.localScale.x;
        BoxCollider2D collider = goal.AddComponent<BoxCollider2D>();
        collider.size = new Vector2(.8f, 1.1f) * unit;
        collider.offset = new Vector2(0f, -.2f) * unit;
        collider.isTrigger = true;
        goal.AddComponent<Goal>().Initialize(manager, PixelArtLibrary.All("PixelAdventure/Items/Checkpoints/End/End (Pressed) (64x64)"));
    }

    private void CreateMovingPlatform(LevelDefinition level, MoverData data)
    {
        Sprite sprite = PixelArtLibrary.First("PixelAdventure/Traps/Platforms/Grey Off");
        float worldWidth = data.width * LevelData.Cell;
        Vector2 left = level.CellCenter(data.row, data.col) + new Vector2(-.25f, .25f);
        Vector2 start = new Vector2(left.x + worldWidth * .5f, left.y - .125f);
        GameObject platform = CreateTiledStrip("Plataforma Móvel", sprite, start, worldWidth, .25f, 2);
        Rigidbody2D body = platform.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        BoxCollider2D box = platform.AddComponent<BoxCollider2D>();
        box.size = new Vector2(worldWidth, .25f) / platform.transform.localScale.x;
        box.sharedMaterial = slippery;
        platform.AddComponent<GroundMarker>();
        Vector2 travel = new Vector2(data.travelCols, -data.travelRows) * LevelData.Cell;
        platform.AddComponent<MovingPlatform>().Initialize(start, travel, data.speed * (GameSession.HardMode ? 1.25f : 1f));
        DrawTrack(start, start + travel);
    }

    private void CreateSaw(LevelDefinition level, SawData data)
    {
        Sprite[] frames = PixelArtLibrary.All("PixelAdventure/Traps/Saw/On (38x38)");
        Vector2 start = level.CellCenter(data.row, data.col);
        GameObject saw = CreateSprite("Serra", frames.Length > 0 ? frames[0] : null, start, 1f, 5);
        saw.AddComponent<PixelSpriteAnimator>().Initialize(frames, 24f);
        Rigidbody2D body = saw.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        CircleCollider2D collider = saw.AddComponent<CircleCollider2D>();
        collider.radius = .4f / saw.transform.localScale.x;
        collider.isTrigger = true;
        saw.AddComponent<Hazard>();
        Vector2 travel = new Vector2(data.travelCols, -data.travelRows) * LevelData.Cell;
        saw.AddComponent<MovingPlatform>().Initialize(start, travel, data.speed * (GameSession.HardMode ? 1.45f : 1f));
        DrawTrack(start, start + travel);
    }

    /// <summary>Corrente pontilhada mostrando o caminho de serras e plataformas móveis.</summary>
    private void DrawTrack(Vector2 from, Vector2 to)
    {
        Sprite chain = PixelArtLibrary.First("PixelAdventure/Traps/Platforms/Chain");
        float distance = Vector2.Distance(from, to);
        int links = Mathf.FloorToInt(distance / .35f);
        for (int i = 0; i <= links; i++)
        {
            Vector2 point = links == 0 ? from : Vector2.Lerp(from, to, i / (float)links);
            GameObject link = CreateSprite("Trilho", chain, point, .16f, 1);
            link.GetComponent<SpriteRenderer>().color = new Color(1f, 1f, 1f, .55f);
        }
    }
}

public sealed class GroundMarker : MonoBehaviour { }

public sealed class CameraFollow : MonoBehaviour
{
    private Transform target;
    private float levelWidth, levelHeight;
    private Camera cachedCamera;
    private Vector3 velocity;
    private float shakeUntil, shakeStrength;

    public void Shake(float strength, float duration) { shakeStrength = strength; shakeUntil = Time.time + duration; }

    public void Configure(Transform followTarget, float width, float height)
    {
        target = followTarget; levelWidth = width; levelHeight = height;
        if (cachedCamera == null) cachedCamera = GetComponent<Camera>();
    }

    public void SnapToTarget() { if (target != null) transform.position = Desired(); velocity = Vector3.zero; }

    private Vector3 Desired()
    {
        float halfHeight = cachedCamera.orthographicSize;
        float halfWidth = halfHeight * cachedCamera.aspect;
        float x = target.position.x + 1.5f;
        x = levelWidth > halfWidth * 2f ? Mathf.Clamp(x, halfWidth, levelWidth - halfWidth) : levelWidth * .5f;
        float y = levelHeight > halfHeight * 2f ? Mathf.Clamp(target.position.y, halfHeight, levelHeight - halfHeight) : levelHeight * .5f;
        return new Vector3(x, y, -10f);
    }

    private void LateUpdate()
    {
        if (target == null) return;
        Vector3 position = Vector3.SmoothDamp(transform.position, Desired(), ref velocity, .12f);
        transform.position = position;
        if (Time.time < shakeUntil)
        {
            float strength = shakeStrength * ((shakeUntil - Time.time) / .3f);
            transform.position = position + (Vector3)(Random.insideUnitCircle * Mathf.Min(strength, shakeStrength));
        }
    }
}

/// <summary>Move um objeto cinemático indo e voltando entre dois pontos (plataformas e serras).</summary>
public sealed class MovingPlatform : MonoBehaviour
{
    private Rigidbody2D body;
    private Vector2 origin, travel, lastPosition;
    private float speed, elapsed;
    public Vector2 Velocity { get; private set; }

    public void Initialize(Vector2 startPosition, Vector2 travelDistance, float movementSpeed)
    {
        origin = startPosition; travel = travelDistance; speed = movementSpeed; lastPosition = startPosition;
    }

    private void Awake() { body = GetComponent<Rigidbody2D>(); }

    private void FixedUpdate()
    {
        elapsed += Time.fixedDeltaTime * speed;
        Vector2 next = origin + travel * ((1f - Mathf.Cos(elapsed)) * .5f);
        Velocity = (next - lastPosition) / Time.fixedDeltaTime;
        lastPosition = next;
        body.MovePosition(next);
    }
}

public sealed class Collectible : MonoBehaviour
{
    private GameManager manager;
    private bool taken;
    public void Initialize(GameManager gameManager) { manager = gameManager; }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (taken || other.GetComponent<PlayerController>() == null) return;
        taken = true;
        GetComponent<Collider2D>().enabled = false;
        manager.Collect();
        AudioManager.Play("fruit", .8f, .05f);
        Effects.Sparkle(transform.position);
        GetComponent<PixelSpriteAnimator>().PlayOnce(PixelArtLibrary.All("PixelAdventure/Items/Fruits/Collected"), 20f, () => Destroy(gameObject));
    }
}

public sealed class Hazard : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D other) { Hit(other); }
    private void OnTriggerStay2D(Collider2D other) { Hit(other); }
    private static void Hit(Collider2D other)
    {
        PlayerController player = other.GetComponent<PlayerController>();
        if (player != null) player.Die();
    }
}

public sealed class Trampoline : MonoBehaviour
{
    private Sprite idle;
    private Sprite[] jump;
    private PixelSpriteAnimator animator;

    public void Initialize(Sprite idleSprite, Sprite[] jumpFrames) { idle = idleSprite; jump = jumpFrames; animator = GetComponent<PixelSpriteAnimator>(); }

    private void OnTriggerEnter2D(Collider2D other)
    {
        PlayerController player = other.GetComponent<PlayerController>();
        if (player == null || player.VerticalSpeed > 1f) return;
        player.Bounce(11f);
        AudioManager.Play("trampoline", .9f);
        animator.PlayOnce(jump, 24f, () => GetComponent<SpriteRenderer>().sprite = idle);
    }
}

public sealed class Checkpoint : MonoBehaviour
{
    private GameManager manager;
    private Vector2 spawnPoint;
    private bool activated;
    private Sprite[] flagOut, flagIdle;

    public void Initialize(GameManager gameManager, Vector2 point, Sprite[] outFrames, Sprite[] idleFrames)
    {
        manager = gameManager; spawnPoint = point; flagOut = outFrames; flagIdle = idleFrames;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (activated) return;
        PlayerController player = other.GetComponent<PlayerController>();
        if (player == null) return;
        activated = true;
        manager.ActivateCheckpoint(player, spawnPoint);
        AudioManager.Play("checkpoint", .8f);
        PixelSpriteAnimator animator = GetComponent<PixelSpriteAnimator>();
        animator.PlayOnce(flagOut, 30f, () => animator.Initialize(flagIdle, 15f));
    }
}

public sealed class Goal : MonoBehaviour
{
    private GameManager manager;
    private Sprite[] pressed;
    public void Initialize(GameManager gameManager, Sprite[] pressedFrames) { manager = gameManager; pressed = pressedFrames; }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponent<PlayerController>() == null) return;
        if (!manager.TryComplete()) return;
        GetComponent<PixelSpriteAnimator>().PlayOnce(pressed, 16f, null);
        Effects.Confetti((Vector2)transform.position + Vector2.up * .3f);
        AudioManager.Play("level_complete", .9f);
    }
}
