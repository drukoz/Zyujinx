using LibHac.Mem;

namespace LibHac.FsSystem.Impl;

public interface IBlockCacheManagerEntry<TRange> where TRange : struct, IBlockCacheManagerRange
{
	TRange Range { get; }

	bool IsValid { get; set; }

	bool IsWriteBack { get; set; }

	bool IsCached { get; set; }

	bool IsFlushing { set; }

	ulong Handle { get; set; }

	Buffer Buffer { get; set; }

	short Age { get; set; }

	void Invalidate();

	bool IsAllocated();
}
