using System;
using System.Collections.Generic;
using UnityEngine;

public static class PixelArtLibrary
{
    private static readonly Dictionary<string, Sprite[]> Cache = new Dictionary<string, Sprite[]>();
    private static readonly Dictionary<long, Sprite> TileCache = new Dictionary<long, Sprite>();
    private static Font font;

    public static Sprite First(string resourcePath)
    {
        Sprite[] sprites = All(resourcePath);
        return sprites.Length > 0 ? sprites[0] : null;
    }

    /// <summary>Carrega todos os quadros de uma spritesheet, ordenados pelo número do quadro (_0, _1, ... _10).</summary>
    public static Sprite[] All(string resourcePath)
    {
        if (Cache.TryGetValue(resourcePath, out Sprite[] cached)) return cached;

        Sprite[] sprites = Resources.LoadAll<Sprite>(resourcePath);
        Array.Sort(sprites, (a, b) => FrameNumber(a.name).CompareTo(FrameNumber(b.name)));
        Cache[resourcePath] = sprites;
        if (sprites.Length == 0) Debug.LogWarning("Sprite não encontrado: " + resourcePath);
        return sprites;
    }

    /// <summary>Bloco 16x16 do tileset de terreno pela coluna/linha da imagem (linha 0 = topo).</summary>
    public static Sprite TerrainTile(int column, int row)
    {
        long key = column * 1000L + row;
        if (TileCache.TryGetValue(key, out Sprite tile)) return tile;
        Sprite[] tiles = All("PixelAdventure/Terrain/Terrain Sliced (16x16)");
        foreach (Sprite sprite in tiles)
        {
            Rect rect = sprite.rect;
            int spriteColumn = Mathf.RoundToInt(rect.x / 16f);
            int spriteRow = Mathf.RoundToInt((sprite.texture.height - rect.y - rect.height) / 16f);
            if (spriteColumn == column && spriteRow == row) { tile = sprite; break; }
        }
        if (tile == null && tiles.Length > 0) tile = tiles[0];
        TileCache[key] = tile;
        return tile;
    }

    public static Font Font
    {
        get
        {
            if (font == null) font = Resources.Load<Font>("Fonts/PixelifySans-500");
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return font;
        }
    }

    private static int FrameNumber(string spriteName)
    {
        int underscore = spriteName.LastIndexOf('_');
        if (underscore < 0) return 0;
        return int.TryParse(spriteName.Substring(underscore + 1), out int number) ? number : 0;
    }
}

public sealed class PixelSpriteAnimator : MonoBehaviour
{
    [SerializeField] private float framesPerSecond = 10f;

    private SpriteRenderer spriteRenderer;
    private Sprite[] frames;
    private float timer;
    private int frameIndex;
    private bool loop = true;
    private Action onComplete;

    public void Initialize(Sprite[] animationFrames, float animationFramesPerSecond = 10f)
    {
        framesPerSecond = animationFramesPerSecond;
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        SetFrames(animationFrames);
    }

    public void SetFrames(Sprite[] animationFrames)
    {
        if (ReferenceEquals(frames, animationFrames) && loop) return;
        frames = animationFrames;
        loop = true;
        onComplete = null;
        Restart();
    }

    /// <summary>Toca uma animação uma única vez e chama o callback ao terminar.</summary>
    public void PlayOnce(Sprite[] animationFrames, float animationFramesPerSecond, Action finished)
    {
        frames = animationFrames;
        framesPerSecond = animationFramesPerSecond;
        loop = false;
        onComplete = finished;
        Restart();
    }

    private void Restart()
    {
        timer = 0f;
        frameIndex = 0;
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (frames != null && frames.Length > 0 && spriteRenderer != null) spriteRenderer.sprite = frames[0];
    }

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void Update()
    {
        if (frames == null || frames.Length == 0 || spriteRenderer == null) return;
        if (loop && frames.Length < 2) return;

        timer += Time.deltaTime;
        float frameDuration = 1f / Mathf.Max(1f, framesPerSecond);
        while (timer >= frameDuration)
        {
            timer -= frameDuration;
            if (!loop && frameIndex >= frames.Length - 1)
            {
                Action callback = onComplete;
                onComplete = null;
                loop = true;
                frames = null;
                if (callback != null) callback();
                return;
            }
            frameIndex = (frameIndex + 1) % frames.Length;
            spriteRenderer.sprite = frames[frameIndex];
        }
    }
}
