using System;
using LibHac.Common;
using LibHac.Fs.Impl;
using LibHac.Os;

namespace LibHac.Fs.Fsa;

/// <summary>
/// Contains functions meant for internal use for interacting with mounted file systems.
/// </summary>
/// <remarks>Based on nnSdk 16.2.0</remarks>
public static class UserFileSystemPrivate
{
	public static Result CreateFile(this FileSystemClient fs, U8Span path, long size, CreateFileOptions option)
	{
		global::System.Span<byte> span = stackalloc byte[768];
		FileSystemAccessor fileSystem;
		U8Span subPath;
		Result result;
		if (fs.Impl.IsEnabledAccessLog())
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = fs.Impl.FindFileSystem(out fileSystem, out subPath, path);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			U8StringBuilder sb = new U8StringBuilder(span, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogPath).Append(path).Append(AccessLogStrings.LogQuote);
			span = sb.Buffer;
			fs.Impl.OutputAccessLogUnlessResultSuccess(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(span)), "CreateFile");
		}
		else
		{
			result = fs.Impl.FindFileSystem(out fileSystem, out subPath, path);
		}
		fs.Impl.AbortIfNeeded(result, "CreateFile");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (fs.Impl.IsEnabledAccessLog() && fileSystem.IsEnabledAccessLog())
		{
			Tick systemTick3 = fs.Hos.Os.GetSystemTick();
			result = fileSystem.CreateFile(subPath, size, option);
			Tick systemTick4 = fs.Hos.Os.GetSystemTick();
			U8StringBuilder sb2 = new U8StringBuilder(span, autoExpand: true);
			_ = ref sb2.Append(AccessLogStrings.LogPath).Append(path).Append(AccessLogStrings.LogQuote)
				.Append(AccessLogStrings.LogSize)
				.AppendFormat(size, 'G', 255);
			span = sb2.Buffer;
			fs.Impl.OutputAccessLog(result, systemTick3, systemTick4, null, new U8Span(global::System.Span<byte>.op_Implicit(span)), "CreateFile");
		}
		else
		{
			result = fileSystem.CreateFile(subPath, size, option);
		}
		fs.Impl.AbortIfNeeded(result, "CreateFile");
		return result;
	}

	public static Result GetTotalSpaceSize(this FileSystemClient fs, out long totalSpace, U8Span path)
	{
		UnsafeHelpers.SkipParamInit<long>(out totalSpace);
		Result result = fs.Impl.FindFileSystem(out var fileSystem, out var subPath, path);
		fs.Impl.AbortIfNeeded(result, "GetTotalSpaceSize");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = fileSystem.GetTotalSpaceSize(out totalSpace, subPath);
		fs.Impl.AbortIfNeeded(result, "GetTotalSpaceSize");
		return result;
	}

	public static Result SetConcatenationFileAttribute(this FileSystemClient fs, U8Span path)
	{
		Result result = fs.Impl.FindFileSystem(out var fileSystem, out var subPath, path);
		fs.Impl.AbortIfNeeded(result, "SetConcatenationFileAttribute");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = fileSystem.QueryEntry(global::System.Span<byte>.Empty, global::System.ReadOnlySpan<byte>.Empty, QueryId.SetConcatenationFileAttribute, subPath);
		fs.Impl.AbortIfNeeded(result, "SetConcatenationFileAttribute");
		return result;
	}

	public static Result QueryUnpreparedFileInformation(this FileSystemClient fs, out UnpreparedFileInformation info, U8Span path)
	{
		UnsafeHelpers.SkipParamInit<UnpreparedFileInformation>(out info);
		Result result = fs.Impl.FindFileSystem(out var fileSystem, out var _, path);
		fs.Impl.AbortIfNeeded(result, "QueryUnpreparedFileInformation");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = fileSystem.QueryEntry(SpanHelpers.AsByteSpan(ref info), global::System.ReadOnlySpan<byte>.Empty, QueryId.QueryUnpreparedFileInformation, new U8Span((global::System.ReadOnlySpan<byte>)new byte[1] { 47 }));
		fs.Impl.AbortIfNeeded(result, "QueryUnpreparedFileInformation");
		return result;
	}

	private static void SetOrChangeMin(ref int minValue, ref bool hasMinValue, int value, bool hasValue)
	{
		if (hasValue)
		{
			if (!hasMinValue)
			{
				minValue = value;
				hasMinValue = true;
			}
			else if (minValue > value)
			{
				minValue = value;
			}
		}
	}

	public static Result GetPathLengthMax(this FileSystemClient fs, out long outLength, U8Span path)
	{
		UnsafeHelpers.SkipParamInit<long>(out outLength);
		Result result = fs.Impl.FindFileSystem(out var fileSystem, out var _, path);
		fs.Impl.AbortIfNeeded(result, "GetPathLengthMax");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = fileSystem.GetFileSystemAttribute(out var outAttribute);
		fs.Impl.AbortIfNeeded(result, "GetPathLengthMax");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		int minValue = 0;
		bool hasMinValue = false;
		SetOrChangeMin(ref minValue, ref hasMinValue, outAttribute.DirectoryPathLengthMax, outAttribute.DirectoryPathLengthMaxHasValue);
		SetOrChangeMin(ref minValue, ref hasMinValue, outAttribute.FilePathLengthMax, outAttribute.FilePathLengthMaxHasValue);
		SetOrChangeMin(ref minValue, ref hasMinValue, 768, hasValue: true);
		outLength = minValue;
		return Result.Success;
	}

	public static Result GetEntryNameLengthMax(this FileSystemClient fs, out long outLength, U8Span path)
	{
		UnsafeHelpers.SkipParamInit<long>(out outLength);
		Result result = fs.Impl.FindFileSystem(out var fileSystem, out var _, path);
		fs.Impl.AbortIfNeeded(result, "GetEntryNameLengthMax");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = fileSystem.GetFileSystemAttribute(out var outAttribute);
		fs.Impl.AbortIfNeeded(result, "GetEntryNameLengthMax");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		int minValue = 0;
		bool hasMinValue = false;
		SetOrChangeMin(ref minValue, ref hasMinValue, outAttribute.DirectoryNameLengthMax, outAttribute.DirectoryNameLengthMaxHasValue);
		SetOrChangeMin(ref minValue, ref hasMinValue, outAttribute.FileNameLengthMax, outAttribute.FileNameLengthMaxHasValue);
		SetOrChangeMin(ref minValue, ref hasMinValue, 768, hasValue: true);
		outLength = minValue;
		return Result.Success;
	}

	public static Result GetUtf16PathLengthMax(this FileSystemClient fs, out bool outHasValue, out long outLength, U8Span path)
	{
		UnsafeHelpers.SkipParamInit<bool, long>(out outHasValue, out outLength);
		Result result = fs.Impl.FindFileSystem(out var fileSystem, out var _, path);
		fs.Impl.AbortIfNeeded(result, "GetUtf16PathLengthMax");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = fileSystem.GetFileSystemAttribute(out var outAttribute);
		fs.Impl.AbortIfNeeded(result, "GetUtf16PathLengthMax");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		int minValue = 0;
		bool hasMinValue = false;
		SetOrChangeMin(ref minValue, ref hasMinValue, outAttribute.Utf16CreateDirectoryPathLengthMax, outAttribute.Utf16CreateDirectoryPathLengthMaxHasValue);
		SetOrChangeMin(ref minValue, ref hasMinValue, outAttribute.Utf16DeleteDirectoryPathLengthMax, outAttribute.Utf16DeleteDirectoryPathLengthMaxHasValue);
		SetOrChangeMin(ref minValue, ref hasMinValue, outAttribute.Utf16RenameSourceDirectoryPathLengthMax, outAttribute.Utf16RenameSourceDirectoryPathLengthMaxHasValue);
		SetOrChangeMin(ref minValue, ref hasMinValue, outAttribute.Utf16RenameDestinationDirectoryPathLengthMax, outAttribute.Utf16RenameDestinationDirectoryPathLengthMaxHasValue);
		SetOrChangeMin(ref minValue, ref hasMinValue, outAttribute.Utf16OpenDirectoryPathLengthMax, outAttribute.Utf16OpenDirectoryPathLengthMaxHasValue);
		SetOrChangeMin(ref minValue, ref hasMinValue, outAttribute.Utf16FilePathLengthMax, outAttribute.Utf16FilePathLengthMaxHasValue);
		SetOrChangeMin(ref minValue, ref hasMinValue, outAttribute.Utf16DirectoryPathLengthMax, outAttribute.Utf16DirectoryPathLengthMaxHasValue);
		outHasValue = hasMinValue;
		outLength = minValue;
		return Result.Success;
	}

	public static Result GetUtf16EntryNameLengthMax(this FileSystemClient fs, out bool outHasValue, out long outLength, U8Span path)
	{
		UnsafeHelpers.SkipParamInit<bool, long>(out outHasValue, out outLength);
		Result result = fs.Impl.FindFileSystem(out var fileSystem, out var _, path);
		fs.Impl.AbortIfNeeded(result, "GetUtf16EntryNameLengthMax");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = fileSystem.GetFileSystemAttribute(out var outAttribute);
		fs.Impl.AbortIfNeeded(result, "GetUtf16EntryNameLengthMax");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		int minValue = 0;
		bool hasMinValue = false;
		SetOrChangeMin(ref minValue, ref hasMinValue, outAttribute.Utf16FileNameLengthMax, outAttribute.Utf16FileNameLengthMaxHasValue);
		SetOrChangeMin(ref minValue, ref hasMinValue, outAttribute.Utf16DirectoryNameLengthMax, outAttribute.Utf16DirectoryNameLengthMaxHasValue);
		outHasValue = hasMinValue;
		outLength = minValue;
		return Result.Success;
	}

	public static Result GetFileSystemAttributeForDebug(this FileSystemClient fs, out FileSystemAttribute outAttribute, U8Span path)
	{
		UnsafeHelpers.SkipParamInit<FileSystemAttribute>(out outAttribute);
		Result result = fs.Impl.FindFileSystem(out var fileSystem, out var _, path);
		fs.Impl.AbortIfNeeded(result, "GetFileSystemAttributeForDebug");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = fileSystem.GetFileSystemAttribute(out outAttribute);
		fs.Impl.AbortIfNeeded(result, "GetFileSystemAttributeForDebug");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}
}
