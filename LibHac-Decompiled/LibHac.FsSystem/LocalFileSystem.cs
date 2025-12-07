using System;
using System.Buffers;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text.Unicode;
using System.Threading;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.FsSystem.Impl;
using LibHac.Tools.FsSystem;
using LibHac.Util;

namespace LibHac.FsSystem;

public class LocalFileSystem : IAttributeFileSystem
{
	/// <summary>
	/// Specifies the case-sensitivity of a <see cref="T:LibHac.FsSystem.LocalFileSystem" />.
	/// </summary>
	public enum PathMode
	{
		/// <summary>
		/// Uses the default case-sensitivity of the underlying file system.
		/// </summary>
		DefaultCaseSensitivity,
		/// <summary>
		/// Treats the file system as case-sensitive.
		/// </summary>
		CaseSensitive
	}

	private Path.Stored _rootPath;

	private string _rootPathUtf16;

	private readonly FileSystemClient _fsClient;

	private PathMode _mode;

	private readonly bool _useUnixTime;

	private static readonly char[] SplitChars = new char[2] { '/', '\\' };

	public LocalFileSystem()
		: this(useUnixTimeStamps: true)
	{
	}

	public LocalFileSystem(bool useUnixTimeStamps)
	{
		_useUnixTime = useUnixTimeStamps;
	}

	public LocalFileSystem(FileSystemClient fsClient, bool useUnixTimeStamps)
		: this(useUnixTimeStamps)
	{
		_fsClient = fsClient;
	}

	/// <summary>
	/// Opens a directory on local storage as an <see cref="T:LibHac.Fs.Fsa.IFileSystem" />.
	/// The directory will be created if it does not exist.
	/// </summary>
	/// <param name="rootPath">The path that will be the root of the <see cref="T:LibHac.FsSystem.LocalFileSystem" />.</param>
	public LocalFileSystem(string rootPath)
	{
		Result result = Initialize(rootPath, PathMode.DefaultCaseSensitivity, ensurePathExists: true);
		if (result.IsFailure())
		{
			throw new HorizonResultException(result, "Error creating LocalFileSystem.");
		}
	}

	public static Result Create(out LocalFileSystem fileSystem, string rootPath, PathMode pathMode = PathMode.DefaultCaseSensitivity, bool ensurePathExists = true)
	{
		UnsafeHelpers.SkipParamInit<LocalFileSystem>(out fileSystem);
		LocalFileSystem localFileSystem = new LocalFileSystem();
		Result result = localFileSystem.Initialize(rootPath, pathMode, ensurePathExists);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		fileSystem = localFileSystem;
		return Result.Success;
	}

	public Result Initialize(string rootPath, PathMode pathMode, bool ensurePathExists)
	{
		if (rootPath == null)
		{
			return ResultFs.NullptrArgument.Log();
		}
		_mode = pathMode;
		if (string.IsNullOrEmpty(rootPath))
		{
			Path path = new Path();
			try
			{
				Result result = path.InitializeAsEmpty();
				if (result.IsFailure())
				{
					return result.Miss();
				}
				result = _rootPath.Initialize(ref path);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				return Result.Success;
			}
			finally
			{
				path.Dispose();
			}
		}
		string fullPath;
		try
		{
			fullPath = Path.GetFullPath(rootPath);
		}
		catch (PathTooLongException)
		{
			return ResultFs.TooLongPath.Log();
		}
		catch (global::System.Exception)
		{
			return ResultFs.InvalidCharacter.Log();
		}
		if (!Directory.Exists(fullPath))
		{
			if (!ensurePathExists || File.Exists(fullPath))
			{
				return ResultFs.PathNotFound.Log();
			}
			try
			{
				Directory.CreateDirectory(fullPath);
			}
			catch (global::System.Exception ex2) when (ex2.HResult < 0)
			{
				return HResult.HResultToHorizonResult(ex2.HResult).Log();
			}
		}
		global::System.ReadOnlySpan<byte> span = StringUtils.StringToUtf8(fullPath);
		Path path2 = new Path();
		try
		{
			Result result;
			if (span.At(0) == 47 && span.At(1) != 47)
			{
				result = path2.Initialize(span);
				if (result.IsFailure())
				{
					return result.Miss();
				}
			}
			else
			{
				result = path2.InitializeWithReplaceUnc(span);
				if (result.IsFailure())
				{
					return result.Miss();
				}
			}
			PathFlags flags = default(PathFlags);
			flags.AllowWindowsPath();
			flags.AllowRelativePath();
			flags.AllowEmptyPath();
			result = path2.Normalize(flags);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = _rootPath.Initialize(ref path2);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			_rootPathUtf16 = ((object)_rootPath).ToString();
			return Result.Success;
		}
		finally
		{
			path2.Dispose();
		}
	}

