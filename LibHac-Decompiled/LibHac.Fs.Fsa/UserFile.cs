using System;
using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Fs.Impl;
using LibHac.Os;

namespace LibHac.Fs.Fsa;

/// <summary>
/// Contains functions for interacting with opened files.
/// </summary>
/// <remarks>Based on nnSdk 13.4.0 (FS 13.1.0)</remarks>
[SkipLocalsInit]
public static class UserFile
{
	private static FileAccessor Get(FileHandle handle)
	{
		return handle.File;
	}

	private static Result ReadFileImpl(FileSystemClient fs, out long bytesRead, FileHandle handle, long offset, global::System.Span<byte> destination, in ReadOption option)
	{
		return Get(handle).Read(out bytesRead, offset, destination, in option);
	}

	public static Result ReadFile(this FileSystemClient fs, FileHandle handle, long offset, global::System.Span<byte> destination, in ReadOption option)
	{
		Result result = ReadFileImpl(fs, out var bytesRead, handle, offset, destination, in option);
		fs.Impl.AbortIfNeeded(result, "ReadFile");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (bytesRead == destination.Length)
		{
			return Result.Success;
		}
		result = ResultFs.OutOfRange.Log();
		fs.Impl.AbortIfNeeded(result, "ReadFile");
		return result;
	}

	public static Result ReadFile(this FileSystemClient fs, FileHandle handle, long offset, global::System.Span<byte> destination)
	{
		global::System.Span<byte> destination2 = destination;
		ReadOption option = ReadOption.None;
		Result result = ReadFileImpl(fs, out var bytesRead, handle, offset, destination2, in option);
		fs.Impl.AbortIfNeeded(result, "ReadFile");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (bytesRead == destination.Length)
		{
			return Result.Success;
		}
		result = ResultFs.OutOfRange.Log();
		fs.Impl.AbortIfNeeded(result, "ReadFile");
		return result;
	}

	public static Result ReadFile(this FileSystemClient fs, out long bytesRead, FileHandle handle, long offset, global::System.Span<byte> destination, in ReadOption option)
	{
		Result result = ReadFileImpl(fs, out bytesRead, handle, offset, destination, in option);
		fs.Impl.AbortIfNeeded(result, "ReadFile");
		return result;
	}

	public static Result ReadFile(this FileSystemClient fs, out long bytesRead, FileHandle handle, long offset, global::System.Span<byte> destination)
	{
		ReadOption option = ReadOption.None;
		Result result = ReadFileImpl(fs, out bytesRead, handle, offset, destination, in option);
		fs.Impl.AbortIfNeeded(result, "ReadFile");
		return result;
	}

