using ZZMI_Hub.Core.Mods.Pipeline;

namespace ZZMI_Hub.Tools.IniRewriter;

internal sealed class FormatStage(IModStep step, bool followUp = false) : IModStep
{
	public string Name => step.Name;

	public void Apply(ModContext mod)
	{
		var last = mod.Feature(_ => new LastFormat());

		if (followUp && last.Lines is { } lines && mod.Ini.ToLines().SequenceEqual(lines))
			return;

		step.Apply(mod);

		if (!followUp)
			last.Lines = mod.Ini.ToLines();
	}

	private sealed class LastFormat
	{
		public List<string>? Lines { get; set; }
	}
}
