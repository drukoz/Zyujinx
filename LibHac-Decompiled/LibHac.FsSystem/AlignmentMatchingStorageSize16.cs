using System.Runtime.InteropServices;

namespace LibHac.FsSystem;

[StructLayout(0, Size = 1)]
public struct AlignmentMatchingStorageSize16 : IAlignmentMatchingStorageSize
{
	public static uint Alignment => 16u;
}
