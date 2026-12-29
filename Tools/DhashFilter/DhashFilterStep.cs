using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Core.Mods.Tools;
using ZZMI_Hub.Data.FixerData.Lookup;
using ZZMI_Hub.Tools.DhashFilter.Filters;
using ZZMI_Hub.Tools.DhashFilter.Textures;
using ZZMI_Hub.Tools.Shared.Ini;

namespace ZZMI_Hub.Tools.DhashFilter;

public sealed class DhashFilterStep(FixerIndex? index) : IModStep
{
	private readonly bool _hasDhashes = index is not null && index.Database.Characters
		.SelectMany(character => character.Textures.Values)
		.Any(textures => textures.Values.Any(texture => texture.Dhash is not null));

	public string Name => ToolIds.Dhash;

	public bool NeedsOtherMods => true;

	public void Apply(ModContext mod)
	{
		if (ZzmiSlotFix.IsItself(mod.Ini) || !ConcernsTextures(mod.Ini))
			return;

		if (index is null || !_hasDhashes)
		{
			mod.Report.Warning(Name, null, index is null ? MessageCode.FiltersNeedData : MessageCode.FiltersNeedDhashes);
			return;
		}

		if (mod.Workspace.IsSingleIni)
			mod.Report.Warning(Name, null, MessageCode.FiltersNeedFolder);

		var plan = ConversionPlan.Of(mod, index);
		new Conversion(mod, Name).Apply(plan);
		ReportLeft(mod, plan);
	}

	private static bool ConcernsTextures(IniDocument ini) => ini.Sections
		.Where(section => section.Kind.IsCommandList())
		.SelectMany(section => section.Walk())
		.Any(line => TextureKeys.IsTextureLine(line.Entry) || TextureKeys.IsPostSlotLine(line.Entry) || TextureFilters.IsLine(line.Entry));

	private void ReportLeft(ModContext mod, ConversionPlan plan)
	{
		var left = plan.Lines.Where(l => l.Answer.Reason is not null && mod.OwnerOf(l.Line.Section) == mod).ToLookup(l => l.Answer.Reason!.Value, l => l.Line);

		foreach (var lines in left)
		{
			var reason = Message.Of(lines.Key);
			mod.Report.Add(ReportLevel.Info, Name, Message.Of(MessageCode.TextureLinesLeft, lines.Count()).Because(reason));

			foreach (var line in lines)
				mod.Report.Add(ReportLevel.Detail, Name, Message.Of(MessageCode.TextureLineLeft, line.Entry.Key).Because(reason), ReportSubject.Of(line.Section, line.Entry));
		}
	}
}
