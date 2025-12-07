using System;
using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Fs.Impl;
using LibHac.Os;

namespace LibHac.Fs.Fsa;

/// <summary>
/// Contains functions for interacting with opened directories.
/// </summary>
/// <remarks>Based on nnSdk 13.4.0 (FS 13.1.0)</remarks>
[SkipLocalsInit]
public static class UserDirectory
{
	private static DirectoryAccessor Get(DirectoryHandle handle)
	{
		return handle.Directory;
	}

	public static Result ReadDirectory(this FileSystemClient fs, out long entriesRead, global::System.Span<DirectoryEntry> entryBuffer, DirectoryHandle handle)
	{
		Result result;
		if (fs.Impl.IsEnabledAccessLog() && fs.Impl.IsEnabledHandleAccessLog(handle))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = Get(handle).Read(out entriesRead, entryBuffer);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			global::System.Span<byte> buffer = stackalloc byte[80];
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogEntryBufferCount).AppendFormat(entryBuffer.Length, 'G', 255).Append(AccessLogStrings.LogEntryCount)
				.AppendFormat(entriesRead, 'G', 255);
			fs.Impl.OutputAccessLog(result, systemTick, systemTick2, handle, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "ReadDirectory");
		}
		else
		{
			result = Get(handle).Read(out entriesRead, entryBuffer);
		}
		fs.Impl.AbortIfNeeded(result, "ReadDirectory");
		return result;
	}

	public static Result GetDirectoryEntryCount(this FileSystemClient fs, out long count, DirectoryHandle handle)
	{
		Result entryCount;
		if (fs.Impl.IsEnabledAccessLog() && fs.Impl.IsEnabledHandleAccessLog(handle))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			entryCount = Get(handle).GetEntryCount(out count);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			global::System.Span<byte> buffer = stackalloc byte[80];
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogEntryCount).AppendFormat(count, 'G', 255);
			fs.Impl.OutputAccessLog(entryCount, systemTick, systemTick2, handle, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "GetDirectoryEntryCount");
		}
		else
		{
			entryCount = Get(handle).GetEntryCount(out count);
		}
		fs.Impl.AbortIfNeeded(entryCount, "GetDirectoryEntryCount");
		return entryCount;
	}

	public static void CloseDirectory(this FileSystemClient fs, DirectoryHandle handle)
	{
		if (fs.Impl.IsEnabledAccessLog() && fs.Impl.IsEnabledHandleAccessLog(handle))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			Get(handle).Dispose();
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			fs.Impl.OutputAccessLog(Result.Success, systemTick, systemTick2, handle, U8Span.Empty, "CloseDirectory");
		}
		else
		{
			Get(handle).Dispose();
		}
	}
}
