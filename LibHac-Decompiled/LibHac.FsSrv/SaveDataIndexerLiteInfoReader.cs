using System;
using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.FsSrv.Sf;
using LibHac.Sf;

namespace LibHac.FsSrv;

/// <summary>
/// Iterates through all the save data indexed in a <see cref="T:LibHac.FsSrv.SaveDataIndexerLite" />.
/// </summary>
/// <remarks>Based on nnSdk 13.4.0 (FS 13.1.0)</remarks>
internal class SaveDataIndexerLiteInfoReader : SaveDataInfoReaderImpl, ISaveDataInfoReader, global::System.IDisposable
{
	private bool _finishedIterating;

	private SaveDataInfo _info;

	public SaveDataIndexerLiteInfoReader()
	{
		_finishedIterating = true;
		_info = default(SaveDataInfo);
	}

	public void Dispose()
	{
	}

	public SaveDataIndexerLiteInfoReader(in SaveDataAttribute key, in SaveDataIndexerValue value)
	{
		_finishedIterating = false;
		_info = default(SaveDataInfo);
		_info.SaveDataId = value.SaveDataId;
		_info.SpaceId = value.SpaceId;
		_info.Size = value.Size;
		_info.StaticSaveDataId = key.StaticSaveDataId;
		_info.ProgramId = key.ProgramId;
		_info.Type = key.Type;
		_info.UserId = key.UserId;
	}

	public Result Read(out long readCount, OutBuffer saveDataInfoBuffer)
	{
		UnsafeHelpers.SkipParamInit<long>(out readCount);
		if (_finishedIterating || saveDataInfoBuffer.Size == 0)
		{
			readCount = 0L;
			return Result.Success;
		}
		if (saveDataInfoBuffer.Size < global::System.Runtime.CompilerServices.Unsafe.SizeOf<SaveDataInfo>())
		{
			return ResultFs.InvalidSize.Log();
		}
		saveDataInfoBuffer.As<SaveDataInfo>() = _info;
		readCount = 1L;
		_finishedIterating = true;
		return Result.Success;
	}
}
