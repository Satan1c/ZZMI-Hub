using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace ZZMI_Hub.Tests.Cli.Native;

internal static class NativeLibrary
{
	private static readonly Dictionary<string, MethodInfo> Exports = Assembly.Load("zzmi_hub").GetExportedTypes()
		.SelectMany(type => type.GetMethods())
		.Where(method => method.IsDefined(typeof(UnmanagedCallersOnlyAttribute)))
		.ToDictionary(method => method.GetCustomAttribute<UnmanagedCallersOnlyAttribute>()!.EntryPoint!);

	private delegate nint Answer();

	private delegate nint AnswerTo(nint request);

	private delegate void Release(nint reply);

	public static string Call(string name) => Take(Export<Answer>(name)());

	public static JsonNode Call(string name, object request) => CallWithText(name, JsonSerializer.Serialize(request));

	public static JsonNode CallWithText(string name, string? request)
	{
		var text = Marshal.StringToCoTaskMemUTF8(request);

		try
		{
			return JsonNode.Parse(Take(Export<AnswerTo>(name)(text)))!;
		}
		finally
		{
			Marshal.FreeCoTaskMem(text);
		}
	}

	private static string Take(nint reply)
	{
		try
		{
			return Marshal.PtrToStringUTF8(reply)!;
		}
		finally
		{
			Export<Release>("zzmi_free")(reply);
		}
	}

	private static TFunction Export<TFunction>(string name) where TFunction : Delegate =>
		Marshal.GetDelegateForFunctionPointer<TFunction>(Exports[name].MethodHandle.GetFunctionPointer());
}
