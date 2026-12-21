# Solitaire Collection

Play five solitaire variants and ten casual games offline on Windows. Each game has daily challenges and saves your progress separately.

Version 1.1.0 adds **Gem Drop**, **Mahjong 3D**, **Ultimate Word Games** and **Minesweeper**. Ultimate Word Games includes Word Paths, Word Twister and Crosswords, with offline word lists and clues in English, French and Spanish.

## Download for Windows

The [latest public release](https://github.com/patriceac/SolitaireCollection/releases/latest) offers two downloads for **64-bit Windows**. Both include the .NET runtime. For the 15-game collection, [build version 1.1.0 from source](#build-on-windows).

- **[Download the installer (v1.0.1)](https://github.com/patriceac/SolitaireCollection/releases/download/v1.0.1/SolitaireCollection-1.0.1-x64-Setup.exe)** to add Solitaire Collection to your Start menu.
- **[Download the portable app](https://github.com/patriceac/SolitaireCollection/releases/latest/download/SolitaireCollection.exe)** to play without installing.

Windows may show an unknown publisher warning because the files are self-signed. The [latest release](https://github.com/patriceac/SolitaireCollection/releases/latest) includes SHA-256 checksums for both downloads.

## Screenshots

The game boards below are rendered from rounds in progress. Select a screenshot to see it at full size.

### Solitaire

| Game selection | Klondike |
| :---: | :---: |
| ![Home screen with all 15 games](Design/Home-English.png) | ![Klondike with three aces on the foundations and a descending red and black run](Design/Gameplay/01-Klondike.png) |
| **Spider** | **FreeCell** |
| ![Two-suit Spider with one of eight runs completed](Design/Gameplay/02-Spider.png) | ![FreeCell with two free cells occupied and all four foundations started](Design/Gameplay/03-FreeCell.png) |
| **Pyramid** | **TriPeaks** |
| ![Pyramid highlighting a four and a nine that add up to thirteen](Design/Gameplay/04-Pyramid.png) | ![TriPeaks with a six-card streak and the eight of clubs on the waste pile](Design/Gameplay/05-TriPeaks.png) |

### Casual games

| Mahjong | Bubble |
| :---: | :---: |
| ![Mahjong with a matching pair of tiles highlighted in green](Design/Gameplay/06-Mahjong.png) | ![Bubble with a bank shot aimed off the right wall](Design/Gameplay/07-Bubble.png) |
| **Jewel** | **Gravity Blocks** |
| ![Jewel with a suggested swap and 19 of 29 jewels collected](Design/Gameplay/08-Jewel.png) | ![Gravity Blocks with three pieces to choose from and a fully charged gravity meter](Design/Gameplay/09-GravityBlocks.png) |
| **Sudoku** | **Jigsaw** |
| ![Sudoku with pencil marks and the selected six highlighted across the grid](Design/Gameplay/10-Sudoku.png) | ![Jigsaw showing a seaside village with 15 of 24 pieces in place](Design/Gameplay/11-Jigsaw.png) |
| **Gem Drop** | **Mahjong 3D** |
| ![Gem Drop with four stone blocks left and three blue gems collected](Design/Gameplay/12-GemDrop.png) | ![Mahjong 3D with a sun cube selected in a rotating tower](Design/Gameplay/13-Mahjong3D.png) |
| **Ultimate Word Games** | **Minesweeper** |
| ![Tracing MOON in Word Paths after finding five words](Design/Gameplay/14-WordGames.png) | ![Minesweeper with six flags on a medium board](Design/Gameplay/15-Minesweeper.png) |

Ultimate Word Games also includes [Word Twister](Design/Gameplay/14-WordTwister.png) and [Crosswords](Design/Gameplay/14-Crosswords.png).

## Play

The app follows the Windows display language by default. Choose English, [French](Design/Home-French.png) or [Spanish](Design/Home-Spanish.png) from the globe menu. Other system languages fall back to English.

Select a cover to start a game, resume a saved round or play today's challenge. The house button returns to the collection. Daily and regular games are saved separately in `%LOCALAPPDATA%\SolitaireCollection\library.json`.

| Key | Action |
| --- | --- |
| F1 / F2 | Rules / new game |
| Ctrl+Z / Ctrl+Y | Undo / redo |
| Ctrl+H / Ctrl+P | Hint / pause (H and P also work outside word games) |
| Left / Right | Rotate the tower in Mahjong 3D |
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
