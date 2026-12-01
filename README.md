# Fruit Rush

Jogo de plataforma 2D em pixel art feito na **Unity 6.5 (6000.5.8f1)** com **C#**.
Colete todas as frutas, desvie das armadilhas e chegue à bandeira nas 3 fases.

Projeto da disciplina **Desenvolvimento de Games (AK522A)**, Engenharia de Software, UNAERP 2026.
Prof. Thiago Nicola Cajuela Garcia.

- **Lucas Queiroz Balduino** (RA 839808)
- **Joaquim Tavares de Matos Neto** (RA 839756)

**Jogue no navegador:** https://lucasqueiroz2120.itch.io/fruit-rush

![Menu inicial](Docs/screenshots/01-menu.png)

## Como jogar

| Tecla | Ação |
|---|---|
| A / D ou setas | Andar |
| Espaço, W ou seta para cima | Pular (aperte de novo no ar para o pulo duplo) |
| Esc | Pausar |
| R | Reiniciar a fase |
| M | Ligar ou desligar o som |

No menu, os botões funcionam com o mouse ou com as setas + Enter.

**Objetivo:** em cada fase, colete as 8 frutas e toque na bandeira final. A bandeira só libera quando todas as frutas foram coletadas. Espinhos, serras, fogo aceso, o bloco esmagador e os buracos fazem o personagem voltar ao último checkpoint. Vença as 3 fases para ver a tela de vitória com seu tempo total e número de mortes.

**Modo difícil:** sem checkpoints e com armadilhas mais rápidas.

## Screenshots

| | |
|---|---|
| ![Escolha de personagem e fase](Docs/screenshots/02-personagem-e-fase.png) | ![Fase 1](Docs/screenshots/03-fase1-campos-verdes.png) |
| Escolha de personagem e fase | Fase 1: O Primeiro Salto |
| ![Fase 2](Docs/screenshots/04-fase2-por-do-sol.png) | ![Fase 3](Docs/screenshots/05-fase3-prova-final.png) |
| Fase 2: Caminho Suspenso | Fase 3: A Prova Final |

## Como clonar e rodar localmente

**Requisitos:** Unity Hub e Unity **6000.5.8f1**. Para gerar a versão web, instale também o módulo **WebGL Build Support**.

1. Clone o repositório:
   ```bash
   git clone https://github.com/lucasqueiroz2120/FruitRush.git
   ```
2. No Unity Hub, clique em **Add → Add project from disk** e selecione a pasta clonada.
3. Abra o projeto com a versão 6000.5.8f1. Na primeira abertura a Unity recria a pasta `Library`, o que leva alguns minutos.
4. Abra a cena `Assets/Scenes/Menu.unity` e aperte **Play**. O jogo sempre começa pelo Menu, mesmo que outra cena esteja aberta no editor.

### Gerar o build

- **Navegador (WebGL):** File → Build Profiles → Web → Switch Platform → Build.
- **Windows:** File → Build Profiles → Windows → Build.

As duas cenas já estão registradas no build, nesta ordem: `Menu` (índice 0) e `Main` (gameplay).

## Estrutura do projeto

```
Assets/
  Scenes/       Menu.unity (tela inicial) e Main.unity (gameplay)
  Scripts/      todo o código do jogo (C#)
  Resources/    sprites, sons, música e fonte carregados em tempo de execução
  Editor/       PlayFromMenu.cs: faz o Play do editor sempre começar pelo Menu
Docs/
  screenshots/  imagens usadas neste README
Packages/, ProjectSettings/   configuração do projeto Unity
```

### Scripts principais

| Script | Responsabilidade |
|---|---|
| `LevelData.cs` | As 3 fases desenhadas como mapas de texto (cada caractere é um bloco) |
| `GameBootstrap.cs` | Lê os mapas e monta a fase por código: terreno, colisores, frutas, armadilhas, câmera e HUD |
| `PlayerController.cs` | Movimento, pulo duplo, coyote time, buffer de pulo, morte e renascimento |
| `GameManager.cs` | Estado da fase: frutas, mortes, tempo, pausa, checkpoints e vitória |
| `Traps.cs` | Plataforma que cai, bloco esmagador e armadilha de fogo |
| `MenuBootstrap.cs` | Tela inicial, escolha de personagem e de fase, opções |
| `SaveSystem.cs` | Salva progresso, recordes e opções em JSON |
| `AudioManager.cs` | Música e efeitos sonoros |
| `GameplaySelfTests.cs` | 41 testes automáticos das regras e do level design, rodados ao iniciar |

## Tecnologias

- Unity 6000.5.8f1 (Built-in Render Pipeline), C#
- Física 2D da Unity (`Rigidbody2D`, colisores e triggers)
- Unity UI (uGUI) para menu e HUD, criados por código
- Input Manager (teclado)

## Créditos

- Arte: pacote **Pixel Adventure**, de Pixel Frog.
- Fonte: **Pixelify Sans** (SIL Open Font License).
- Sons e música: gerados para o projeto.
