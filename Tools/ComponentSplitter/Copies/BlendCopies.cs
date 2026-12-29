using ZZMI_Hub.Core.Buffers.Conversion;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Core.Buffers.Layouts;
using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Core.Mods.Files;
using ZZMI_Hub.Data.FixerData.Model;
using ZZMI_Hub.Tools.Shared.Buffers;
using ZZMI_Hub.Tools.Shared.Planning;

namespace ZZMI_Hub.Tools.ComponentSplitter.Copies;

internal static class BlendCopies
{
	public static Dictionary<string, string> Create(SplitContext split, PlanTarget target) =>
		split.Skins.ToDictionary(skins => skins.Resource.Name, skins => Create(split, target, skins), StringComparer.OrdinalIgnoreCase);

	private static string Create(SplitContext split, PlanTarget target, ModSkins skins)
	{
		var mod = split.Mod;
		var layout = target.Latest?.Layouts?.Get(BufferRole.Blend) ?? skins.Layout;
		var converted = LayoutConverter.Convert(skins.Data, skins.Layout, layout, target.Bones.Remap());
		var section = target.Name.Equals(split.OldName, StringComparison.OrdinalIgnoreCase) && StaysInPlace(split, skins.Resource, converted.Data)
			? skins.Resource.Section
			: CopyResourceSection(split, target, skins.Resource.Section, converted.Data);
		section.Set("stride", layout.Stride.ToString());

		if (target.Bones.IsIdentity)
			mod.IniEdited(split.Step, ReportSubject.Of(section), MessageCode.BlendCopyUnchanged, target.Name);
		else
			mod.IniEdited(split.Step, ReportSubject.Of(section), MessageCode.BlendCopyBones, target.Name, target.Bones);

		return section.Name;
	}

	private static bool StaysInPlace(SplitContext split, ResourceInfo resource, byte[] data) =>
		split.Mod.Files.Claim(resource.FullPath!, data) switch
		{
			WriteOutcome.Held => OwnCopy.Move(split.Mod, split.Step, split.User, resource, data),
			WriteOutcome.Conflict => OwnCopy.Repoint(split.Mod, split.Step, split.User, resource, data),
			_ => true,
		};

	private static IniSection CopyResourceSection(SplitContext split, PlanTarget target, IniSection source, byte[] data)
	{
		var ini = split.Mod.Ini;

		var name = Naming.Unique(Naming.ForTarget(source.Name, split.OldName, target.Name), n => ini.Find(n) is not null);
		var copy = source.Clone(name);
		var file = Naming.ForTarget(source.Value("filename")!, split.OldName, target.Name);
		if (file == source.Value("filename"))
			file = Path.ChangeExtension(file, null) + target.Name + Path.GetExtension(file);

		file = OwnCopy.FreeFile(split.Mod, file, data);
		split.Mod.Files.Write(split.Mod.Resolve(file), data);
		copy.Set("filename", file);

		ini.InsertAfter(source, copy);
		return copy;
	}
}
