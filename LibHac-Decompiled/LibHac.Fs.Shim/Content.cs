using System;
using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Diag;
using LibHac.Fs.Fsa;
using LibHac.Fs.Impl;
using LibHac.FsSrv.Sf;
using LibHac.Ncm;
using LibHac.Os;

namespace LibHac.Fs.Shim;

/// <summary>
/// Contains functions for mounting content file systems.
/// </summary>
/// <remarks>Based on nnSdk 14.3.0</remarks>
[SkipLocalsInit]
public static class Content
{
	private static FileSystemProxyType ConvertToFileSystemProxyType(ContentType type)
	{
		switch (type)
		{
		case ContentType.Meta:
			return FileSystemProxyType.Meta;
		case ContentType.Control:
			return FileSystemProxyType.Control;
		case ContentType.Manual:
			return FileSystemProxyType.Manual;
		case ContentType.Data:
			return FileSystemProxyType.Data;
		default:
			Abort.UnexpectedDefault("ConvertToFileSystemProxyType");
			return FileSystemProxyType.Code;
		}
	}

	private static Result MountContentImpl(FileSystemClient fs, U8Span mountName, U8Span path, ContentAttributes attributes, ulong id, ContentType contentType)
	{
		Result result = fs.Impl.CheckMountNameAcceptingReservedMountName(mountName);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		FileSystemProxyType fsType = ConvertToFileSystemProxyType(contentType);
		result = PathUtility.ConvertToFspPath(out var fspPath, path);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		SharedRef<LibHac.FsSrv.Sf.IFileSystem> baseFileSystem = default(SharedRef<LibHac.FsSrv.Sf.IFileSystem>);
		try
		{
			result = sharedRef.Get.OpenFileSystemWithId(ref baseFileSystem.Ref, ref fspPath, attributes, id, fsType);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			using UniqueRef<LibHac.Fs.Fsa.IFileSystem> uniqueRef = new UniqueRef<LibHac.Fs.Fsa.IFileSystem>(new FileSystemServiceObjectAdapter(ref baseFileSystem));
			if (!uniqueRef.HasValue)
			{
				return ResultFs.AllocationMemoryFailedInContentA.Log();
			}
			result = fs.Register(mountName, ref uniqueRef.Ref);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			return Result.Success;
		}
		finally
		{
			((global::System.IDisposable)baseFileSystem).Dispose();
		}
	}