	public static Result WriteFile(this FileSystemClient fs, FileHandle handle, long offset, global::System.ReadOnlySpan<byte> source, in WriteOption option)
	{
		Result result;
		if (fs.Impl.IsEnabledAccessLog() && fs.Impl.IsEnabledHandleAccessLog(handle))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = Get(handle).Write(offset, source, in option);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			global::System.Span<byte> buffer = stackalloc byte[96];
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogOffset).AppendFormat(offset, 'G', 255).Append(AccessLogStrings.LogSize)
				.AppendFormat(source.Length, 'G', 255);
			if (option.HasFlushFlag())
			{
				_ = ref sb.Append(AccessLogStrings.LogWriteOptionFlush);
			}
			fs.Impl.OutputAccessLog(result, systemTick, systemTick2, handle, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "WriteFile");
			sb.Dispose();
		}
		else
		{
			result = Get(handle).Write(offset, source, in option);
		}
		fs.Impl.AbortIfNeeded(result, "WriteFile");
		return result;
	}

	public static Result FlushFile(this FileSystemClient fs, FileHandle handle)
	{
		Result result;
		if (fs.Impl.IsEnabledAccessLog() && fs.Impl.IsEnabledHandleAccessLog(handle))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = Get(handle).Flush();
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			fs.Impl.OutputAccessLog(result, systemTick, systemTick2, handle, U8Span.Empty, "FlushFile");
		}
		else
		{
			result = Get(handle).Flush();
		}
		fs.Impl.AbortIfNeeded(result, "FlushFile");
		return result;
	}

	public static Result SetFileSize(this FileSystemClient fs, FileHandle handle, long size)
	{
		Result result;
		if (fs.Impl.IsEnabledAccessLog() && fs.Impl.IsEnabledHandleAccessLog(handle))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = Get(handle).SetSize(size);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			global::System.Span<byte> buffer = stackalloc byte[32];
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogSize).AppendFormat(size, 'G', 255);
			fs.Impl.OutputAccessLog(result, systemTick, systemTick2, handle, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "SetFileSize");
		}
		else
		{
			result = Get(handle).SetSize(size);
		}
		fs.Impl.AbortIfNeeded(result, "SetFileSize");
		return result;
	}

	public static Result GetFileSize(this FileSystemClient fs, out long size, FileHandle handle)
	{
		Result size2;
		if (fs.Impl.IsEnabledAccessLog() && fs.Impl.IsEnabledHandleAccessLog(handle))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			size2 = Get(handle).GetSize(out size);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			global::System.Span<byte> buffer = stackalloc byte[32];
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogSize).AppendFormat(AccessLogImpl.DereferenceOutValue<long>(ref size, size2), 'G', 255);
			fs.Impl.OutputAccessLog(size2, systemTick, systemTick2, handle, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "GetFileSize");
		}
		else
		{
			size2 = Get(handle).GetSize(out size);
		}
		fs.Impl.AbortIfNeeded(size2, "GetFileSize");
		return size2;
	}

	public static OpenMode GetFileOpenMode(this FileSystemClient fs, FileHandle handle)
	{
		OpenMode openMode = Get(handle).GetOpenMode();
		if (fs.Impl.IsEnabledAccessLog() && fs.Impl.IsEnabledHandleAccessLog(handle))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			global::System.Span<byte> buffer = stackalloc byte[32];
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogOpenMode).AppendFormat((int)openMode, 'X', 255);
			fs.Impl.OutputAccessLog(Result.Success, systemTick, systemTick2, handle, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "GetFileOpenMode");
		}
		return openMode;
	}

	public static void CloseFile(this FileSystemClient fs, FileHandle handle)
	{
		if (fs.Impl.IsEnabledAccessLog() && fs.Impl.IsEnabledHandleAccessLog(handle))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			Get(handle).Dispose();
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			fs.Impl.OutputAccessLog(Result.Success, systemTick, systemTick2, handle, U8Span.Empty, "CloseFile");
		}
		else
		{
			Get(handle).Dispose();
		}
	}

	public static Result QueryRange(this FileSystemClient fs, out QueryRangeInfo rangeInfo, FileHandle handle, long offset, long size)
	{
		UnsafeHelpers.SkipParamInit<QueryRangeInfo>(out rangeInfo);
		Result result = Get(handle).OperateRange(SpanHelpers.AsByteSpan(ref rangeInfo), OperationId.QueryRange, offset, size, global::System.ReadOnlySpan<byte>.Empty);
		fs.Impl.AbortIfNeeded(result, "QueryRange");
		return result;
	}

	public static Result InvalidateCache(this FileSystemClient fs, FileHandle handle)
	{
		Result result = Get(handle).OperateRange(global::System.Span<byte>.Empty, OperationId.InvalidateCache, 0L, 9223372036854775807L, global::System.ReadOnlySpan<byte>.Empty);
		fs.Impl.AbortIfNeeded(result, "InvalidateCache");
		return result;
	}

	public static Result QueryUnpreparedRange(this FileSystemClient fs, out Range unpreparedRange, FileHandle handle)
	{
		UnsafeHelpers.SkipParamInit<Range>(out unpreparedRange);
		global::System.Runtime.CompilerServices.Unsafe.SkipInit(out UnpreparedRangeInfo reference);
		global::System.Runtime.CompilerServices.Unsafe.SkipInit<UnpreparedRangeInfo>(ref reference);
		Result result = Get(handle).OperateRange(SpanHelpers.AsByteSpan(ref reference), OperationId.QueryUnpreparedRange, 0L, 0L, global::System.ReadOnlySpan<byte>.Empty);
		fs.Impl.AbortIfNeeded(result, "QueryUnpreparedRange");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		unpreparedRange = reference.Range;
		return Result.Success;
	}

	public static Result QueryUnpreparedRangeDetail(this FileSystemClient fs, out UnpreparedRangeInfo unpreparedRangeInfo, FileHandle handle)
	{
		UnsafeHelpers.SkipParamInit<UnpreparedRangeInfo>(out unpreparedRangeInfo);
		global::System.Runtime.CompilerServices.Unsafe.SkipInit(out UnpreparedRangeInfo reference);
		global::System.Runtime.CompilerServices.Unsafe.SkipInit<UnpreparedRangeInfo>(ref reference);
		Result result = Get(handle).OperateRange(SpanHelpers.AsByteSpan(ref reference), OperationId.QueryUnpreparedRange, 0L, 0L, global::System.ReadOnlySpan<byte>.Empty);
		fs.Impl.AbortIfNeeded(result, "QueryUnpreparedRangeDetail");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		unpreparedRangeInfo = reference;
		return Result.Success;
	}

	public static Result QueryLazyLoadCompletionRate(this FileSystemClient fs, out int completionRate, FileHandle handle, int guideIndex)
	{
		UnsafeHelpers.SkipParamInit<int>(out completionRate);
		global::System.Runtime.CompilerServices.Unsafe.SkipInit(out UnpreparedRangeInfo reference);
		global::System.Runtime.CompilerServices.Unsafe.SkipInit<UnpreparedRangeInfo>(ref reference);
		LazyLoadArguments lazyLoadArguments = default(LazyLoadArguments);
		lazyLoadArguments.GuideIndex = guideIndex;
		LazyLoadArguments reference2 = lazyLoadArguments;
		Result result = Get(handle).OperateRange(SpanHelpers.AsByteSpan(ref reference), OperationId.QueryLazyLoadCompletionRate, 0L, 0L, SpanHelpers.AsReadOnlyByteSpan(ref reference2));
		fs.Impl.AbortIfNeeded(result, "QueryLazyLoadCompletionRate");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		completionRate = reference.CompletionRate;
		return Result.Success;
	}

	public static Result ReadyLazyLoadFileForciblyForDebug(this FileSystemClient fs, FileHandle handle, long offset, long size)
	{
		global::System.Runtime.CompilerServices.Unsafe.SkipInit(out UnpreparedRangeInfo reference);
		global::System.Runtime.CompilerServices.Unsafe.SkipInit<UnpreparedRangeInfo>(ref reference);
		Result result = Get(handle).OperateRange(SpanHelpers.AsByteSpan(ref reference), OperationId.ReadyLazyLoadFile, offset, size, global::System.ReadOnlySpan<byte>.Empty);
		fs.Impl.AbortIfNeeded(result, "ReadyLazyLoadFileForciblyForDebug");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}
}
