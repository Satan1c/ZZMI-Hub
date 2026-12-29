using System.Diagnostics.CodeAnalysis;
using System.Linq.Expressions;
using System.Reflection;
using ZZMI_Hub.Core.Lsp.Editors;
using ZZMI_Hub.Core.Lsp.Xxmi;
using ZZMI_Hub.Core.Messages;

namespace ZZMI_Hub.Tests.Lsp.Support;

internal delegate ProgramAnswer ProgramRunner(string program, IReadOnlyList<string> arguments, byte[] input);

internal static class LspInternals
{
	private const BindingFlags Any = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
	private static readonly TimeSpan Patience = TimeSpan.FromMinutes(2);
	private static readonly Assembly Lsp = typeof(Installer).Assembly;

	public static Installer Installer(HttpClient client, XxmiHost host) =>
		(Installer)Activator.CreateInstance(typeof(Installer), Any, null, [client, null, host], null)!;

	public static void RunProgramsWith(XxmiHost host, ProgramRunner runner)
	{
		Set(host, "Run", Adapted(Type("Runtime.ProcessRun"), runner));
		Set(host, "Talk", Adapted(Type("Runtime.ProcessTalk"), runner));
	}

	public static void WaitPatiently(XxmiHost host)
	{
		foreach (var property in new[] { "Run", "Talk" })
			Set(host, property, Patient((Delegate)Get(host, property)));
	}

	public static void FindProgramsWith(XxmiHost host, Func<string, string?> onPath, Func<string, string?> registered)
	{
		var programs = (RegisteredPrograms)DispatchProxy.Create(Type("Runtime.IRegisteredPrograms"), typeof(RegisteredPrograms));
		programs.PathOf = registered;

		Set(host, "FindExecutable", onPath);
		Set(host, "Registered", programs);
	}

	public static void PlaceIn(XxmiHost host, string systemRoot, string settingsFile, Func<string, string?> variable)
	{
		Set(host, "SystemRoot", systemRoot);
		Set(host, "Settings", new Core.Settings.SettingsStore(settingsFile));
		Set(host, "Variable", variable);
	}

	public static void ReplacePathSetup(XxmiHost host, Func<XxmiHost, Message?> ensure) => Set(host, "EnsureOnPath", ensure);

	public static IReadOnlyList<IEditorSetup> Editors(XxmiHost host, HttpClient client, SyntaxFiles files)
	{
		var pins = Pins(files);
		var highlighting = Create("Highlighting.XxmiHighlighting", client, files.VsCode.Sha256);
		var download = highlighting.GetType().GetMethod("Download")!
			.CreateDelegate<Func<string, CancellationToken, Task<string>>>(highlighting);

		IEditorSetup VsCode(string id, string name, string command) =>
			(IEditorSetup)Create("Editors.VsCode.VsCodeSetup", host, id, name, command, download);

		return
		[
			VsCode("vscode", "Visual Studio Code", "code"),
			VsCode("vscode-insiders", "Visual Studio Code Insiders", "code-insiders"),
			VsCode("vscodium", "VSCodium", "codium"),
			(IEditorSetup)Create("Editors.ManifestEditorSetup", host, client, "neovim", "Neovim", "nvim", null),
			(IEditorSetup)Create("Editors.Kate.KateSetup", host, client, pins),
			(IEditorSetup)Create("Editors.Sublime.SublimeSetup", host, client, pins),
			(IEditorSetup)Create("Editors.NotepadPlus.NotepadPlusSetup", host, client, pins),
		];
	}

	private static object Pins(SyntaxFiles files) => Create(
		"Highlighting.SyntaxPins", SyntaxFiles.Version,
		Pinned(files.Kate), Entries(files.KateEntries), Pinned(files.Sublime), Entries(files.SublimeEntries),
		Pinned(files.NotepadLight), Pinned(files.NotepadDark));

	private static object Pinned(SyntaxFile file) => Create("Highlighting.PinnedFile", file.Name, file.Url, file.Sha256);

	private static Array Entries(IReadOnlyList<SyntaxFile> files)
	{
		var entries = Array.CreateInstance(Type("Highlighting.PinnedEntry"), files.Count);
		for (var i = 0; i < files.Count; i++)
			entries.SetValue(Create("Highlighting.PinnedEntry", files[i].Name, files[i].Sha256), i);

		return entries;
	}

	private static Delegate Adapted(Type type, ProgramRunner runner)
	{
		var invoke = type.GetMethod("Invoke")!;
		var parameters = invoke.GetParameters().Select(parameter => Expression.Parameter(parameter.ParameterType)).ToArray();
		var input = (Expression?)parameters.FirstOrDefault(parameter => parameter.Type == typeof(byte[])) ?? Expression.Constant(Array.Empty<byte>());

		var answer = Expression.Invoke(Expression.Constant(runner), parameters[0], parameters[1], input);
		var result = typeof(LspInternals).GetMethod(nameof(Finished), BindingFlags.Static | BindingFlags.NonPublic)!
			.MakeGenericMethod(invoke.ReturnType.GetGenericArguments());

		return Expression.Lambda(type, Expression.Call(result, answer), parameters).Compile();
	}

	private static Delegate Patient(Delegate run)
	{
		var parameters = run.GetType().GetMethod("Invoke")!.GetParameters().Select(parameter => Expression.Parameter(parameter.ParameterType)).ToArray();
		var arguments = parameters.Select(parameter => parameter.Type == typeof(TimeSpan) ? (Expression)Expression.Constant(Patience) : parameter);

		return Expression.Lambda(run.GetType(), Expression.Invoke(Expression.Constant(run), arguments), parameters).Compile();
	}

	private static Task<TResult> Finished<TResult>(ProgramAnswer answer) =>
		Task.FromResult((TResult)Activator.CreateInstance(typeof(TResult), answer.ExitCode, answer.Output, answer.Error, null)!);

	private static object Get(XxmiHost host, string property) => typeof(XxmiHost).GetProperty(property, Any)!.GetValue(host)!;

	private static void Set(XxmiHost host, string property, object value) =>
		typeof(XxmiHost).GetProperty(property, Any)!.SetValue(host, value);

	private static object Create(string type, params object?[] arguments) =>
		Activator.CreateInstance(Type(type), Any, null, arguments, null)!;

	private static Type Type(string name) => Lsp.GetType("ZZMI_Hub.Core.Lsp." + name, throwOnError: true)!;

	[SuppressMessage("Performance", "CA1852", Justification = "DispatchProxy derives from it.")]
	internal class RegisteredPrograms : DispatchProxy
	{
		public Func<string, string?> PathOf { get; set; } = _ => null;

		protected override object? Invoke(MethodInfo? targetMethod, object?[]? args) => PathOf((string)args![0]!);
	}
}
