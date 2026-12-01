using UnityEngine;
using UnityEngine.UI;

/// <summary>Monta a tela inicial (menu) por código: título, Jogar (personagem + fase), Como jogar e Sair.</summary>
public sealed class MenuBootstrap : MonoBehaviour
{
    public const string GameplayScene = "Main";
    public const string GameTitle = "Fruit Rush";

    private GameObject mainPanel, howToPanel, playPanel, optionsPanel;
    private Button startButton, backButton, firstLevelButton, optionsFirst;
    private Image[] characterCards;
    private Text characterLabel, soundLabel, modeLabel;
    private Button[] levelButtons;
    private Text[] levelInfo;

    private void Awake()
    {
        Time.timeScale = 1f;
        Application.targetFrameRate = 60;
        Camera camera = MenuCamera();
        BuildBackdrop(camera);
        UiKit.EnsureEventSystem();
        BuildUi();
        AudioManager.PlayMusic("music_menu");
    }

    private void Update()
    {
        bool back = Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.Backspace);
        if (back && (howToPanel.activeSelf || playPanel.activeSelf || optionsPanel.activeSelf)) ShowMain();
        if (Input.GetKeyDown(KeyCode.M)) { AudioManager.ToggleMute(); RefreshSoundLabel(); }
        if (playPanel.activeSelf)
        {
            if (Input.GetKeyDown(KeyCode.Q)) SelectCharacter(SaveSystem.Data.character - 1);
            if (Input.GetKeyDown(KeyCode.E)) SelectCharacter(SaveSystem.Data.character + 1);
        }
    }

    private static Camera MenuCamera()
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
        camera.transform.position = new Vector3(0f, 0f, -10f);
        return camera;
    }

    private static void BuildBackdrop(Camera camera)
    {
        Scenery.CreateBackdrop(camera, 0);

        for (int column = -20; column < 20; column++)
        {
            for (int row = 0; row < 3; row++)
            {
                GameObject block = new GameObject("Chão");
                SpriteRenderer renderer = block.AddComponent<SpriteRenderer>();
                renderer.sprite = PixelArtLibrary.TerrainTile(7, row == 0 ? 0 : 1);
                block.transform.position = new Vector3(column * .5f + .25f, -5.25f + (2 - row) * .5f, 0f);
            }
        }

        // Os quatro personagens desfilando no chão + frutas
        for (int i = 0; i < GameSession.Characters.Length; i++)
        {
            GameObject hero = new GameObject("Personagem");
            hero.AddComponent<SpriteRenderer>().sortingOrder = 5;
            hero.transform.position = new Vector3(-7.6f + i * 1.25f, -3.45f, 0f);
            hero.transform.localScale = new Vector3(2.6f, 2.6f, 1f);
            hero.AddComponent<PixelSpriteAnimator>().Initialize(PixelArtLibrary.All("PixelAdventure/Main Characters/" + GameSession.Characters[i] + "/Idle (32x32)"), 12f + i);
        }

        string[] fruits = { "Apple", "Cherries", "Melon", "Orange", "Strawberry" };
        for (int i = 0; i < fruits.Length; i++)
        {
            GameObject fruit = new GameObject("Fruta");
            fruit.AddComponent<SpriteRenderer>().sortingOrder = 5;
            fruit.transform.position = new Vector3(4.2f + i * 1.15f, -3.6f + Mathf.Sin(i) * .25f, 0f);
            fruit.transform.localScale = new Vector3(2.4f, 2.4f, 1f);
            fruit.AddComponent<PixelSpriteAnimator>().Initialize(PixelArtLibrary.All("PixelAdventure/Items/Fruits/" + fruits[i]), 20f);
            fruit.AddComponent<Bobbing>().Initialize(.12f, 2f + i * .3f);
        }
    }

    private void BuildUi()
    {
        Canvas canvas = UiKit.CreateCanvas("Menu", 10);
        Transform root = canvas.transform;
        Vector2 center = new Vector2(.5f, .5f), top = new Vector2(.5f, 1f), left = new Vector2(0f, 1f);

        // ---------- Tela principal ----------
        mainPanel = Layer(root, "Tela principal");
        Text title = UiKit.CreateText(mainPanel.transform, GameTitle, 120, UiKit.Accent, TextAnchor.MiddleCenter, top, new Vector2(0f, -150f), new Vector2(1100f, 150f));
        Outline titleOutline = title.gameObject.AddComponent<Outline>();
        titleOutline.effectColor = UiKit.Ink;
        titleOutline.effectDistance = new Vector2(6f, -6f);
        title.gameObject.AddComponent<Bobbing>().Initialize(6f, 1.6f, true);
        Text tagline = UiKit.CreateText(mainPanel.transform, "Colete todas as frutas. Chegue à bandeira.", 28, Color.white, TextAnchor.MiddleCenter, top, new Vector2(0f, -248f), new Vector2(900f, 40f));
        Outline taglineOutline = tagline.gameObject.AddComponent<Outline>();
        taglineOutline.effectColor = UiKit.Ink;
        taglineOutline.effectDistance = new Vector2(3f, -3f);

        startButton = UiKit.CreateButton(mainPanel.transform, "Jogar", center, new Vector2(0f, 10f), new Vector2(320f, 60f), ShowPlay);
        UiKit.CreateButton(mainPanel.transform, "Como jogar", center, new Vector2(0f, -65f), new Vector2(320f, 60f), ShowHowTo);
        UiKit.CreateButton(mainPanel.transform, "Opções", center, new Vector2(0f, -140f), new Vector2(320f, 60f), ShowOptions);
#if !UNITY_WEBGL
        // No navegador (WebGL) não existe "fechar o jogo": Application.Quit não faz nada, então o botão Sair só aparece nas versões desktop.
        UiKit.CreateButton(mainPanel.transform, "Sair", center, new Vector2(0f, -215f), new Vector2(320f, 60f), Quit);
#endif

        UiKit.CreateText(mainPanel.transform, "Lucas Queiroz e Joaquim Neto  |  Desenvolvimento de Games, UNAERP 2026", 18, Color.white, TextAnchor.LowerRight, new Vector2(1f, 0f), new Vector2(-370f, 22f), new Vector2(720f, 30f));
        soundLabel = UiKit.CreateText(mainPanel.transform, "", 18, Color.white, TextAnchor.LowerLeft, new Vector2(0f, 0f), new Vector2(150f, 22f), new Vector2(260f, 30f));
        RefreshSoundLabel();

        // ---------- Jogar: personagem + fase ----------
        playPanel = Layer(root, "Jogar");
        UiKit.CreateDim(playPanel.transform, .55f);
        Image playBox = UiKit.CreatePanel(playPanel.transform, center, new Vector2(0f, 10f), new Vector2(1000f, 620f));
        Transform p = playBox.transform;
        UiKit.CreateText(p, "Escolha o personagem", 40, UiKit.Accent, TextAnchor.MiddleCenter, top, new Vector2(0f, -45f), new Vector2(800f, 50f));

        characterCards = new Image[GameSession.Characters.Length];
        for (int i = 0; i < characterCards.Length; i++)
        {
            int index = i;
            Button card = UiKit.CreateButton(p, "", top, new Vector2(-270f + i * 180f, -160f), new Vector2(150f, 150f), () => SelectCharacter(index));
            characterCards[i] = card.GetComponent<Image>();
            Image portrait = UiKit.CreateIcon(card.transform, null, center, new Vector2(0f, 4f), new Vector2(120f, 120f));
            portrait.gameObject.AddComponent<UiSpriteAnimator>().Initialize(PixelArtLibrary.All("PixelAdventure/Main Characters/" + GameSession.Characters[i] + "/Idle (32x32)"), 14f);
        }
        characterLabel = UiKit.CreateText(p, "", 26, Color.white, TextAnchor.MiddleCenter, top, new Vector2(0f, -262f), new Vector2(600f, 36f));

        UiKit.CreateText(p, "Escolha a fase", 40, UiKit.Accent, TextAnchor.MiddleCenter, top, new Vector2(0f, -320f), new Vector2(800f, 50f));
        levelButtons = new Button[LevelData.Levels.Length];
        levelInfo = new Text[LevelData.Levels.Length];
        for (int i = 0; i < levelButtons.Length; i++)
        {
            int index = i;
            Vector2 position = new Vector2(-300f + i * 300f, -405f);
            levelButtons[i] = UiKit.CreateButton(p, "Fase " + (i + 1), top, position, new Vector2(250f, 64f), () => StartGame(index));
            levelInfo[i] = UiKit.CreateText(p, "", 20, UiKit.Muted, TextAnchor.UpperCenter, top, position + new Vector2(0f, -62f), new Vector2(280f, 50f));
        }
        firstLevelButton = levelButtons[0];

        UiKit.CreateButton(p, "Voltar", new Vector2(.5f, 0f), new Vector2(-320f, 50f), new Vector2(200f, 54f), ShowMain);
        Button mode = UiKit.CreateButton(p, "", new Vector2(.5f, 0f), new Vector2(0f, 50f), new Vector2(330f, 54f), () => { SaveSystem.Data.hardMode = !SaveSystem.Data.hardMode; SaveSystem.Save(); RefreshPlayPanel(); });
        modeLabel = mode.GetComponentInChildren<Text>();
        UiKit.CreateButton(p, "Zerar progresso", new Vector2(.5f, 0f), new Vector2(330f, 50f), new Vector2(290f, 54f), () => { SaveSystem.ResetProgress(); RefreshPlayPanel(); });

        // ---------- Opções (volume) ----------
        optionsPanel = Layer(root, "Opções");
        UiKit.CreateDim(optionsPanel.transform, .55f);
        Image optionsBox = UiKit.CreatePanel(optionsPanel.transform, center, new Vector2(0f, 0f), new Vector2(680f, 380f));
        Transform o = optionsBox.transform;
        UiKit.CreateText(o, "Opções", 48, UiKit.Accent, TextAnchor.MiddleCenter, top, new Vector2(0f, -50f), new Vector2(600f, 60f));
        optionsFirst = UiKit.CreateVolumeRow(o, "Música", true, top, new Vector2(0f, -135f));
        UiKit.CreateVolumeRow(o, "Efeitos", false, top, new Vector2(0f, -205f));
        UiKit.CreateButton(o, "Voltar", new Vector2(.5f, 0f), new Vector2(0f, 55f), new Vector2(260f, 58f), ShowMain);

        // ---------- Como jogar ----------
        howToPanel = Layer(root, "Como jogar");
        UiKit.CreateDim(howToPanel.transform, .55f);
        Image panel = UiKit.CreatePanel(howToPanel.transform, center, new Vector2(0f, 10f), new Vector2(980f, 600f));
        Transform h = panel.transform;
        UiKit.CreateText(h, "Como jogar", 48, UiKit.Accent, TextAnchor.MiddleCenter, top, new Vector2(0f, -50f), new Vector2(800f, 60f));

        UiKit.CreateText(h, "Objetivo", 30, Color.white, TextAnchor.UpperLeft, left, new Vector2(270f, -105f), new Vector2(460f, 40f));
        UiKit.CreateText(h, "Colete todas as frutas da fase e toque na bandeira final. Termine as 3 fases no menor tempo.", 22, UiKit.Muted, TextAnchor.UpperLeft, left, new Vector2(270f, -170f), new Vector2(460f, 90f));

        UiKit.CreateText(h, "Controles", 30, Color.white, TextAnchor.UpperLeft, left, new Vector2(270f, -250f), new Vector2(460f, 40f));
        UiKit.CreateText(h, "A / D ou setas: andar\nEspaço, W ou seta para cima: pular\nNo ar, pule de novo: pulo duplo\nEsc: pausar   R: reiniciar   M: som", 22, UiKit.Muted, TextAnchor.UpperLeft, left, new Vector2(270f, -340f), new Vector2(460f, 140f));

        UiKit.CreateText(h, "Na fase", 30, Color.white, TextAnchor.UpperLeft, left, new Vector2(730f, -105f), new Vector2(400f, 40f));
        Row(h, 0, "PixelAdventure/Items/Fruits/Apple", "Fruta: colete todas");
        Row(h, 1, "PixelAdventure/Traps/Spikes/Idle", "Espinhos: encostou, perdeu");
        Row(h, 2, "PixelAdventure/Traps/Saw/On (38x38)", "Serra: desvie no tempo certo");
        Row(h, 3, "PixelAdventure/Traps/Trampoline/Idle", "Trampolim: salto bem alto");
        Row(h, 4, "PixelAdventure/Items/Checkpoints/Checkpoint/Checkpoint (Flag Idle)(64x64)", "Checkpoint: volta daqui");
        Row(h, 5, "PixelAdventure/Traps/Falling Platforms/Off", "Plataforma frágil: cai se ficar");
        Row(h, 6, "PixelAdventure/Traps/Spike Head/Idle", "Esmagador: passe quando subir");
        Row(h, 7, "PixelAdventure/Traps/Fire/Off", "Fogo: acende em ciclos");
        Row(h, 8, "PixelAdventure/Items/Checkpoints/End/End (Idle)", "Bandeira: fim da fase");
        UiKit.CreateText(h, "Cair no buraco volta ao checkpoint.\nModo difícil: sem checkpoints e armadilhas mais rápidas.", 18, UiKit.Muted, TextAnchor.UpperLeft, left, new Vector2(270f, -455f), new Vector2(460f, 60f));

        backButton = UiKit.CreateButton(h, "Voltar", new Vector2(.5f, 0f), new Vector2(0f, 55f), new Vector2(260f, 58f), ShowMain);
        ShowMain();
    }

    private static GameObject Layer(Transform root, string name)
    {
        GameObject layer = new GameObject(name, typeof(RectTransform));
        layer.transform.SetParent(root, false);
        UiKit.Stretch((RectTransform)layer.transform);
        return layer;
    }

    private static void Row(Transform parent, int index, string spritePath, string label)
    {
        float y = -155f - index * 37f;
        UiKit.CreateIcon(parent, PixelArtLibrary.First(spritePath), new Vector2(0f, 1f), new Vector2(560f, y), new Vector2(34f, 34f));
        UiKit.CreateText(parent, label, 21, UiKit.Muted, TextAnchor.MiddleLeft, new Vector2(0f, 1f), new Vector2(760f, y), new Vector2(360f, 42f));
    }

    private void SelectCharacter(int index)
    {
        int count = GameSession.Characters.Length;
        SaveSystem.Data.character = (index % count + count) % count;
        SaveSystem.Save();
        RefreshPlayPanel();
    }

    private void RefreshPlayPanel()
    {
        SaveData data = SaveSystem.Data;
        for (int i = 0; i < characterCards.Length; i++)
        {
            Outline outline = characterCards[i].GetComponent<Outline>();
            bool chosen = i == data.character;
            outline.effectColor = chosen ? UiKit.Accent : UiKit.Ink;
            outline.effectDistance = chosen ? new Vector2(6f, -6f) : new Vector2(3f, -3f);
        }
        characterLabel.text = GameSession.CharacterNames[data.character] + "   (Q / E para trocar)";
        modeLabel.text = data.hardMode ? "Modo: DIFÍCIL" : "Modo: Normal";
        modeLabel.color = data.hardMode ? new Color(1f, .45f, .4f) : Color.white;
        for (int i = 0; i < levelButtons.Length; i++)
        {
            bool unlocked = i < data.unlockedLevels;
            levelButtons[i].interactable = unlocked;
            levelButtons[i].GetComponentInChildren<Text>().text = unlocked ? "Fase " + (i + 1) : "Bloqueada";
            float best = (data.hardMode ? data.bestTimesHard : data.bestTimes)[i];
            levelInfo[i].text = !unlocked ? "Conclua a fase " + i : best > 0f ? "Recorde: " + SaveSystem.FormatTime(best) : "Ainda não concluída";
        }
    }

    private void RefreshSoundLabel() { soundLabel.text = AudioManager.Muted ? "M: som desligado" : "M: liga/desliga o som"; }

    private void ShowMain()
    {
        howToPanel.SetActive(false);
        playPanel.SetActive(false);
        optionsPanel.SetActive(false);
        mainPanel.SetActive(true);
        UiKit.Select(startButton);
    }

    private void ShowHowTo()
    {
        howToPanel.SetActive(true);
        UiKit.Select(backButton);
    }

    private void ShowOptions()
    {
        optionsPanel.SetActive(true);
        UiKit.Select(optionsFirst);
    }

    private void ShowPlay()
    {
        RefreshPlayPanel();
        playPanel.SetActive(true);
        UiKit.Select(firstLevelButton);
    }

    private static void StartGame(int level)
    {
        GameSession.StartNewRun(level);
        SceneFader.FadeTo(GameplayScene);
    }

    private static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}