	private Result ResolveFullPath(out string outFullPath, [In][RequiresLocation] ref Path path, bool checkCaseSensitivity)
	{
		UnsafeHelpers.SkipParamInit<string>(out outFullPath);
		Path path2 = new Path();
		try
		{
			Result result = path2.Initialize(path.GetString());
			if (result.IsFailure())
			{
				return result.Miss();
			}
			PathFlags flags = default(PathFlags);
			flags.AllowWindowsPath();
			flags.AllowRelativePath();
			flags.AllowEmptyPath();
			result = path2.Normalize(flags);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			Path path3 = _rootPath.DangerousGetPath();
			try
			{
				using Path path4 = new Path();
				result = path4.Combine(ref path3, ref path2);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				string text = ((object)path4).ToString();
				if (_mode == PathMode.CaseSensitive && checkCaseSensitivity)
				{
					result = CheckPathCaseSensitively(text);
					if (result.IsFailure())
					{
						return result.Miss();
					}
				}
				outFullPath = text;
				return Result.Success;
			}
			finally
			{
				path3.Dispose();
			}
		}
		finally
		{
			path2.Dispose();
		}
	}

	protected override Result DoGetFileAttributes(out NxFileAttributes attributes, [In][RequiresLocation] ref Path path)
	{
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0043: Invalid comparison between Unknown and I4
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		UnsafeHelpers.SkipParamInit<NxFileAttributes>(out attributes);
		Result result = ResolveFullPath(out var outFullPath, ref path, checkCaseSensitivity: true);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = GetFileInfo(out var fileInfo, outFullPath);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if ((int)((FileSystemInfo)fileInfo).Attributes == -1)
		{
			return ResultFs.PathNotFound.Log();
		}
		attributes = ((FileSystemInfo)fileInfo).Attributes.ToNxAttributes();
		return Result.Success;
	}

	protected override Result DoSetFileAttributes([In][RequiresLocation] ref Path path, NxFileAttributes attributes)
	{
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Invalid comparison between Unknown and I4
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		Result result = ResolveFullPath(out var outFullPath, ref path, checkCaseSensitivity: true);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = GetFileInfo(out var fileInfo, outFullPath);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if ((int)((FileSystemInfo)fileInfo).Attributes == -1)
		{
			return ResultFs.PathNotFound.Log();
		}
		FileAttributes attributes2 = ((FileSystemInfo)fileInfo).Attributes.ApplyNxAttributes(attributes);
		try
		{
			((FileSystemInfo)fileInfo).Attributes = attributes2;
		}
		catch (IOException)
		{
			return ResultFs.PathNotFound.Log();
		}
		return Result.Success;
	}

	protected override Result DoGetFileSize(out long fileSize, [In][RequiresLocation] ref Path path)
	{
		UnsafeHelpers.SkipParamInit<long>(out fileSize);
		Result result = ResolveFullPath(out var outFullPath, ref path, checkCaseSensitivity: true);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = GetFileInfo(out var fileInfo, outFullPath);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return GetSizeInternal(out fileSize, fileInfo);
	}

	protected override Result DoCreateDirectory([In][RequiresLocation] ref Path path)
	{
		return DoCreateDirectory(ref path, NxFileAttributes.None);
	}

	protected override Result DoCreateDirectory([In][RequiresLocation] ref Path path, NxFileAttributes archiveAttribute)
	{
		Result result = ResolveFullPath(out var outFullPath, ref path, checkCaseSensitivity: false);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = GetDirInfo(out var directoryInfo, outFullPath);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (((FileSystemInfo)directoryInfo).Exists)
		{
			return ResultFs.PathAlreadyExists.Log();
		}
		DirectoryInfo parent = directoryInfo.Parent;
		if (parent == null || !((FileSystemInfo)parent).Exists)
		{
			return ResultFs.PathNotFound.Log();
		}
		return CreateDirInternal(directoryInfo, archiveAttribute);
	}

	protected override Result DoCreateFile([In][RequiresLocation] ref Path path, long size, CreateFileOptions option)
	{
		Result result = ResolveFullPath(out var outFullPath, ref path, checkCaseSensitivity: false);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = GetFileInfo(out var fileInfo, outFullPath);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (((FileSystemInfo)fileInfo).Exists)
		{
			return ResultFs.PathAlreadyExists.Log();
		}
		DirectoryInfo directory = fileInfo.Directory;
		if (directory == null || !((FileSystemInfo)directory).Exists)
		{
			return ResultFs.PathNotFound.Log();
		}
		result = CreateFileInternal(out var file, fileInfo);
		FileStream val = file;
		try
		{
			if (result.IsFailure())
			{
				return result.Miss();
			}
			return SetStreamLengthInternal((Stream)(object)file, size);
		}
		finally
		{
			((global::System.IDisposable)val)?.Dispose();
		}
	}

