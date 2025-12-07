using System;
using LibHac.Util;

namespace LibHac.FsSrv.Impl;

public class ChunkSizeCalculator : global::System.IDisposable
{
	private ulong _divisionAlignment;

	private long _chunkSize;

	private int _divisionCount;

	private int _longChunkCount;

	public ChunkSizeCalculator(long totalSize, ulong divisionAlignment, int divisionCount)
	{
		_divisionAlignment = divisionAlignment;
		_divisionCount = divisionCount;
		_chunkSize = Alignment.AlignDown<long>(totalSize / _divisionCount, _divisionAlignment);
		ulong num = (ulong)Alignment.AlignUp<long>(totalSize - _divisionCount * _chunkSize, _divisionAlignment);
		_longChunkCount = (int)(num / _divisionAlignment);
	}

	public void Dispose()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public int GetDivisionCount()
	{
		return _divisionCount;
	}

	public void GetOffsetAndSize(out long outOffset, out long outSize, int chunkId)
	{
		int num = _divisionCount - _longChunkCount;
		if (chunkId < num)
		{
			outSize = _chunkSize;
			outOffset = _chunkSize * chunkId;
		}
		else
		{
			outSize = (long)_divisionAlignment + _chunkSize;
			outOffset = (chunkId - num) * outSize + num * _chunkSize;
		}
	}
}
