## Changes

- The Windows `.exe` files (desktop app and command line) and the app window on Windows and Linux now show the app icon.
- Users who already have 1.0.0 must download the app again to get the icon, because the app does not offer an update to the same version.

## Features

### Desktop app

- Choose a mods folder, a single mod folder or an `.ini` by dropping it in, typing its path, or using Browse.
- Run the **fix** preset, or tick individual tools and set their options, then press **Run**.
- **Analyze** reports problems, missing files, overrides and the game version each part was made for.
- **Dry run** shows what would change without writing files; changed files can keep `.back` originals, which **Restore** puts back.
- Settings can install the xxmi-lang language server and set up code editors to use it.
- Updates itself to new versions, with one click; the Mac app is downloaded by hand instead.

### Fixing mods

- **format** repairs broken `.ini` lines and tidies section and resource names, conditions and sections that do nothing.
- **split** carries a mod across a character's component split, such as Jane 2.5 or Belle 3.0.
- **texcoord** and **blend** update texture-coordinate buffers and bone indices when a mod's layout or bone palette changed. A component the fixer data has no newest blend layout for is left as it is, with a warning.
- **hash** updates hashes and match values for the current game version.
- **lod** adds overrides so a mod keeps showing when the game draws a lighter mesh at a distance.
- **slotfix** writes the texture lines that ZZMI's SlotFix reads; it is not part of the **fix** preset, so tick it when you want it.
- **info** and **lint** report which character and game version a mod targets and what is wrong with it, without changing files.
- An `.ini` saved as UTF-16 is left alone and reported, because XXMI cannot read it.
- **dhash** turns texture lines into XXMI texture filters that find a texture by its look.

### Fixer data

- **ZZMI-FixerData.bin** holds fixer data for every player character, built from the asset repository's history.
- The fixer data bar shows which data is in use and updates it the way you got it last. Settings can also generate it from GitHub or a local clone, which needs git, and lists the repositories the app has downloaded so you can delete them.

### Themes and languages

- **Street** is the default look and downloads on first run; **Plain** is built in.
- Settings install themes from a `.zip`, switch on **Reduce motion**, and choose a language; English is built in.
- Other languages are folders in `languages/` that are picked in Settings.
- Themes and languages with a git address in their `manifest.json` can be checked for updates and installed.
- A broken theme, language or preset file is reported, and the app still starts.

## Downloads

| File | For |
|---|---|
| `ZZMI-Hub-GUI-win-x64.exe` | Desktop app on Windows (x64) |
| `ZZMI-Hub-GUI-linux-x64` | Desktop app on Linux (x64); `chmod +x` it |
| `ZZMI-Hub-GUI-macos-arm64.zip` | Desktop app on Apple silicon Macs (macOS 14 or later): `ZZMI-Hub.app` |
| `ZZMI-Hub-CLI-win-x64.exe` | Command line on Windows (x64) |
| `ZZMI-Hub-CLI-linux-x64` | Command line on Linux (x64); `chmod +x` it |
| `ZZMI-Hub-CLI-macos-arm64` | Command line on Apple silicon Macs (macOS 14 or later); `chmod +x` it, and `xattr -d com.apple.quarantine` on it if macOS blocks it |
| `ZZMI-Hub-Native-win-x64.zip` | Native library for Windows (x64): `zzmi_hub.dll`, `zzmi_hub.lib`, `zzmi_hub.h`, `LICENSE` |
| `ZZMI-Hub-Native-linux-x64.zip` | Native library for Linux (x64): `zzmi_hub.so`, `zzmi_hub.h`, `LICENSE` |
| `ZZMI-Hub-Native-macos-arm64.zip` | Native library for Apple silicon Macs (macOS 14 or later): `zzmi_hub.dylib`, `zzmi_hub.h`, `LICENSE` |
| `ZZMI-FixerData.bin` | Fixer data for every player character, from the asset history |
| `ZZMI-Hub-Theme-Street.zip` | The default look; the app downloads it on first run |

`ZZMI-Hub-update.txt` and its signature `ZZMI-Hub-update.txt.sig` are what the desktop app checks before it updates itself or the fixer data.
Every other file has its SHA-256 listed under Checksums in these notes; the desktop app checks the theme against it, and downloads it again only when it differs.

Put `ZZMI-FixerData.bin` next to the executable: the fixers that follow character history (`split`, `hash`, `texcoord`, `blend`) need it.
The desktop app can also generate it: **Generate from GitHub** under Fixer data in Settings (needs git).

On a Mac, unzip `ZZMI-Hub-GUI-macos-arm64.zip` and move `ZZMI-Hub.app` to Applications. The app is not notarized, so macOS blocks it the first time: open it once and dismiss the warning, then press **Open Anyway** under System Settings > Privacy & Security. The Mac app does not update itself; download new versions by hand.

The Mac build has only been tested on a GitHub runner (Apple silicon, macOS 26), not on a personal Mac. If you run it, report problems on this repository's issues page on GitHub.

## Usage

Open `ZZMI-Hub-GUI` (`ZZMI-Hub.app` on a Mac), choose or drop a mods folder, and press **Run** with the **fix** preset.
A mod folder or an `.ini` works the same way.
Every changed file keeps its original beside it as `<name>.back`.
Later fixes leave that `.back` as it is; tick **Refresh the .back files on the next run** to replace the backups of every mod that run changes with its files as they are now.
**Restore** puts back the `.back` of every file a fix changed and removes the files fixes added. Other `.back` files are left alone. Edits you made after a fix are lost.
The repairs are checked against the mod files, not in the game, so test a fixed mod in game before you rely on it.

Fixer data in this release was generated from [ZZ-Model-Importer-Assets](https://github.com/Satan1c/ZZ-Model-Importer-Assets) at `{assets}`, with LoD meshes from [LoDs](https://github.com/xardas228/LoDs) at `{lods}`.