	protected override Result DoDeleteDirectory([In][RequiresLocation] ref Path path)
	{
		Result result = ResolveFullPath(out var outFullPath, ref path, checkCaseSensitivity: true);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = GetDirInfo(out var dir, outFullPath);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return TargetLockedAvoidance.RetryToAvoidTargetLocked(() => DeleteDirectoryInternal(dir, recursive: false), _fsClient);
	}

	protected override Result DoDeleteDirectoryRecursively([In][RequiresLocation] ref Path path)
	{
		Result result = ResolveFullPath(out var outFullPath, ref path, checkCaseSensitivity: true);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = GetDirInfo(out var dir, outFullPath);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return TargetLockedAvoidance.RetryToAvoidTargetLocked(() => DeleteDirectoryInternal(dir, recursive: true), _fsClient);
	}

	protected override Result DoCleanDirectoryRecursively([In][RequiresLocation] ref Path path)
	{
		Result result = ResolveFullPath(out var outFullPath, ref path, checkCaseSensitivity: true);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = GetDirInfo(out var directoryInfo, outFullPath);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return CleanDirectoryInternal(directoryInfo, _fsClient);
	}

	protected override Result DoDeleteFile([In][RequiresLocation] ref Path path)
	{
		Result result = ResolveFullPath(out var outFullPath, ref path, checkCaseSensitivity: true);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = GetFileInfo(out var file, outFullPath);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return TargetLockedAvoidance.RetryToAvoidTargetLocked(() => DeleteFileInternal(file), _fsClient);
	}

	protected override Result DoOpenDirectory(ref UniqueRef<IDirectory> outDirectory, [In][RequiresLocation] ref Path path, OpenDirectoryMode mode)
	{
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		Result result = ResolveFullPath(out var outFullPath, ref path, checkCaseSensitivity: true);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = GetDirInfo(out var dirInfo, outFullPath);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (!((global::System.Enum)((FileSystemInfo)dirInfo).Attributes).HasFlag((global::System.Enum)(object)(FileAttributes)16))
		{
			return ResultFs.PathNotFound.Log();
		}
		IDirectory dirTemp = null;
		result = TargetLockedAvoidance.RetryToAvoidTargetLocked(() => OpenDirectoryInternal(out dirTemp, mode, dirInfo), _fsClient);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		outDirectory.Reset(dirTemp);
		return Result.Success;
	}

	protected override Result DoOpenFile(ref UniqueRef<IFile> outFile, [In][RequiresLocation] ref Path path, OpenMode mode)
	{
		Result result = ResolveFullPath(out var fullPath, ref path, checkCaseSensitivity: true);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = GetEntryType(out var entryType, ref path);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (entryType == DirectoryEntryType.Directory)
		{
			return ResultFs.PathNotFound.Log();
		}
		FileStream fileStream = null;
		result = TargetLockedAvoidance.RetryToAvoidTargetLocked(() => OpenFileInternal(out fileStream, fullPath, mode), _fsClient);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		outFile.Reset(new LocalFile(fileStream, mode));
		return Result.Success;
	}

	protected override Result DoRenameDirectory([In][RequiresLocation] ref Path currentPath, [In][RequiresLocation] ref Path newPath)
	{
		Result result = ResolveFullPath(out var outFullPath, ref currentPath, checkCaseSensitivity: true);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = ResolveFullPath(out var outFullPath2, ref newPath, checkCaseSensitivity: false);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (outFullPath == outFullPath2)
		{
			return Result.Success;
		}
		result = GetDirInfo(out var currentDirInfo, outFullPath);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = GetDirInfo(out var newDirInfo, outFullPath2);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return TargetLockedAvoidance.RetryToAvoidTargetLocked(() => RenameDirInternal(currentDirInfo, newDirInfo), _fsClient);
	}

	protected override Result DoRenameFile([In][RequiresLocation] ref Path currentPath, [In][RequiresLocation] ref Path newPath)
	{
		Result result = ResolveFullPath(out var outFullPath, ref currentPath, checkCaseSensitivity: true);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = ResolveFullPath(out var outFullPath2, ref newPath, checkCaseSensitivity: false);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (outFullPath == outFullPath2)
		{
			return Result.Success;
		}
		result = GetFileInfo(out var currentFileInfo, outFullPath);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = GetFileInfo(out var newFileInfo, outFullPath2);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return TargetLockedAvoidance.RetryToAvoidTargetLocked(() => RenameFileInternal(currentFileInfo, newFileInfo), _fsClient);
	}

