using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Tools.Shared.Ini.Unused;
using ZZMI_Hub.Tools.SlotFix.Glow;
using ZZMI_Hub.Tools.SlotFix.Skin;
using ZZMI_Hub.Tools.SlotFix.Swaps;
using ZZMI_Hub.Tools.SlotFix.Textures;

namespace ZZMI_Hub.Tools.SlotFix;

internal sealed class SlotRun
{
	private readonly string _step;

	public SlotRun(ModContext mod, string step, IReadOnlySet<IniSection> known, SlotFixOptions options)
	{
		(Mod, _step, Known, Options) = (mod, step, known, options);

		Files = new TextureFiles(mod);
		Samples = new Samples(Files);
		Contents = new Contents(Files);
		Blacks = new BlackTextures(Files, Samples);
		Swaps = new TextureSwaps(mod.Ini);
	}

	public ModContext Mod { get; }

	public string Step => _step;

	public IniDocument Ini => Mod.Ini;

	public SlotFixOptions Options { get; }

	public bool SetUp { get; init; }

	public bool ChecksFiles => Options.Force || !SetUp;

	public HashSet<string> Settled { get; } = new(StringComparer.OrdinalIgnoreCase);

	public bool MayRead(string resource) => Options.Force || (!SetUp && !Settled.Contains(resource));

	public IReadOnlySet<IniSection> Known { get; }

	public TextureLedger Textures { get; } = new();

	public CheckedParts Checked { get; } = new();

	public TextureFiles Files { get; }

	public Samples Samples { get; }

	public Contents Contents { get; }

	public BlackTextures Blacks { get; }

	public TextureSwaps Swaps { get; }

	public void Edited(IniSection section, MessageCode code, params object?[] args) =>
		Mod.SectionEdited(section, _step, ReportSubject.Of(section), code, args);

	public void Edited(ReportSubject about, MessageCode code, params object?[] args) => Mod.IniEdited(_step, about, code, args);

	public void Warning(IniSection section, MessageCode code, params object?[] args) =>
		Mod.Report.Warning(_step, ReportSubject.Of(section), code, args);

	public void Warning(ReportSubject about, MessageCode code, params object?[] args) =>
		Mod.Report.Warning(_step, about, code, args);

	public void Info(ReportSubject about, MessageCode code, params object?[] args) => Mod.Report.Info(_step, about, code, args);

	public void Info(MessageCode code) => Mod.Report.Info(_step, null, code);

	public void Remove(IniSection section) => SectionRemoval.Remove(Ini, section);
}
