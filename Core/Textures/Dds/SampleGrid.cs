namespace ZZMI_Hub.Core.Textures.Dds;

internal readonly record struct SampleGrid(int Step, int Width, int Height)
{
	private const int BytesPerPixel = 4;

	public static SampleGrid? Of(DdsHeader header, int maxSize)
	{
		var step = (Math.Max(header.Width, header.Height) + (long)maxSize - 1) / maxSize;
		var width = (header.Width + step - 1) / step;
		var height = (header.Height + step - 1) / step;

		return width * height > Limits.MaxSampledBytes / BytesPerPixel ? null : new SampleGrid((int)step, (int)width, (int)height);
	}
}