	protected override Result DoGetEntryType(out DirectoryEntryType entryType, [In][RequiresLocation] ref Path path)
	{
		UnsafeHelpers.SkipParamInit<DirectoryEntryType>(out entryType);
		Result result = ResolveFullPath(out var outFullPath, ref path, checkCaseSensitivity: true);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = GetDirInfo(out var directoryInfo, outFullPath);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (((FileSystemInfo)directoryInfo).Exists)
		{
			entryType = DirectoryEntryType.Directory;
			return Result.Success;
		}
		result = GetFileInfo(out var fileInfo, outFullPath);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (((FileSystemInfo)fileInfo).Exists)
		{
			entryType = DirectoryEntryType.File;
			return Result.Success;
		}
		return ResultFs.PathNotFound.Log();
	}

	protected override Result DoGetFileTimeStampRaw(out FileTimeStampRaw timeStamp, [In][RequiresLocation] ref Path path)
	{
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		//IL_0066: Unknown result type (might be due to invalid IL or missing references)
		//IL_007b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0080: Unknown result type (might be due to invalid IL or missing references)
		//IL_0095: Unknown result type (might be due to invalid IL or missing references)
		//IL_009a: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ea: Unknown result type (might be due to invalid IL or missing references)
		UnsafeHelpers.SkipParamInit<FileTimeStampRaw>(out timeStamp);
		Result result = ResolveFullPath(out var outFullPath, ref path, checkCaseSensitivity: true);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = GetFileInfo(out var fileInfo, outFullPath);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (!((FileSystemInfo)fileInfo).Exists)
		{
			return ResultFs.PathNotFound.Log();
		}
		DateTimeOffset val;
		if (_useUnixTime)
		{
			val = new DateTimeOffset(((FileSystemInfo)fileInfo).CreationTimeUtc);
			timeStamp.Created = ((DateTimeOffset)(ref val)).ToUnixTimeSeconds();
			val = new DateTimeOffset(((FileSystemInfo)fileInfo).LastAccessTimeUtc);
			timeStamp.Accessed = ((DateTimeOffset)(ref val)).ToUnixTimeSeconds();
			val = new DateTimeOffset(((FileSystemInfo)fileInfo).LastWriteTimeUtc);
			timeStamp.Modified = ((DateTimeOffset)(ref val)).ToUnixTimeSeconds();
		}
		else
		{
			val = new DateTimeOffset(((FileSystemInfo)fileInfo).CreationTimeUtc);
			timeStamp.Created = ((DateTimeOffset)(ref val)).ToFileTime();
			val = new DateTimeOffset(((FileSystemInfo)fileInfo).LastAccessTimeUtc);
			timeStamp.Accessed = ((DateTimeOffset)(ref val)).ToFileTime();
			val = new DateTimeOffset(((FileSystemInfo)fileInfo).LastWriteTimeUtc);
			timeStamp.Modified = ((DateTimeOffset)(ref val)).ToFileTime();
		}
		timeStamp.IsLocalTime = false;
		return Result.Success;
	}

	protected override Result DoGetFreeSpaceSize(out long freeSpace, [In][RequiresLocation] ref Path path)
	{
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		UnsafeHelpers.SkipParamInit<long>(out freeSpace);
		string outFullPath;
		Result result = ResolveFullPath(out outFullPath, ref path, checkCaseSensitivity: true);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		freeSpace = new DriveInfo(outFullPath).AvailableFreeSpace;
		return Result.Success;
	}

	protected override Result DoGetTotalSpaceSize(out long totalSpace, [In][RequiresLocation] ref Path path)
	{
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		UnsafeHelpers.SkipParamInit<long>(out totalSpace);
		string outFullPath;
		Result result = ResolveFullPath(out outFullPath, ref path, checkCaseSensitivity: true);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		totalSpace = new DriveInfo(outFullPath).TotalSize;
		return Result.Success;
	}

	protected override Result DoGetFileSystemAttribute(out FileSystemAttribute outAttribute)
	{
		outAttribute = default(FileSystemAttribute);
		outAttribute.Utf16DirectoryNameLengthMax = 255;
		outAttribute.Utf16DirectoryNameLengthMaxHasValue = true;
		outAttribute.Utf16FileNameLengthMax = 255;
		outAttribute.Utf16FileNameLengthMaxHasValue = true;
		outAttribute.Utf16DirectoryPathLengthMax = 259;
		outAttribute.Utf16DirectoryPathLengthMaxHasValue = true;
		outAttribute.Utf16FilePathLengthMax = 259;
		outAttribute.Utf16FilePathLengthMaxHasValue = true;
		outAttribute.Utf16CreateDirectoryPathLengthMax = 247;
		outAttribute.Utf16CreateDirectoryPathLengthMaxHasValue = true;
		outAttribute.Utf16DeleteDirectoryPathLengthMax = 259;
		outAttribute.Utf16DeleteDirectoryPathLengthMaxHasValue = true;
		outAttribute.Utf16RenameSourceDirectoryPathLengthMax = 247;
		outAttribute.Utf16RenameSourceDirectoryPathLengthMaxHasValue = true;
		outAttribute.Utf16RenameDestinationDirectoryPathLengthMax = 247;
		outAttribute.Utf16RenameDestinationDirectoryPathLengthMaxHasValue = true;
		outAttribute.Utf16OpenDirectoryPathLengthMax = 259;
		outAttribute.Utf16OpenDirectoryPathLengthMaxHasValue = true;
		int length = _rootPath.GetLength();
		ulong outCount;
		Result result = Utility.CountUtf16CharacterForUtf8String(out outCount, _rootPath.GetString());
		if (result.IsFailure())
		{
			return result.Miss();
		}
		Utility.SubtractAllPathLengthMax(ref outAttribute, length);
		Utility.SubtractAllUtf16CountMax(ref outAttribute, (int)outCount);
		return Result.Success;
	}

