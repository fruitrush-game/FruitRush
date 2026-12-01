using System.Collections.Generic;
using UnityEngine;

/// <summary>Sistemas de partículas criados por código (poeira, brilho, confete) e tremida de câmera.</summary>
public static class Effects
{
    private static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();

    /// <summary>Poeira ao pular e ao pousar.</summary>
    public static void Dust(Vector2 position, int count = 8)
    {
        ParticleSystem system = Create("Poeira", "PixelAdventure/Other/Dust Particle", position, 1, 1);
        var main = system.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(.25f, .45f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(.8f, 2f);
        main.startSize = new ParticleSystem.MinMaxCurve(.12f, .28f);
        main.gravityModifier = -.05f;
        var shape = system.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 70f;
        shape.radius = .2f;
        shape.rotation = new Vector3(-90f, 0f, 0f);
        var size = system.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));
        Burst(system, count);
    }

    /// <summary>Brilho ao coletar fruta.</summary>
    public static void Sparkle(Vector2 position)
    {
        ParticleSystem system = Create("Brilho", "PixelAdventure/Other/Dust Particle", position, 1, 1);
        var main = system.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(.3f, .5f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 3.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(.08f, .16f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, .9f, .35f), Color.white);
        var shape = system.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = .1f;
        Burst(system, 12);
    }

    /// <summary>Chuva de confete colorido ao concluir a fase.</summary>
    public static void Confetti(Vector2 position)
    {
        ParticleSystem system = Create("Confete", "PixelAdventure/Other/Confetti (16x16)", position, 6, 1);
        var main = system.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(5f, 9f);
        main.startSize = new ParticleSystem.MinMaxCurve(.25f, .45f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.gravityModifier = .9f;
        var shape = system.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 35f;
        shape.radius = .3f;
        shape.rotation = new Vector3(-90f, 0f, 0f);
        var rotation = system.rotationOverLifetime;
        rotation.enabled = true;
        rotation.z = new ParticleSystem.MinMaxCurve(-6f, 6f);
        Burst(system, 60);
    }

    private static ParticleSystem Create(string label, string spritePath, Vector2 position, int tilesX, int tilesY)
    {
        GameObject effect = new GameObject(label);
        effect.transform.position = new Vector3(position.x, position.y, -1f);
        ParticleSystem system = effect.AddComponent<ParticleSystem>();
        system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = system.main;
        main.duration = .2f;
        main.loop = false;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.stopAction = ParticleSystemStopAction.Destroy;
        var emission = system.emission;
        emission.rateOverTime = 0f;

        ParticleSystemRenderer renderer = effect.GetComponent<ParticleSystemRenderer>();
        renderer.sortingOrder = 20;
        renderer.material = MaterialFor(spritePath);

        if (tilesX * tilesY > 1)
        {
            var sheet = system.textureSheetAnimation;
            sheet.enabled = true;
            sheet.numTilesX = tilesX;
            sheet.numTilesY = tilesY;
            sheet.animation = ParticleSystemAnimationType.WholeSheet;
            sheet.frameOverTime = new ParticleSystem.MinMaxCurve(0f);
            sheet.startFrame = new ParticleSystem.MinMaxCurve(0f, tilesX * tilesY - .01f);
        }
        return system;
    }

    private static void Burst(ParticleSystem system, int count)
    {
        var emission = system.emission;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
        system.Play();
    }

    private static Material MaterialFor(string spritePath)
    {
        if (Materials.TryGetValue(spritePath, out Material material) && material != null) return material;
        Sprite sprite = PixelArtLibrary.First(spritePath);
        material = new Material(Shader.Find("Sprites/Default"));
        if (sprite != null) material.mainTexture = sprite.texture;
        Materials[spritePath] = material;
        return material;
    }
}
