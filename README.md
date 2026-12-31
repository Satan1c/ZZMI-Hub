# ZZMI-Hub

Toolbox for ZZMI (Zenless Zone Zero) mods run through XXMI: brings old mods up to the current game version and keeps their `.ini` files clean.
It has a desktop app and a command line, both native.
Releases contain the desktop app, the command line and the native library for Windows (x64), Linux (x64) and Apple silicon Macs (macOS 14 or later), plus the fixer data and the default theme. Intel Macs can [build from source](#building).

![ZZMI-Hub run report after a fix, listing the changes made to each .ini file](docs/screenshots/fix-results.png)

## Contents

- [Screenshots](#screenshots)
- [Desktop app](#desktop-app)
  - [Updating](#updating)
- [Command line](#command-line)
  - [Presets](#presets)
- [Fixer data](#fixer-data)
- [Where ZZMI-Hub keeps its files](#where-zzmi-hub-keeps-its-files)
- [Privacy](#privacy)
- [Using ZZMI-Hub from other programs](#using-zzmi-hub-from-other-programs)
- [Customization](#customization)
  - [Themes and fonts](#themes-and-fonts)
  - [Overlays and options](#overlays-and-options)
  - [Languages](#languages)
  - [Updating themes and languages](#updating-themes-and-languages)
- [Development](#development)
  - [Layout](#layout)
  - [Tools](#tools)
  - [Building](#building)
  - [Releasing](#releasing)
- [Licence](#licence)

## Screenshots

<table>
<tr>
<td><img src="docs/screenshots/mods.png" alt="Desktop app with all seven mods ticked and the format and split tools on, before a run" width="100%"><br>Mods and tools chosen before a run</td>
<td><img src="docs/screenshots/analysis.png" alt="Analysis report listing the problems and suggestions found in the mods" width="100%"><br>Problems and suggestions found by analysis</td>
</tr>
<tr>
<td><img src="docs/screenshots/analysis-details.png" alt="Analysis report showing a mod's overrides and the game version each part was made for" width="100%"><br>Overrides and the game version each part was made for</td>
<td><img src="docs/screenshots/options.png" alt="Tool options and run settings beside the run report of the seven mods" width="100%"><br>Tool options, run settings and the report</td>
</tr>
<tr>
<td><img src="docs/screenshots/plain-theme.png" alt="Dry run with the plain theme, reporting the files that would change without writing them" width="100%"><br>Dry run with the plain theme</td>
</tr>
</table>

## Desktop app

`ZZMI-Hub-GUI` offers everything the command line does.
It is a single file: the native libraries it draws with (Skia, HarfBuzz, and the platform's own) travel inside it and are unpacked into `cache/native/` of the app's folder on start, once per version.
Choose or drop a mods folder, a mod folder or an `.ini`, pick a preset or tick tools (their options appear below them), then **Run** or **Analyze**.
Hand-driven tools get editors for what they need: a dropdown of the buffers the chosen path declares, layout rows with a running stride, and bone pairs typed one box after another (Space, Tab or Enter moves on; pasting `12:4, 13:5` or two columns fills them).
The run report lists what each `.ini` went through, opening the ones with warnings or errors; the analysis report shows problems, missing files, overrides with their draws, and which game version each part was made for.
**Restore** puts back the original of every changed file and removes the files that fixes added; edits made after a fix are lost.
The fixer data bar shows which fixer data is in use and updates it the way you got it last (downloaded from the release by default).
Settings can also:

- generate it from GitHub or a local clone
- delete the cached repository clones
- read LoD meshes from a local clone of the LoD repository
- use another file

Tools explain themselves in a tooltip on hover or keyboard focus. In a narrow window the tools and the report take turns.

### Updating

The app looks for a newer release when it starts, and shows a bar when there is one; nothing is downloaded or installed until you press **Update**.
Every update is signed by the developer. The app first checks the signed list of the release's files against the two public keys built into it (the main key and a spare one) and that the list belongs to the offered, newer version.
Only then does it download the program, compare it with the SHA-256 in that list, put it in the place of the running one under the same file name and restart.
If the signature, the version or the file does not match, nothing is replaced and the bar says why.
If the new version closes before its window opens, the previous one is put back.
Until the new version runs, the previous one is kept beside it as `<name>.old`; if the app does not start after an update that was cut off, rename that file back to `<name>`.
Settings, presets, themes, fixer data and backups stay as they are.

Where the app cannot replace itself (its folder is not writable, or the release has no file for the system), the bar leads to the download page instead.
The check at the start can be turned off under Settings > Updates, where **Check for updates** looks at once.

### Mac app

The Mac download is for Apple silicon Macs only and needs macOS 14 or later; Intel Macs build the app from source (see [Building](#building)).
Unzip `ZZMI-Hub-GUI-macos-arm64.zip` and move `ZZMI-Hub.app` to Applications.

The app is not notarized, so macOS blocks its first launch:

1. Open `ZZMI-Hub.app` once. macOS says it cannot be opened; dismiss the warning.
2. Open System Settings > Privacy & Security and press **Open Anyway** next to the message about ZZMI-Hub.

The Mac command line (`ZZMI-Hub-CLI-macos-arm64`) is a bare file: after a browser download, run `chmod +x ZZMI-Hub-CLI-macos-arm64` on it. If macOS blocks it, run `xattr -d com.apple.quarantine ZZMI-Hub-CLI-macos-arm64`. The same xattr command applies to `zzmi_hub.dylib` from the native library, after you unzip `ZZMI-Hub-Native-macos-arm64.zip`.

The Mac app does not update itself, so download each new version by hand.

## Command line

```
ZZMI-Hub <command> [path] [options]
```

Run it without arguments for an interactive menu.

| Command | Does |
| --- | --- |
| `fix` | Preset: `format`, `split`, `texcoord`, `blend`, `hash`, for mods made for older game versions; `slotfix` is not part of it, run it when you want it (`run fix,slotfix`) |
| `info` | Which character, component and game version a mod targets, and what `fix` would do |
| `hash` | Updates hashes and `match_first_index` / `match_index_count` |
| `texcoord` | Converts Texcoord buffers when their layout changed (COLOR/UV precision, added UV sets); by hand with `--manual --resource ResourceHairTexcoord --from "COLOR0:R8G8B8A8_UNORM, TEXCOORD0:R16G16_FLOAT" --to "…, TEXCOORD1:R16G16_FLOAT"` |
| `blend` | Remaps bone indices in Blend buffers when the bone palette changed, and, run without `hash`, brings the hashes of the components it remapped to the latest version too (a component whose hashes cannot be updated is left for `fix`; one whose newest layout the fixer data does not know is left as it is, with a warning); by hand with `--manual --resource ResourceHairBlend --map "12=4, 13=5"` |
| `split` | Carries mods across component splits, e.g. Jane 2.5 (Hair → Hair + Arms) or Belle 3.0 (Hair → Legs + Hair + Earrings + Hairpin) |
| `lod` | Adds overrides for LoD1 and LoD2, so a mod keeps showing when the game draws a lighter mesh at a distance; run it after `fix` (`run fix,lod`), or `run fix,slotfix,lod` to give the copies converted texture lines |
| `slotfix` | Writes the `Resource\ZZMI\<Slot>` texture lines ZZMI's SlotFix reads, when asked (`slotfix <path>`, `run fix,slotfix`), since some mods bind textures by hash on purpose: converts old texture overrides and `ps-t` lines (and drops the finished overrides and the skin command list), repairs copies, sets flat or empty normal maps to the shared flat one; `--force` also checks the texture files of mods already set up with SlotFix, RabbitFX or SetTextures and of textures whose slot is already known, and sets black glow textures to `EmptyGlowMap`; `--pack` shares one command list between sections that set identical textures, `--rabbitfx` moves sections that use RabbitFX only for the four textures to ZZMI's SetTextures; `--prune off` keeps the sections and resources it left without effect, which it removes as `format` does (on by default) |
| `dhash` | Turns SlotFix and fixed-slot texture lines into XXMI texture filters (`ps-t[FilterYanagiBodyADiffuse] = …`), which find the game's texture by its look instead of its slot, when asked (`dhash <path>`, `run fix,slotfix,dhash`). Needs fixer data with texture dhashes, which many textures do not have yet: a line it cannot convert for certain stays as it is, with the reason in the report |
| `ttl` | Replaces `CustomShader` transparency (a `blend = ADD BLEND_FACTOR INV_BLEND_FACTOR` shader with one `drawindexed`) with the Texture Transparency Library bundled in the ZZMI Package: each `run = CustomShaderX` becomes `$\TTL\alpha`, `$\TTL\_1` to `_3` and `run = CommandList\TTL\Draw`, and the shader goes once nothing runs it; a shader with anything TTL cannot reproduce is left with a warning |
| `format` | Repairs `.ini` problems and brings old exporter layouts to the current one, before the other fixers run, and tidies up the parts, skips and conditions they leave behind; touches nothing else |
| `lint` | Reports `.ini` problems, and the old layouts and textures `format` and `slotfix` convert, without changing anything |
| `layout` | Converts any one buffer between layouts by hand: `--resource ResourcePosition --from "…" --to "…"` |
| `run` | Any tools and presets, always in the pipeline order of the catalog, e.g. `run split,hash,lint` |
| `presets` | Lists presets; `presets save <id> <tools and presets> [--set "name=value"]` and `presets delete <id>` manage your own |
| `tools` | Lists every tool with its options, and the presets |
| `analyze` | Prints what mods contain and what is wrong with them, as JSON for other programs |
| `restore` | Puts back the originals of every changed file and removes files fixes added, unless they changed since; other edits made after a fix are lost |
| `gen-data` | Builds the fixer data from the asset repository's history |
| `convert-data` | Converts fixer data between binary (`.bin`) and JSON |
| `messages` | Prints every message code with its English template, as JSON |
| `lsp` | Installs the xxmi-lang language server and sets up editors for it: `lsp install`, `lsp setup [<editor-id>...]` (every editor it finds when none is named), `lsp status`, and `lsp folder <editor-id> <path>` for an editor it does not find |
| `slotfix-check` | Checks the glow name lines of ZZMI's `SlotFix.ini` against the code under them, `slotfix-check [SlotFix.ini or install folder]`; needs fixer data |

Every tool command takes `--dry-run`, `--no-backup`, `--refresh-backups` (replaces the backups of every mod that the run changes with its files as they are now; not with `--no-backup`), `--include-disabled`, `--data <file>`, `-v` and `--json`, plus its own options (`format --menu keep|bottom|remove`, `format --name-style spaced`). Read-only tools (`info`, `lint`) never write. An unknown option stops a command with an error, and `restore` has no `--dry-run`.

`--mod <name>` limits a tool command, `run` or `analyze` to one mod, and may be repeated. The name is the mod's .ini relative to the folder, as the reports show it; the other mods are still read, so the chosen ones can refer to them, but are not changed or backed up. If the repair of a chosen mod would also change one of the others, for example because its LoD overrides are there, the chosen one is left unchanged too, and the report names the .ini to choose with it. A name that matches no mod is warned about and ignored.
An option given plainly reaches every tool in the chain that has it; prefixed with a tool's id it reaches that tool alone and wins over the plain one, as in `run texcoord,blend --mode convert --blend.mode declare`. Presets can name options either way, and the desktop app keeps each tool's own.

When a command reports that something unexpected went wrong, run it again with `ZZMI_HUB_DEBUG=1` set and add the full error it prints to your report.

The notes below describe what `format`, `lint` and `--menu` do.

<details>
<summary>Format, lint and <code>--menu</code> behaviour</summary>

`format` writes a file only when it changed something, and leaves a file with nothing to change untouched. Apart from the changes below, it keeps the order, spacing within a line, blank lines, lines outside sections, leading comments and section headers as written. It does the following:

- Respells keys and commands in the case XXMI documents (`DrawIndexed`, `CheckTextureOverride`, `hash`, `vb0`), changing only their letters; a key it does not define keeps its spelling. `lint` does not check casing.
- Fixes a missing `endif` or `]`, `elseif`, text after a section header or a value, and lines XXMI ignores (commented out).
- Adds `handling = skip` where a replaced mesh would still draw. A part with neither `match_first_index` nor `match_index_count` and no Blend override gets a warning instead, as its skip would also hide passes such as shadow, depth or effects.
- Removes a part that only skips when another section of the `.ini` always hides that draw: the Blend override of its component, or an override with the same `hash` and no other `match_*` line than `match_priority`. One with a comment of yours, or whose name something uses, stays; `--prune off` keeps the section and drops only its skip.
- Keeps `handling = skip` in Blend sections. A component whose parts the mod all replaces or hides, drawing at least one, has one skip in its own Blend section and none in its parts. Otherwise each part the mod hides or draws gets its own `[TextureOverride<Component><Part>Blend]`, with the Blend hash, `match_first_index`, `match_index_count` and the skip (without the part letter when the component has one part), so parts the mod leaves alone still draw. The section of a hidden part goes away, that of a drawn part keeps its other lines. A condition moves with its skip.
- A skip stays on its part when the Blend hash or the range is unknown, or when the section has a comment of yours or a name something uses. It also stays, with an info line, when another component uses the same buffer and when an override sets something its condition reads. A part the mod draws next to parts of the game gets that line whenever its skip stays.
- Repairs a wrong `override_byte_stride` to the Position stride (the stride of the `vb0` resource, when every `vb0` resource agrees on it) in sections that bind `vb0` or no vertex buffer at all. A section that binds only `vb1` or `vb2` keeps a stride that fits one of its buffers; one that fits none is reported, not changed.
- Removes `uav_byte_stride`, which `lint` notes as unused in ZZZ.
- Removes the exporter's comment `;Add slot check here to compatible with ZZMI if you manually add more …`, which tells the reader to add slot checks that break SlotFix; any case and any spaces or tabs after `;` match, only a comment that starts that way goes, and `lint` does not report it.
- Indents section bodies with tabs, one per level of `if`, and empties whitespace-only lines.

`format` also renames sections that exporters named after hashes or counters (`TextureOverride_VB_625c2692__Blend`, `Resource_Texture_3f9f0d8a`, `_IB_1`, or names in other scripts), and follows every reference to them in the `.ini` files of the same folder tree: `vb0 = ...`, `ref`, `copy`, `run` and the like, leaving the spacing of those lines as it is. Names that read well are never touched, apart from a resource name ending in `DiffuseMap`, which ends in `Diffuse` instead; a run of 8 digits counts as a hash when a `hash =` line of the mod or the fixer data has it. A file with a `namespace`, whose names other mods may use, is not renamed. A texture override, vertex buffer override or index buffer part of a component the fixer data knows is named for it (`TextureOverrideYanagiBodyBlend`, `TextureOverrideYanagiBodyA`), and a resource for what it is bound to (`ResourceYanagiBodyPosition`, `ResourceYanagiBodyADiffuse`); a command list only one component runs is named for it and for the Blend, Position or Texcoord override that runs it, or else for what it binds; a resource is named for the part that owns it, not for the first place that binds it (the index buffer of the part whose own section binds it first, a copy for what it was copied from). Without fixer data only resources whose file has a readable name are renamed, and one that cannot be named is left, with a note under `-v`. A new name is unique within the mod's files (a name already taken gets a number), not across mods: each `.ini` has its path as an implicit namespace in XXMI, and exporter mods commonly share such names. `--rename-sections off` (overrides and command lists) and `--rename-resources off` keep the names, both on by default, and `--name-style spaced` writes `TextureOverride Yanagi BodyA`, `Resource.BodyA` (the IB of that part), `Resource.BodyA.Diffuse` and `CommandList.Body.Textures` instead of the joined names; only overrides keep the character, and the letter of a part joins the word before it. `lint` says what would be renamed.

`format` also simplifies conditions and `if` trees, in `if`/`elif` and in the `condition =` of `[Key…]` sections, each only where what the `.ini` does stays the same. `--simplify off` keeps them as written (on by default), `--reorder-draws off` stops it moving draw calls to join `if` blocks, and `lint` says what would change.

`format` also removes sections that do nothing: a texture or shader override with only `hash` and `match_*` lines, an empty override or `CommandList` (with the `run` lines that call it), and a `Resource` no line of the mod's `.ini` files uses; one only comments use is commented out whole, under the note `; disabled by ZZMI-Hub: only comments use this resource`, and the files stay. A comment directly above a removed section goes with it. `--prune off` keeps them (on by default); files with a `namespace` keep their command lists and resources.
- A variable that only ever holds 0 or 1 (declared in the file, and every assignment in the mod's `.ini` files is `0`, `1`, `0.0` or `1.0` or a key list of them, in a key with no `transition`, `release_transition` or their types) gets `$x == 1` and `$x != 0` written `$x`, and `$x == 0` and `$x != 1` written `!$x`. `$x != 1` is not `!$x` for a variable that can be 2, so a variable that cycles through more values, is set from another variable or an expression, or lives in a file with a `namespace` (other mods may set it) is left alone. `!!e` becomes `e` only when `e` is a comparison, `&&`, `||`, `!` or such a variable.
- Redundant parentheses go and spacing is regular (`$a>=2&&$b` becomes `$a >= 2 && $b`); a condition it cannot read with certainty is not touched.
- An `if C` that is all a branch under `C` holds is inlined, and two `if C` blocks in a row become one when the first assigns nothing `C` reads and runs no command list.
- Lines every branch of an `if`/`else` chain ends with are written once below it, and lines every branch starts with once above it, when they assign nothing the conditions read.
- A block with nothing in it, an empty last branch and an `elif` repeating an earlier condition go; an empty branch before others stays, since it keeps them from running.
- A condition that is always true or false (`1`, `0`, `2 > 3`) leaves only the branch that runs; numbers are computed as 32-bit floats, as the game does (`0.1 + 0.2 == 0.3` holds).
- Conditions that depend on `random`, the clock (`TIME`) or a resource are never compared, and a block with a `local` declaration in it is left as it is.
- Comments in a branch that goes away stay, above where the block was, in their order; the `if`, `elif` and `else` lines of branches that stay are written as they were unless their condition changes, and then in lower case.

A second `format` run changes nothing more.

With fixer data, `format` also converts mods made with older exporters to the current layout (XXMI-Tools template, 2026-06), one component at a time. A component is recognised by the hashes its sections carry, never by their names; one the data does not know is left as it is, with a warning, and so is any section whose shape it does not recognise.
- The override keyed on the Position hash (`vb0`, `vb2` and `draw` outside any `DRAW_TYPE` branch) becomes the Blend override with its two branches (`DRAW_TYPE == 2 || 4` binds `vb1`, `vb2` and checks the index buffer overrides; `DRAW_TYPE == 1` binds `vb0`, `vb2` and draws). It is renamed `…Blend` when that name is free, or fills a Blend override that is already there (one with only a hash is replaced when the draw is toggled); a toggle around the draw stays around the branches, one that swaps a buffer ahead of the draw is repeated in each branch that binds the buffer, and assignments that ran with the draw move into the branch that draws. A Blend override with only the skinning branch, or one filtered by `filter_index` and `vb0 == N`, gets the same treatment, and one already in the current layout is not touched. A component without a Blend buffer gets `CheckTextureOverride = ib` on its Position override.
- `VertexLimitRaise` gets `override_vertex_count` and `override_byte_stride` (the Position stride) when they are missing or empty; a value somebody wrote stays here, and is checked by the stride repair above.
- The index buffer override that only skipped the original and drew the parts goes: each part gets `handling = skip` and, when the fixer data knows it, `match_index_count`; a part range no section covers gets an override that only skips it, and `DrawIndexed = auto` becomes `DrawIndexed = <indices>, 0, 0` when the buffer's size says exactly how many and no toggle swaps the buffer.
- The parts' per-part index buffer sections are then brought to a canonical shape, a component at a time: a section that only skips or sets textures and names a part with `match_first_index` but not `match_index_count` gets the count the fixer data knows; an `ib = null` that unbinds the index buffer is dead weight when the section also skips (it is removed), and becomes `handling = skip` when it does not, so the draw is suppressed instead of merely unbound. A section whose skip moves to a Blend section stays out of what follows. Two or more others of a component collapse into one, all or nothing: when the component has a Blend buffer, no section skips and they cover every part with the same texture placement, they become a single override keyed on the component's Blend hash (a match-free section fires on every part's draw, so full coverage is mandatory); otherwise they become one index buffer section with a single `if` / `elif` chain, one branch per part in ascending order, each branch the part's own lines and its condition the canonical `index_count == <count> && first_index == <first>` (the count first, when the data knows it) or `first_index == <first>` when it does not. The `hash`, `lod`, `split` and `slotfix` tools follow these canonical branches: a section with part-ish `if` conditions in any other shape is left as it is, with a `PartConditionNotCanonical` warning that its parts will not be followed. The Blend rekey assumes every pass of a component binds its index buffer and Blend buffer together; a mod that swaps only some buffer of a component would see a different set of parts matched after the rekey, which is why the merged `if` form (each branch a one-for-one translation) is taken whenever the rekey's conditions are not met.

`lint` (and `format`, which also repairs) checks each `.ini` the way XXMI reads it. Inside an XXMI folder (one with `d3dx.ini` above the mods), it reads that folder as XXMI does, includes, `Mods` and libraries alike, so a name taken from another namespace is checked too: `CommandList\ZZMI\SetTextures` must exist, and a missing library or one too old for a name says so.
For ZZMI's SlotFix it reports textures given through `Resource\ZZMI\…` that no `CommandList\ZZMI\SetTextures` (or `SetTex`, for the `D`/`N`/… aliases) ever places, textures set after the last run of a section, and copies where `= ref` does; `slotfix` adds the `ref`.

`format --menu bottom` moves a mod's in-game toggle menu below everything else, under a `; Menu, safe to remove ----` banner later formats keep last, so it can be deleted in one go; `--menu remove` drops it, and with `--menu-keys` the keys that switch toggles too.
The model stays whole: what its overrides run, read and draw from, and the lines of [Constants] and [Present] that feed them, such as shape-key shaders. The menu's own lines of [Constants] and [Present] move to second copies of those sections, which XXMI appends to the first.
Variables only the menu uses go with it, declarations included: below, they sit in the second [Constants] next to the menu; with `--menu remove`, they are dropped. Variables the model reads stay where they are.
Either way, each toggle variable gets the states it takes written above it (`; 0,1,2`), from the keys that cycle it, what is assigned to it and what it is compared with, so it can be set by hand.
Only a menu that draws on screen counts; a mod with toggle keys alone is left as is unless `--menu remove --menu-keys` asks for its keys to go.

</details>

<details>
<summary>SlotFix behaviour (<code>slotfix</code>)</summary>

`slotfix` is not part of `fix`: it is an alternative to ZZMI's library, and some mods bind textures by hash on purpose. It runs after the other fixers when combined with them, so the hashes that identify a mod's textures are the latest ones. Without fixer data it still repairs and tidies the lines a mod has; only the conversion of old texture overrides needs the data. Textures behind a toggle are converted too. A part with no texture list of its own in the data uses part A's, and a part whose data lists textures but no normal map gets no flat one.
- The four main textures (Diffuse, NormalMap, LightMap, MaterialMap) swapped by a texture hash override (`this = Resource`), or by `ps-t3` to `ps-t6` in the part, become `Resource\ZZMI\<Slot> = ref …` lines before `run = CommandList\ZZMI\SetTextures` (added when missing), and the texture overrides are dropped. The slot comes from the fixer data for the hash, or from the register, not from a name. A hash of an older game version is converted too, for a part whose mesh the mod replaces and whose older versions agree on its slot. A texture override that `hash` commented out because its hash is shared with other characters (under the note `; disabled by ZZMI-Hub: shared texture hash`) is read by `slotfix` too, with the pruned resources it needs, so `fix` then `slotfix` binds what `slotfix` alone would; one it cannot convert stays commented. A normal map swapped by hash is bound as the part's normal map when its file is there; when the file is missing it becomes `Resource\ZZMI\FlatNormalMap`, the mod's own kept as a comment. Where the fixer data gives one hash to both LightMap and MaterialMap and the mod overrides it with two textures, they are ordered by how they look; a pair that is not clear stays as it is. Two textures for one slot, other registers and anything else are left as they are, the first with a warning.
- A copy (`Resource\ZZMI\Diffuse = ResourceHair`) gets its `ref`.
- With `--force`, a glow texture (`GlowGradient`, `GlowMap`, `GlowMap2`, `GlowMap3`, `WengineFx`, `WengineFx2`, `WengineFx3`) that is plain black becomes `Resource\ZZMI\EmptyGlowMap`. When all of a section's are black it keeps one `GlowMap = ref Resource\ZZMI\EmptyGlowMap` line, which SlotFix spreads over the seven slots; otherwise each black one is set to it in its own slot. A resource nothing names any more is dropped from the `.ini`; its file stays.
- A texture override that every part has taken over is removed when it holds nothing but `hash`, `this`, `match_priority` and `if` blocks of `this` lines; one that does more keeps all but its `this` line. The blocks move into each part that needs the texture as `Resource\ZZMI\<Slot> = ref …` lines under the same conditions (a block without `else` stays without one), when the conditions read only global variables and nothing else of the part sets the slot. `run = CommandListSkinTexture` is removed from a section that sets its textures through `SetTextures` (ZZMI's or RabbitFX's), unless it has a `ps-t` line of its own or a swap of its component's textures is left. A section that loses it and has no normal map gets `NormalMap = ref Resource\ZZMI\FlatNormalMap` (the flat-map rule), as the skin list gave it. A part whose command list runs the skin list under conditions, and whose texture overrides run lists with the same conditions, is converted branch by branch: each branch gets its own slot lines and SetTextures run in place of the skin list, and a branch without a normal map gets the flat one. Branches pair up on identical conditions; a texture list with a branch that has no partner, or that is not a plain swap, leaves the component as it is and is reported as `TextureListBranchLeft`. Every `CheckTextureOverride = ps-t3` to `ps-t6` line of a section that runs SetTextures is removed, since it replaces the game's textures SetTextures reads, unless a swap of its component's textures is left (needs fixer data; a section reaching SetTextures through a command list counts, but a check in a command list stays; `TextureSwapUnchecked` names the swaps of a hash the data does not know that stop applying; `lint` warns about the others). A `ps-t2` line or check above the section's top-level `run = CommandList\ZZMI\SetTextures` (or RabbitFX's) moves to just after that run, so it cannot change what SlotFix detects, as `ps-t2` often holds a Noise texture; a `ps-t2` check that cannot be moved (inside a block above the run, or in a section without that run) is removed like the others. Checks on `ps-t0`, `ps-t1`, `ps-t7` and up are left alone. Both the skin-list removal and the flat-map rule need fixer data. A `run = CommandList\ZZMI\SetTextures` (or RabbitFX's) with no `Resource` line of its family set before it in the draw (in the section, the command lists it runs, or another override of the same draw) is removed, as it would apply nothing.
- A normal map (`Resource\ZZMI\NormalMap` or `Resource\RabbitFX\NormalMap`, also one converted from `ps-t4`) whose file is flat or empty (at least 99.5% of the samples within 0.03 of 0.5 in red and green, or black, or fully transparent) is set to `ref Resource\ZZMI\FlatNormalMap`, the mod's own line kept as a comment; the file and its resource stay. This needs no fixer data.
- `--rabbitfx` turns a section whose only use of RabbitFX is `Resource\RabbitFX\{Diffuse,NormalMap,LightMap,MaterialMap}` and `run = CommandList\RabbitFX\SetTextures` into the `Resource\ZZMI\…` lines and `run = CommandList\ZZMI\SetTextures`. Any other use of RabbitFX leaves the section as it is, and says which line did it. Without fixer data the skin list of the converted section stays.
- The texture files are read for the four main slots in every section that sets textures, but not for a texture that the fixer data, its dump file name or a `ps-t3` to `ps-t6` line already places; a texture the fixer data does not know is linked to its part by its dump file name (`<meshhash>_<n>_<texhash>_Hash_DiffuseMap.dds`). A mod already set up with SlotFix, RabbitFX or SetTextures (plain `ps-t` lines do not count) skips both and gets the info lines `skipped: the mod already sets its textures through SlotFix, RabbitFX or SetTextures` and ``texture files not checked: the mod already uses SlotFix, RabbitFX or SetTextures; turn on `force` to check them``; `--force` does both in such mods too, and reads the placed textures as well. A NormalMap is told by its colours, and wins over the slot the mod gave it; a LightMap and a MaterialMap in one section are put in order when the pair rule is clear. A Diffuse is never moved because of its file. Every place the files disagree with the slots is reported, moved or not.
- `--pack` gives sections whose texture lines are the same, slot for slot and by file content (the resources may be named differently), one `[CommandList<Name>Textures<N>]` with the lines of the first of them; each runs it just before `CommandList\ZZMI\SetTextures`. The other resources and their files stay.

</details>

<details>
<summary>Texture filter behaviour (<code>dhash</code>)</summary>

A line is converted when the fixer data knows the component and part its section draws, the texture's role (Diffuse, NormalMap, LightMap or MaterialMap) is certain, and the newest version of the game has a texture with a dhash in that role. The resource, the order of the lines and the `if` blocks around them stay.

- `Resource\ZZMI\<Slot> = …` lines take their role from the slot. They convert together or not at all, over every section that draws the same part and every draw that shares a `run = CommandList\ZZMI\SetTextures` with it, as SlotFix could take a texture a filter has replaced for one of the game's; the run goes with them. A glow texture keeps all of them on SlotFix, and so does a `ps-t` line for the same texture.
- `ps-tN = …` lines take their role from the name of the resource or its dump file, never from the slot number, and convert one by one. A `post ps-tN` line stays, as it runs once the draw is done.
- Each override with filters gets two runs, unless it has them: `run = SnapshotInitialTextures` before its first line that may bind a texture, so the filters look for the game's own textures, and `post run = RestoreInitialTextures` at its end, so the next draw finds those textures again. Shared command lists get neither. A mod that an earlier version converted gets the runs it lacks. When the draw already runs `RestoreInitialTextures` before its end, its lines stay.
- The lines also stay when it is not certain what comes first on the draw: when another section of the mod for the same mesh, a `ShaderOverride` or an override without a hash binds textures too. Sections of one mod, which is a folder with those inside it, always count as drawn together; two mods that each draw the mesh themselves count as alternatives.
- An override without filters restores nothing, so its textures may still be bound for a later draw. A line therefore stays when another part of the mod leaves its texture over the same original, which is one a filter would also match or, where its dhash is not known, one with the same hash; that can make further lines stay. Known limit: a `ps-t` line whose role is not certain, or that empties its slot with `null`, keeps no other line from converting, so where the game does not bind its texture again, the filter of a later draw may find nothing and the draw shows the texture left there.
- A texture stays as it is when its hash stands for different textures and more than one part of the component uses it, when another texture of the part looks too much like it, when it is one flat colour, which any other flat texture of that colour would match, or when a shared command list would need a different filter for each draw. The same goes for a component that could be one of several whose textures differ, and for a line with an option filters are not known to support, such as `unless_null`.
- A command list converts only when everything that runs it is known. It stays when a file of another namespace, a key or only a custom shader runs it, or when a run that leads nowhere has its name. Open the mod folder rather than a single `.ini`: with one `.ini`, only the lines that sit in the overrides themselves convert.
- With only part of a mod selected, a line converts only when no `.ini` left out has to change with it. The report says which lines wait for the rest of the mod.
- Each `.ini` gets one `[Filter…]` section per game texture, with `match_confidence = 0.90`: flat normal and light maps match too easily at XXMI's default of 0.75.
- `slotfix` leaves parts that have filters alone, so run it before `dhash`; a chain does so by itself.

</details>

Notes on the options of `texcoord`, `blend`, `layout` and `lod` follow.

<details>
<summary>By-hand texcoord, blend and layout, and lod</summary>

`texcoord --manual`, `blend --manual` and `layout` are for what the asset history does not cover, such as LoD meshes and custom models: they work on a buffer you name, with layouts and bone pairs you give.
A manual remap applies each time it runs, so run it once, on the original files.
Options that only apply by hand (`--resource`, `--from`, `--to`, `--map`, `--layout`) are ignored otherwise, and the desktop app shows them only once **By hand** is on and a buffer is chosen.
`texcoord`, `blend` and `layout` take `--mode declare` to leave buffers untouched and write XXMI's `vbN->ElementFormat(...)` / `ElementOffset(...)` lines instead (needs a recent XXMI); those lines go right after each line binding the buffer, since XXMI applies them to the draws of that same run.
Every tool reads such lines when it interprets a mod's buffers, and leaves a buffer alone when its declarations already make the game read it right.

`lod` moves each override's commands into a `[CommandList…]` and adds `…LoD1` / `…LoD2` overrides with the lighter mesh's hashes and part ranges that run the same list, so toggles stay in one place.
LoD meshes keep LoD0's skeleton, so the mod's own buffers serve every level; a component the game has no LoD mesh for is reported and left as it is.
A copy uses the mod's own textures, a texture set on one part alone stays on that part, and a part the author hid stays hidden.
For what the LoD repository does not cover (NPCs, weapons, new skins), `lod --dumps <folder>` takes your own dumps laid out the same way: `<Name>LoD0`, `<Name>LoD1`, ... folders, each with a `hash.json`.

`lod --separate-inis` writes each level's overrides in an `.ini` of its own (`<name> LoD1.ini`), so a level can be turned off by disabling one file. A mod that already keeps its LoD overrides in separate `.ini` files has them updated in place either way.

</details>

Before a fix changes a file for the first time, it keeps the original beside it as `<name>.back` (`mod.ini.back`, `HairBlend.buf.back`), which XXMI never loads.
Each file has one backup, and later fixes leave it as it is. A `.back` that came with the mod counts as the backup too, once a fix changes its file.
With `--refresh-backups`, the state right before the run becomes the backup of every mod that the run changes: older backups of the mod that fixes made or used are replaced or removed, and files that earlier fixes added count as the mod's own from then on. Mods that the run does not change keep their backups. A mod here is a folder with `.ini` files, together with the folders that share backed-up files with it.
A buffer file that parts or `.ini` files need differently, or that a disabled `.ini` also uses, is copied instead of changed; the copies are among the added files.
`restore` moves the `.back` of every file that a fix changed over that file and deletes the files that fixes added. Whatever you changed in a backed-up file after the fix is lost: copy it first if you want to keep it.
An added file is deleted only while it is as a fix wrote it. If its size or write time differs, for example because a newer version of the mod brought a file of the same name, `restore` keeps it and names it.
Before the first file moves, `restore` checks what could stop it: a changed file whose `.back` is missing, a changed file that is now a link, a folder in the place of a changed file, a locked file, a folder that cannot be read or written to, a changed file that is gone while one of the same name with `DISABLED` in front is beside its backup (rename that one back first) or, on Windows, a file that another program has open. A mod with such a file is named and stays as it is, the other mods are restored, and the exit code is 1. A folder that cannot be read is named and gives the same exit code.
If a file fails after that, `restore` names it with the reason, goes on with the others and keeps the list of that folder, so you can restore again (exit code 1).
If a `.back` is missing, put it back to restore that mod. Otherwise the next fix that changes the file keeps it as it is then as the new `.back`, and `restore` goes back to that state.
A link to a folder outside the chosen one is not followed: `restore` names it, and you choose the folder it leads to if you want that one restored. If the list of changed files is right in that folder, the exit code is 1.
For the same reason, a fix changes nothing in a mod whose `.ini` or buffer leads through a link to a file outside the mod: it names the file, and mods that share files or a namespace with such an `.ini` stay as they are too. A mod that lies as a whole in a linked folder is fixed.

Other `.back` files, such as a `notes.txt.back` that came with the mod, are left alone. `restore` says how many there are; to put one back by hand, remove `.back` from its name.
The same goes for backups that version 0.1.0 made, as it kept no record of them.

The files that fixes changed or added are listed in `zzmi-hub-backups.txt` in the same folder. The entry of a file is written before the file changes.
A changed file can be restored by any installation, for example after you moved the mod to another computer.
An added file is listed with its size, its write time and the random id that the hub keeps in [its folder](#where-zzmi-hub-keeps-its-files). `restore` deletes only what its own installation added.
If the list of a mod is damaged or cannot be read, `restore` names it and leaves the mod as it is. A run names a mod and leaves it as it is when it cannot read its list, cannot write the entry of a file that it would change, finds a folder or a link in the place of such a file or of its `.back`, or finds that the file (with `--refresh-backups`, also its `.back`) is locked or its folder cannot be written to; mods that share files or a namespace with it stay too, and all others are changed. If it cannot write the entry of an added file, it warns once, with the reason, and `restore` then leaves that file.
Files such as `<name>.back.1` or `<name>.before-restore`, which earlier versions made, are left alone.
If the hub was closed or the power failed while it was saving a mod, restore that mod first and then run again.
Only one ZZMI-Hub changes mods at a time: while one runs or restores, a second one refuses to and changes nothing (exit code 1). An analysis, `--dry-run` and the tools that only report work meanwhile.

### Presets

A preset names tools and other presets, plus option values: `fix` is `format, split, texcoord, blend, hash`.
However a preset lists them, it runs each tool once, in the pipeline order of the catalog, so `run blend,format` runs `format` first, and a combination such as `fix, lod` runs `lod` after `hash`, and `fix, lod, slotfix` runs `slotfix` before `lod`, so that the LoD copies share its texture lines; a preset's own option values win over those of presets it combines.
`format` comes back twice for each `.ini` a later tool changed: after `hash`, to shape the part sections `slotfix` and `lod` read, and after `lod`, to tidy up parts, skips, conditions and unused sections.

Your own presets are files in `presets/` of the app's folder (below), one `<id>.json` each, easy to share:

```json
{ "id": "fix-lods", "summary": "Fix and add LoDs", "chain": ["fix", "lod"], "defaults": { "mode": "declare" } }
```

Each becomes a command (`ZZMI-Hub fix-lods <path>`) and a button in the desktop app, which also saves the ticked tools and options as a preset.
A file that names something unknown, or takes the name of a tool, shipped preset or command, is skipped and reported.

## Fixer data

The desktop app downloads `ZZMI-FixerData.bin` from the ZZMI-Hub release by default, so nothing needs generating; the command line and the library take it with `--data` or find it next to the executable.
It installs only data that the developer signed: it checks the signed list of that release's files as for an update, except that the data need not be newer, and Update only downloads when the signed checksum differs from your file's.
If the check fails, the data in use stays. Data that you generate or add yourself needs no signature.
Generating it yourself is optional (it needs git and about 2 GB of cached repositories). The file is generated from [ZZ-Model-Importer-Assets](https://github.com/Satan1c/ZZ-Model-Importer-Assets), with LoD meshes from [LoDs](https://github.com/xardas228/LoDs):

```
ZZMI-Hub gen-data                              # both from GitHub (assets from its `rewrite` branch), partial clones cached in the app's folder
ZZMI-Hub gen-data --local path/to/ZZ-Model-Importer-Assets --local-lods path/to/LoDs
ZZMI-Hub gen-data --no-lods                    # skip LoD meshes
ZZMI-Hub gen-data --json                       # readable ZZMI-FixerData.json instead
ZZMI-Hub convert-data ZZMI-FixerData.bin ZZMI-FixerData.json
```

The data covers player characters by default, and `gen-data --categories PlayerCharacterData,BangbooData` adds more.

The `.bin` and `.json` files hold the same data. The notes below cover what the format holds and how the data is generated.

<details>
<summary>Data format and how it is generated</summary>

The binary file is compact (about 41 KB for every character's history): each string once in a sorted table, every kind of value in a stream of its own (a component is stored as what changed from the one before it), the whole Brotli-compressed.
JSON holds the same data for reading and diffing; both load the same way, and the format is recognised from the file's content.

It walks the repository's first-parent history. Every change to a character's `hash.json` or dumps becomes a version (hashes, part ranges, texture hashes and buffer layouts).
Between versions, the dumped vertices are matched by position. That shows where each changed component went: renamed, split into several, or with its bones renumbered. Splits and bone remaps come from the data, not from hand-written tables.
Dumps may be text (`*-vb0=hash.txt`) or raw buffers with a `.fmt` header beside them (`*-vb0=hash.buf` + `.fmt`, `*-ib=hash.buf`).
Raw buffers may also be named after the component alone (`JaneBody-vb.buf` + `JaneBody.fmt`, and one `JaneBodyA-ib.buf` per part).

Each character has a table by component and texture hash with the dhash and DXGI format of the original game textures, as far as `hash.json` gives them. The newest value wins, and a texture keeps an older dhash when newer entries have none.

LoD1 and LoD2 are the lighter meshes the game draws at a distance. Each character's `<Name>LoD1`, `<Name>LoD2` folders are read and tied to its latest version, which `<Name>LoD0` must match; components whose LoD0 dump is older are left out.

Releases attach a freshly generated data file next to the executables, which is what the app downloads.
The file's date is that of the newest source commit (assets or LoDs), not of the run, so the same sources always give the same bytes.

</details>

## Where ZZMI-Hub keeps its files

Everything it keeps for itself lives under one folder:

| Platform | Folder |
| --- | --- |
| Windows | `%LOCALAPPDATA%\ZZMI-Hub` |
| Linux, macOS | `$XDG_DATA_HOME/zzmi-hub`, by default `~/.local/share/zzmi-hub` |

It holds `settings.json` (what the desktop app remembers: path, ticked tools, option values, run choices, window layout, theme and language), `presets/`, `data/` (fixer data the app generates, found automatically), `themes/`, `languages/`, `cache/` (repository clones, safe to delete), `installation-id` (the random id in the lists of added files; without it, `restore` leaves the files that earlier fixes added) and `mods.lock` (an empty file that a run or `restore` locks while it changes mods).
Only the desktop app fills this folder. The command line and the native library are for other programs, which pass what they need; they use what the folder holds when it exists (your presets, fixer data, the chosen language) and store only `mods.lock` there, and `installation-id` when they first need it for a list of added files.
While it holds nothing else, `gen-data` clones into a temporary folder it removes afterwards (or into `--cache <folder>`), and without the folder `presets save` asks for it first.
Set `ZZMI_HUB_HOME` to move the whole folder, e.g. for a portable setup. A settings file that cannot be read is kept as `settings.json.bad` and defaults are used.

A GitHub token is optional: GitHub limits how many requests you can make per hour, and a token raises that limit. It needs no special permissions. The app uses the one pasted under Settings > GitHub, where it can also be checked, or else `GH_TOKEN` (then `GITHUB_TOKEN`). A pasted token is stored in `settings.json` (owner-only on Linux and macOS); the environment's is never copied there.

## Privacy

ZZMI-Hub sends nothing about you, your files or your mods, and has no telemetry. It only asks for files and version numbers; the servers see your IP address, as with any download.
These are all the network requests it makes:

| What | From | When |
| --- | --- | --- |
| Newest ZZMI-Hub release | GitHub | when the desktop app starts, or with **Check for updates** |
| The update itself | GitHub | when you press **Update** |
| Default theme (Street) | GitHub, the ZZMI-Hub release | at the first start; at later starts the app looks for a changed one while the theme is installed |
| Fixer data | GitHub, the ZZMI-Hub release or the asset repositories | when you download or generate it |
| `SlotFix.ini` (the glow layouts of ZZMI) | GitHub, `Satan1c/ZZMI-Package` | when a run, an analysis or `slotfix-check` needs it and no installed ZZMI has it; it is then kept in `cache/` |
| Themes and languages with a git source | the address in their manifest | when you check for their updates or install them |
| Language server and highlighting files | GitHub, `xxmi-lang/xxmi-lang`, `lupomikti/3dmigoto-ini-extensions` and `lupomikti/migoto-vscode` | when you check for, install or set them up |
| GitHub token check | GitHub | when you check the token |

A GitHub token, if you use one, is sent only to `api.github.com`.
To turn the update check off, clear the box under Settings > Updates. The look at the default theme stops when you use another theme and remove Street.

ZZMI-Hub writes only:

- the mods you run it on, with their backups beside the changed files
- its own folder, and files you ask it to create elsewhere
- while the desktop app updates itself, the folder of its program: the program, `<name>.new`, `<name>.old`, `<name>.starting-<id>` and the hidden `.<name>.update-lock`, which stays there empty on Linux and macOS
- when you install the language server, a folder of its own, which on Windows is added to your `Path`
- the settings and extensions of the editors you set up for it

It never touches the game or its process.

## Using ZZMI-Hub from other programs

Every way in speaks the same JSON, described in `Native/include/zzmi_hub.h`:

| Host | Use |
| --- | --- |
| Native exe or DLL (an injected mod manager) | Load `zzmi_hub.dll` / `.so` / `.dylib` and call `zzmi_tools`, `zzmi_run`, `zzmi_analyze` (`zzmi_mods` lists the mods they can be limited to); free every reply with `zzmi_free` |
| .NET program or library | Reference `ZZMI_Hub.Host` and call `HubApi.Tools()`, `HubApi.Run(...)`, `HubApi.Analyze(...)` |
| Anything that can start a process | `ZZMI-Hub <tool> --json`, `ZZMI-Hub analyze`, `ZZMI-Hub tools --json` |

Calls are independent and thread-safe, never throw across the C boundary (failures come back as `{"error": ...}`), and keep fixer data parsed between calls until its file changes.
While another program changes mods, `zzmi_run` answers with the error `40914`. Calls of one program are not kept apart, so do not let two of them change the same mods at once.
They do file work, so a mod manager inside the game should call them off its render thread.

Replies carry no prose: every error, note and entry is a code with its values, numbered like HTTP statuses (`40401` is a file not found, `42201` a stride that does not fit its layout), so each front end words them in its own language.
`ZZMI-Hub messages` lists the codes with the English templates the app itself uses; the same texts are in `languages/en/messages.csv`.

## Customization

How to change the app's look and language, and keep them up to date.

### Themes and fonts

The look comes from a theme file, not from the app: the app itself only has a plain built-in look.
On first start it switches to the Street theme: the copy in `themes/street` if there is one, else it downloads `ZZMI-Hub-Theme-Street.zip` (attached to each release). Offline, it keeps the built-in look and says so on the main screen, with a button to try again.

A theme is a folder (or a `.zip` of one); Settings installs one from a `.zip` or opens the themes folder.

To start a theme, copy `themes/plain` under a new id (folder name and `id` alike) and edit it. The app writes that folder on start: the built-in look with every value a theme can set, at its default, each with a comment saying what it does and what it takes. It is rewritten when the app updates, so edit a copy, not it. The same files are in this repository's `Themes/plain`.

`Themes/street` is a complete example of a theme with its own fonts and textures:

<details>
<summary>Folder layout of Themes/street</summary>

```
street/
  manifest.json   who made it, its format, what it builds on, its fonts and modules
  colors.json     one file per module, each a flat list of "name": value
  fonts.json
  shape.json
  textures.json
  motion.json
  fonts/
  textures/       street.png, an atlas of tiles, and street.atlas.json naming its regions
```

</details>

Its `manifest.json` looks like this:

<details>
<summary>Example manifest.json</summary>

```json
{
	"format": 1,
	"id": "street",
	"name": "Street",
	"version": "1.0.0",
	"author": "ZZMI-Hub",
	"extends": "plain",
	"fonts": ["fonts/Rubik-Bold.ttf"],
	"atlases": { "street": "textures/street.atlas.json" },
	"modules": { "colors": "colors.json", "fonts": "fonts.json", "textures": "textures.json" }
}
```

</details>

- `format` is the theme format the theme is written in. A theme in a format this ZZMI-Hub does not read stays listed, greyed out with the reason, and cannot be picked.
- `extends` names a theme this one starts from (`plain` by default), so a theme can change only its colours, say, and keep the rest of another; the files a value names are read from the folder of the theme that set it.
- Modules are `colors`, `fonts`, `shape`, `textures`, `motion` and `metrics`. Each is optional, and anything left out keeps the value of the theme it builds on.
- Every value a theme can set is declared once, with its type, default, bounds or choices, and a description, in `Gui/Themes/Tokens/ThemeTokens.cs`. Values that do not fit are left out, and the theme says which and why.

The app draws no textures of its own: a theme brings its images, whole or as regions of an atlas, and each is tiled over its colour (`ground` over the ground colour, `panel` over the surface, `busy` over the select colour, crawling while the app works). An atlas file names its image and regions:

<details>
<summary>Example atlas file</summary>

```json
{ "image": "street.png", "regions": { "stripes": { "x": 0, "y": 0, "width": 22, "height": 22 } } }
```

</details>

Themes only set looks and cannot run code or read files outside their folder.

The modules and the values each can set:

<details>
<summary>Modules and the values they set</summary>

| Module | Values |
| --- | --- |
| `colors` | `ground`, `surface`, `raised`, `ink`, `paper`, `text`, `textDim`, `textFaint`, `act`, `select`, `alert`, `focus`, `pop`, `off`, `onAccent`, `codeSection`, `codePrefix`, `codeKey`, `codeValue`, `codeReference`, `codeVariable`, `codeNumber`, `codeComment` (the .ini code in analysis) |
| `fonts` | `role.<role>.family`, `.weight`, `.italic`, `.upper`, `.shift`; `element.<element>.role`, `.family`, `.weight`, `.italic`, `.upper`, `.size` |
| `shape` | `outline`, `radius`, `pills`, `notch`, `slant`, `shadow` |
| `textures` | `ground`, `panel`, `presets` (the edge of the preset strip), `busy`: `none`, an image in the theme's folder, or `atlas:region` |
| `motion` | `lift`, `press`, `busyCrawl`, `tooltipDelay`, `wordmarkTilt`, `stickerTilt` |
| `metrics` | `gap`, `panelPadding`, `controlHeight`, `bigControlHeight`, `smallControlHeight`, `toolHeight`, `toolColumns` |

</details>

The `code*` colours default to ones tuned for dark grounds, so a light theme should set all eight.

Fonts come in two layers. Seven roles (`display`, `title`, `heading`, `body`, `label`, `button`, `mono`) each set a family, weight, italic and capitals, and a shift: how many px (-4 to 4, positive down) the font's text moves down inside small boxes, the section tags (from the role of `sectionNumber`) and badges (from `badge`), which keep their height. Digits and capitals have no descenders, so how far down they need to go depends on the font; the defaults suit the app's own font (2 for `display` and `title`, 1 for the rest).
Then each element, a single place text appears, takes its role's font, and a theme can change its role, family, weight, italic, capitals or size; an element value left empty follows the role.

The elements, their role and size, and where each appears:

<details>
<summary>Elements: role, size and where each appears</summary>

| Element | Role | Size | Where |
| --- | --- | --- | --- |
| `wordmark` | display | 26 | The ZZMI·HUB wordmark |
| `pageTitle` | title | 44 | Page titles: Run report, Analysis, Settings |
| `sectionTitle` | title | 26 | Section titles: Presets, Tools, Themes |
| `sectionNumber` | title | 16 | The numbers on section tags |
| `heading` | heading | 16 | Headings inside panels and cards |
| `body` | body | 14 | Everything else you read |
| `hint` | body | 13 | Small hints under controls |
| `label` | label | 12 | Labels next to fields and chips |
| `button` | button | 14 | Buttons |
| `tool` | button | 14 | Tool pills |
| `tab` | button | 14 | Page and view pills |
| `badge` | label | 11 | Badges: levels and counts |
| `sticker` | button | 15 | Stuck-on notes, such as an empty page's |
| `tooltip` | body | 13 | Tooltips |
| `field` | body | 14 | Text boxes and dropdowns |
| `path` | mono | 14 | The path box |
| `code` | mono | 13 | File names, steps, versions and counters |
| `status` | body | 14 | The status line |

</details>

An example of font settings, using the keys from the `fonts` module:

<details>
<summary>Example font settings</summary>

```json
{
	"role.button.family": "Rubik",
	"role.button.weight": 700,
	"role.title.shift": 0,
	"element.tool.role": "title",
	"element.tool.size": 16,
	"element.sticker.upper": true
}
```

</details>

Fonts are the theme's to set; to use other ones, copy a theme and change its `fonts.json`.
Settings has **Reduce motion**, which stops buttons rising, pills sliding and stripes crawling.

### Overlays and options

An overlay is a pack with `"kind": "overlay"` in its manifest. It is not a look of its own: Settings lists it under Overlays, and ticking it stacks its values over the theme in use. A colour-blind palette is just an overlay; none ships with the app.

```json
{ "format": 1, "id": "deuteranopia", "name": "Deuteranopia", "kind": "overlay", "modules": { "colors": "colors.json" } }
```

```json
{ "act": "#2E86FF", "select": "#FFD400", "alert": "#FF7A00" }
```

The rules for overlays, and how they combine with the theme, are below.

<details>
<summary>Overlay rules</summary>

- An overlay brings only what is in its own folder (modules, fonts, atlases); its `extends` is ignored, with a warning. An overlay cannot be a theme's base (or be `extends`ed), and a theme cannot be ticked as an overlay.
- Ticked overlays apply in the order listed (move them with Up and Down), after the theme and its options; for each value the last one wins. An atlas with the same name as an earlier one replaces it.
- Overlays update, install and are checked like themes, through `git` and the same `.zip` files.

</details>

A theme or overlay can declare options, switches that show under it in Settings. An option adds modules right after its owner's own, in the order declared:

<details>
<summary>Option example and rules</summary>

```json
"options": [
	{
		"id": "high-contrast",
		"name": "High contrast",
		"description": "Brighter text and heavier outlines",
		"default": false,
		"modules": { "colors": "high-contrast.colors.json", "shape": "high-contrast.shape.json" }
	}
]
```

Option ids follow the theme id rules (so `plain` is reserved) and are unique within their owner; `name` and `description` (the tooltip) are optional. Their files must be inside the pack's folder, and their problems are reported with the option they came from. The options of the themes a theme builds on apply too, and are listed under it with the theme they came from.
The choice is remembered in `settings.json` as `themeOverlays` (the ticked overlay ids in order) and `themeOptions` (for a theme or overlay id, the option ids switched on; an owner with no entry keeps each option's `default`). Ids that are not installed are ignored, but an overlay that is only missing for now keeps its place in the order.

</details>

### Languages

English is built in. Other languages are folders in `languages/` of the app's folder (below), picked in Settings; the command line uses the same choice:

```
languages/uk/
  manifest.json   { "name": "Українська", "version": "1.0.0", "author": "…", "app": "1.0.0" }
  messages.csv    key,text rows, e.g. FileNotFound,файл не знайдено
```

The app writes English out as `languages/en` to copy from; it rewrites that folder on updates and never reads it.
A language may translate any number of lines: lines left out or empty stay in English.
`{0}`, `{1}`, ... stand for values such as names and paths, and may move or be left out.
`{0:file|files}` prints the first word when the value is 1 and the second otherwise; it works only for values that the English line uses this way.
A language made for another version still loads: lines whose key is gone or whose values no longer fit show in English, and Settings (or the command line) says which.

### Updating themes and languages

A theme or language can name where it is kept with an optional `"git": "https://host/me/pack.git"` in its `manifest.json`: any host, any valid git repository address ending in `.git` (`git@host:me/pack.git` works too).
The `manifest.json` must be at the top of the repository; Settings then offers Check for updates, and an update replaces the installed folder with the head of the repository's default branch (installed only if it loads as the same theme or language, otherwise the old one stays).
Packs without `"git"` are never touched, and an address that is not valid is reported and ignored. Updating needs git; the command line and the native library never update packs.

## Development

### Layout

The table maps each folder to its project and what it holds.

<details>
<summary>Folder and project table</summary>

| Folder | Project | Holds |
| --- | --- | --- |
| `Core/Ini` | `ZZMI_Hub.Core.Ini` | Lossless `.ini` model that reads files the way the XXMI DLL does: parser with diagnostics, writer that gives untouched lines back as they were, expressions |
| `Core/Buffers` | `ZZMI_Hub.Core.Buffers` | DXGI element formats, vertex layouts, layout-to-layout conversion, index buffers, dump reader |
| `Core/Git` | `ZZMI_Hub.Core.Git` | Runs git without ever prompting, and checks the addresses it is given |
| `Core/Files` | `ZZMI_Hub.Core.Files` | Safe file writes and paths, and the app's folders |
| `Core/Lsp` | `ZZMI_Hub.Core.Lsp` | Installs the xxmi-lang language server and sets up code editors to use it (VS Code, Sublime Text, Kate, Notepad++) |
| `Core/Messages` | `ZZMI_Hub.Core.Messages` | The message codes behind every line the tools and the app report |
| `Core/Processes` | `ZZMI_Hub.Core.Processes` | Runs child processes |
| `Core/Settings` | `ZZMI_Hub.Core.Settings` | `settings.json`: what the app remembers |
| `Core/Mods` | `ZZMI_Hub.Core.Mods` | Loads a mod folder once; steps edit it as a pipeline and one commit writes everything with backups. Also the tool contract (`ITool`, `ToolRegistry`) |
| `Core/Packs` | `ZZMI_Hub.Core.Packs` | Updates a theme or language folder from the repository its manifest names |
| `Core/Textures` | `ZZMI_Hub.Core.Textures` | Tells texture slots apart from the texture itself (DDS reader, BC1/BC3/BC6H/BC7 decoders, measurements, the LightMap/MaterialMap pair rule) |
| `Core/Updates` | `ZZMI_Hub.Core.Updates` | Checks the developer's signature of a release, finds a newer one of the desktop app, and puts it in the place of the running program and back |
| `Data/FixerData` | `ZZMI_Hub.Data.FixerData` | Fixer data schema, storage and hash lookups |
| `Data/Generator` | `ZZMI_Hub.Data.Generator` | Builds fixer data from git history, including geometry matching |
| `Data/Glow` | `ZZMI_Hub.Data.Glow` | Glow texture layouts and the checks of glow textures |
| `Tools/Shared` | `ZZMI_Hub.Tools.Shared` | Identifies what a mod targets and plans its upgrade, and holds the `.ini` lookups several tools need; the only tool project another one may reference |
| `Tools/<Name>` | `ZZMI_Hub.Tools.<Name>` | One tool per project: `ComponentSplitter`, `HashUpdater`, `TexcoordRemapper`, `BlendRemapper`, `IniRewriter`, `Inspector`, `LayoutConverter`, `LodOverrides`, `SlotFix`, `DhashFilter`, `Ttl` |
| `Host` | `ZZMI_Hub.Host` | What any front end needs: the tool catalog, which also hands `lint` the checks of `slotfix` and `ttl`, a runner for any chain of tools, and `HubApi` |
| `Native` | `ZZMI_Hub.Native` | `zzmi_hub` native library with a C interface (`Native/include/zzmi_hub.h`) |
| `Text` | `ZZMI_Hub.Text` | The English message texts (`Text/en/messages.csv`) |
| `ZZMI-Hub` | `ZZMI-Hub` | The command line, generated from the catalog |
| `Gui/Themes` | `ZZMI_Hub.Gui.Themes` | Theme manifests and modules, the registry of every themable value (`Tokens`), installing themes from a `.zip` and downloading the default one |
| `Gui/ViewModels` | `ZZMI_Hub.Gui.ViewModels` | The desktop app's state and commands, free of any UI framework |
| `Gui/Desktop` | `ZZMI_Hub.Gui.Desktop` | The Avalonia desktop app (`ZZMI-Hub-GUI`); `Theming` turns a theme into the resources every control reads |
| `Themes/street` | | The default theme, released as its own `.zip` |
| `Tests` | `ZZMI_Hub.Tests` | Behaviour tests: tools run on sample mods, the CLI, the GUI view models, the LSP protocol and the file formats (see `Tests/README.md`) |

</details>

Each project's namespace matches its name, so code lives under `ZZMI_Hub.<Folder>.<Name>`.

### Tools

A tool describes itself (`ITool`): an id, a summary, typed options, and a factory for the step that does its work.
`Host/ToolCatalog.cs` registers the shipped tools and presets.
To add a tool:

1. Create `Tools/<Name>/` with a project, a `<Name>Tool.cs` implementing `ITool` (`Core/Mods/Tools/ITool.cs`: `Id`, `Summary`, `Options`, `ChangesFiles`, `Create`) and the step that does the work.
2. Add its id as a constant in `Core/Mods/Tools/ToolIds.cs`, and use that constant for the tool's `Id` and the step's `Name`. Users type the id, so it must not change later.
3. Add the project to `ZZMI-Hub.slnx` and reference it from `Host/ZZMI_Hub.Host.csproj`.
4. Add it to `ToolCatalog.Stages`, the list of everything a chain runs, in order. A tool that has to run at several points has a stage for each, as `format` does.
5. Add a value to `Core/Messages/MessageCode.cs` and a row to `Text/en/messages.csv` for each message the tool reports.
6. Add the tool to the tool table in this README and, if it changes files, to the `CASES` list in `scripts/check-idempotence.sh`.
7. The CLI, the desktop app and the native library pick the tool up from the catalog, so nothing is added there.

Tests fail when `ToolIds` and the registered tools differ, when an English message is missing, and when a CSV key has no code.

A CLI command that is not a tool must also be added to `ReservedIds` in `Host/ToolCatalog.cs`, so a user preset cannot take its name. A test fails when it is missing.

An INI rule is a class implementing `IIniRule` (`Tools/IniRewriter/Rules/IIniRule.cs`), whose `Apply(ModContext mod, string step, bool fix)` repairs what it can when `fix` is set, without changing what the mod does.
Add one line for it to `DefaultRules` in `Tools/IniRewriter/IniRewriteStep.cs`. `format` and `lint` both take that list through `RewriteOptions.For(...)`.

A SlotFix pass is a static method (usually `Run`) in `Tools/SlotFix/`, and one line in `SlotPasses.Ordered` calls it. The order of that list is the run order.
A pass that applies only in some cases names its condition with `When:`, such as `WithFingerprint`, `WithoutFingerprint` or `RabbitFxOn`.

Front ends never hard-code tools: the CLI makes a command per tool and preset, and the desktop app lists the catalog, renders each option by its kind, and hands the ticked chain to `HubApi.Run`.

```csharp
var catalog = ToolCatalog.Create();
var result = ToolRunner.Run(new RunRequest
{
	Path = modsFolder,
	Tools = catalog.Resolve("fix"),
	Settings = new ToolSettings().WithDefaults(catalog.Preset("fix")!.Defaults),
});
```

In code, steps also compose like LINQ over a workspace; nothing is written until `Commit`:

```csharp
new ModRun(
	ModWorkspace.Open(path).Mods,
	mods => mods.SplitComponents(index).UpdateHashes(index).Rewrite()).Commit();
```

### Building

```
make                      # lists all targets and options
make test
make publish              # the desktop app, one file
make publish APP=cli      # or APP=native for the native library
make dist                 # the release files that this system can build
```

The apps go to `build/` and the release files to `dist/`. `make dist` downloads about 3 GB of model data the first time.

Tests cover the logic assemblies (CI holds each to a line-coverage floor, set in `.github/workflows/release.yml`; the Avalonia views are not held to any); `make test COVERAGE=yes` writes a Cobertura report into `build/coverage` (tests run on the Microsoft Testing Platform, set in `global.json`, and the whole run fails instead of hanging past 15 minutes).

`scripts/check-idempotence.sh <mods folder>` runs each tool and `fix` twice over a copy of a mods folder and fails when the second run changes a file.

NativeAOT has to publish on the target OS; `.github/workflows/release.yml` uses the same targets, tests and builds Windows, Linux and Apple silicon macOS in one run, holds every assembly to a line-coverage floor, and drafts a release on `v*` tags with templated notes and the binary fixer data attached.

### Releasing

The app installs only updates and fixer data signed with a key that only the developer has, and that key is not on GitHub.
Before it is used, `make sign` proves that the files of the draft are those that the last successful workflow run of the tagged commit listed in its log, so a file replaced in the draft afterwards is not signed.
The run itself stops at a file that is not the one its job made, so a file replaced between the jobs is not signed either.
It does not prove that the build itself is sound: that rests on the tagged commit, on GitHub, and on the actions, packages and caches that the run uses.

1. Once: `make keys` creates the main and the spare key (in `~/ZZMI-Hub-keys`, or in `KEYS=<folder>`) and asks for their passwords. Commit the two public files it writes to `Core/Updates/Keys`, and keep the folder backed up outside the repository.
2. `make release` pushes the tag of the version in `Directory.Build.props` after you confirm, or moves it to the current commit. It works only on a clean `main` that is in step with GitHub, and refuses to move a tag that was built with other public keys.
3. Wait for the workflow on GitHub. It stops if the public keys are missing or the built files are not those of `.github/release-files.txt`, and otherwise leaves the release as a draft. Leave "immutable releases" off in the repository, because a new run for the same tag turns the published release into a draft again.
4. `make sign` checks the draft, shows its files, signs them after you confirm, and, if every published version that has keys would accept the signature, adds it to the release notes and publishes the release. `KEY=spare` signs with the spare key, `KEYS=<folder>` uses another key folder.

To publish newer fixer data without a new build of the app, for example after the assets repository got a new character, run `make sign-data`.
It works on the published release of the version in `Directory.Build.props`:

- It generates the data from the latest assets with the generator of the release's tag, so that the released apps can read it, and stops if nothing changed. The first run downloads about 3 GB.
- It lists what was added and removed, and asks before it signs with the key that signed the release (`KEYS=<folder>` uses another key folder).
- It replaces the data, `ZZMI-Hub-update.txt` and its signature, and updates the release notes: the checksum of the data, the signature and the sentence that names the commits of the assets and LoDs. The app, the theme, the tag and the version stay as they are.
- It keeps the replaced files in `build/release-backup`, and puts them back if an upload fails.

Any other change needs `make release` and then `make sign`: to the app, the theme or the generator, to the version, or to the key that signs.

The app never installs an update or fixer data from a release that is not signed.

### Tester builds

`scripts/tester-build.sh [rid ...]` builds non-AOT (JIT), self-contained, single-file builds on macOS or Linux. The default RID is `win-x64`; other RIDs work too, e.g. `scripts/tester-build.sh win-x64 linux-x64`.
Output goes to `scripts/build/<rid>/` and `scripts/ZZMI-Hub-<version>-tester-<rid>.7z` (maximum LZMA2) when 7-Zip is installed (`brew install sevenzip` on macOS, `pacman -S 7zip` on Arch). Otherwise, or with `--zip`, it makes `.zip` instead.
These are for testers only: they are bigger, start slower than release builds, and can hide AOT-only issues. Releases stay NativeAOT, built by CI on each target OS.
The native library (`zzmi_hub`) is not included. `--no-fixer-data` skips generating `ZZMI-FixerData.bin`, which clones `Satan1c/ZZ-Model-Importer-Assets` and `xardas228/LoDs` (needs network); if that fails, the build continues without it.

## Licence

ZZMI-Hub is free software under the [GNU General Public License v3](LICENSE).
