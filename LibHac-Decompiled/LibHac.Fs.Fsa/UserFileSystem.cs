using System;
using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Fs.Impl;
using LibHac.Fs.Shim;
using LibHac.FsSrv.Sf;
using LibHac.Os;
using LibHac.Util;

namespace LibHac.Fs.Fsa;

/// <summary>
/// Contains functions for interacting with mounted file systems.
/// </summary>
/// <remarks>Based on nnSdk 13.4.0 (FS 13.1.0)</remarks>
[SkipLocalsInit]
public static class UserFileSystem
{
	public static Result CreateFile(this FileSystemClient fs, U8Span path, long size)
	{
		return fs.CreateFile(path, size, CreateFileOptions.None);
	}

	public static Result DeleteFile(this FileSystemClient fs, U8Span path)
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
			_ = ref sb.Append(AccessLogStrings.LogPath).Append(path).Append(34);
			span = sb.Buffer;
			fs.Impl.OutputAccessLogUnlessResultSuccess(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(span)), "DeleteFile");
		}
		else
		{
			result = fs.Impl.FindFileSystem(out fileSystem, out subPath, path);
		}
		fs.Impl.AbortIfNeeded(result, "DeleteFile");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (fs.Impl.IsEnabledAccessLog() && fileSystem.IsEnabledAccessLog())
		{
			Tick systemTick3 = fs.Hos.Os.GetSystemTick();
			result = fileSystem.DeleteFile(subPath);
			Tick systemTick4 = fs.Hos.Os.GetSystemTick();
			fs.Impl.OutputAccessLog(result, systemTick3, systemTick4, null, new U8Span(global::System.Span<byte>.op_Implicit(span)), "DeleteFile");
		}
		else
		{
			result = fileSystem.DeleteFile(subPath);
		}
		fs.Impl.AbortIfNeeded(result, "DeleteFile");
		return result;
	}

	public static Result CreateDirectory(this FileSystemClient fs, U8Span path)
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
			_ = ref sb.Append(AccessLogStrings.LogPath).Append(path).Append(34);
			span = sb.Buffer;
			fs.Impl.OutputAccessLogUnlessResultSuccess(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(span)), "CreateDirectory");
		}
		else
		{
			result = fs.Impl.FindFileSystem(out fileSystem, out subPath, path);
		}
		fs.Impl.AbortIfNeeded(result, "CreateDirectory");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (fs.Impl.IsEnabledAccessLog() && fileSystem.IsEnabledAccessLog())
		{
			Tick systemTick3 = fs.Hos.Os.GetSystemTick();
			result = fileSystem.CreateDirectory(subPath);
			Tick systemTick4 = fs.Hos.Os.GetSystemTick();
			fs.Impl.OutputAccessLog(result, systemTick3, systemTick4, null, new U8Span(global::System.Span<byte>.op_Implicit(span)), "CreateDirectory");
		}
		else
		{
			result = fileSystem.CreateDirectory(subPath);
		}
		fs.Impl.AbortIfNeeded(result, "CreateDirectory");
		return result;
	}

	public static Result DeleteDirectory(this FileSystemClient fs, U8Span path)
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
			_ = ref sb.Append(AccessLogStrings.LogPath).Append(path).Append(34);
			span = sb.Buffer;
			fs.Impl.OutputAccessLogUnlessResultSuccess(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(span)), "DeleteDirectory");
		}
		else
		{
			result = fs.Impl.FindFileSystem(out fileSystem, out subPath, path);
		}
		fs.Impl.AbortIfNeeded(result, "DeleteDirectory");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (fs.Impl.IsEnabledAccessLog() && fileSystem.IsEnabledAccessLog())
		{
			Tick systemTick3 = fs.Hos.Os.GetSystemTick();
			result = fileSystem.DeleteDirectory(subPath);
			Tick systemTick4 = fs.Hos.Os.GetSystemTick();
			fs.Impl.OutputAccessLog(result, systemTick3, systemTick4, null, new U8Span(global::System.Span<byte>.op_Implicit(span)), "DeleteDirectory");
		}
		else
		{
			result = fileSystem.DeleteDirectory(subPath);
		}
		fs.Impl.AbortIfNeeded(result, "DeleteDirectory");
		return result;
	}

	public static Result DeleteDirectoryRecursively(this FileSystemClient fs, U8Span path)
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
			_ = ref sb.Append(AccessLogStrings.LogPath).Append(path).Append(34);
			span = sb.Buffer;
			fs.Impl.OutputAccessLogUnlessResultSuccess(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(span)), "DeleteDirectoryRecursively");
		}
		else
		{
			result = fs.Impl.FindFileSystem(out fileSystem, out subPath, path);
		}
		fs.Impl.AbortIfNeeded(result, "DeleteDirectoryRecursively");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (fs.Impl.IsEnabledAccessLog() && fileSystem.IsEnabledAccessLog())
		{
			Tick systemTick3 = fs.Hos.Os.GetSystemTick();
			result = fileSystem.DeleteDirectoryRecursively(subPath);
			Tick systemTick4 = fs.Hos.Os.GetSystemTick();
			fs.Impl.OutputAccessLog(result, systemTick3, systemTick4, null, new U8Span(global::System.Span<byte>.op_Implicit(span)), "DeleteDirectoryRecursively");
		}
		else
		{
			result = fileSystem.DeleteDirectoryRecursively(subPath);
		}
		fs.Impl.AbortIfNeeded(result, "DeleteDirectoryRecursively");
		return result;
	}

	public static Result CleanDirectoryRecursively(this FileSystemClient fs, U8Span path)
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
			_ = ref sb.Append(AccessLogStrings.LogPath).Append(path).Append(34);
			span = sb.Buffer;
			fs.Impl.OutputAccessLogUnlessResultSuccess(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(span)), "CleanDirectoryRecursively");
		}
		else
		{
			result = fs.Impl.FindFileSystem(out fileSystem, out subPath, path);
		}
		fs.Impl.AbortIfNeeded(result, "CleanDirectoryRecursively");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (fs.Impl.IsEnabledAccessLog() && fileSystem.IsEnabledAccessLog())
		{
			Tick systemTick3 = fs.Hos.Os.GetSystemTick();
			result = fileSystem.CleanDirectoryRecursively(subPath);
			Tick systemTick4 = fs.Hos.Os.GetSystemTick();
			fs.Impl.OutputAccessLog(result, systemTick3, systemTick4, null, new U8Span(global::System.Span<byte>.op_Implicit(span)), "CleanDirectoryRecursively");
		}
		else
		{
			result = fileSystem.CleanDirectoryRecursively(subPath);
		}
		fs.Impl.AbortIfNeeded(result, "CleanDirectoryRecursively");
		return result;
	}

	public static Result RenameFile(this FileSystemClient fs, U8Span currentPath, U8Span newPath)
	{
		global::System.Span<byte> span = stackalloc byte[768];
		FileSystemAccessor fileSystem;
		U8Span subPath;
		Result result;
		if (fs.Impl.IsEnabledAccessLog())
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = fs.Impl.FindFileSystem(out fileSystem, out subPath, currentPath);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			U8StringBuilder sb = new U8StringBuilder(span, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogPath).Append(currentPath).Append(AccessLogStrings.LogNewPath)
				.Append(newPath)
				.Append(34);
			span = sb.Buffer;
			fs.Impl.OutputAccessLogUnlessResultSuccess(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(span)), "RenameFile");
		}
		else
		{
			result = fs.Impl.FindFileSystem(out fileSystem, out subPath, currentPath);
		}
		fs.Impl.AbortIfNeeded(result, "RenameFile");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		FileSystemAccessor fileSystem2;
		U8Span subPath2;
		if (fs.Impl.IsEnabledAccessLog())
		{
			Tick systemTick3 = fs.Hos.Os.GetSystemTick();
			result = fs.Impl.FindFileSystem(out fileSystem2, out subPath2, newPath);
			Tick systemTick4 = fs.Hos.Os.GetSystemTick();
			fs.Impl.OutputAccessLogUnlessResultSuccess(result, systemTick3, systemTick4, null, new U8Span(global::System.Span<byte>.op_Implicit(span)), "RenameFile");
		}
		else
		{
			result = fs.Impl.FindFileSystem(out fileSystem2, out subPath2, newPath);
		}
		fs.Impl.AbortIfNeeded(result, "RenameFile");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (fs.Impl.IsEnabledAccessLog() && fileSystem.IsEnabledAccessLog())
		{
			Tick systemTick5 = fs.Hos.Os.GetSystemTick();
			result = ((fileSystem != fileSystem2) ? ResultFs.RenameToOtherFileSystem.Log() : fileSystem.RenameFile(subPath, subPath2));
			Tick systemTick6 = fs.Hos.Os.GetSystemTick();
			fs.Impl.OutputAccessLog(result, systemTick5, systemTick6, null, new U8Span(global::System.Span<byte>.op_Implicit(span)), "RenameFile");
		}
		else
		{
			result = ((fileSystem != fileSystem2) ? ResultFs.RenameToOtherFileSystem.Log() : fileSystem.RenameFile(subPath, subPath2));
		}
		fs.Impl.AbortIfNeeded(result, "RenameFile");
		return result;
	}

	public static Result RenameDirectory(this FileSystemClient fs, U8Span currentPath, U8Span newPath)
	{
		global::System.Span<byte> span = stackalloc byte[768];
		FileSystemAccessor fileSystem;
		U8Span subPath;
		Result result;
		if (fs.Impl.IsEnabledAccessLog())
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = fs.Impl.FindFileSystem(out fileSystem, out subPath, currentPath);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			U8StringBuilder sb = new U8StringBuilder(span, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogPath).Append(currentPath).Append(AccessLogStrings.LogNewPath)
				.Append(newPath)
				.Append(34);
			span = sb.Buffer;
			fs.Impl.OutputAccessLogUnlessResultSuccess(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(span)), "RenameDirectory");
		}
		else
		{
			result = fs.Impl.FindFileSystem(out fileSystem, out subPath, currentPath);
		}
		fs.Impl.AbortIfNeeded(result, "RenameDirectory");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		FileSystemAccessor fileSystem2;
		U8Span subPath2;
		if (fs.Impl.IsEnabledAccessLog())
		{
			Tick systemTick3 = fs.Hos.Os.GetSystemTick();
			result = fs.Impl.FindFileSystem(out fileSystem2, out subPath2, newPath);
			Tick systemTick4 = fs.Hos.Os.GetSystemTick();
			fs.Impl.OutputAccessLogUnlessResultSuccess(result, systemTick3, systemTick4, null, new U8Span(global::System.Span<byte>.op_Implicit(span)), "RenameDirectory");
		}
		else
		{
			result = fs.Impl.FindFileSystem(out fileSystem2, out subPath2, newPath);
		}
		fs.Impl.AbortIfNeeded(result, "RenameDirectory");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (fs.Impl.IsEnabledAccessLog() && fileSystem.IsEnabledAccessLog())
		{
			Tick systemTick5 = fs.Hos.Os.GetSystemTick();
			result = ((fileSystem != fileSystem2) ? ResultFs.RenameToOtherFileSystem.Log() : fileSystem.RenameDirectory(subPath, subPath2));
			Tick systemTick6 = fs.Hos.Os.GetSystemTick();
			fs.Impl.OutputAccessLog(result, systemTick5, systemTick6, null, new U8Span(global::System.Span<byte>.op_Implicit(span)), "RenameDirectory");
		}
		else
		{
			result = ((fileSystem != fileSystem2) ? ResultFs.RenameToOtherFileSystem.Log() : fileSystem.RenameDirectory(subPath, subPath2));
		}
		fs.Impl.AbortIfNeeded(result, "RenameDirectory");
		return result;
	}

	public static Result GetEntryType(this FileSystemClient fs, out DirectoryEntryType type, U8Span path)
	{
		UnsafeHelpers.SkipParamInit<DirectoryEntryType>(out type);
		global::System.Span<byte> span = stackalloc byte[768];
		FileSystemAccessor fileSystem;
		U8Span subPath;
		Result result;
		if (fs.Impl.IsEnabledAccessLog())
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = fs.Impl.FindFileSystem(out fileSystem, out subPath, path);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			IdString idString = default(IdString);
			U8StringBuilder sb = new U8StringBuilder(span, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogPath).Append(path).Append(AccessLogStrings.LogEntryType)
				.Append(idString.ToString(AccessLogImpl.DereferenceOutValue(ref type, result)));
			span = sb.Buffer;
			fs.Impl.OutputAccessLogUnlessResultSuccess(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(span)), "GetEntryType");
		}
		else
		{
			result = fs.Impl.FindFileSystem(out fileSystem, out subPath, path);
		}
		fs.Impl.AbortIfNeeded(result, "GetEntryType");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (fs.Impl.IsEnabledAccessLog() && fileSystem.IsEnabledAccessLog())
		{
			Tick systemTick3 = fs.Hos.Os.GetSystemTick();
			result = fileSystem.GetEntryType(out type, subPath);
			Tick systemTick4 = fs.Hos.Os.GetSystemTick();
			IdString idString2 = default(IdString);
			U8StringBuilder sb2 = new U8StringBuilder(span, autoExpand: true);
			_ = ref sb2.Append(AccessLogStrings.LogPath).Append(path).Append(AccessLogStrings.LogEntryType)
				.Append(idString2.ToString(AccessLogImpl.DereferenceOutValue(ref type, result)));
			span = sb2.Buffer;
			fs.Impl.OutputAccessLog(result, systemTick3, systemTick4, null, new U8Span(global::System.Span<byte>.op_Implicit(span)), "GetEntryType");
		}
		else
		{
			result = fileSystem.GetEntryType(out type, subPath);
		}
		fs.Impl.AbortIfNeeded(result, "GetEntryType");
		return result;
	}

	public static Result GetFreeSpaceSize(this FileSystemClient fs, out long freeSpace, U8Span path)
	{
		UnsafeHelpers.SkipParamInit<long>(out freeSpace);
		U8Span subPath2 = U8Span.Empty;
		global::System.Span<byte> span = stackalloc byte[768];
		FileSystemAccessor fileSystem2;
		Result result;
		if (fs.Impl.IsEnabledAccessLog())
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = FindImpl(fs, path, out fileSystem2, ref subPath2);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			U8StringBuilder sb = new U8StringBuilder(span, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogPath).Append(path).Append(34)
				.Append(AccessLogStrings.LogSize)
				.AppendFormat(AccessLogImpl.DereferenceOutValue<long>(ref freeSpace, result), 'G', 255);
			span = sb.Buffer;
			fs.Impl.OutputAccessLogUnlessResultSuccess(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(span)), "GetFreeSpaceSize");
		}
		else
		{
			result = FindImpl(fs, path, out fileSystem2, ref subPath2);
		}
		fs.Impl.AbortIfNeeded(result, "GetFreeSpaceSize");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (fs.Impl.IsEnabledAccessLog() && fileSystem2.IsEnabledAccessLog())
		{
			Tick systemTick3 = fs.Hos.Os.GetSystemTick();
			result = GetImpl(out freeSpace, fileSystem2, subPath2);
			Tick systemTick4 = fs.Hos.Os.GetSystemTick();
			U8StringBuilder sb2 = new U8StringBuilder(span, autoExpand: true);
			_ = ref sb2.Append(AccessLogStrings.LogPath).Append(path).Append(34)
				.Append(AccessLogStrings.LogSize)
				.AppendFormat(AccessLogImpl.DereferenceOutValue<long>(ref freeSpace, result), 'G', 255);
			span = sb2.Buffer;
			fs.Impl.OutputAccessLog(result, systemTick3, systemTick4, null, new U8Span(global::System.Span<byte>.op_Implicit(span)), "GetFreeSpaceSize");
		}
		else
		{
			result = GetImpl(out freeSpace, fileSystem2, subPath2);
		}
		fs.Impl.AbortIfNeeded(result, "GetFreeSpaceSize");
		return result;
		[CompilerGenerated]
		static Result FindImpl(FileSystemClient fs, U8Span path, out FileSystemAccessor fileSystem, ref U8Span subPath)
		{
			if (fs.Impl.IsValidMountName(path))
			{
				return fs.Impl.Find(out fileSystem, path);
			}
			return fs.Impl.FindFileSystem(out fileSystem, out subPath, path);
		}
		[CompilerGenerated]
		static Result GetImpl(out long freeSpace, FileSystemAccessor fileSystem, U8Span subPath)
		{
			UnsafeHelpers.SkipParamInit<long>(out freeSpace);
			if (subPath.IsEmpty() && StringUtils.Compare(subPath, (global::System.ReadOnlySpan<byte>)new byte[1] { 47 }) != 0)
			{
				return ResultFs.InvalidMountName.Log();
			}
			return fileSystem.GetFreeSpaceSize(out freeSpace, new U8Span((global::System.ReadOnlySpan<byte>)new byte[1] { 47 }));
		}
	}

	public static Result OpenFile(this FileSystemClient fs, out FileHandle handle, U8Span path, OpenMode mode)
	{
		UnsafeHelpers.SkipParamInit<FileHandle>(out handle);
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
			_ = ref sb.Append(AccessLogStrings.LogPath).Append(path).Append(34)
				.Append(AccessLogStrings.LogOpenMode)
				.AppendFormat((int)mode, 'X', 255);
			span = sb.Buffer;
			fs.Impl.OutputAccessLogUnlessResultSuccess(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(span)), "OpenFile");
		}
		else
		{
			result = fs.Impl.FindFileSystem(out fileSystem, out subPath, path);
		}
		fs.Impl.AbortIfNeeded(result, "OpenFile");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		using UniqueRef<FileAccessor> uniqueRef = default(UniqueRef<FileAccessor>);
		if (fs.Impl.IsEnabledAccessLog() && fileSystem.IsEnabledAccessLog())
		{
			Tick systemTick3 = fs.Hos.Os.GetSystemTick();
			result = fileSystem.OpenFile(ref uniqueRef.Ref, subPath, mode);
			Tick systemTick4 = fs.Hos.Os.GetSystemTick();
			fs.Impl.OutputAccessLog(result, systemTick3, systemTick4, uniqueRef.Get, new U8Span(global::System.Span<byte>.op_Implicit(span)), "OpenFile");
		}
		else
		{
			result = fileSystem.OpenFile(ref uniqueRef.Ref, subPath, mode);
		}
		fs.Impl.AbortIfNeeded(result, "OpenFile");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		handle = new FileHandle(uniqueRef.Release());
		return Result.Success;
	}

	public static Result OpenFile(this FileSystemClient fs, out FileHandle handle, ref UniqueRef<IFile> file, OpenMode mode)
	{
		FileAccessor file2 = new FileAccessor(fs.Hos, ref file, null, mode);
		handle = new FileHandle(file2);
		return Result.Success;
	}

	public static Result OpenDirectory(this FileSystemClient fs, out DirectoryHandle handle, U8Span path, OpenDirectoryMode mode)
	{
		UnsafeHelpers.SkipParamInit<DirectoryHandle>(out handle);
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
			_ = ref sb.Append(AccessLogStrings.LogPath).Append(path).Append(34)
				.Append(AccessLogStrings.LogOpenMode)
				.AppendFormat((int)mode, 'X', 255);
			span = sb.Buffer;
			fs.Impl.OutputAccessLogUnlessResultSuccess(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(span)), "OpenDirectory");
		}
		else
		{
			result = fs.Impl.FindFileSystem(out fileSystem, out subPath, path);
		}
		fs.Impl.AbortIfNeeded(result, "OpenDirectory");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		using UniqueRef<DirectoryAccessor> uniqueRef = default(UniqueRef<DirectoryAccessor>);
		if (fs.Impl.IsEnabledAccessLog() && fileSystem.IsEnabledAccessLog())
		{
			Tick systemTick3 = fs.Hos.Os.GetSystemTick();
			result = fileSystem.OpenDirectory(ref uniqueRef.Ref, subPath, mode);
			Tick systemTick4 = fs.Hos.Os.GetSystemTick();
			fs.Impl.OutputAccessLog(result, systemTick3, systemTick4, uniqueRef.Get, new U8Span(global::System.Span<byte>.op_Implicit(span)), "OpenDirectory");
		}
		else
		{
			result = fileSystem.OpenDirectory(ref uniqueRef.Ref, subPath, mode);
		}
		fs.Impl.AbortIfNeeded(result, "OpenDirectory");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		handle = new DirectoryHandle(uniqueRef.Release());
		return Result.Success;
	}

	private static Result CommitImpl(FileSystemClient fs, U8Span mountName, [CallerMemberName] string functionName = "")
	{
		global::System.Span<byte> span = stackalloc byte[48];
		FileSystemAccessor fileSystem;
		Result result;
		if (fs.Impl.IsEnabledAccessLog())
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = fs.Impl.Find(out fileSystem, mountName);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			U8StringBuilder sb = new U8StringBuilder(span, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogName).Append(mountName).Append(34);
			span = sb.Buffer;
			fs.Impl.OutputAccessLogUnlessResultSuccess(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(span)), functionName);
		}
		else
		{
			result = fs.Impl.Find(out fileSystem, mountName);
		}
		fs.Impl.AbortIfNeeded(result, "CommitImpl");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (fs.Impl.IsEnabledAccessLog() && fileSystem.IsEnabledAccessLog())
		{
			Tick systemTick3 = fs.Hos.Os.GetSystemTick();
			result = fileSystem.Commit();
			Tick systemTick4 = fs.Hos.Os.GetSystemTick();
			fs.Impl.OutputAccessLog(result, systemTick3, systemTick4, null, new U8Span(global::System.Span<byte>.op_Implicit(span)), functionName);
		}
		else
		{
			result = fileSystem.Commit();
		}
		fs.Impl.AbortIfNeeded(result, "CommitImpl");
		return result;
	}

	public unsafe static Result Commit(this FileSystemClient fs, global::System.ReadOnlySpan<U8String> mountNames)
	{
		if (mountNames.Length < 0)
		{
			return ResultFs.InvalidCommitNameCount.Log();
		}
		if (mountNames.Length > 10)
		{
			return ResultFs.InvalidCommitNameCount.Log();
		}
		if (mountNames.Length == 0)
		{
			return Result.Success;
		}
		using SharedRef<IMultiCommitManager> sharedRef2 = default(SharedRef<IMultiCommitManager>);
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		Result result = sharedRef.Get.OpenMultiCommitManager(ref sharedRef2.Ref);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		for (int i = 0; i < mountNames.Length; i++)
		{
			result = fs.Impl.Find(out var fileSystem, *(U8String*)mountNames[i]);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			SharedRef<LibHac.FsSrv.Sf.IFileSystem> fileSystem2 = fileSystem.GetMultiCommitTarget();
			try
			{
				if (!fileSystem2.HasValue)
				{
					return ResultFs.UnsupportedCommitTarget.Log();
				}
				result = sharedRef2.Get.Add(ref fileSystem2);
				if (result.IsFailure())
				{
					return result.Miss();
				}
			}
			finally
			{
				((global::System.IDisposable)fileSystem2).Dispose();
			}
		}
		result = sharedRef2.Get.Commit();
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public static Result Commit(this FileSystemClient fs, U8Span mountName, CommitOption option)
	{
		global::System.Span<byte> span = stackalloc byte[64];
		FileSystemAccessor fileSystem2;
		Result result;
		if (fs.Impl.IsEnabledAccessLog())
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = fs.Impl.Find(out fileSystem2, mountName);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			U8StringBuilder sb = new U8StringBuilder(span, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogName).Append(mountName).Append(AccessLogStrings.LogCommitOption)
				.AppendFormat((int)option.Flags, 'X', 255);
			span = sb.Buffer;
			fs.Impl.OutputAccessLogUnlessResultSuccess(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(span)), "Commit");
		}
		else
		{
			result = fs.Impl.Find(out fileSystem2, mountName);
		}
		fs.Impl.AbortIfNeeded(result, "Commit");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (fs.Impl.IsEnabledAccessLog() && fileSystem2.IsEnabledAccessLog())
		{
			Tick systemTick3 = fs.Hos.Os.GetSystemTick();
			result = RunCommit(fs, option, fileSystem2);
			Tick systemTick4 = fs.Hos.Os.GetSystemTick();
			fs.Impl.OutputAccessLog(result, systemTick3, systemTick4, null, new U8Span(global::System.Span<byte>.op_Implicit(span)), "Commit");
		}
		else
		{
			result = RunCommit(fs, option, fileSystem2);
		}
		fs.Impl.AbortIfNeeded(result, "Commit");
		return result;
		[CompilerGenerated]
		static Result RunCommit(FileSystemClient fs, CommitOption option, FileSystemAccessor fileSystem)
		{
			if ((option.Flags & (CommitOptionFlag.ClearRestoreFlag | CommitOptionFlag.SetRestoreFlag)) == 0)
			{
				return fileSystem.Commit();
			}
			if (option.Flags != CommitOptionFlag.ClearRestoreFlag && option.Flags != CommitOptionFlag.SetRestoreFlag)
			{
				return ResultFs.InvalidCommitOption.Log();
			}
			SaveDataAttribute attribute;
			Result saveDataAttribute = fileSystem.GetSaveDataAttribute(out attribute);
			if (saveDataAttribute.IsFailure())
			{
				return saveDataAttribute.Miss();
			}
			if (attribute.ProgramId == SaveData.InvalidProgramId)
			{
				attribute.ProgramId = SaveData.AutoResolveCallerProgramId;
			}
			SaveDataExtraData extraDataMask = default(SaveDataExtraData);
			extraDataMask.Flags = SaveDataFlags.Restore;
			SaveDataExtraData extraData = default(SaveDataExtraData);
			extraDataMask.Flags = ((option.Flags == CommitOptionFlag.SetRestoreFlag) ? SaveDataFlags.Restore : SaveDataFlags.None);
			return fs.Impl.WriteSaveDataFileSystemExtraData(SaveDataSpaceId.User, attribute, in extraData, in extraDataMask);
		}
	}

	public static Result Commit(this FileSystemClient fs, U8Span mountName)
	{
		return CommitImpl(fs, mountName, "Commit");
	}

	public static Result CommitSaveData(this FileSystemClient fs, U8Span mountName)
	{
		return CommitImpl(fs, mountName, "CommitSaveData");
	}
}