/// <summary>Faz um objeto (sprite ou UI) flutuar suavemente.</summary>
public sealed class Bobbing : MonoBehaviour
{
    private float amplitude = .1f, speed = 2f, phase;
    private bool isUi;
    private Vector3 origin;
    private RectTransform rect;

    public void Initialize(float bobAmplitude, float bobSpeed, bool ui = false)
    {
        amplitude = bobAmplitude; speed = bobSpeed; isUi = ui;
        phase = Random.value * 6.28f;
        rect = transform as RectTransform;
        origin = isUi && rect != null ? (Vector3)rect.anchoredPosition : transform.localPosition;
    }

    private void Update()
    {
        float offset = Mathf.Sin(Time.unscaledTime * speed + phase) * amplitude;
        if (isUi && rect != null) rect.anchoredPosition = new Vector2(origin.x, origin.y + offset);
        else transform.localPosition = origin + new Vector3(0f, offset, 0f);
    }
}

/// <summary>Fundo em blocos repetidos que rola devagar e acompanha a câmera (efeito parallax).</summary>
public sealed class ScrollingBackdrop : MonoBehaviour
{
    private Camera targetCamera;
    private float tile, scrollSpeed, parallax = .35f;

    public static ScrollingBackdrop Create(Camera camera, string backgroundName, float speed)
    {
        Sprite sprite = PixelArtLibrary.First("PixelAdventure/Background/" + backgroundName);
        GameObject backdrop = new GameObject("Fundo");
        SpriteRenderer renderer = backdrop.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.drawMode = SpriteDrawMode.Tiled;
        renderer.sortingOrder = -100;
        float scale = 1.6f;
        backdrop.transform.localScale = new Vector3(scale, scale, 1f);
        float tileWorld = sprite != null ? sprite.bounds.size.x * scale : 1f;
        float height = camera.orthographicSize * 2f + tileWorld * 2f;
        float width = height * 2.4f + tileWorld * 2f;
        renderer.size = new Vector2(width / scale, height / scale);
        ScrollingBackdrop scroller = backdrop.AddComponent<ScrollingBackdrop>();
        scroller.targetCamera = camera;
        scroller.tile = tileWorld;
        scroller.scrollSpeed = speed;
        return scroller;
    }

    private void LateUpdate()
    {
        if (targetCamera == null) return;
        Vector3 cameraPosition = targetCamera.transform.position;
        float offsetX = Mathf.Repeat(cameraPosition.x * parallax, tile);
        float offsetY = Mathf.Repeat(Time.time * scrollSpeed, tile);
        transform.position = new Vector3(cameraPosition.x - offsetX, cameraPosition.y - offsetY, 5f);
    }
}
