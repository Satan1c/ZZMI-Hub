using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using ZZMI_Hub.Core.Buffers.Layouts;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Core.Mods.Tools;
using ZZMI_Hub.Core.Mods.Workspace;
using ZZMI_Hub.Data.FixerData.Lookup;
using ZZMI_Hub.Host.Api.Contracts;
using ZZMI_Hub.Tools.Shared.Buffers.Layouts;

namespace ZZMI_Hub.Host.Api;

public static class HubApi
{
	public static ApiCatalog Tools() => ApiCatalog.From(ToolCatalog.Load());

	public static ApiRunReport Run(ApiRunRequest request)
	{
		var chain = ToolCatalog.Load().Registry.Chain(request.Tools);
		if (chain.Unknown.Count > 0)
			return ApiRunReport.Failed(Message.Of(MessageCode.UnknownTools, string.Join(", ", chain.Unknown)));
		if (chain.Tools.Count == 0)
			return ApiRunReport.Failed(Message.Of(MessageCode.NoTools));

		var settings = new ToolSettings();
		foreach (var (name, value) in request.Settings)
			settings.Set(name, value);

		return ApiRunReport.From(ToolRunner.Run(new RunRequest
		{
			Path = request.Path,
			Tools = chain.Tools,
			Settings = settings.WithDefaults(chain.Defaults),
			DryRun = request.DryRun,
			Backup = request.Backup,
			RefreshBackups = request.RefreshBackups,
			IncludeDisabled = request.IncludeDisabled,
			Mods = request.Mods,
			DataPath = request.DataPath,
		}));
	}

	public static ApiAnalysisReport Analyze(ApiAnalyzeRequest request) => AnalysisBuilder.Build(request);

	public static ApiModList Mods(ApiModsRequest request) => ModListing.Of(request);

	public static ApiLayoutSuggestion? SuggestLayouts(ApiLayoutRequest request)
	{
		if (request.Kind == BufferKind.Any || !File.Exists(request.Path))
			return null;

		FixerIndex index;
		try
		{
			index = FixerDataSource.Load(request.DataPath).Index;
		}
		catch (MessageException exception)
		{
			return ApiLayoutSuggestion.Failed(exception.Payload);
		}

		var role = request.Kind switch
		{
			BufferKind.Position => BufferRole.Position,
			BufferKind.Texcoord => BufferRole.Texcoord,
			_ => BufferRole.Blend,
		};
		var mod = ModWorkspace.Open(request.Path).Mods.Single();
		if (mod.Skipped)
			return ApiLayoutSuggestion.Failed(mod.Report.Entries.First(entry => entry.Level == ReportLevel.Error).Message);

		return LayoutSuggestions.For(mod, index, request.Resource, role) is { } layouts
			? new ApiLayoutSuggestion(layouts.From.Describe(), layouts.To.Describe(), ApiMessage.From(layouts.Reason))
			: null;
	}

	public static string ToolsJson() => JsonSerializer.Serialize(Tools(), ApiJson.Default.ApiCatalog);

	public static string RunJson(string requestJson) =>
		Respond(requestJson, ApiJson.Default.ApiRunRequest, Run, error => ApiRunReport.Failed(error), ApiJson.Default.ApiRunReport);

	public static string AnalyzeJson(string requestJson) =>
		Respond(requestJson, ApiJson.Default.ApiAnalyzeRequest, Analyze, ApiAnalysisReport.Failed, ApiJson.Default.ApiAnalysisReport);

	public static string ModsJson(string requestJson) =>
		Respond(requestJson, ApiJson.Default.ApiModsRequest, Mods, ApiModList.Failed, ApiJson.Default.ApiModList);

	private static string Respond<TRequest, TReport>(
		string json, JsonTypeInfo<TRequest> requestType, Func<TRequest, TReport> handle, Func<Message, TReport> fail, JsonTypeInfo<TReport> reportType)
	{
		TReport report;
		try
		{
			report = JsonSerializer.Deserialize(json, requestType) is { } request ? handle(request) : fail(Message.Of(MessageCode.RequestEmpty));
		}
		catch (JsonException exception)
		{
			report = fail(Message.Of(MessageCode.RequestNotJson, exception.Message));
		}

		return JsonSerializer.Serialize(report, reportType);
	}
}
