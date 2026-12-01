using UnityEngine;
using UnityEngine.UI;

/// <summary>Regras da partida + HUD enxuto (frutas, mortes, tempo) + telas de pausa, fase concluída e vitória.</summary>
public sealed class GameManager : MonoBehaviour
{
    private GameBootstrap bootstrap;
    private int collected, total;
    private bool phaseCompleted, adventureFinished, paused;
    private float toastUntil, bannerUntil;
    private bool newRecord;
    private Text muteText;

    private Text fruitText, deathText, timeText, toastText, bannerText;
    private GameObject pausePanel, completePanel, victoryPanel;
    private Text completeStats, victoryStats;
    private Button pauseFirst, completeFirst, victoryFirst;

    public int CurrentLevel { get; private set; }
    public Canvas Hud { get; private set; }
    public bool InputEnabled { get { return !phaseCompleted && !adventureFinished && !paused; } }

    public void Initialize(GameBootstrap gameBootstrap)
    {
        bootstrap = gameBootstrap;
        BuildHud();
    }

    // ------------------------------------------------------------------ regras

    public void BeginLevel(int levelIndex, string levelName, int collectibleCount)
    {
        CancelInvoke();
        CurrentLevel = levelIndex;
        collected = 0; total = collectibleCount;
        phaseCompleted = false; adventureFinished = false;
        GameSession.LevelTime = 0f; GameSession.LevelDeaths = 0;
        SetPaused(false);
        completePanel.SetActive(false);
        victoryPanel.SetActive(false);
        bannerText.text = levelName;
        bannerUntil = Time.time + 2.2f;
        toastUntil = 0f;
        UpdateHud();
    }

    public void Collect()
    {
        if (phaseCompleted) return;
        collected++;
        if (collected == total) Toast("Todas as frutas! Vá para a bandeira");
        UpdateHud();
    }

    public void OnPlayerDied()
    {
        GameSession.Deaths++;
        GameSession.LevelDeaths++;
        UpdateHud();
    }

    public void ActivateCheckpoint(PlayerController player, Vector2 position)
    {
        player.SetCheckpoint(position);
        Toast("Checkpoint!");
    }

    /// <summary>Chamado ao tocar a bandeira. Só conclui se todas as frutas foram coletadas.</summary>
    public bool TryComplete()
    {
        if (phaseCompleted) return false;
        if (!PlatformerRules.IsLevelComplete(collected, total))
        {
            int missing = total - collected;
            Toast(missing == 1 ? "Falta 1 fruta!" : "Faltam " + missing + " frutas!");
            return false;
        }
        phaseCompleted = true;
        newRecord = SaveSystem.RegisterLevelComplete(CurrentLevel, GameSession.LevelTime, GameSession.LevelDeaths);
        if (bootstrap.Player != null) bootstrap.Player.Freeze();
        Invoke(nameof(ShowComplete), .7f);
        return true;
    }

    private void ShowComplete()
    {
        bool hasNext = PlatformerRules.NextLevelIndex(CurrentLevel, bootstrap.LevelCount) < bootstrap.LevelCount;
        if (!hasNext) { FinishAdventure(); return; }
        float best = (SaveSystem.Data.hardMode ? SaveSystem.Data.bestTimesHard : SaveSystem.Data.bestTimes)[CurrentLevel];
        completeStats.text = "Tempo: " + FormatTime(GameSession.LevelTime) + (newRecord ? "   NOVO RECORDE!" : "   (recorde " + FormatTime(best) + ")")
            + "\nMortes na fase: " + GameSession.LevelDeaths + "\nFrutas: " + collected + " / " + total;
        completePanel.SetActive(true);
        UiKit.Select(completeFirst);
    }

    public void FinishAdventure()
    {
        adventureFinished = true;
        completePanel.SetActive(false);
        victoryStats.text = "Tempo total: " + FormatTime(GameSession.PlayTime) + "\nMortes: " + GameSession.Deaths + (newRecord ? "\nNovo recorde na última fase!" : "");
        AudioManager.Play("level_complete", 1f);
        victoryPanel.SetActive(true);
        UiKit.Select(victoryFirst);
    }

