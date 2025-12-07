namespace LibHac.FsSystem.Impl;

public interface IBlockCacheManagerRange
{
	long Offset { get; }

	long GetEndOffset();
}
