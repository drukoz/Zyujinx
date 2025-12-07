namespace LibHac.Fat;

public struct FatReport
{
	public ushort FileCurrentOpenCount;

	public ushort FilePeakOpenCount;

	public ushort DirectoryCurrentOpenCount;

	public ushort DirectoryPeakOpenCount;
}
