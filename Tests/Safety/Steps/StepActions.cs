using System.Text;
using ZZMI_Hub.Core.Ini.Syntax;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;

namespace ZZMI_Hub.Tests.Safety.Steps;

internal static class StepActions
{
	public const string EditMark = "; edited";

	public static void Edit(ModContext mod)
	{
		mod.Ini.Preamble.Add(new IniComment(EditMark[1..]));
		ReportEdit(mod);
	}

	public static void Fail(ModContext mod) => throw new InvalidDataException("bad data");

	public static void ReadPeerSection(ModContext mod) => mod.ResolveSection("CommandListShared");

	public static void EditPeerSection(ModContext mod)
	{
		var peer = mod.NamespaceGroup.First(other => other != mod);

		mod.SectionEdited(peer.Ini.Sections[0], "step", null, MessageCode.NoTools);
	}

	public static void RemoveSections(ModContext mod)
	{
		mod.Ini.Sections.Clear();
		ReportEdit(mod);
	}

	public static void ChangeNamespace(ModContext mod)
	{
		mod.Ini.Preamble.OfType<IniEntry>().Single(entry => entry.Is("namespace")).Value = "Moved";
		ReportEdit(mod);
	}

	public static Action<ModContext> Write(string path, string text) => mod => mod.Files.Write(path, Encoding.UTF8.GetBytes(text));

	public static Action<ModContext> Read(string path) => mod => mod.Files.Read(path);

	public static Action<ModContext> Append(string path) => mod => mod.Files.Write(path, [.. mod.Files.Read(path), (byte)'+']);

	private static void ReportEdit(ModContext mod) => mod.IniEdited("step", null, MessageCode.NoTools);
}
