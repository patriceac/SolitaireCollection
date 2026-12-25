# Solitaire Collection

Play five solitaire variants and ten casual games offline on Windows. Each game has daily challenges and saves your progress separately.

Ultimate Word Games includes Word Paths, Word Twister and Crosswords, with offline word lists and clues in English, French and Spanish.

## Download for Windows

Choose one download for **64-bit Windows**. Both include all 15 games and the .NET runtime.

- **[Download the installer (v1.3.0)](https://github.com/patriceac/SolitaireCollection/releases/download/v1.3.0/SolitaireCollection-1.3.0-x64-Setup.exe)** to install or update Solitaire Collection and keep your saved games.
- **[Download the portable app (v1.3.0)](https://github.com/patriceac/SolitaireCollection/releases/download/v1.3.0/SolitaireCollection.exe)** to play without installing.

Both files are self-signed and timestamped by DigiCert. Windows may show an unknown publisher warning. See the [latest release](https://github.com/patriceac/SolitaireCollection/releases/latest) for release notes and SHA-256 checksums.

## Screenshots

The game boards below are rendered from rounds in progress. Select a screenshot to see it at full size.

### Solitaire

| Game selection | Klondike |
| :---: | :---: |
| ![Home screen with all 15 games](Design/Home-English.png) | ![Klondike with three aces on the foundations and a descending red and black run](Design/Gameplay/01-Klondike.png) |
| **Spider** | **FreeCell** |
| ![Two-suit Spider with one of eight runs completed](Design/Gameplay/02-Spider.png) | ![FreeCell with two free cells occupied and all four foundations started](Design/Gameplay/03-FreeCell.png) |
| **Pyramid** | **TriPeaks** |
| ![Pyramid highlighting an eight and a five that add up to thirteen](Design/Gameplay/04-Pyramid.png) | ![TriPeaks with a six-card streak and the eight of clubs on the waste pile](Design/Gameplay/05-TriPeaks.png) |

### Casual games

| Mahjong | Bubble |
| :---: | :---: |
| ![Turtle Mahjong with 128 tiles remaining](Design/Gameplay/06-Mahjong.png) | ![Bubble with a dotted aiming line and three reserve bubbles](Design/Gameplay/07-Bubble.png) |
| **Jewel** | **Gravity Blocks** |
| ![Jewel with a suggested swap, three target colors and a bonus jewel](Design/Gameplay/08-Jewel.png) | ![Gravity Blocks with a ten-by-ten board, three playable pieces and a preview](Design/Gameplay/09-GravityBlocks.png) |
| **Sudoku** | **Jigsaw** |
| ![Classic Sudoku on Expert with the first cell selected](Design/Gameplay/10-Sudoku.png) | ![Square Jigsaw showing a garden with 14 of 49 pieces in place](Design/Gameplay/11-Jigsaw.png) |
| **Gem Drop** | **Mahjong 3D** |
| ![Gem Drop with five logs left and three fireballs ready](Design/Gameplay/12-GemDrop.png) | ![Mahjong 3D with a fourfold multiplier in the first of five towers](Design/Gameplay/13-Mahjong3D.png) |
| **Ultimate Word Games** | **Minesweeper** |
| ![Word Paths with two stars earned after finding three words](Design/Gameplay/14-WordGames.png) | ![Classic Minesweeper with nine mines after the opening reveal](Design/Gameplay/15-Minesweeper.png) |

Ultimate Word Games also includes [Word Twister](Design/Gameplay/14-WordTwister.png) and [Crosswords](Design/Gameplay/14-Crosswords.png).

## Play

The app follows the Windows display language by default. Choose English, [French](Design/Home-French.png) or [Spanish](Design/Home-Spanish.png) from the globe menu. Other system languages fall back to English.

Select a cover to start a game, resume a saved round or play today's challenge. The house button returns to the collection. Daily and regular games are saved separately in `%LOCALAPPDATA%\SolitaireCollection\library.json`.

The five card games default to **Winnable deal**. Choose **Random deal** for unrestricted shuffles. Four-suit Spider draws from 28 verified deals in winnable mode. **Solver** follows hints on a copy of the current position. If it finds a win, it highlights the first move and shows the number of moves in that solution. Other solutions may exist even when the solver cannot find one.

The card toolbar has five buttons. **New** opens the deal selector. **Undo All** returns to the opening deal and keeps your redo history. Open **More** on the right for Restart, Redo and, in Klondike and FreeCell, Auto-finish. Use the arrow on the left to hide or show the toolbar.

Try **Classic** for 60 shots in Bubble, cascades in Jewel, a 10 × 10 board in Gravity Blocks, log missions in Gem Drop or nine mines in an 8 × 8 field. Sudoku offers six Classic difficulties and irregular regions. Right-click a digit to toggle a pencil mark. In Jigsaw, pick an image and use **Edges** to work on the border first. Mahjong includes the 144-tile Turtle layout. Mahjong 3D offers five towers on one clock. In either game, press Enter to play the hinted pair.

| Key | Action |
| --- | --- |
| F1 / F2 | Rules / new game |
| Ctrl+Z / Ctrl+Y | Undo / redo |
| Ctrl+H / Ctrl+P | Hint / pause (H and P also work outside word games) |
| Space | Draw in Klondike or TriPeaks, deal in Spider, or advance the stock in Pyramid |
| Left / Right or A / D | Rotate the tower in Mahjong 3D |
| Ctrl+R | Rotate the Word Paths grid |
| F | Arm the fireball in Gem Drop or toggle a flag in Minesweeper |
| Enter | Submit a word or accept a word hint |
| Home | Game collection |
| F11 | Full screen |

## Build on Windows

The app uses WPF and .NET 8. Install the .NET 8 SDK and run these commands from the repository root.

```powershell
dotnet run -c Release --project .\Tests\SolitaireCollection.Tests.csproj
dotnet publish .\Desktop\SolitaireCollection.csproj -c Release -p:PublishProfile=Portable
```

Run `Release\SolitaireCollection.exe` to play. The portable build includes the runtime for 64-bit Windows.

See the [word list credits and licenses](Core/Lexicons/NOTICE.txt) for the dictionaries bundled with the app.

## Build an installer

After publishing the portable app, run `ISCC.exe .\Installer\SolitaireCollection.iss` with Inno Setup 7 on your PATH. Setup installs for the current Windows account and adds a Start menu entry. Uninstalling keeps saved games.

For a signed build, install the Windows SDK signing tools and run `.\Installer\Build-SignedInstaller.ps1 -Thumbprint <certificate-thumbprint>` with your own code-signing certificate in the current user's Personal store. The script signs the app, installer and uninstaller and requests DigiCert timestamps. The resulting files are in `Release\`.
