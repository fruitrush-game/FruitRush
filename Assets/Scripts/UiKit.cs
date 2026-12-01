using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>Paleta e componentes de interface usados no menu e no HUD.</summary>
public static class UiKit
{
    public static readonly Color Ink = new Color(0.09f, 0.06f, 0.12f);
    public static readonly Color Panel = new Color(0.13f, 0.09f, 0.18f, 0.94f);
    public static readonly Color PanelBorder = new Color(0.98f, 0.78f, 0.27f);
    public static readonly Color Accent = new Color(0.98f, 0.78f, 0.27f);
    public static readonly Color ButtonIdle = new Color(0.36f, 0.24f, 0.50f);
    public static readonly Color ButtonHover = new Color(0.93f, 0.47f, 0.22f);
    public static readonly Color Muted = new Color(0.80f, 0.76f, 0.88f);

    public static Canvas CreateCanvas(string name, int sortingOrder)
    {
        GameObject canvasObject = new GameObject(name);
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = sortingOrder;
        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObject.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    public static void EnsureEventSystem()
    {
        if (UnityEngine.Object.FindFirstObjectByType<EventSystem>() != null) return;
        GameObject eventSystem = new GameObject("EventSystem");
        eventSystem.AddComponent<EventSystem>();
        eventSystem.AddComponent<StandaloneInputModule>();
    }

    public static RectTransform CreateRect(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
    {
        GameObject rectObject = new GameObject(name, typeof(RectTransform));
        rectObject.transform.SetParent(parent, false);
        RectTransform rect = (RectTransform)rectObject.transform;
        rect.anchorMin = anchor; rect.anchorMax = anchor; rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = position; rect.sizeDelta = size;
        return rect;
    }

    public static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
    }

    public static Text CreateText(Transform parent, string content, int fontSize, Color color, TextAnchor alignment, Vector2 anchor, Vector2 position, Vector2 size)
    {
        RectTransform rect = CreateRect("Texto", parent, anchor, position, size);
        Text text = rect.gameObject.AddComponent<Text>();
        text.font = PixelArtLibrary.Font;
        text.text = content;
        text.fontSize = fontSize;
        text.color = color;
        text.alignment = alignment;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.lineSpacing = 1.1f;
        Shadow shadow = rect.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, .55f);
        shadow.effectDistance = new Vector2(2f, -2f);
        return text;
    }

    public static Image CreatePanel(Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
    {
        RectTransform rect = CreateRect("Painel", parent, anchor, position, size);
        Image image = rect.gameObject.AddComponent<Image>();
        image.color = Panel;
        Outline outline = rect.gameObject.AddComponent<Outline>();
        outline.effectColor = PanelBorder;
        outline.effectDistance = new Vector2(4f, -4f);
        Shadow shadow = rect.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, .5f);
        shadow.effectDistance = new Vector2(10f, -10f);
        return image;
    }

    public static Image CreateDim(Transform parent, float alpha)
    {
        RectTransform rect = CreateRect("Fundo escuro", parent, new Vector2(.5f, .5f), Vector2.zero, Vector2.zero);
        Stretch(rect);
        Image image = rect.gameObject.AddComponent<Image>();
        image.color = new Color(Ink.r, Ink.g, Ink.b, alpha);
        return image;
    }

    public static Button CreateButton(Transform parent, string label, Vector2 anchor, Vector2 position, Vector2 size, Action onClick)
    {
        RectTransform rect = CreateRect("Botão " + label, parent, anchor, position, size);
        Image image = rect.gameObject.AddComponent<Image>();
        image.color = Color.white;
        Outline outline = rect.gameObject.AddComponent<Outline>();
        outline.effectColor = Ink;
        outline.effectDistance = new Vector2(3f, -3f);
        Shadow shadow = rect.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, .45f);
        shadow.effectDistance = new Vector2(0f, -6f);

        Button button = rect.gameObject.AddComponent<Button>();
        ColorBlock colors = button.colors;
        colors.normalColor = ButtonIdle;
        colors.highlightedColor = ButtonHover;
        colors.selectedColor = ButtonHover;
        colors.pressedColor = new Color(.75f, .33f, .14f);
        colors.disabledColor = new Color(.3f, .3f, .3f);
        colors.colorMultiplier = 1f;
        colors.fadeDuration = .06f;
        button.colors = colors;
        button.targetGraphic = image;
        button.onClick.AddListener(() => { AudioManager.Play("click", .6f); if (onClick != null) onClick(); });

