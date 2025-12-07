using LibHac.Common.FixedArrays;
using LibHac.Fs;

namespace LibHac.FsSystem;

public struct HierarchicalDuplexInformation
{
	public struct Entry
	{
		public Int64 Offset;

		public Int64 Size;

		public int OrderBlock;
	}

	public Array3<Entry> Info;
}