	protected override Result DoCommit()
	{
		return Result.Success;
	}

	protected override Result DoQueryEntry(global::System.Span<byte> outBuffer, global::System.ReadOnlySpan<byte> inBuffer, QueryId queryId, [In][RequiresLocation] ref Path path)
	{
		return ResultFs.UnsupportedOperation.Log();
	}

	internal static FileAccess GetFileAccess(OpenMode mode)
	{
		return (FileAccess)(mode & OpenMode.ReadWrite);
	}

	internal static FileShare GetFileShare(OpenMode mode)
	{
		if (((global::System.Enum)mode).HasFlag((global::System.Enum)OpenMode.Write))
		{
			return (FileShare)1;
		}
		return (FileShare)3;
	}

	internal static Result OpenFileInternal(out FileStream stream, string path, OpenMode mode)
	{
		//IL_0004: Unknown result type (might be due to invalid IL or missing references)
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Expected O, but got Unknown
		try
		{
			stream = new FileStream(path, (FileMode)3, GetFileAccess(mode), GetFileShare(mode));
			return Result.Success;
		}
		catch (global::System.Exception ex) when (ex.HResult < 0)
		{
			UnsafeHelpers.SkipParamInit<FileStream>(out stream);
			return HResult.HResultToHorizonResult(ex.HResult).Log();
		}
	}

	private static Result OpenDirectoryInternal(out IDirectory directory, OpenDirectoryMode mode, DirectoryInfo dirInfo)
	{
		try
		{
			global::System.Collections.Generic.IEnumerator<FileSystemInfo> enumerator = dirInfo.EnumerateFileSystemInfos().GetEnumerator();
			directory = new LocalDirectory(enumerator, dirInfo, mode);
			return Result.Success;
		}
		catch (global::System.Exception ex) when (ex.HResult < 0)
		{
			UnsafeHelpers.SkipParamInit<IDirectory>(out directory);
			return HResult.HResultToHorizonResult(ex.HResult).Log();
		}
	}

	private static Result GetSizeInternal(out long fileSize, FileInfo file)
	{
		UnsafeHelpers.SkipParamInit<long>(out fileSize);
		try
		{
			fileSize = file.Length;
			return Result.Success;
		}
		catch (global::System.Exception ex) when (ex.HResult < 0)
		{
			return HResult.HResultToHorizonResult(ex.HResult).Log();
		}
	}

	private static Result CreateFileInternal(out FileStream file, FileInfo fileInfo)
	{
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Expected O, but got Unknown
		UnsafeHelpers.SkipParamInit<FileStream>(out file);
		try
		{
			file = new FileStream(((FileSystemInfo)fileInfo).FullName, (FileMode)1, (FileAccess)3);
		}
		catch (global::System.Exception ex) when (ex.HResult < 0)
		{
			return HResult.HResultToHorizonResult(ex.HResult).Log();
		}
		return Result.Success;
	}

	private static Result SetStreamLengthInternal(Stream stream, long size)
	{
		try
		{
			stream.SetLength(size);
		}
		catch (global::System.Exception ex) when (ex.HResult < 0)
		{
			return HResult.HResultToHorizonResult(ex.HResult).Log();
		}
		return Result.Success;
	}