        Text text = CreateText(rect, label, 30, Color.white, TextAnchor.MiddleCenter, new Vector2(.5f, .5f), new Vector2(0f, 2f), size);
        text.raycastTarget = false;
        rect.gameObject.AddComponent<ButtonPop>();
        return button;
    }

    public static Image CreateIcon(Transform parent, Sprite sprite, Vector2 anchor, Vector2 position, Vector2 size)
    {
        RectTransform rect = CreateRect("Ícone", parent, anchor, position, size);
        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.preserveAspect = true;
        image.raycastTarget = false;
        return image;
    }

    /// <summary>Linha de volume: rótulo, botão -, barra de 10 blocos, botão +.</summary>
    public static Button CreateVolumeRow(Transform parent, string label, bool isMusic, Vector2 anchor, Vector2 position)
    {
        RectTransform row = CreateRect("Volume " + label, parent, anchor, position, new Vector2(560f, 56f));
        CreateText(row, label, 26, Color.white, TextAnchor.MiddleLeft, new Vector2(0f, .5f), new Vector2(75f, 0f), new Vector2(150f, 40f));
        Image[] blocks = new Image[10];
        for (int i = 0; i < blocks.Length; i++)
        {
            RectTransform block = CreateRect("Bloco", row, new Vector2(0f, .5f), new Vector2(232f + i * 25f, 0f), new Vector2(19f, 30f));
            blocks[i] = block.gameObject.AddComponent<Image>();
            blocks[i].raycastTarget = false;
        }
        Action refresh = () =>
        {
            int filled = Mathf.RoundToInt(AudioManager.GetVolume(isMusic) * 10f);
            for (int i = 0; i < blocks.Length; i++) blocks[i].color = i < filled ? Accent : new Color(1f, 1f, 1f, .15f);
        };
        Button minus = CreateButton(row, "-", new Vector2(0f, .5f), new Vector2(185f, 0f), new Vector2(46f, 46f), () => { AudioManager.SetVolume(isMusic, AudioManager.GetVolume(isMusic) - .1f); refresh(); });
        CreateButton(row, "+", new Vector2(0f, .5f), new Vector2(510f, 0f), new Vector2(46f, 46f), () => { AudioManager.SetVolume(isMusic, AudioManager.GetVolume(isMusic) + .1f); refresh(); });
        refresh();
        return minus;
    }

    public static void Select(Button button)
    {
        if (button == null || EventSystem.current == null) return;
        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(button.gameObject);
    }
}

/// <summary>Anima um Image de UI com os quadros de uma spritesheet (personagens no menu).</summary>
public sealed class UiSpriteAnimator : MonoBehaviour
{
    private Image image;
    private Sprite[] frames;
    private float fps = 12f, timer;
    private int index;
    public void Initialize(Sprite[] animationFrames, float framesPerSecond)
    {
        image = GetComponent<Image>(); frames = animationFrames; fps = framesPerSecond; index = 0;
        if (frames != null && frames.Length > 0) image.sprite = frames[0];
    }
    private void Update()
    {
        if (frames == null || frames.Length < 2) return;
        timer += Time.unscaledDeltaTime;
        while (timer >= 1f / fps) { timer -= 1f / fps; index = (index + 1) % frames.Length; image.sprite = frames[index]; }
    }
}

/// <summary>Pequena animação de escala quando o botão é destacado (mouse ou teclado).</summary>
public sealed class ButtonPop : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler, IPointerExitHandler
{
    private float target = 1f;
    private bool hovered, selected;
    public void OnSelect(BaseEventData eventData) { selected = true; Refresh(); if (Time.unscaledTime > .5f) AudioManager.Play("hover", .5f); }
    public void OnDeselect(BaseEventData eventData) { selected = false; Refresh(); }
    public void OnPointerEnter(PointerEventData eventData)
    {
        hovered = true;
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(gameObject);
        Refresh();
    }
    public void OnPointerExit(PointerEventData eventData) { hovered = false; Refresh(); }
    private void Refresh() { target = hovered || selected ? 1.07f : 1f; }
    private void Update()
    {
        float scale = Mathf.MoveTowards(transform.localScale.x, target, Time.unscaledDeltaTime * 1.2f);
        transform.localScale = new Vector3(scale, scale, 1f);
    }
}

/// <summary>Transição com fade entre cenas. Sobrevive à troca de cena para fazer o fade de entrada.</summary>
public sealed class SceneFader : MonoBehaviour
{
    private static SceneFader instance;
    private Image overlay;
    private bool busy;

    public static void FadeTo(string sceneName)
    {
        if (instance == null) Create();
        if (!instance.busy) instance.StartCoroutine(instance.Run(sceneName));
    }

    /// <summary>Chamado no início de cada cena para garantir o fade de entrada.</summary>
    public static void FadeIn()
    {
        if (instance == null) Create();
        instance.StartCoroutine(instance.Fade(1f, 0f, .35f));
    }

    private static void Create()
    {
        Canvas canvas = UiKit.CreateCanvas("Transição", 1000);
        DontDestroyOnLoad(canvas.gameObject);
        instance = canvas.gameObject.AddComponent<SceneFader>();
        instance.overlay = UiKit.CreateDim(canvas.transform, 0f);
        instance.overlay.color = new Color(UiKit.Ink.r, UiKit.Ink.g, UiKit.Ink.b, 0f);
        instance.overlay.raycastTarget = false;
    }

    private IEnumerator Run(string sceneName)
    {
        busy = true;
        overlay.raycastTarget = true;
        yield return Fade(0f, 1f, .35f);
        Time.timeScale = 1f;
        AsyncOperation load = SceneManager.LoadSceneAsync(sceneName);
        while (!load.isDone) yield return null;
        yield return Fade(1f, 0f, .35f);
        overlay.raycastTarget = false;
        busy = false;
    }

    private IEnumerator Fade(float from, float to, float duration)
    {
        float time = 0f;
        while (time < duration)
        {
            time += Time.unscaledDeltaTime;
            SetAlpha(Mathf.Lerp(from, to, time / duration));
            yield return null;
        }
        SetAlpha(to);
    }

    private void SetAlpha(float alpha)
    {
        Color color = overlay.color; color.a = alpha; overlay.color = color;
    }
}
