using System;
using System.Collections.Generic;
using UnityEngine;

public static class GameplaySelfTests
{
    public static IReadOnlyList<string> Run()
    {
        List<string> passed = new List<string>();
        Check("Limita movimento negativo", PlatformerRules.ClampInput(-3f) == -1f, passed);
        Check("Limita movimento positivo", PlatformerRules.ClampInput(3f) == 1f, passed);
        Check("Mantém movimento neutro", PlatformerRules.ClampInput(0f) == 0f, passed);
        Check("Mantém movimento válido", PlatformerRules.ClampInput(0.6f) == 0.6f, passed);
        Check("Velocidade horizontal positiva", PlatformerRules.HorizontalVelocity(1f, 6f) == 6f, passed);
        Check("Velocidade horizontal negativa", PlatformerRules.HorizontalVelocity(-1f, 6f) == -6f, passed);
        Check("Parada horizontal", PlatformerRules.HorizontalVelocity(0f, 6f) == 0f, passed);
        Check("Primeiro pulo permitido", PlatformerRules.CanJump(0, 2), passed);
        Check("Segundo pulo permitido", PlatformerRules.CanJump(1, 2), passed);
        Check("Terceiro pulo bloqueado", !PlatformerRules.CanJump(2, 2), passed);
        Check("Limite zero bloqueia pulo", !PlatformerRules.CanJump(0, 0), passed);
        Check("Pulo avança contador", PlatformerRules.NextJumpCount(0, 2) == 1, passed);
        Check("Pulo duplo avança contador", PlatformerRules.NextJumpCount(1, 2) == 2, passed);
        Check("Contador não ultrapassa limite", PlatformerRules.NextJumpCount(2, 2) == 2, passed);
        Check("Pouso restaura pulos", PlatformerRules.ResetJumps() == 0, passed);
        Check("Pouso novo restaura pulos", PlatformerRules.IsLanding(false, true), passed);
        Check("Contato contínuo não restaura pulos", !PlatformerRules.IsLanding(true, true), passed);
        Check("Ar não restaura pulos", !PlatformerRules.IsLanding(false, false), passed);
        Check("Queda detectada", PlatformerRules.IsOutOfBounds(-7.1f, -7f), passed);
        Check("Altura segura não mata", !PlatformerRules.IsOutOfBounds(-6.9f, -7f), passed);
        Check("Vitória exige todas frutas", PlatformerRules.IsLevelComplete(8, 8), passed);
        Check("Vitória bloqueada sem fruta", !PlatformerRules.IsLevelComplete(7, 8), passed);
        Check("Fase vazia é válida", PlatformerRules.IsLevelComplete(0, 0), passed);
        Check("Avança para a próxima fase", PlatformerRules.NextLevelIndex(0, 3) == 1, passed);
        Check("Última fase não ultrapassa limite", PlatformerRules.NextLevelIndex(2, 3) == 3, passed);
        Check("Sem fases permanece no limite", PlatformerRules.NextLevelIndex(0, 0) == 0, passed);

        // Validação do level design: nada flutuando, nada em cima de espinho
        for (int i = 0; i < LevelData.Levels.Length; i++)
        {
            LevelDefinition level = LevelData.Levels[i];
            string label = "Fase " + (i + 1) + ": ";
            Check(label + "tem um início e uma bandeira", level.Count('P') == 1 && level.Count('G') == 1, passed);
            Check(label + "tem frutas", level.Count('o') > 0, passed);
            Check(label + "linhas do mapa com a mesma largura", SameWidth(level), passed);
            Check(label + "nenhum espinho flutuando", SpikesGrounded(level), passed);
            Check(label + "nenhuma fruta em cima de espinho", FruitsSafe(level), passed);
        }
        return passed;
    }

    private static bool SameWidth(LevelDefinition level)
    {
        foreach (string row in level.rows) if (row.Length != level.Width) return false;
        return true;
    }

    private static bool SpikesGrounded(LevelDefinition level)
    {
        for (int r = 0; r < level.Height; r++)
            for (int c = 0; c < level.Width; c++)
                if (level.rows[r][c] == '^' && level.At(r + 1, c) != '#') return false;
        return true;
    }

    private static bool FruitsSafe(LevelDefinition level)
    {
        for (int r = 0; r < level.Height; r++)
            for (int c = 0; c < level.Width; c++)
                if (level.rows[r][c] == 'o' && (level.At(r + 1, c) == '^' || level.At(r + 2, c) == '^')) return false;
        return true;
    }

    private static void Check(string name, bool condition, ICollection<string> passed)
    {
        if (!condition) { Debug.LogError("[Aventura do Joaquim] Teste falhou: " + name); return; }
        passed.Add(name);
    }
}

public static class PlatformerRules
{
    public static float ClampInput(float input) { return Mathf.Clamp(input, -1f, 1f); }
    public static float HorizontalVelocity(float input, float speed) { return ClampInput(input) * speed; }
    public static bool CanJump(int jumpsUsed, int maxJumps) { return jumpsUsed < maxJumps; }
    public static int NextJumpCount(int jumpsUsed, int maxJumps) { return CanJump(jumpsUsed, maxJumps) ? jumpsUsed + 1 : jumpsUsed; }
    public static int ResetJumps() { return 0; }
    public static bool IsLanding(bool wasGrounded, bool isGrounded) { return !wasGrounded && isGrounded; }
    public static bool IsOutOfBounds(float y, float limit) { return y < limit; }
    public static bool IsLevelComplete(int collected, int total) { return collected == total; }
    public static int NextLevelIndex(int currentLevel, int levelCount) { return Mathf.Min(currentLevel + 1, levelCount); }
}