	private static Result CleanDirectoryInternal(DirectoryInfo dir, FileSystemClient fsClient)
	{
		try
		{
			global::System.Collections.Generic.IEnumerator<FileInfo> enumerator = dir.EnumerateFiles().GetEnumerator();
			try
			{
				while (((global::System.Collections.IEnumerator)enumerator).MoveNext())
				{
					FileInfo fileInfo = enumerator.Current;
					Result result = TargetLockedAvoidance.RetryToAvoidTargetLocked(() => DeleteFileInternal(fileInfo), fsClient);
					if (result.IsFailure())
					{
						return result.Miss();
					}
				}
			}
			finally
			{
				((global::System.IDisposable)enumerator)?.Dispose();
			}
			global::System.Collections.Generic.IEnumerator<DirectoryInfo> enumerator2 = dir.EnumerateDirectories().GetEnumerator();
			try
			{
				while (((global::System.Collections.IEnumerator)enumerator2).MoveNext())
				{
					DirectoryInfo dirInfo = enumerator2.Current;
					Result result2 = TargetLockedAvoidance.RetryToAvoidTargetLocked(() => DeleteDirectoryInternal(dirInfo, recursive: true), fsClient);
					if (result2.IsFailure())
					{
						return result2.Miss();
					}
				}
			}
			finally
			{
				((global::System.IDisposable)enumerator2)?.Dispose();
			}
		}
		catch (global::System.Exception ex) when (ex.HResult < 0)
		{
			return HResult.HResultToHorizonResult(ex.HResult).Log();
		}
		return Result.Success;
	}

	private static Result DeleteDirectoryInternal(DirectoryInfo dir, bool recursive)
	{
		//IL_0074: Unknown result type (might be due to invalid IL or missing references)
		//IL_008d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0094: Unknown result type (might be due to invalid IL or missing references)
		if (!((FileSystemInfo)dir).Exists)
		{
			return ResultFs.PathNotFound.Log();
		}
		try
		{
			try
			{
				dir.Delete(recursive);
			}
			catch (global::System.Exception ex) when (((Func<bool>)delegate
			{
				// Could not convert BlockContainer to single expression
				int hResult = ex.HResult;
				return ((hResult == -2147024891 || hResult == -2146232800) ? 1 : 0) != 0;
			}).Invoke())
			{
				if (recursive)
				{
					Result result = DeleteDirectoryRecursivelyWithReadOnly(dir);
					if (result.IsFailure())
					{
						return result.Miss();
					}
				}
				else
				{
					if (((global::System.Enum)((FileSystemInfo)dir).Attributes).HasFlag((global::System.Enum)(object)(FileAttributes)1))
					{
						((FileSystemInfo)dir).Attributes = (FileAttributes)(((FileSystemInfo)dir).Attributes & -2);
					}
					dir.Delete(false);
				}
			}
		}
		catch (global::System.Exception ex2) when (ex2.HResult < 0)
		{
			return HResult.HResultToHorizonResult(ex2.HResult).Log();
		}
		return EnsureDeleted((FileSystemInfo)(object)dir);
	}

	private static Result DeleteFileInternal(FileInfo file)
	{
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0057: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		if (!((FileSystemInfo)file).Exists)
		{
			return ResultFs.PathNotFound.Log();
		}
		try
		{
			try
			{
				((FileSystemInfo)file).Delete();
			}
			catch (object obj) when (((Func<bool>)delegate
			{
				// Could not convert BlockContainer to single expression
				object obj2 = ((obj is UnauthorizedAccessException) ? obj : null);
				return obj2 != null && ((global::System.Exception)obj2).HResult == -2147024891;
			}).Invoke())
			{
				if (((global::System.Enum)((FileSystemInfo)file).Attributes).HasFlag((global::System.Enum)(object)(FileAttributes)1))
				{
					((FileSystemInfo)file).Attributes = (FileAttributes)(((FileSystemInfo)file).Attributes & -2);
				}
				((FileSystemInfo)file).Delete();
			}
		}
		catch (global::System.Exception ex) when (ex.HResult < 0)
		{
			return HResult.HResultToHorizonResult(ex.HResult).Log();
		}
		return EnsureDeleted((FileSystemInfo)(object)file);
	}

