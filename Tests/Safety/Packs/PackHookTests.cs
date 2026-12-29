using ZZMI_Hub.Core.Packs;
using ZZMI_Hub.Tests.App;

namespace ZZMI_Hub.Tests.Safety.Packs;

[CollectionDefinition(DisableParallelization = true)]
[Collection(typeof(PackHookTests))]
[Trait("Area", "Safety")]
public sealed class PackHookTests : IDisposable
{
	private const string GlobalConfig = "GIT_CONFIG_GLOBAL";

	private readonly TempFolder _folder = new();
	private readonly InstalledPack _pack = new();
	private readonly string? _previous = Environment.GetEnvironmentVariable(GlobalConfig);

	public PackHookTests()
	{
		var config = Path.Combine(_folder.Path, "gitconfig");
		File.WriteAllText(config, "[core]\n\thooksPath = .githooks\n");
		Environment.SetEnvironmentVariable(GlobalConfig, config);
	}

	public void Dispose()
	{
		Environment.SetEnvironmentVariable(GlobalConfig, _previous);
		_pack.Dispose();
		_folder.Dispose();
	}

	[Fact]
	public void A_pack_cannot_run_a_hook_that_it_brings_along()
	{
		var trace = Path.Combine(_folder.Path, "hook-ran");
		_pack.Source.Script(".githooks/post-checkout", $"#!/bin/sh\n: > '{trace}'\n");
		_pack.Publish("New");

		Assert.Equal(UpdateState.Updated, _pack.Update().State);

		Assert.False(File.Exists(trace));
	}
}
