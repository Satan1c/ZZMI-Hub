using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Core.Mods.Tools;
using ZZMI_Hub.Tools.IniRewriter.Layouts;
using ZZMI_Hub.Tools.IniRewriter.Names;
using ZZMI_Hub.Tools.IniRewriter.Simplify;
using ZZMI_Hub.Tools.Shared.Identification;

namespace ZZMI_Hub.Tools.IniRewriter;

public sealed class LintTool(IReadOnlyList<Func<ToolServices, IModStep>> checks) : ITool
{
	public string Id => ToolIds.Lint;

	public string Summary => "Report .ini problems without changing anything";

	public IReadOnlyList<ToolOption> Options => [];

	public bool ChangesFiles => false;

	public IModStep Create(ToolServices services, ToolSettings settings)
	{
		var index = OptionalFixerData.Of(services);

		return new LintStep(
			new IniRewriteStep(RewriteOptions.For(index) with { Fix = false, Rename = new RenameRule(index, RenameOptions.Default), Simplify = new SimplifyRule() }),
			[.. checks.Select(create => create(services))]);
	}
}
