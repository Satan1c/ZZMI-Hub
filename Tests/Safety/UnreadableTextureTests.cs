using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Pipeline;
using ZZMI_Hub.Tests.App;
using ZZMI_Hub.Tests.Cases;
using ZZMI_Hub.Tests.Gui.Support;

namespace ZZMI_Hub.Tests.Safety;

[Trait("Area", "Safety")]
public sealed class UnreadableTextureTests
{
	[Theory]
	[InlineData("slotfix")]
	[InlineData("lint")]
	public void A_texture_that_cannot_be_read_is_reported_once(string tool)
	{
		using var mod = ModCase.Load("SlotFix/a-light-map-and-material-map-with-one-hash").Install();

		using var locked = new LockedFile(mod.PathOf("One.dds"));
		var run = mod.Run([tool]);

		var reported = Assert.Single(RunReport.Read(run.Output), message => message.Code == MessageCode.CouldNotRead);
		Assert.Equal(ReportLevel.Warning, reported.Level);
		Assert.Contains("One.dds", reported.Entry);
	}
}
