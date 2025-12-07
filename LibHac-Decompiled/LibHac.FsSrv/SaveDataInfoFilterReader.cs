using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.FsSrv.Sf;
using LibHac.Sf;

namespace LibHac.FsSrv;

/// <summary>
/// Wraps a <see cref="T:LibHac.FsSrv.SaveDataInfoReaderImpl" /> and only allows <see cref="T:LibHac.Fs.SaveDataInfo" />
/// that match a provided <see cref="T:LibHac.FsSrv.SaveDataInfoFilter" /> to be returned.
/// </summary>
/// <remarks>Based on nnSdk 13.4.0 (FS 13.1.0)</remarks>
internal class SaveDataInfoFilterReader : SaveDataInfoReaderImpl, ISaveDataInfoReader, global::System.IDisposable
{
	private SharedRef<SaveDataInfoReaderImpl> _reader;

	private SaveDataInfoFilter _infoFilter;

	public SaveDataInfoFilterReader([In][RequiresLocation] ref SharedRef<SaveDataInfoReaderImpl> reader, in SaveDataInfoFilter infoFilter)
	{
		_reader = SharedRef<SaveDataInfoReaderImpl>.CreateCopy(ref reader);
		_infoFilter = infoFilter;
	}

	public void Dispose()
	{
		_reader.Destroy();
	}

	[SkipLocalsInit]
	public Result Read(out long readCount, OutBuffer saveDataInfoBuffer)
	{
		UnsafeHelpers.SkipParamInit<long>(out readCount);
		global::System.Span<SaveDataInfo> span = saveDataInfoBuffer.AsSpan<SaveDataInfo>();
		int num = 0;
		global::System.Runtime.CompilerServices.Unsafe.SkipInit(out SaveDataInfo value);
		while (num < span.Length)
		{
			global::System.Runtime.CompilerServices.Unsafe.SkipInit<SaveDataInfo>(ref value);
			long readCount2;
			Result result = _reader.Get.Read(out readCount2, OutBuffer.FromStruct(ref value));
			if (result.IsFailure())
			{
				return result.Miss();
			}
			if (readCount2 == 0L)
			{
				break;
			}
			if (_infoFilter.Includes(in value))
			{
				span[num] = value;
				num++;
			}
		}
		readCount = num;
		return Result.Success;
	}
}
