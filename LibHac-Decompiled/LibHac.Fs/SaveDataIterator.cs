using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs.Impl;
using LibHac.FsSrv.Sf;
using LibHac.Os;
using LibHac.Sf;

namespace LibHac.Fs;

/// <summary>
/// Allows iterating through the <see cref="T:LibHac.Fs.SaveDataInfo" /> of a list of save data.
/// </summary>
/// <remarks>Based on nnSdk 14.3.0</remarks>
public class SaveDataIterator : global::System.IDisposable
{
	private readonly FileSystemClient _fsClient;

	private SharedRef<ISaveDataInfoReader> _reader;

	internal SaveDataIterator(FileSystemClient fsClient, [In][RequiresLocation] ref SharedRef<ISaveDataInfoReader> reader)
	{
		_reader = SharedRef<ISaveDataInfoReader>.CreateCopy(ref reader);
		_fsClient = fsClient;
	}

	public void Dispose()
	{
		_reader.Destroy();
	}

	private Result ReadSaveDataInfoImpl(out long readCount, global::System.Span<SaveDataInfo> buffer)
	{
		Result result = _reader.Get.Read(out readCount, OutBuffer.FromSpan(buffer));
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public Result ReadSaveDataInfo(out long readCount, global::System.Span<SaveDataInfo> buffer)
	{
		FileSystemClient fsClient = _fsClient;
		global::System.Span<byte> buffer2 = stackalloc byte[80];
		Result result;
		if (fsClient.Impl.IsEnabledAccessLog(AccessLogTarget.System) && fsClient.Impl.IsEnabledHandleAccessLog(null))
		{
			Tick systemTick = fsClient.Hos.Os.GetSystemTick();
			result = ReadSaveDataInfoImpl(out readCount, buffer);
			Tick systemTick2 = fsClient.Hos.Os.GetSystemTick();
			U8StringBuilder sb = new U8StringBuilder(buffer2, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogSize).AppendFormat(buffer.Length, 'd', 255);
			fsClient.Impl.OutputAccessLog(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "ReadSaveDataInfo");
		}
		else
		{
			result = ReadSaveDataInfoImpl(out readCount, buffer);
		}
		fsClient.Impl.AbortIfNeeded(result, "ReadSaveDataInfo");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}
}
