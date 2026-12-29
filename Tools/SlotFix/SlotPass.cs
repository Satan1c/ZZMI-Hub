namespace ZZMI_Hub.Tools.SlotFix;

internal readonly record struct SlotPass(Action<SlotPassContext> Run, Func<SlotPassContext, bool>? When = null)
{
	public void RunIfDue(SlotPassContext context)
	{
		if (When is null || When(context))
			Run(context);
	}
}
