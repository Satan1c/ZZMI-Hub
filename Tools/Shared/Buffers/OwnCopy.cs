using ZZMI_Hub.Core.Ini;
using ZZMI_Hub.Core.Ini.Queries;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Tools.Shared.Planning;

namespace ZZMI_Hub.Tools.Shared.Buffers;

public static class OwnCopy
{
	public static IniSection? Make(ModContext mod, string step, BufferUser user, ResourceInfo resource, byte[] data) =>
		Repoint(mod, step, user, resource, data) ? resource.Section : Rebind(mod, step, user, resource, data);

	public static bool CanMake(ModContext mod, BufferUser user, ResourceInfo resource) =>
		CanRepoint(mod, user, resource) || CanRebind(mod, user, resource, user.BindingsOf(resource.Section));

	public static bool Repoint(ModContext mod, string step, BufferUser user, ResourceInfo resource, byte[] data)
	{
		if (!CanRepoint(mod, user, resource))
			return false;

		WriteCopy(mod, mod, step, resource.Section, FileFor(mod, resource.FileName!, user.Name, data), data);
		return true;
	}

	public static bool Move(ModContext mod, string step, BufferUser? user, ResourceInfo resource, byte[] data)
	{
		if (HolderOf(mod, resource) is not { } holder)
			return false;

		WriteCopy(mod, holder, step, resource.Section, FileFor(holder, resource.FileName!, user?.Name ?? "", data), data);
		return true;
	}

	public static bool CanMove(ModContext mod, ResourceInfo resource) => HolderOf(mod, resource) is not null;

	private static ModContext? HolderOf(ModContext mod, ResourceInfo resource) =>
		mod.NamespaceGroup.FirstOrDefault(member => member.IsWritten && member.Ini.Sections.Contains(resource.Section));

	private static void WriteCopy(ModContext mod, ModContext holder, string step, IniSection section, string file, byte[] data)
	{
		var shared = holder.Resolve(section.Value("filename")!);
		var copy = holder.Resolve(file);

		mod.Files.WriteCopy(copy, shared, data);
		section.Set("filename", file);
		mod.SectionEdited(section, step, ReportSubject.Of(section), MessageCode.BufferCopied, Path.GetFileName(shared), Path.GetFileName(copy));
	}

	private static string FileFor(ModContext mod, string file, string owner, byte[] data) =>
		FreeFile(mod, file.Insert(file.Length - Path.GetExtension(file).Length, owner), data);

	public static string FreeFile(ModContext mod, string file, byte[] data)
	{
		var extension = Path.GetExtension(file);
		var stem = file[..^extension.Length];

		return Naming.Unique(stem, candidate => !mod.Files.CanHold(mod.Resolve(candidate + extension), data)) + extension;
	}

	private static bool CanRepoint(ModContext mod, BufferUser user, ResourceInfo resource) =>
		mod.Ini.Sections.Contains(resource.Section) && user.OtherBindingsOf(mod, resource.Section).Count == 0;

	private static IniSection? Rebind(ModContext mod, string step, BufferUser user, ResourceInfo resource, byte[] data)
	{
		var bindings = user.BindingsOf(resource.Section);
		if (!CanRebind(mod, user, resource, bindings))
			return null;

		var copy = resource.Section.Clone(Naming.Unique(resource.Name + user.Name, name => mod.ResolveSection(name) is not null));
		mod.Ini.InsertAfter(resource.Section, copy);
		foreach (var entry in bindings.Select(b => b.Entry.Entry))
			entry.Value = entry.Value!.Replace(resource.Name, copy.Name, StringComparison.OrdinalIgnoreCase);

		WriteCopy(mod, mod, step, copy, FileFor(mod, resource.FileName!, user.Name, data), data);
		return copy;
	}

	private static bool CanRebind(ModContext mod, BufferUser user, ResourceInfo resource, List<ResourceBinding> bindings)
	{
		if (bindings.Count == 0 || !mod.Ini.Sections.Contains(resource.Section))
			return false;

		var others = user.OtherBindingsOf(mod, resource.Section).Select(b => b.Entry.Entry).ToHashSet();

		return bindings.All(b =>
			mod.Ini.Sections.Contains(b.Entry.Section)
			&& !others.Contains(b.Entry.Entry)
			&& b.ResourceName.Equals(resource.Name, StringComparison.OrdinalIgnoreCase));
	}
}
