using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Diag;
using LibHac.FsSrv.Sf;
using LibHac.Sf;

namespace LibHac.Fs.Impl;

/// <summary>
/// An adapter for interacting with an <see cref="T:LibHac.FsSrv.Sf.ISaveDataChunkExporter" />
/// IPC service object via the non-IPC <see cref="T:LibHac.Fs.ISaveDataChunkExporter" /> interface.
/// </summary>
/// <remarks>Based on nnSdk 14.3.0</remarks>
public class SaveDataChunkExporter : ISaveDataChunkExporter, global::System.IDisposable
{
	private SharedRef<LibHac.FsSrv.Sf.ISaveDataChunkExporter> _baseInterface;

	private FileSystemClient _fsClient;

	public SaveDataChunkExporter(FileSystemClient fs, [In][RequiresLocation] ref SharedRef<LibHac.FsSrv.Sf.ISaveDataChunkExporter> baseInterface)
	{
		_baseInterface = SharedRef<LibHac.FsSrv.Sf.ISaveDataChunkExporter>.CreateCopy(ref baseInterface);
		_fsClient = fs;
	}

	public void Dispose()
	{
		_baseInterface.Destroy();
	}

	public Result Pull(out ulong outPulledSize, global::System.Span<byte> destination)
	{
		UnsafeHelpers.SkipParamInit<ulong>(out outPulledSize);
		ulong outBytesRead;
		Result result = _baseInterface.Get.Pull(out outBytesRead, new OutBuffer(destination), (ulong)destination.Length);
		_fsClient.Impl.AbortIfNeeded(result, "Pull");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		outPulledSize = outBytesRead;
		return Result.Success;
	}

	public long GetRestRawDataSize()
	{
		long outRemainingSize;
		Result restRawDataSize = _baseInterface.Get.GetRestRawDataSize(out outRemainingSize);
		_fsClient.Impl.LogResultErrorMessage(restRawDataSize, "GetRestRawDataSize");
		Abort.DoAbortUnless(restRawDataSize.IsSuccess());
		return outRemainingSize;
	}
}
