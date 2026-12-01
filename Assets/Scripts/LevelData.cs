// Gerado a partir do designer de fases. Cada caractere = 1 bloco de 0,5 unidade.
// Legenda: # terreno | = plataforma de passagem (atravessa por baixo) | ^ espinhos | o fruta
//          T trampolim | C checkpoint | G bandeira final | P início do jogador
//          F plataforma que cai | K bloco esmagador | f armadilha de fogo (faz parte do chão)
using UnityEngine;

public static class LevelData
{
    public const float Cell = 0.5f;

    public static readonly LevelDefinition[] Levels =
    {
        new LevelDefinition("1 - O Primeiro Salto", "Blue", 0, new[]
        {
            "##                                                                                                                    ##",
            "##                                                                                                                    ##",
            "##                                                                                                                    ##",
            "##                                                                                                                    ##",
            "##                                                                                                                    ##",
            "##                                                                                                                    ##",
            "##                                                                                                                    ##",
            "##                                                                                                                    ##",
            "##                                                                                                                    ##",
            "##                                                                                                                    ##",
            "##                                                o                                                                   ##",
            "##                                             ======                                                                 ##",
            "##                                                                                                                    ##",
            "##                                                                                                                    ##",
            "##                                         o             o                  o                                o        ##",
            "##              o                       ======          ###             =========                           ###       ##",
            "##                                                      ###                                                 ###       ##",
            "##       o    ####          o                           ###                                  FFFF       ### ###       ##",
            "##   P        ####    ^^^                               ###  C     ^^      ^^^                          ### ###   G   ##",
            "###############################     #######################################################       ######################",
            "###############################     #######################################################       ######################",
            "###############################     #######################################################       ######################",
        },
        new MoverData[] {  },
        new SawData[] {  }),
        new LevelDefinition("2 - Caminho Suspenso", "Green", 1, new[]
        {
            "##                                                                                                                                        ##",
            "##                                                                                                                                        ##",
            "##                                                                                                                                        ##",
            "##                                                                                                                                        ##",
            "##                                                                                                                                        ##",
            "##                                                                                                                                        ##",
            "##                                                                                                                                        ##",
            "##                                                                                                                                        ##",
            "##                                                                                                                                        ##",
            "##                                                                                                                                        ##",
            "##                                             o                                                                                          ##",
            "##                                         ========                   o                                                                   ##",
            "##                                                                  ####                                                                  ##",
            "##                                                     o            ####                              o                                   ##",
            "##                           o                       ====                                           FFFF                                  ##",
            "##                                                                                          o                                o            ##",
            "##                                                                                         ###                              ###           ##",
            "##          o                                                                              ###                              ###           ##",
            "##   P          ^^                      T   ^^^^^^^       C                            ^^^ ###             C                ###      G    ##",
            "#######################            ##########################                      ############f#f#############        #####################",
            "#######################            ##########################                      ############################        #####################",
            "#######################            ##########################                      ############################        #####################",
        },
        new MoverData[] { new MoverData(17, 24, 4, 6, 0, 1.2f), new MoverData(18, 62, 4, 0, -6, 1f), new MoverData(12, 74, 4, 5, 0, 1.4f), new MoverData(17, 112, 3, 3, 0, 1.6f) },
        new SawData[] {  }),
        new LevelDefinition("3 - A Prova Final", "Purple", 2, new[]
        {
            "##                                                                                                                                                            ##",
            "##                                                                                                                                                            ##",
            "##                                                                                                                                                            ##",
            "##                                                                                                                                                            ##",
            "##                                                                                                                                                            ##",
            "##                                                                                                                                                            ##",
            "##                                                                                                                                                            ##",
            "##                                                                                                                                                            ##",
            "##                                                                                                                                                            ##",
            "##                                                           o                                                                                                ##",
            "##                                                         FFFF                 o                                                                 K           ##",
            "##                                                                             ###                      K                                                     ##",
            "##                                          o                                  ###                                                                            ##",
            "##                                       =======                               ###      o                                    o               o                ##",
            "##                                  o                                          ###   =======                                ###           ======              ##",
            "##                                =====                                        ###                                          ###                               ##",
            "##                    ##                                                       ###                               ###        ###                               ##",
            "##          o         ##                                                       ###                               ###        ###                               ##",
            "##   P                                    ^^^^^   C                         T  ###  ^^^^^^^^^      C        ^^^  ###  ^^^^  ###                           G   ##",
            "###################        ##########################                    ############################################################################ff#########",
            "###################        ##########################                    #######################################################################################",
            "###################        ##########################                    #######################################################################################",
        },
        new MoverData[] { new MoverData(18, 54, 3, 0, -7, 1.1f), new MoverData(11, 67, 3, 4, 0, 1.5f) },
        new SawData[] { new SawData(18, 31, 8, 0, 1.3f), new SawData(10, 41, 6, 0, 1f), new SawData(6, 66, 0, 8, 1.2f), new SawData(11, 85, 6, 0, 1.6f), new SawData(18, 128, 7, 0, 1.8f) }),
    };
}

public sealed class LevelDefinition
{
    public readonly string name, background;
    public readonly int theme;
    public readonly string[] rows;
    public readonly MoverData[] movers;
    public readonly SawData[] saws;
    public int Height { get { return rows.Length; } }
    public int Width { get { return rows[0].Length; } }
    public LevelDefinition(string name, string background, int theme, string[] rows, MoverData[] movers, SawData[] saws)
    { this.name = name; this.background = background; this.theme = theme; this.rows = rows; this.movers = movers; this.saws = saws; }
    public char At(int row, int col)
    {
        if (col < 0 || col >= Width) return '#';
        if (row >= Height) return '#';
        if (row < 0) return ' ';
        return rows[row][col];
    }
    /// <summary>Centro da célula (linha 0 = topo) em coordenadas do mundo.</summary>
    public Vector2 CellCenter(int row, int col) { return new Vector2((col + .5f) * LevelData.Cell, (Height - 1 - row + .5f) * LevelData.Cell); }
    public static bool IsSolid(char c) { return c == '#' || c == 'f'; }
    public bool SolidAt(int row, int col) { return IsSolid(At(row, col)); }
    public int Count(char c) { int n = 0; foreach (string r in rows) foreach (char ch in r) if (ch == c) n++; return n; }
}

public readonly struct MoverData
{
    public readonly int row, col, width, travelCols, travelRows; public readonly float speed;
    public MoverData(int row, int col, int width, int travelCols, int travelRows, float speed)
    { this.row = row; this.col = col; this.width = width; this.travelCols = travelCols; this.travelRows = travelRows; this.speed = speed; }
}

public readonly struct SawData
{
    public readonly int row, col, travelCols, travelRows; public readonly float speed;
    public SawData(int row, int col, int travelCols, int travelRows, float speed)
    { this.row = row; this.col = col; this.travelCols = travelCols; this.travelRows = travelRows; this.speed = speed; }
}
