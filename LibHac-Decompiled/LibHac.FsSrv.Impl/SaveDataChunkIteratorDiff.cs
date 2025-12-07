using System;
using LibHac.FsSrv.Sf;

namespace LibHac.FsSrv.Impl;

public class SaveDataChunkIteratorDiff : ISaveDataChunkIterator, global::System.IDisposable
{
	private SaveDataChunkDiffInfo _diffInfo;

	private uint _endId;

	private bool _isExport;

	private uint _currentId;

	public SaveDataChunkIteratorDiff(in SaveDataChunkDiffInfo diffInfo, bool isExport, int count)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public void Dispose()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private bool IsEnd()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result Next()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result IsEnd(out bool isEnd)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result GetId(out uint chunkId)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}
}
