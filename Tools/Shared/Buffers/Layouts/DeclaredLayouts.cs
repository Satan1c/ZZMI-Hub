using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Analysis;
using ZZMI_Hub.Core.Mods.Pipeline;

namespace ZZMI_Hub.Tools.Shared.Buffers.Layouts;

public static class DeclaredLayouts
{
	public static void Remove(ModContext mod, string step, IReadOnlyList<LayoutDeclaration> declarations) =>
		Remove(mod, step, declarations, MessageCode.DeclarationNowGameLayout);

	public static void Remove(ModContext mod, string step, IReadOnlyList<LayoutDeclaration> declarations, MessageCode reason)
	{
		foreach (var declaration in declarations)
		{
			declaration.Entry.Container.Remove(declaration.Entry.Entry);
			mod.IniEdited(step, ReportSubject.Of(declaration.Entry.Section, declaration.Entry.Entry), reason, declaration.Entry.Entry.Key);
		}
	}
}
