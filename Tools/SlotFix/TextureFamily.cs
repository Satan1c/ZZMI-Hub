using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Tools.Shared.Ini;
using ZZMI_Hub.Tools.SlotFix.Lines;

namespace ZZMI_Hub.Tools.SlotFix;

internal sealed record TextureFamily(string Prefix, string Run)
{
	public static readonly TextureFamily Zzmi = new(@"Resource\ZZMI\", TextureLines.SetTextures);
	public static readonly TextureFamily RabbitFx = new(@"Resource\RabbitFX\", @"CommandList\RabbitFX\SetTextures");
	public static readonly TextureFamily[] All = [Zzmi, RabbitFx];

	public static TextureFamily Of(IniSection part) =>
		(RabbitFx.Lines(part).Any() || RabbitFx.HasRun(part)) && !Zzmi.Lines(part).Any() ? RabbitFx : Zzmi;

	public static TextureFamily Reached(ModContext mod, IniSection part) =>
		All.FirstOrDefault(f => part.Walk().Any(e => f.Reaches(mod, part, e.Entry))) ?? Of(part);

	public bool Reaches(ModContext mod, IniSection part, IniEntry entry) =>
		IsRun(entry) || PartDrawSite.Reached(mod, entry, [part]).Any(HasRun);

	public string SlotKey(string slot) => Prefix + slot;

	public string? SlotOf(string key) =>
		key.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase) ? SlotTexture.SlotOf(key[Prefix.Length..]) : null;

	public bool Writes(string key) => key.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase);

	public IEnumerable<IniEntry> Lines(IniSection part) => part.Walk().Select(e => e.Entry).Where(e => SlotOf(e.Key) is not null);

	public bool HasRun(IniSection part) => part.Walk().Any(e => IsRun(e.Entry));

	public bool IsRun(IniEntry entry) => entry.Is("run") && entry.ValueCode.Trim().Equals(Run, StringComparison.OrdinalIgnoreCase);

	public bool Sets(ModContext mod, IniSection part)
	{
		var scope = PartDrawSite.Scope(mod, part);

		return scope.Any(s => Lines(s).Any()) && scope.Any(HasRun);
	}
}