    private void Update()
    {
        if (!phaseCompleted && !adventureFinished && !paused) { GameSession.PlayTime += Time.deltaTime; GameSession.LevelTime += Time.deltaTime; }
        if (Input.GetKeyDown(KeyCode.M)) { AudioManager.ToggleMute(); UpdateMuteLabel(); }

        if (Input.GetKeyDown(KeyCode.Escape) && !phaseCompleted && !adventureFinished) SetPaused(!paused);
        if (Input.GetKeyDown(KeyCode.R) && !paused && !adventureFinished && !phaseCompleted) bootstrap.RestartCurrentLevel();

        float alpha = Mathf.Clamp01((toastUntil - Time.time) / .3f);
        toastText.color = new Color(1f, 1f, 1f, alpha);
        float bannerAlpha = Mathf.Clamp01((bannerUntil - Time.time) / .5f);
        bannerText.color = new Color(UiKit.Accent.r, UiKit.Accent.g, UiKit.Accent.b, bannerAlpha);
        timeText.text = FormatTime(GameSession.LevelTime);
    }

    private void SetPaused(bool value)
    {
        paused = value;
        Time.timeScale = paused ? 0f : 1f;
        if (pausePanel != null)
        {
            pausePanel.SetActive(paused);
            if (paused) UiKit.Select(pauseFirst);
        }
    }

    private void Toast(string message)
    {
        toastText.text = message;
        toastUntil = Time.time + 1.8f;
    }

    private void UpdateHud()
    {
        fruitText.text = collected + " / " + total;
        deathText.text = GameSession.Deaths.ToString();
    }

    private static string FormatTime(float seconds) { return SaveSystem.FormatTime(seconds); }

    private void UpdateMuteLabel() { if (muteText != null) muteText.text = AudioManager.Muted ? "M: som desligado" : "Esc: pausa  |  M: som"; }

    // ------------------------------------------------------------------ interface

