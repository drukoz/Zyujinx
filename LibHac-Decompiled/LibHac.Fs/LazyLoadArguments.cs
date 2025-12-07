using LibHac.Common.FixedArrays;

namespace LibHac.Fs;

public struct LazyLoadArguments
{
	public int GuideIndex;

	public Array60<byte> Reserved;
}
