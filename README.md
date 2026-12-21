# Solitaire Collection

Solitaire Collection is an offline Windows app with 11 games, daily challenges and separate saves for each game. It uses WPF and .NET 8.

![Solitaire Collection home screen](Design/Home-English.png)

**Solitaire** · Klondike, Spider, FreeCell, Pyramid and TriPeaks

**Casual games** · Mahjong, Bubble, Jewel, Gravity Blocks, Sudoku and Jigsaw

The app follows the Windows display language by default. Choose English, [French](Design/Home-French.png) or [Spanish](Design/Home-Spanish.png) from the globe menu. Other system languages fall back to English.

## Play

Select a cover to start a game, resume a saved round or play today's challenge. The house button returns to the collection. Daily and regular games are saved separately in `%LOCALAPPDATA%\SolitaireCollection\library.json`.

| Key | Action |
| --- | --- |
| F1 / F2 | Rules / new game |
| Ctrl+Z / Ctrl+Y | Undo / redo |
| H | Hint |
| P | Pause |
| Home | Game collection |
| F11 | Full screen |

## Build on Windows

Install the .NET 8 SDK and run these commands from the repository root.

```powershell
dotnet run -c Release --project .\Tests\SolitaireCollection.Tests.csproj
dotnet publish .\Desktop\SolitaireCollection.csproj -c Release -p:PublishProfile=Portable
```

Run `Release\SolitaireCollection.exe` to play. The portable build includes the runtime for 64-bit Windows.

## Build an installer

After publishing the portable app, run `ISCC.exe .\Installer\SolitaireCollection.iss` with Inno Setup 7 on your PATH. Setup installs for the current Windows account and adds a Start menu entry. Uninstalling keeps saved games.

For a signed build, install the Windows SDK signing tools and run `.\Installer\Build-SignedInstaller.ps1 -Thumbprint <certificate-thumbprint>` with your own code-signing certificate in the current user's Personal store. The script signs the app, installer and uninstaller and requests DigiCert timestamps. The resulting files are in `Release\`.
