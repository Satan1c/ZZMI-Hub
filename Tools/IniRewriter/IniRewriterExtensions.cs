using ZZMI_Hub.Core.Mods.Pipeline;

namespace ZZMI_Hub.Tools.IniRewriter;

public static class IniRewriterExtensions
{
	public static IEnumerable<ModContext> Rewrite(this IEnumerable<ModContext> mods, RewriteOptions? options = null) =>
		mods.Then(new IniRewriteStep(options ?? new RewriteOptions()));

	public static IEnumerable<ModContext> Lint(this IEnumerable<ModContext> mods) =>
		mods.Rewrite(new RewriteOptions { Fix = false });
}
