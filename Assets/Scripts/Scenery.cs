using UnityEngine;
using UnityEngine.UI;

/// <summary>Cenário de cada fase: fundo em camadas com parallax, decoração no chão, partículas de ambiente, vinheta e música.</summary>
public sealed class Scenery : MonoBehaviour
{
    private struct Layer { public string sprite; public float parallax, drift; public Layer(string s, float p, float d = 0f) { sprite = s; parallax = p; drift = d; } }
    private struct Theme
    {
        public Layer[] layers; public string music; public Color terrainTint; public string[] decorations; public float decorationChance;
        public string ambient; public bool vignette; public int terrainCol, terrainRow;
    }

    private static readonly Theme[] Themes =
    {
        new Theme { layers = new[] { new Layer("l1_sky", 0f), new Layer("l1_clouds", .05f, .25f), new Layer("l1_far", .12f), new Layer("l1_mid", .25f), new Layer("l1_near", .4f) },
                    music = "music_game", terrainTint = Color.white, terrainCol = 6, terrainRow = 0, decorationChance = .22f,
                    decorations = new[] { "deco_grass", "deco_grass", "deco_flower_red", "deco_flower_yellow" } },
        new Theme { layers = new[] { new Layer("l2_sky", .02f), new Layer("l2_far", .12f), new Layer("l2_mid", .25f), new Layer("l2_near", .4f) },
                    music = "music_game", terrainTint = new Color(1f, .93f, .88f), terrainCol = 6, terrainRow = 4, decorationChance = .2f,
                    decorations = new[] { "deco_leaves", "deco_leaves", "deco_mushroom", "deco_grass" }, ambient = "leaf" },
        new Theme { layers = new[] { new Layer("l3_sky", .02f), new Layer("l3_far", .1f), new Layer("l3_mid", .25f), new Layer("l3_fog", .45f, .35f) },
                    music = "music_dark", terrainTint = new Color(.78f, .72f, .9f), terrainCol = 0, terrainRow = 0, decorationChance = .16f,
                    decorations = new[] { "deco_tomb", "deco_cross", "deco_skull", "deco_deadbush", "deco_deadbush" }, ambient = "ember", vignette = true },
    };

    private Camera targetCamera;
    private GameObject vignette, ambientObject;
    private Transform[] layerObjects;
    private Layer[] layerData;
    private const float LayerWidth = 32f; // 512 px a 16 px por unidade

    public static int ThemeCount { get { return Themes.Length; } }
    public static Color TerrainTint(int theme) { return Themes[Clamp(theme)].terrainTint; }
    public static Vector2Int TerrainBlock(int theme) { Theme t = Themes[Clamp(theme)]; return new Vector2Int(t.terrainCol, t.terrainRow); }
    private static int Clamp(int theme) { return Mathf.Clamp(theme, 0, Themes.Length - 1); }

    /// <summary>Só o fundo em camadas (usado no menu).</summary>
    public static Scenery CreateBackdrop(Camera camera, int themeIndex) { return Build(camera, Themes[Clamp(themeIndex)]); }

    public static Scenery Create(Camera camera, LevelDefinition level, Transform levelRoot, Canvas hud)
    {
        Theme theme = Themes[Clamp(level.theme)];
        Scenery scenery = Build(camera, theme);
        scenery.Decorate(level, levelRoot, theme);
        if (!string.IsNullOrEmpty(theme.ambient)) scenery.Ambient(theme.ambient, camera);
        if (theme.vignette && hud != null) scenery.vignette = Vignette(hud);
        AudioManager.PlayMusic(theme.music);
        return scenery;
    }

    private static Scenery Build(Camera camera, Theme theme)
    {
        GameObject root = new GameObject("Cenário");
        Scenery scenery = root.AddComponent<Scenery>();
        scenery.targetCamera = camera;
        scenery.layerData = theme.layers;
        scenery.layerObjects = new Transform[theme.layers.Length];

        float height = camera.orthographicSize * 2f;
        for (int i = 0; i < theme.layers.Length; i++)
        {
            Sprite sprite = Resources.Load<Sprite>("Scenery/" + theme.layers[i].sprite);
            GameObject layer = new GameObject("Camada " + theme.layers[i].sprite);
            layer.transform.SetParent(root.transform, false);
            SpriteRenderer renderer = layer.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.drawMode = SpriteDrawMode.Tiled;
            renderer.sortingOrder = -100 + i;
            float scale = sprite != null ? height / sprite.bounds.size.y : 1f;
            layer.transform.localScale = new Vector3(scale, scale, 1f);
            renderer.size = new Vector2(LayerWidth * 3f / scale, height / scale);
            scenery.layerObjects[i] = layer.transform;
        }
        return scenery;
    }

    private void LateUpdate()
    {
        if (targetCamera == null) return;
        Vector3 cam = targetCamera.transform.position;
        for (int i = 0; i < layerObjects.Length; i++)
        {
            float offset = Mathf.Repeat(cam.x * layerData[i].parallax + Time.time * layerData[i].drift, LayerWidth);
            layerObjects[i].position = new Vector3(cam.x - offset + LayerWidth * .5f, cam.y, 10f);
        }
    }

