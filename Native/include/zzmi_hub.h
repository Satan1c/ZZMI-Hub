/*
 * ZZMI-Hub native interface.
 *
 * Load zzmi_hub.dll (Windows), zzmi_hub.so (Linux) or zzmi_hub.dylib (macOS) and call these functions.
 * All text is zero-terminated UTF-8.
 *
 * Every function returns a string allocated by the library: always non-null, and always released with zzmi_free.
 * Replies are JSON in the shapes listed below;
 * when something goes wrong, the reply carries an "error" field instead of the library crashing the caller.
 *
 * The library never sends prose: every message (an error, a note, an entry) is a code and its values,
 *   { "code": 40401, "args": [ "..." ], "cause"?: a message that led to it },
 * numbered like HTTP statuses (status × 100 + n: 200xx done, 404xx not found, 422xx does not fit, …).
 * "ZZMI-Hub messages" prints every code with its English template, "{0}", "{1}", … standing for its values.
 * "{0:file|files}" stands for the first word when that value is 1, and for the second otherwise.
 *
 * Calls are independent and may run on any thread, including concurrently.
 * They do real file work, so call them off a render or game thread.
 * Fixer data is parsed on first use and kept until its file changes.
 */

#ifndef ZZMI_HUB_H
#define ZZMI_HUB_H

#ifdef __cplusplus
extern "C" {
#endif

/* The library version, e.g. "1.0.0" (plain text, not JSON). */
char *zzmi_version(void);

/*
 * The tools and presets, for building a UI:
 *   { "tools": [ { "id", "summary", "changesFiles", "options": [ { "name", "description",
 *                  "kind": "Flag"|"Choice"|"Text"|"Resource"|"Layout"|"Mapping", "default", "choices",
 *                  "requires": the option it applies after ("!name": while that one is unset),
 *                  "buffer": "Any"|"Position"|"Texcoord"|"Blend",
 *                  "fill": "None"|"Source"|"Target" (the chosen buffer's layout a layout option takes) } ] } ],
 *     "presets": [ { "id", "summary", "chain": [ tools and presets as written ], "tools": [ ids it runs, in order ],
 *                    "defaults": { name or tool.name: value }, "isUser" } ],
 *     "problems": [ messages: user preset files that were skipped, and why ] }
 */
char *zzmi_tools(void);

/*
 * Runs tools over a mods folder, a single mod folder or a single .ini.
 * Request:
 *   { "path": "...", "tools": [ "fix" ], "settings": { "format": "always", "blend.mode": "declare" },
 *     "dryRun": false, "backup": true, "refreshBackups": false, "includeDisabled": false, "mods": null, "dataPath": null }
 * "refreshBackups" replaces the .back files of every mod this call changes with its files as they are now.
 * "mods" limits the run to those mods, named as zzmi_mods lists them (a mod's .ini relative to the folder); null runs on all.
 * The others are still read, so the chosen ones can refer to them, but are not changed or backed up.
 * A name that matches no mod is ignored, with a warning among the notes.
 * A plain setting reaches every tool that has the option; "tool.name" reaches that tool alone and wins.
 * Reply:
 *   { "error"?: message, "notes": [ messages ], "readOnly", "dryRun", "written": [ paths ], "backedUp": [ .back paths ],
 *     "mods": [ { "path", "entries": [ { "level": "Change"|"Warning"|..., "step", "message",
 *                                        "subject": section, resource or file; "" for a line outside any section;
 *                                                   null for the whole .ini,
 *                                        "line": 0 for none } ] } ] }
 */
char *zzmi_run(const char *request_json);

/*
 * Reads mods without changing anything.
 * Request:
 *   { "path": "...", "includeDisabled": false, "mods": null, "identify": true, "dataPath": null, "lint": true }
 * "mods" limits the reply to those mods, named as zzmi_mods lists them; null reads all.
 * Reply:
 *   { "error"?: message, "notes": [ messages ],
 *     "mods": [ { "path", "namespace"?, "diagnostics": [ { "severity", "message", "line", "section"? } ]: what the parser found,
 *                                   then what the lint rules found (unless "lint" is false), without repeating the parser's,
 *                 "sections": [ { "name", "kind", "line" } ],
 *                 "resources": [ { "name", "fileName"?, "fullPath"?, "exists", "stride"?, "format"? } ],
 *                 "overrides": [ { "section", "hash"?, "matchFirstIndex"?, "matchIndexCount"?,
 *                                  "bindings": [ { "slot", "resource", "section", "line",
 *                                                  "conditions": [ the if/elif/else chain around it, outermost first;
 *                                                                  "else" for an else branch ] } ],
 *                                  "draws": [ { "kind", "count", "start", "baseVertex", "object"?, "section", "conditions": [], "line" } ],
 *                                  "line", "hashLine", "matchFirstIndexLine", "matchIndexCountLine": 0 where not written
 *                                    (hash, match_first_index and match_index_count are also in "settings"),
 *                                  "settings": [ { "key", "value", "line" }: every setting written directly in the override
 *                                                (hash, match_*, handling, override_*, ...), in the order written ] } ],
 *                 "components"?: [ { "character", "component", "version", "latestVersion", "upToDate",
 *                                    "status": message, "work": [ messages: what fixing it involves ] } ],
 *                 "variables": [ { "name", "scope": "Global"|"Local"|"Persist"|"Unknown" (declared in no file read),
 *                                  "locked", "line": 0 where declared in another file,
 *                                  "file"?: that file, relative to the folder searched (the install's root for "installed"), with "/",
 *                                  "fileLine": its line there (0 when "file" is absent),
 *                                  "zzmi": true when ZZMI core declares it,
 *                                  "installed": true when the XXMI install defines it; then "scope", "locked", "file", "fileLine" and "states" are its declaration,
 *                                  "namespace"?: another file's, "states": [ values seen; empty when unknown ] } ] } ] }
 */
char *zzmi_analyze(const char *request_json);

/*
 * Lists the mods under a path without reading them, for choosing which ones zzmi_run and zzmi_analyze take.
 * Request:
 *   { "path": "...", "includeDisabled": false }
 * Reply:
 *   { "error"?: message, "mods": [ each mod's .ini, relative to the folder searched ] }
 */
char *zzmi_mods(const char *request_json);

/* Releases a string returned by any function above. */
void zzmi_free(char *reply);

#ifdef __cplusplus
}
#endif

#endif
