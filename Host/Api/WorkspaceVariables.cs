using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Mods.Install;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Core.Mods.Workspace;
using ZZMI_Hub.Host.Api.Contracts;

namespace ZZMI_Hub.Host.Api;

internal sealed class WorkspaceVariables(ModWorkspace workspace)
{
	private readonly Dictionary<IniDocument, List<VariableOccurrence>> _occurrences = [];
	private readonly Dictionary<IniDocument, IReadOnlyDictionary<string, IReadOnlyList<string>>> _states = [];

	public List<ApiVariable> Of(ModContext mod) =>
		Occurrences(mod.Ini).GroupBy(o => o.Name, StringComparer.OrdinalIgnoreCase)
			.Select(group => Describe(mod.Ini, group)).ToList();

	private ApiVariable Describe(IniDocument ini, IGrouping<string, VariableOccurrence> group)
	{
		if (group.First().IsNamespaced)
			return External(ini, group.Key);

		if (group.FirstOrDefault(o => o.Role is VariableRole.Global or VariableRole.Local) is { } declared)
			return Variable(group.Key, declared, declared.Line, null, States(ini, group.Key));

		if (ini.Namespace is { Length: > 0 } shared && Declaration(shared, group.Key) is { } peer)
			return Variable(group.Key, peer.Global, 0, null, States(peer.Owner, group.Key), peer.Owner);

		return Undeclared(ini, group.Key, null, States(ini, group.Key));
	}

	private ApiVariable External(IniDocument ini, string name)
	{
		var split = name.LastIndexOf('\\');
		var (space, local) = (name[2..split], "$" + name[(split + 1)..]);

		if (Declaration(space, local) is { } found)
			return Variable(name, found.Global, 0, space, States(found.Owner, local), found.Owner);

		return Undeclared(ini, name, space, []);
	}

	private ApiVariable Undeclared(IniDocument ini, string name, string? space, IReadOnlyList<string> states)
	{
		var origin = VariableOrigin.Of(workspace.Install, ini.Path!, ini, name);
		if (origin.Declaration is not { } declared)
			return new ApiVariable(name, VariableScope.Unknown, false, 0, space, states, Zzmi: origin.Zzmi, Installed: origin.Installed);

		var scope = declared.Persistent ? VariableScope.Persist : VariableScope.Global;

		return new ApiVariable(name, scope, declared.Locked, 0, space, declared.States, declared.File, declared.Line, origin.Zzmi, Installed: true);
	}

	private ApiVariable Variable(
		string name, VariableOccurrence declared, int line, string? space, IReadOnlyList<string> states, IniDocument? owner = null)
	{
		var (file, fileLine) = owner is null ? (null, 0) : (RelativePath(owner), declared.Line);

		return new ApiVariable(name, ScopeOf(declared), declared.Locked, line, space, states, file, fileLine);
	}

	private string RelativePath(IniDocument ini) =>
		Path.GetRelativePath(workspace.Root, ini.Path!).Replace(Path.DirectorySeparatorChar, '/');

	private static VariableScope ScopeOf(VariableOccurrence declared) => declared.Role switch
	{
		VariableRole.Local => VariableScope.Local,
		_ => declared.Persistent ? VariableScope.Persist : VariableScope.Global,
	};

	private (IniDocument Owner, VariableOccurrence Global)? Declaration(string space, string name) =>
		GlobalDeclarations.Find(workspace.InNamespace(space).Select(mod => mod.Ini), space, name, Occurrences);

	private IReadOnlyList<string> States(IniDocument ini, string name)
	{
		if (!_states.TryGetValue(ini, out var states))
			_states[ini] = states = VariableStates.All(ini.Walk().ToList());

		return states.GetValueOrDefault(name, []);
	}

	private List<VariableOccurrence> Occurrences(IniDocument ini)
	{
		if (!_occurrences.TryGetValue(ini, out var occurrences))
			_occurrences[ini] = occurrences = ini.Variables().ToList();

		return occurrences;
	}
}
