using System.Reflection;

namespace ZZMI_Hub.Tests.App;

internal sealed record RunOutcome(int ExitCode, string Output, string Errors);

internal static class HubProgram
{
	private static readonly MethodInfo Main = Assembly.Load("ZZMI-Hub").EntryPoint!;

	private static readonly MethodInfo Guarded = Main.Module.GetType("ZZMI_Hub.Cli.CommandLine")!.GetMethod("Guarded")!;

	public static RunOutcome Run(params string[] arguments) => Call(Main, arguments);

	public static RunOutcome RunFailing(Exception failure) => Call(Guarded, new Func<int>(() => throw failure));

	private static RunOutcome Call(MethodInfo method, object argument) =>
		ConsoleCapture.Of(() => (int)method.Invoke(null, BindingFlags.DoNotWrapExceptions, null, [argument], null)!);
}
