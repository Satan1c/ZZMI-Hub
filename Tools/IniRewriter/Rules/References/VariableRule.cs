using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Install;
using ZZMI_Hub.Core.Mods.Pipeline;

namespace ZZMI_Hub.Tools.IniRewriter.Rules.References;

public sealed class VariableRule : IIniRule
{
	private static readonly HashSet<string> MainGlobals = new(["$costume_mods"], StringComparer.OrdinalIgnoreCase);

	public void Apply(ModContext mod, string step, bool fix)
	{
		var occurrences = mod.Ini.Variables().ToList();
		var globals = Globals(mod, step, occurrences);
		var locals = Locals(mod, step, occurrences);
		var shared = new Lazy<HashSet<string>>(() => SharedGlobals(mod));

		foreach (var use in occurrences.Where(o => o.IsUse && !locals.Visible(o)).DistinctBy(o => (o.Section, o.Name.ToLowerInvariant())))
			CheckUse(mod, step, use, globals, shared);

		foreach (var write in occurrences.Where(o => o.Role == VariableRole.Assignment && globals.TryGetValue(o.Name, out var global) && global.Locked))
			mod.Report.Warning(step, About(write), MessageCode.LockedAssigned, write.Name);

		NoteUnused(mod, step, occurrences, locals);
	}

	private static Dictionary<string, VariableOccurrence> Globals(ModContext mod, string step, List<VariableOccurrence> occurrences)
	{
		var globals = new Dictionary<string, VariableOccurrence>(StringComparer.OrdinalIgnoreCase);
		foreach (var global in occurrences.Where(o => o.Role == VariableRole.Global))
		{
			if (!globals.TryAdd(global.Name, global))
				mod.Report.Warning(step, About(global), MessageCode.VariableRedeclared, global.Name, globals[global.Name].Line);
		}

		return globals;
	}

	private static LocalScopes Locals(ModContext mod, string step, List<VariableOccurrence> occurrences)
	{
		var locals = new LocalScopes(occurrences);
		foreach (var rejected in locals.Rejected)
			mod.Report.Warning(step, About(rejected), MessageCode.LocalRedeclared, rejected.Name);

		return locals;
	}

	private static void CheckUse(ModContext mod, string step, VariableOccurrence use, Dictionary<string, VariableOccurrence> globals,
		Lazy<HashSet<string>> shared)
	{
		if (globals.ContainsKey(use.Name) || shared.Value.Contains(use.Name))
			return;

		switch (Resolve(mod, use))
		{
			case { Kind: NameResolution.Undefined }:
				mod.Report.Error(step, About(use), MessageCode.UnknownVariable, use.Name);
				break;
			case { Kind: NameResolution.NamespaceMissing, Namespace: var ns }:
				mod.Report.Error(step, About(use), MessageCode.NamespaceMissing, use.Name, ns);
				break;
			case { Kind: NameResolution.NotInNamespace, Namespace: var ns }:
				mod.Report.Error(step, About(use), MessageCode.NotInNamespace, use.Name, ns);
				break;
		}
	}

	private static ResolvedName Resolve(ModContext mod, VariableOccurrence use)
	{
		var origin = VariableOrigin.Of(mod.Workspace.Install, mod.IniPath, mod.Ini, use.Name);
		if (mod.Workspace.Install is not null)
			return origin.Zzmi ? new ResolvedName(NameResolution.Defined) : origin.Resolved;

		var known = use.IsNamespaced || MainGlobals.Contains(use.Name) || origin.Defined;
		return new ResolvedName(known ? NameResolution.Defined : NameResolution.Undefined);
	}

	private static HashSet<string> SharedGlobals(ModContext mod)
	{
		var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		if (mod.Ini.Namespace is not { Length: > 0 } shared)
			return names;

		names.UnionWith(GlobalDeclarations.In(NamespacePeers(mod).Select(peer => peer.Ini), shared).Select(d => d.Global.Name));
		return names;
	}

	private static void NoteUnused(ModContext mod, string step, List<VariableOccurrence> occurrences, LocalScopes locals)
	{
		var peers = NamespacePeers(mod);
		var used = occurrences.Where(o => o.IsUse).Select(o => o.Name).Concat(peers.SelectMany(peer => PeerUses(peer, mod.Ini.Namespace!)))
			.ToHashSet(StringComparer.OrdinalIgnoreCase);
		var exported = mod.Ini.Namespace is not null && peers.Count == 0;
		var declared = occurrences.Where(o => o.Role == VariableRole.Global && !exported).Concat(locals.Accepted);
		foreach (var unused in declared.Where(d => !used.Contains(d.Name)).DistinctBy(d => d.Name.ToLowerInvariant()))
			mod.Report.Detail(step, About(unused), MessageCode.VariableNeverUsed, unused.Name);
	}

	private static List<ModContext> NamespacePeers(ModContext mod) =>
		mod.Namespace is not { } space ? [] : [.. mod.Workspace.InNamespace(space).Where(other => other != mod)];

	private static IEnumerable<string> PeerUses(ModContext peer, string space) =>
		peer.Ini.Variables().Where(o => o.IsUse).Select(o => o.Name.Replace($@"$\{space}\", "$", StringComparison.OrdinalIgnoreCase));

	private static ReportSubject About(VariableOccurrence occurrence) => new(occurrence.Section.Name, occurrence.Line);

	private sealed class LocalScopes
	{
		private readonly Dictionary<VariableOccurrence, int> _order;
		private readonly Dictionary<IniSection, Dictionary<string, List<VariableOccurrence>>> _accepted = new(ReferenceEqualityComparer.Instance);

		public LocalScopes(List<VariableOccurrence> occurrences)
		{
			_order = new Dictionary<VariableOccurrence, int>(ReferenceEqualityComparer.Instance);
			for (var i = 0; i < occurrences.Count; i++)
				_order[occurrences[i]] = i;

			foreach (var local in occurrences.Where(o => o.Role == VariableRole.Local))
			{
				if (Declared(local, local).Any())
					Rejected.Add(local);
				else
					Accept(local);
			}
		}

		public List<VariableOccurrence> Accepted { get; } = [];

		public List<VariableOccurrence> Rejected { get; } = [];

		public bool Visible(VariableOccurrence use) => Declared(use, use).Any();

		private void Accept(VariableOccurrence local)
		{
			Accepted.Add(local);

			if (!_accepted.TryGetValue(local.Section, out var byName))
				_accepted[local.Section] = byName = new Dictionary<string, List<VariableOccurrence>>(StringComparer.OrdinalIgnoreCase);

			byName.ListFor(local.Name).Add(local);
		}

		private IEnumerable<VariableOccurrence> Declared(VariableOccurrence at, VariableOccurrence from) =>
			(_accepted.TryGetValue(from.Section, out var byName) && byName.TryGetValue(from.Name, out var same) ? same : [])
				.Where(local => _order[local] < _order[at] && local.Encloses(from.Scope));
	}
}