	private static Result DeleteDirectoryRecursivelyWithReadOnly(DirectoryInfo rootDir)
	{
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c4: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			global::System.Collections.Generic.IEnumerator<FileSystemInfo> enumerator = rootDir.EnumerateFileSystemInfos().GetEnumerator();
			try
			{
				while (((global::System.Collections.IEnumerator)enumerator).MoveNext())
				{
					FileSystemInfo current = enumerator.Current;
					FileInfo val = (FileInfo)(object)((current is FileInfo) ? current : null);
					if (val != null)
					{
						if (((global::System.Enum)((FileSystemInfo)val).Attributes).HasFlag((global::System.Enum)(object)(FileAttributes)1))
						{
							((FileSystemInfo)val).Attributes = (FileAttributes)(((FileSystemInfo)val).Attributes & -2);
						}
						((FileSystemInfo)val).Delete();
						continue;
					}
					DirectoryInfo val2 = (DirectoryInfo)(object)((current is DirectoryInfo) ? current : null);
					if (val2 != null)
					{
						Result result = DeleteDirectoryRecursivelyWithReadOnly(val2);
						if (!result.IsFailure())
						{
							continue;
						}
						return result.Miss();
					}
					return ResultFs.UnexpectedInLocalFileSystemF.Log();
				}
			}
			finally
			{
				((global::System.IDisposable)enumerator)?.Dispose();
			}
			if (((global::System.Enum)((FileSystemInfo)rootDir).Attributes).HasFlag((global::System.Enum)(object)(FileAttributes)1))
			{
				((FileSystemInfo)rootDir).Attributes = (FileAttributes)(((FileSystemInfo)rootDir).Attributes & -2);
			}
			rootDir.Delete(true);
		}
		catch (global::System.Exception ex) when (ex.HResult < 0)
		{
			return HResult.HResultToHorizonResult(ex.HResult).Log();
		}
		return Result.Success;
	}

	private static Result CreateDirInternal(DirectoryInfo dir, NxFileAttributes attributes)
	{
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			dir.Create();
			((FileSystemInfo)dir).Refresh();
			if (((global::System.Enum)attributes).HasFlag((global::System.Enum)NxFileAttributes.Archive))
			{
				((FileSystemInfo)dir).Attributes = (FileAttributes)(((FileSystemInfo)dir).Attributes | 0x20);
			}
		}
		catch (global::System.Exception ex) when (ex.HResult < 0)
		{
			return HResult.HResultToHorizonResult(ex.HResult).Log();
		}
		return Result.Success;
	}

	private static Result RenameDirInternal(DirectoryInfo source, DirectoryInfo dest)
	{
		if (!((FileSystemInfo)source).Exists)
		{
			return ResultFs.PathNotFound.Log();
		}
		if (((FileSystemInfo)dest).Exists)
		{
			return ResultFs.PathAlreadyExists.Log();
		}
		try
		{
			source.MoveTo(((FileSystemInfo)dest).FullName);
		}
		catch (global::System.Exception ex) when (ex.HResult < 0)
		{
			return HResult.HResultToHorizonResult(ex.HResult).Log();
		}
		return Result.Success;
	}

	private static Result RenameFileInternal(FileInfo source, FileInfo dest)
	{
		if (!((FileSystemInfo)source).Exists)
		{
			return ResultFs.PathNotFound.Log();
		}
		if (((FileSystemInfo)dest).Exists)
		{
			return ResultFs.PathAlreadyExists.Log();
		}
		try
		{
			source.MoveTo(((FileSystemInfo)dest).FullName);
		}
		catch (global::System.Exception ex) when (ex.HResult < 0)
		{
			return HResult.HResultToHorizonResult(ex.HResult).Log();
		}
		return Result.Success;
	}

	private static Result GetFileInfo(out FileInfo fileInfo, string path)
	{
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_000e: Expected O, but got Unknown
		UnsafeHelpers.SkipParamInit<FileInfo>(out fileInfo);
		try
		{
			fileInfo = new FileInfo(path);
			return Result.Success;
		}
		catch (global::System.Exception ex) when (ex.HResult < 0)
		{
			return HResult.HResultToHorizonResult(ex.HResult).Log();
		}
	}

	private static Result GetDirInfo(out DirectoryInfo directoryInfo, string path)
	{
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_000e: Expected O, but got Unknown
		UnsafeHelpers.SkipParamInit<DirectoryInfo>(out directoryInfo);
		try
		{
			directoryInfo = new DirectoryInfo(path);
			return Result.Success;
		}
		catch (global::System.Exception ex) when (ex.HResult < 0)
		{
			return HResult.HResultToHorizonResult(ex.HResult).Log();
		}
	}

	private static Result EnsureDeleted(FileSystemInfo entry)
	{
		for (int i = 0; i < 1000; i++)
		{
			entry.Refresh();
			if (!entry.Exists)
			{
				return Result.Success;
			}
		}
		for (int j = 0; j < 100; j++)
		{
			Thread.Sleep(10);
			entry.Refresh();
			if (!entry.Exists)
			{
				return Result.Success;
			}
		}
		return ResultFs.TargetLocked.Log();
	}

	public static Result GetCaseSensitivePath(out int bytesWritten, global::System.Span<byte> buffer, U8Span path, U8Span workingDirectoryPath)
	{
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_0066: Invalid comparison between Unknown and I4
		//IL_0077: Unknown result type (might be due to invalid IL or missing references)
		//IL_007a: Invalid comparison between Unknown and I4
		//IL_007c: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Invalid comparison between Unknown and I4
		UnsafeHelpers.SkipParamInit<int>(out bytesWritten);
		string path2 = StringUtils.Utf8ZToString(path);
		string workingDirectoryPath2 = StringUtils.Utf8ZToString(workingDirectoryPath);
		string caseSensitivePath;
		int rootPathLength;
		Result caseSensitivePathFull = GetCaseSensitivePathFull(out caseSensitivePath, out rootPathLength, path2, workingDirectoryPath2);
		if (caseSensitivePathFull.IsFailure())
		{
			return caseSensitivePathFull.Miss();
		}
		int num = default(int);
		int num2 = default(int);
		OperationStatus val = Utf8.FromUtf16(MemoryExtensions.AsSpan(caseSensitivePath, rootPathLength), buffer.Slice(0, buffer.Length - 1), ref num, ref num2, true, true);
		if ((int)val == 1)
		{
			return ResultFs.TooLongPath.Log();
		}
		if ((int)val == 3 || (int)val == 2)
		{
			return ResultFs.InvalidCharacter.Log();
		}
		buffer[num2] = 0;
		bytesWritten = num2;
		return Result.Success;
	}

	private Result CheckPathCaseSensitively(string path)
	{
		string caseSensitivePath;
		int rootPathLength;
		Result caseSensitivePathFull = GetCaseSensitivePathFull(out caseSensitivePath, out rootPathLength, path, _rootPathUtf16);
		if (caseSensitivePathFull.IsFailure())
		{
			return caseSensitivePathFull.Miss();
		}
		if (path.Length != caseSensitivePath.Length)
		{
			return ResultFs.PathNotFound.Log();
		}
		for (int i = 0; i < path.Length; i++)
		{
			if (path[i] != caseSensitivePath[i] && (!WindowsPath.IsDosDelimiterW(path[i]) || !WindowsPath.IsDosDelimiterW(caseSensitivePath[i])))
			{
				return ResultFs.PathNotFound.Log();
			}
		}
		return Result.Success;
	}

	private static Result GetCaseSensitivePathFull(out string caseSensitivePath, out int rootPathLength, string path, string workingDirectoryPath)
	{
		caseSensitivePath = null;
		UnsafeHelpers.SkipParamInit<int>(out rootPathLength);
		string path2;
		int num;
		if (WindowsPath.IsWindowsPathW(string.op_Implicit(path)))
		{
			path2 = path;
			num = 0;
		}
		else
		{
			num = ((!WindowsPath.IsDosDelimiterW(workingDirectoryPath[workingDirectoryPath.Length - 1])) ? workingDirectoryPath.Length : (workingDirectoryPath.Length - 1));
			path2 = Combine(workingDirectoryPath, path);
		}
		Result correctCasedPath = GetCorrectCasedPath(out caseSensitivePath, path2);
		if (correctCasedPath.IsFailure())
		{
			return correctCasedPath.Miss();
		}
		rootPathLength = num;
		return Result.Success;
	}

	private static string Combine(string path1, string path2)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		if (path1 == null || path2 == null)
		{
			throw new NullReferenceException();
		}
		if (string.IsNullOrEmpty(path1))
		{
			return path2;
		}
		if (string.IsNullOrEmpty(path2))
		{
			return path1;
		}
		bool flag = WindowsPath.IsDosDelimiterW(path1[path1.Length - 1]);
		bool flag2 = WindowsPath.IsDosDelimiterW(path2[0]);
		if (!flag && !flag2)
		{
			return path1 + (byte)47 + path2;
		}
		if (flag ^ flag2)
		{
			return path1 + path2;
		}
		return string.Concat(string.op_Implicit(path1), MemoryExtensions.AsSpan(path2, 1));
	}

	public static Result GetCorrectCasedPath(out string casedPath, string path)
	{
		UnsafeHelpers.SkipParamInit<string>(out casedPath);
		string text = string.Empty;
		int num = 0;
		if (WindowsPath.IsUncPathW(string.op_Implicit(path)))
		{
			num = 4;
		}
		string[] array = path.Split(SplitChars);
		foreach (string text2 in array)
		{
			if (num-- > 0)
			{
				text = text + text2 + "/";
				continue;
			}
			if (string.IsNullOrEmpty(text))
			{
				text = text2 + "/";
				continue;
			}
			if (string.IsNullOrEmpty(text2))
			{
				if (!text.EndsWith('/'))
				{
					text += "/";
				}
				break;
			}
			if (text2.Contains('~'))
			{
				text = text + "/" + text2;
				continue;
			}
			try
			{
				string[] fileSystemEntries = Directory.GetFileSystemEntries(text, text2);
				if (fileSystemEntries.Length != 0)
				{
					int num2 = fileSystemEntries[0].LastIndexOf('\\');
					if (num2 == -1)
					{
						num2 = fileSystemEntries[0].LastIndexOf('/');
						text += fileSystemEntries[0].Substring(num2 + 1);
					}
					else
					{
						text = text + "/" + fileSystemEntries[0].Substring(num2 + 1);
					}
					continue;
				}
				return ResultFs.PathNotFound.Log();
			}
			catch
			{
				return ResultFs.PathNotFound.Log();
			}
		}
		casedPath = text;
		return Result.Success;
	}
}