    /// <summary>Plantinhas, lápides etc. sobre o terreno, em posições fixas (sorteio com semente).</summary>
    private void Decorate(LevelDefinition level, Transform levelRoot, Theme theme)
    {
        System.Random random = new System.Random(level.name.Length * 97 + level.Width);
        Transform group = new GameObject("Decoração").transform;
        group.SetParent(levelRoot, false);
        for (int row = 1; row < level.Height; row++)
        {
            for (int col = 0; col < level.Width; col++)
            {
                if (level.rows[row][col] != '#' || level.rows[row - 1][col] != ' ') continue;
                if (col < 2 || col >= level.Width - 2) continue;
                bool nearObject = false;
                for (int d = -1; d <= 1; d++) { char c = level.At(row - 1, col + d); if (c != ' ' && c != '#') nearObject = true;
                if (level.At(row - 2, col) == 'K') nearObject = true; }
                if (nearObject || random.NextDouble() > theme.decorationChance) continue;

                Sprite sprite = Resources.Load<Sprite>("Scenery/" + theme.decorations[random.Next(theme.decorations.Length)]);
                if (sprite == null) continue;
                GameObject deco = new GameObject("Enfeite");
                deco.transform.SetParent(group, false);
                Vector2 top = level.CellCenter(row, col) + new Vector2((float)(random.NextDouble() - .5) * .2f, .25f);
                deco.transform.position = new Vector3(top.x, top.y - .03f, 0f);
                if (random.NextDouble() < .5) deco.transform.localScale = new Vector3(-1f, 1f, 1f);
                SpriteRenderer renderer = deco.AddComponent<SpriteRenderer>();
                renderer.sprite = sprite;
                renderer.sortingOrder = 1;
            }
        }
    }

    /// <summary>Folhas caindo (fase 2) ou brasas subindo (fase 3), presas à câmera.</summary>
    private void Ambient(string spriteName, Camera camera)
    {
        GameObject ambient = new GameObject("Ambiente");
        ambientObject = ambient;
        ambient.transform.SetParent(camera.transform, false);
        bool leaves = spriteName == "leaf";
        ambient.transform.localPosition = new Vector3(0f, leaves ? camera.orthographicSize + .5f : -camera.orthographicSize - .5f, 10f);
        ParticleSystem system = ambient.AddComponent<ParticleSystem>();
        system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = system.main;
        main.loop = true;
        main.startLifetime = leaves ? 9f : 7f;
        main.startSpeed = leaves ? new ParticleSystem.MinMaxCurve(.6f, 1.2f) : new ParticleSystem.MinMaxCurve(.5f, 1.3f);
        main.startSize = leaves ? new ParticleSystem.MinMaxCurve(.25f, .4f) : new ParticleSystem.MinMaxCurve(.08f, .16f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 80;
        main.prewarm = true;
        var emission = system.emission;
        emission.rateOverTime = leaves ? 3f : 6f;
        var shape = system.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(camera.orthographicSize * camera.aspect * 2.4f, .2f, 1f);
        shape.rotation = new Vector3(leaves ? 90f : -90f, 0f, 0f);
        var velocity = system.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = new ParticleSystem.MinMaxCurve(leaves ? -.6f : -.3f, leaves ? .2f : .3f);
        velocity.y = new ParticleSystem.MinMaxCurve(0f, 0f);
        velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);
        var rotation = system.rotationOverLifetime;
        rotation.enabled = true;
        rotation.z = new ParticleSystem.MinMaxCurve(-1.5f, 1.5f);
        if (!leaves)
        {
            var color = system.colorOverLifetime;
            color.enabled = true;
            Gradient fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, .4f, .3f), 1f) },
                         new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, .2f), new GradientAlphaKey(0f, 1f) });
            color.color = fade;
        }
        ParticleSystemRenderer renderer = ambient.GetComponent<ParticleSystemRenderer>();
        Sprite sprite = Resources.Load<Sprite>("Scenery/" + spriteName);
        Material material = new Material(Shader.Find("Sprites/Default"));
        if (sprite != null) material.mainTexture = sprite.texture;
        renderer.material = material;
        renderer.sortingOrder = leaves ? 15 : -50;
        system.Play();
    }

    private static GameObject Vignette(Canvas hud)
    {
        Sprite sprite = Resources.Load<Sprite>("Scenery/vignette");
        RectTransform rect = UiKit.CreateRect("Vinheta", hud.transform, new Vector2(.5f, .5f), Vector2.zero, Vector2.zero);
        UiKit.Stretch(rect);
        rect.SetAsFirstSibling();
        Image image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.raycastTarget = false;
        return rect.gameObject;
    }

    private void OnDestroy()
    {
        if (vignette != null) Destroy(vignette);
        if (ambientObject != null) Destroy(ambientObject);
    }
}
