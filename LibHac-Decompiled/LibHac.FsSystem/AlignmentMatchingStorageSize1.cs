using System.Runtime.InteropServices;

namespace LibHac.FsSystem;

[StructLayout(0, Size = 1)]
public struct AlignmentMatchingStorageSize1 : IAlignmentMatchingStorageSize
{
	public static uint Alignment => 1u;
}
