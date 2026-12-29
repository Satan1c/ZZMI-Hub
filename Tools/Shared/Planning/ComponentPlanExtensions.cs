using System.Globalization;
using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Data.FixerData.Model;

namespace ZZMI_Hub.Tools.Shared.Planning;

public static class ComponentPlanExtensions
{
	public static Message Status(this ComponentPlan plan)
	{
		var match = plan.Match;
		var made = match.At.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
		if (match.IsLatest)
			return Message.Of(MessageCode.UpToDate, match.Version, made);

		var latest = match.Character.Latest();
		return Message.Of(MessageCode.Outdated, match.Version, made, latest.Index, latest.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
	}
}
