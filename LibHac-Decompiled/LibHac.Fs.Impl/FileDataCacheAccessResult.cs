using LibHac.Common.FixedArrays;

namespace LibHac.Fs.Impl;

internal struct FileDataCacheAccessResult
{
	private const int MaxRegionCount = 8;

	private int _regionCount;

	private Array8<FileRegion> _regions;

	private bool _isFileDataCacheUsed;

	private bool _exceededMaxRegionCount;

	public bool IsFileDataCacheUsed()
	{
		return _isFileDataCacheUsed;
	}

	public bool SetFileDataCacheUsed(bool useFileDataCache)
	{
		return _isFileDataCacheUsed = useFileDataCache;
	}

	public int GetCacheFetchedRegionCount()
	{
		return _regionCount;
	}

	public bool ExceededMaxCacheFetchedRegionCount()
	{
		return _exceededMaxRegionCount;
	}

	public FileRegion GetCacheFetchedRegion(int index)
	{
		return _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array8<FileRegion>, FileRegion>(ref _regions, 8)[index];
	}

	public void AddCacheFetchedRegion(FileRegion region)
	{
		_isFileDataCacheUsed = true;
		if (region.Size != 0L)
		{
			if (_regionCount >= 8)
			{
				_003CPrivateImplementationDetails_003E.InlineArrayElementRef<Array8<FileRegion>, FileRegion>(ref _regions, 7) = region;
				_exceededMaxRegionCount = true;
			}
			else
			{
				_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array8<FileRegion>, FileRegion>(ref _regions, 8)[_regionCount] = region;
				_regionCount++;
			}
		}
	}
}
