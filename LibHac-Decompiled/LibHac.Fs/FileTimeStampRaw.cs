using LibHac.Common.FixedArrays;

namespace LibHac.Fs;

public struct FileTimeStampRaw
{
	public long Created;

	public long Accessed;

	public long Modified;

	public bool IsLocalTime;

	public Array7<byte> Reserved;
}
