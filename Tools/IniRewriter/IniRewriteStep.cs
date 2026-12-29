using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Data.FixerData.Lookup;
using ZZMI_Hub.Tools.IniRewriter.Layouts;
using ZZMI_Hub.Tools.IniRewriter.Menus;
using ZZMI_Hub.Tools.IniRewriter.Rules;
using ZZMI_Hub.Tools.IniRewriter.Rules.Duplicates;
using ZZMI_Hub.Tools.IniRewriter.Rules.Hidden;
using ZZMI_Hub.Tools.IniRewriter.Rules.Lines;
using ZZMI_Hub.Tools.IniRewriter.Rules.References;
using ZZMI_Hub.Tools.IniRewriter.Rules.Strides;

namespace ZZMI_Hub.Tools.IniRewriter;

public sealed record RewriteOptions
{
	public bool Fix { get; init; } = true;

	public IReadOnlyList<IIniRule> Rules { get; init; } = DefaultRules(null);

	public static IReadOnlyList<IIniRule> DefaultRules(FixerIndex? index) =>
	[
		new SyntaxRule(),
		new OverrideRule(index),
		new SpacingRule(),
		new KeyTypoRule(),
		new ListCommaRule(),
		new CasingRule(),
		new ExporterNotesRule(),
		new UavStrideRule(),
		new ByteStrideRule(index),
		new ReferenceRule(),
		new DuplicateSectionRule(),
		new RepeatedSectionRule(),
		new VariableRule(),
		new HiddenComponentRule(),
	];

	public static RewriteOptions For(FixerIndex? index) => new() { Rules = DefaultRules(index), Layout = new LayoutRule(index), Skips = new RedundantSkips(index) };

	public IIniRule? Layout { get; init; }

	public MenuRule? Menu { get; init; }

	public IIniRule? Rename { get; init; }

	public IIniRule Skips { get; init; } = new RedundantSkips();

	public IIniRule? Simplify { get; init; }

	public IIniRule? Prune { get; init; }

	public IIniRule? Indent { get; init; }
}

public sealed class IniRewriteStep(RewriteOptions options) : IModStep
{
	public string Name => "ini";

	public void Apply(ModContext mod)
	{
		foreach (var typos in options.Rules.OfType<KeyTypoRule>())
			typos.Apply(mod, Name, options.Fix);

		options.Layout?.Apply(mod, Name, options.Fix);

		foreach (var rule in options.Rules.Where(r => r is not KeyTypoRule))
			rule.Apply(mod, Name, options.Fix);

		options.Menu?.Apply(mod, Name, options.Fix);
		options.Rename?.Apply(mod, Name, options.Fix);
		options.Skips.Apply(mod, Name, options.Fix);
		options.Simplify?.Apply(mod, Name, options.Fix);
		options.Prune?.Apply(mod, Name, options.Fix);
		options.Indent?.Apply(mod, Name, options.Fix);
	}
}
