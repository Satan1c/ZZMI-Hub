using ZZMI_Hub.Core.Messages;
using ZZMI_Hub.Core.Mods.Tools;
using ZZMI_Hub.Data.FixerData.Lookup;

namespace ZZMI_Hub.Tools.Shared.Identification;

public static class OptionalFixerData
{
	public static FixerIndex? Of(ToolServices services)
	{
		try
		{
			return services.Require<FixerIndex>();
		}
		catch (InvalidOperationException)
		{
			return null;
		}
		catch (MessageException exception) when (exception.Payload.Code == MessageCode.NoFixerData)
		{
			return null;
		}
	}
}
