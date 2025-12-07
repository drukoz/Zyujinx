using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Diag;
using LibHac.FsSrv.Sf;

namespace LibHac.Fs.Impl;

/// <summary>
/// An adapter for interacting with an <see cref="T:LibHac.FsSrv.Sf.ISaveDataChunkIterator" />
/// IPC service object via the non-IPC <see cref="T:LibHac.Fs.ISaveDataChunkIterator" /> interface.
/// </summary>
/// <remarks>Based on nnSdk 14.3.0</remarks>
public class SaveDataChunkIterator : ISaveDataChunkIterator, global::System.IDisposable
{
	private SharedRef<LibHac.FsSrv.Sf.ISaveDataChunkIterator> _baseInterface;

	private FileSystemClient _fsClient;

	public SaveDataChunkIterator(FileSystemClient fs, [In][RequiresLocation] ref SharedRef<LibHac.FsSrv.Sf.ISaveDataChunkIterator> baseInterface)
	{
		_baseInterface = SharedRef<LibHac.FsSrv.Sf.ISaveDataChunkIterator>.CreateCopy(ref baseInterface);
		_fsClient = fs;
	}

	public void Dispose()
	{
		_baseInterface.Destroy();
	}

	public ushort GetId()
	{
		uint chunkId;
		Result id = _baseInterface.Get.GetId(out chunkId);
		_fsClient.Impl.LogResultErrorMessage(id, "GetId");
		Abort.DoAbortUnless(id.IsSuccess());
		return (ushort)chunkId;
	}

	public void Next()
	{
		Result result = _baseInterface.Get.Next();
		_fsClient.Impl.LogResultErrorMessage(result, "Next");
		Abort.DoAbortUnless(result.IsSuccess());
	}

	public bool IsEnd()
	{
		bool isEnd;
		Result result = _baseInterface.Get.IsEnd(out isEnd);
		_fsClient.Impl.LogResultErrorMessage(result, "IsEnd");
		Abort.DoAbortUnless(result.IsSuccess());
		return isEnd;
	}
}
