using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.Json;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Host.Api;
using ZZMI_Hub.Host.Api.Contracts;

namespace ZZMI_Hub.Native;

public static unsafe class Exports
{
	[UnmanagedCallersOnly(EntryPoint = "zzmi_version")]
	public static byte* Version() => Reply(() =>
		typeof(Exports).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion.Split('+')[0]);

	[UnmanagedCallersOnly(EntryPoint = "zzmi_tools")]
	public static byte* Tools() => Reply(HubApi.ToolsJson);

	[UnmanagedCallersOnly(EntryPoint = "zzmi_run")]
	public static byte* Run(byte* request) => Reply(() => HubApi.RunJson(Utf8.Read(request)));

	[UnmanagedCallersOnly(EntryPoint = "zzmi_analyze")]
	public static byte* Analyze(byte* request) => Reply(() => HubApi.AnalyzeJson(Utf8.Read(request)));

	[UnmanagedCallersOnly(EntryPoint = "zzmi_mods")]
	public static byte* Mods(byte* request) => Reply(() => HubApi.ModsJson(Utf8.Read(request)));

	[UnmanagedCallersOnly(EntryPoint = "zzmi_free")]
	public static void Free(byte* reply) => NativeMemory.Free(reply);

	internal static byte* Reply(Func<string> produce)
	{
		string text;
		try
		{
			text = produce();
		}
		catch (Exception exception)
		{
			var error = ApiMessage.From(Message.Of(MessageCode.SystemError, exception.Message));
			text = $"{{\"error\":{JsonSerializer.Serialize(error, ApiJson.Default.ApiMessage)}}}";
		}

		return Utf8.Allocate(text);
	}
}
