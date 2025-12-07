using System;
using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Fs.Fsa;
using LibHac.Fs.Impl;
using LibHac.FsSrv.Sf;
using LibHac.Ncm;
using LibHac.Os;

namespace LibHac.Fs.Shim;

/// <summary>
/// Contains functions for opening the logo partitions of NCA files.
/// </summary>
/// <remarks>Based on nnSdk 14.3.0</remarks>
public static class Logo
{
	public static Result MountLogo(this FileSystemClient fs, U8Span mountName, U8Span path, ContentAttributes attributes, ProgramId programId)
	{
		global::System.Span<byte> buffer = stackalloc byte[768];
		Result result;
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.System))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = Mount(fs, mountName, path, attributes, programId);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogName).Append(mountName).Append(AccessLogStrings.LogQuote)
				.Append(AccessLogStrings.LogPath)
				.Append(path)
				.Append(AccessLogStrings.LogQuote)
				.Append(AccessLogStrings.LogProgramId)
				.AppendFormat(programId.Value, 'X', 255);
			fs.Impl.OutputAccessLog(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "MountLogo");
		}
		else
		{
			result = Mount(fs, mountName, path, attributes, programId);
		}
		fs.Impl.AbortIfNeeded(result, "MountLogo");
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
		static Result Mount(FileSystemClient fs, U8Span mountName, U8Span path, ContentAttributes attributes, ProgramId programId)
		{
			Result result2 = fs.Impl.CheckMountName(mountName);
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			result2 = PathUtility.ConvertToFspPath(out var fspPath, path);
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
			SharedRef<LibHac.FsSrv.Sf.IFileSystem> baseFileSystem = default(SharedRef<LibHac.FsSrv.Sf.IFileSystem>);
			try
			{
				result2 = sharedRef.Get.OpenFileSystemWithId(ref baseFileSystem.Ref, ref fspPath, attributes, programId.Value, FileSystemProxyType.Logo);
				if (!result2.IsFailure())
				{
					using UniqueRef<LibHac.Fs.Fsa.IFileSystem> uniqueRef = new UniqueRef<LibHac.Fs.Fsa.IFileSystem>(new FileSystemServiceObjectAdapter(ref baseFileSystem));
					if (!uniqueRef.HasValue)
					{
						return ResultFs.AllocationMemoryFailedInLogoA.Log();
					}
					result2 = fs.Impl.Fs.Register(mountName, ref uniqueRef.Ref);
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