    private void BuildHud()
    {
        Canvas canvas = UiKit.CreateCanvas("HUD", 10);
        Hud = canvas;
        Transform root = canvas.transform;
        Vector2 topLeft = new Vector2(0f, 1f), topRight = new Vector2(1f, 1f), top = new Vector2(.5f, 1f), center = new Vector2(.5f, .5f);

        // Contadores no canto superior esquerdo
        Image chip = UiKit.CreatePanel(root, topLeft, new Vector2(150f, -50f), new Vector2(240f, 64f));
        chip.color = new Color(UiKit.Panel.r, UiKit.Panel.g, UiKit.Panel.b, .8f);
        UiKit.CreateIcon(chip.transform, PixelArtLibrary.First("PixelAdventure/Items/Fruits/Apple"), new Vector2(0f, .5f), new Vector2(30f, 0f), new Vector2(56f, 56f));
        fruitText = UiKit.CreateText(chip.transform, "0 / 0", 28, Color.white, TextAnchor.MiddleLeft, new Vector2(0f, .5f), new Vector2(95f, 0f), new Vector2(90f, 40f));
        UiKit.CreateIcon(chip.transform, Resources.Load<Sprite>("Scenery/icon_skull"), new Vector2(0f, .5f), new Vector2(160f, 0f), new Vector2(36f, 36f));
        deathText = UiKit.CreateText(chip.transform, "0", 28, Color.white, TextAnchor.MiddleLeft, new Vector2(0f, .5f), new Vector2(215f, 0f), new Vector2(50f, 40f));

        timeText = UiKit.CreateText(root, "00:00", 28, Color.white, TextAnchor.MiddleRight, topRight, new Vector2(-90f, -50f), new Vector2(140f, 40f));
        muteText = UiKit.CreateText(root, "", 18, UiKit.Muted, TextAnchor.MiddleRight, topRight, new Vector2(-150f, -82f), new Vector2(260f, 28f));
        UpdateMuteLabel();

        bannerText = UiKit.CreateText(root, "", 52, UiKit.Accent, TextAnchor.MiddleCenter, top, new Vector2(0f, -150f), new Vector2(1000f, 70f));
        Outline bannerOutline = bannerText.gameObject.AddComponent<Outline>();
        bannerOutline.effectColor = UiKit.Ink; bannerOutline.effectDistance = new Vector2(4f, -4f);
        toastText = UiKit.CreateText(root, "", 30, Color.white, TextAnchor.MiddleCenter, top, new Vector2(0f, -110f), new Vector2(900f, 50f));
        Outline toastOutline = toastText.gameObject.AddComponent<Outline>();
        toastOutline.effectColor = UiKit.Ink; toastOutline.effectDistance = new Vector2(3f, -3f);

        // Pausa
        pausePanel = Overlay(root, "Pausa");
        Image pause = UiKit.CreatePanel(pausePanel.transform, center, Vector2.zero, new Vector2(660f, 520f));
        UiKit.CreateText(pause.transform, "Pausado", 48, UiKit.Accent, TextAnchor.MiddleCenter, top, new Vector2(0f, -55f), new Vector2(400f, 60f));
        pauseFirst = UiKit.CreateButton(pause.transform, "Continuar", top, new Vector2(0f, -135f), new Vector2(300f, 56f), () => SetPaused(false));
        UiKit.CreateButton(pause.transform, "Reiniciar fase", top, new Vector2(0f, -205f), new Vector2(300f, 56f), () => { SetPaused(false); bootstrap.RestartCurrentLevel(); });
        UiKit.CreateButton(pause.transform, "Menu principal", top, new Vector2(0f, -275f), new Vector2(300f, 56f), GoToMenu);
        UiKit.CreateVolumeRow(pause.transform, "Música", true, top, new Vector2(0f, -365f));
        UiKit.CreateVolumeRow(pause.transform, "Efeitos", false, top, new Vector2(0f, -430f));

        // Fase concluída
        completePanel = Overlay(root, "Fase concluída");
        Image complete = UiKit.CreatePanel(completePanel.transform, center, Vector2.zero, new Vector2(560f, 380f));
        UiKit.CreateText(complete.transform, "Fase concluída!", 48, UiKit.Accent, TextAnchor.MiddleCenter, top, new Vector2(0f, -55f), new Vector2(500f, 60f));
        completeStats = UiKit.CreateText(complete.transform, "", 26, Color.white, TextAnchor.MiddleCenter, center, new Vector2(0f, 25f), new Vector2(480f, 120f));
        completeFirst = UiKit.CreateButton(complete.transform, "Próxima fase", center, new Vector2(0f, -85f), new Vector2(320f, 58f), () => bootstrap.AdvanceLevel());
        UiKit.CreateButton(complete.transform, "Menu principal", center, new Vector2(0f, -150f), new Vector2(320f, 50f), GoToMenu);

        // Vitória
        victoryPanel = Overlay(root, "Vitória");
        Image victory = UiKit.CreatePanel(victoryPanel.transform, center, Vector2.zero, new Vector2(620f, 420f));
        UiKit.CreateText(victory.transform, "Você venceu!", 60, UiKit.Accent, TextAnchor.MiddleCenter, top, new Vector2(0f, -65f), new Vector2(560f, 80f));
        UiKit.CreateText(victory.transform, "Você completou a Fruit Rush.", 24, UiKit.Muted, TextAnchor.MiddleCenter, top, new Vector2(0f, -120f), new Vector2(560f, 40f));
        victoryStats = UiKit.CreateText(victory.transform, "", 28, Color.white, TextAnchor.MiddleCenter, center, new Vector2(0f, 5f), new Vector2(520f, 90f));
        victoryFirst = UiKit.CreateButton(victory.transform, "Jogar de novo", center, new Vector2(0f, -95f), new Vector2(320f, 58f), () => { GameSession.StartNewRun(); bootstrap.LoadLevel(0); });
        UiKit.CreateButton(victory.transform, "Menu principal", center, new Vector2(0f, -165f), new Vector2(320f, 50f), GoToMenu);

        pausePanel.SetActive(false);
        completePanel.SetActive(false);
        victoryPanel.SetActive(false);
    }

    private static GameObject Overlay(Transform root, string name)
    {
        GameObject overlay = new GameObject(name, typeof(RectTransform));
        overlay.transform.SetParent(root, false);
        UiKit.Stretch((RectTransform)overlay.transform);
        UiKit.CreateDim(overlay.transform, .6f);
        return overlay;
    }

    private void GoToMenu()
    {
        Time.timeScale = 1f;
        SceneFader.FadeTo("Menu");
    }
}