	public static Result MountContent(this FileSystemClient fs, U8Span mountName, U8Span path, ContentAttributes attributes, ContentType contentType)
	{
		global::System.Span<byte> buffer = stackalloc byte[768];
		Result result;
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.System))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = PreMount(contentType);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			IdString idString = default(IdString);
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogName).Append(mountName).Append(AccessLogStrings.LogQuote)
				.Append(AccessLogStrings.LogPath)
				.Append(path)
				.Append(AccessLogStrings.LogQuote)
				.Append(AccessLogStrings.LogContentType)
				.Append(idString.ToString(contentType));
			fs.Impl.OutputAccessLogUnlessResultSuccess(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "MountContent");
		}
		else
		{
			result = PreMount(contentType);
		}
		fs.Impl.AbortIfNeeded(result, "MountContent");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		ProgramId programId = default(ProgramId);
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.System))
		{
			Tick systemTick3 = fs.Hos.Os.GetSystemTick();
			result = MountContentImpl(fs, mountName, path, attributes, programId.Value, contentType);
			Tick systemTick4 = fs.Hos.Os.GetSystemTick();
			IdString idString2 = default(IdString);
			U8StringBuilder sb2 = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb2.Append(AccessLogStrings.LogName).Append(mountName).Append(AccessLogStrings.LogQuote)
				.Append(AccessLogStrings.LogPath)
				.Append(path)
				.Append(AccessLogStrings.LogQuote)
				.Append(AccessLogStrings.LogProgramId)
				.AppendFormat(programId.Value, 'X', 255)
				.Append(AccessLogStrings.LogContentType)
				.Append(idString2.ToString(contentType));
			fs.Impl.OutputAccessLog(result, systemTick3, systemTick4, null, new U8Span(global::System.Span<byte>.op_Implicit(sb2.Buffer)), "MountContent");
		}
		else
		{
			result = MountContentImpl(fs, mountName, path, attributes, programId.Value, contentType);
		}
		fs.Impl.AbortIfNeeded(result, "MountContent");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.System))
		{
			fs.Impl.EnableFileSystemAccessorAccessLog(mountName);
		}
		return Result.Success;
		[CompilerGenerated]
		static Result PreMount(ContentType contentType)
		{
			if (contentType != 0)
			{
				return ResultFs.InvalidArgument.Log();
			}
			return Result.Success;
		}
	}

	public static Result MountContent(this FileSystemClient fs, U8Span mountName, U8Span path, ContentAttributes attributes, ProgramId programId, ContentType contentType)
	{
		global::System.Span<byte> buffer = stackalloc byte[768];
		Result result;
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.System))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = MountContentImpl(fs, mountName, path, attributes, programId.Value, contentType);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			IdString idString = default(IdString);
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogName).Append(mountName).Append(AccessLogStrings.LogQuote)
				.Append(AccessLogStrings.LogPath)
				.Append(path)
				.Append(AccessLogStrings.LogQuote)
				.Append(AccessLogStrings.LogProgramId)
				.AppendFormat(programId.Value, 'X', 255)
				.Append(AccessLogStrings.LogContentType)
				.Append(idString.ToString(contentType));
			buffer = sb.Buffer;
			fs.Impl.OutputAccessLog(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(buffer)), "MountContent");
		}
		else
		{
			result = MountContentImpl(fs, mountName, path, attributes, programId.Value, contentType);
		}
		fs.Impl.AbortIfNeeded(result, "MountContent");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.System))
		{
			fs.Impl.EnableFileSystemAccessorAccessLog(mountName);
		}
		return Result.Success;
	}

	public static Result MountContent(this FileSystemClient fs, U8Span mountName, U8Span path, ContentAttributes attributes, DataId dataId, ContentType contentType)
	{
		global::System.Span<byte> buffer = stackalloc byte[768];
		Result result;
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.System))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = MountContentImpl(fs, mountName, path, attributes, dataId.Value, contentType);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			IdString idString = default(IdString);
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogName).Append(mountName).Append(AccessLogStrings.LogQuote)
				.Append(AccessLogStrings.LogPath)
				.Append(path)
				.Append(AccessLogStrings.LogQuote)
				.Append(AccessLogStrings.LogDataId)
				.AppendFormat(dataId.Value, 'X', 255)
				.Append(AccessLogStrings.LogContentType)
				.Append(idString.ToString(contentType));
			fs.Impl.OutputAccessLog(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "MountContent");
		}
		else
		{
			result = MountContentImpl(fs, mountName, path, attributes, dataId.Value, contentType);
		}
		fs.Impl.AbortIfNeeded(result, "MountContent");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.System))
		{
			fs.Impl.EnableFileSystemAccessorAccessLog(mountName);
		}
		return Result.Success;
	}

	public static Result MountContent(this FileSystemClient fs, U8Span mountName, ProgramId programId, ContentType contentType)
	{
		global::System.Span<byte> buffer = stackalloc byte[768];
		Result result;
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.System))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = Mount(fs, mountName, programId, contentType);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			IdString idString = default(IdString);
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogName).Append(mountName).Append(AccessLogStrings.LogQuote)
				.Append(AccessLogStrings.LogProgramId)
				.AppendFormat(programId.Value, 'X', 255)
				.Append(AccessLogStrings.LogContentType)
				.Append(idString.ToString(contentType));
			fs.Impl.OutputAccessLog(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "MountContent");
		}
		else
		{
			result = Mount(fs, mountName, programId, contentType);
		}
		fs.Impl.AbortIfNeeded(result, "MountContent");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.System))
		{
			fs.Impl.EnableFileSystemAccessorAccessLog(mountName);
		}
		return Result.Success;
		[CompilerGenerated]
		static Result Mount(FileSystemClient fs, U8Span mountName, ProgramId programId, ContentType contentType)
		{
			Result result2 = fs.Impl.CheckMountNameAcceptingReservedMountName(mountName);
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			FileSystemProxyType fsType = ConvertToFileSystemProxyType(contentType);
			using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
			SharedRef<LibHac.FsSrv.Sf.IFileSystem> baseFileSystem = default(SharedRef<LibHac.FsSrv.Sf.IFileSystem>);
			try
			{
				result2 = sharedRef.Get.OpenFileSystemWithPatch(ref baseFileSystem.Ref, programId, fsType);
				if (!result2.IsFailure())
				{
					using UniqueRef<LibHac.Fs.Fsa.IFileSystem> uniqueRef = new UniqueRef<LibHac.Fs.Fsa.IFileSystem>(new FileSystemServiceObjectAdapter(ref baseFileSystem));
					if (!uniqueRef.HasValue)
					{
						return ResultFs.AllocationMemoryFailedInContentA.Log();
					}
					result2 = fs.Register(mountName, ref uniqueRef.Ref);
					if (result2.IsFailure())
					{
						return result2.Miss();
					}
					return Result.Success;
				}
				return result2.Miss();
			}
			finally
			{
				((global::System.IDisposable)baseFileSystem).Dispose();
			}
		}
	}
}
