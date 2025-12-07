using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.FsSrv.Sf;
using LibHac.Sf;

namespace LibHac.Fs.Impl;

/// <summary>
/// An adapter for interacting with an <see cref="T:LibHac.FsSrv.Sf.ISaveDataChunkImporter" />
/// IPC service object via the non-IPC <see cref="T:LibHac.Fs.ISaveDataChunkImporter" /> interface.
/// </summary>
/// <remarks>Based on nnSdk 14.3.0</remarks>
public class SaveDataChunkImporter : ISaveDataChunkImporter, global::System.IDisposable
{
	private SharedRef<LibHac.FsSrv.Sf.ISaveDataChunkImporter> _baseInterface;

	private FileSystemClient _fsClient;

	public SaveDataChunkImporter(FileSystemClient fs, [In][RequiresLocation] ref SharedRef<LibHac.FsSrv.Sf.ISaveDataChunkImporter> baseInterface)
	{
		_baseInterface = SharedRef<LibHac.FsSrv.Sf.ISaveDataChunkImporter>.CreateCopy(ref baseInterface);
		_fsClient = fs;
	}

	public void Dispose()
	{
		_baseInterface.Destroy();
	}

	public Result Push(global::System.ReadOnlySpan<byte> source)
	{
		Result result = _baseInterface.Get.Push(new InBuffer(source), (ulong)source.Length);
		_fsClient.Impl.AbortIfNeeded(result, "Push");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}
}
