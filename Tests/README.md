# Behaviour tests

These tests check that the app does its job, through what a user or another program sees: a tool run on a mod folder, the CLI, the GUI view models, the LSP protocol and file formats.

- No tests of private helpers, constants, constructors or message wording, and no `InternalsVisibleTo`.
- One test per behaviour, named after the behaviour, and no second test for it through another layer.
- The suite runs in parallel, on Windows and Linux, without network access, in well under a minute.

## Cases

`Mods/<Tool>/<case-name>/` is one run of the tools on a mod:

- `mod/` is the input. Write short inis of your own for the characters of `Game/SampleGame*.cs`; never copy a real mod.
- `expected/` holds only the files that change.
- A buffer is written as text, in `BodyBlend.buf.txt` or `BodyA.ib.txt`: the layout on the first line, then one vertex or triangle per line.
- `case.json` describes the run. Only `tools` is required:

| Member | Meaning |
| --- | --- |
| `tools`, `options` | the tool ids, and more arguments for the command line, where `{mod}` stands for the mod's folder |
| `target` | the file of the mod to run the tools on, instead of the whole mod |
| `exitCode`, `messages` | the exit code, and the codes of every warning and error, and of the other messages the case is about |
| `report` | every line of the report in order, for the cases that are about the report itself |
| `data` | `Empty` for game data that knows no character |
| `madeFor` | the index of the character's version the mod was made for, when it is not the current one |
| `files` | files to make instead of storing them, by a name from `Game/SampleFiles.cs` |
| `changes` | what the run is meant to change in the game, one line per part and register |
| `optOut` | rules that do not hold for the case, each with the reason |

To add a case, write `mod/` and `case.json`, regenerate, and review `expected/` as a diff. For a buffer the run is to create, write its `.txt` with the layout line first. Never regenerate to make a failing test pass before you know why it fails.

```
ZZMI_HUB_REGENERATE=1 dotnet test --project Tests
dotnet test --project Tests --filter-trait Area=SlotFix
```

## Rules

Checked for every case (`Rules/`): a second run changes nothing, restore brings back the original bytes, a dry run writes nothing, no problem is reported twice, the order of the chosen tools does not matter, each draw looks the same for every combination of the mod's variables, but for `changes`, and every comment of the author is still there.
