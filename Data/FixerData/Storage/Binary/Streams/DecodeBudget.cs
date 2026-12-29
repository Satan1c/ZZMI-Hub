namespace ZZMI_Hub.Data.FixerData.Storage.Binary.Streams;

internal sealed class DecodeBudget
{
	internal const string ExpandedMessage = "The fixer data expands to more than any fixer data should.";

	private long _spent;

	public long Spent => _spent;

	public void Spend(long elements)
	{
		_spent += elements;
		if (_spent > FixerDataLimits.MaxElements)
			throw ByteCursor.Corrupt(ExpandedMessage);
	}
}
