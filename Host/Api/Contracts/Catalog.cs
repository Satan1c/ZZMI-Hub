using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Tools;

namespace ZZMI_Hub.Host.Api.Contracts;

public sealed record ApiOption(
	string Name,
	string Description,
	ToolOptionKind Kind,
	string? Default,
	IReadOnlyList<string>? Choices,
	string? Requires = null,
	BufferKind Buffer = BufferKind.Any,
	LayoutFill Fill = LayoutFill.None);

public sealed record ApiTool(string Id, string Summary, bool ChangesFiles, IReadOnlyList<ApiOption> Options);

public sealed record ApiPreset(string Id, string Summary, IReadOnlyList<string> Chain, IReadOnlyList<string> Tools, IReadOnlyDictionary<string, string> Defaults, bool IsUser);

public sealed record ApiCatalog(IReadOnlyList<ApiTool> Tools, IReadOnlyList<ApiPreset> Presets, IReadOnlyList<ApiMessage> Problems)
{
	public static ApiCatalog From(CatalogLoad load) => From(load.Registry, load.Problems);

	public static ApiCatalog From(ToolRegistry registry, IReadOnlyList<Message>? problems = null) => new(
		registry.Listed.Select(t => new ApiTool(t.Id, t.Summary, t.ChangesFiles,
			t.Options.Select(o => new ApiOption(o.Name, o.Description, o.Kind, o.Default, o.Choices, o.Requires, o.Buffer, o.Fill)).ToList())).ToList(),
		registry.Presets.Select(p => new ApiPreset(p.Id, p.Summary, p.Chain, [.. registry.Resolve(p.Id).Select(t => t.Id)], registry.DefaultsOf(p.Id), p.IsUser)).ToList(),
		ApiMessage.From(problems ?? []));
}
