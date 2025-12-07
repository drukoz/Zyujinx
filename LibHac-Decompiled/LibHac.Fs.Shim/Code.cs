using System;
using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Fs.Fsa;
using LibHac.Fs.Impl;
using LibHac.FsSrv.Sf;
using LibHac.Ncm;
using LibHac.Os;
using LibHac.Sf;

namespace LibHac.Fs.Shim;

/// <summary>
/// Contains functions for mounting code file systems.
/// </summary>
/// <remarks>Based on nnSdk 14.3.0</remarks>
[SkipLocalsInit]
public static class Code
{
	public static Result MountCode(this FileSystemClient fs, out CodeVerificationData verificationData, U8Span mountName, U8Span path, ContentAttributes attributes, ProgramId programId)
	{
		Result result;
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.System))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = Mount(fs, out verificationData, mountName, path, attributes, programId);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			global::System.Span<byte> buffer = stackalloc byte[768];
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogName).Append(mountName).Append(AccessLogStrings.LogQuote)
				.Append(AccessLogStrings.LogPath)
				.Append(path)
				.Append(AccessLogStrings.LogQuote)
				.Append(AccessLogStrings.LogProgramId)
				.AppendFormat(programId.Value, 'X', 255);
			fs.Impl.OutputAccessLog(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "MountCode");
		}
		else
		{
			result = Mount(fs, out verificationData, mountName, path, attributes, programId);
		}
		fs.Impl.AbortIfNeeded(result, "MountCode");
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
		static Result Mount(FileSystemClient fs, out CodeVerificationData verificationData, U8Span mountName, U8Span path, ContentAttributes attributes, ProgramId programId)
		{
			UnsafeHelpers.SkipParamInit<CodeVerificationData>(out verificationData);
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
			using SharedRef<IFileSystemProxyForLoader> sharedRef = fs.Impl.GetFileSystemProxyForLoaderServiceObject();
			result2 = sharedRef.Get.SetCurrentProcess(fs.Hos.Os.GetCurrentProcessId().Value);
			if (!result2.IsFailure())
			{
				SharedRef<LibHac.FsSrv.Sf.IFileSystem> baseFileSystem = default(SharedRef<LibHac.FsSrv.Sf.IFileSystem>);
				try
				{
					result2 = sharedRef.Get.OpenCodeFileSystem(ref baseFileSystem.Ref, OutBuffer.FromStruct(ref verificationData), ref fspPath, attributes, programId);
					if (!result2.IsFailure())
					{
						using UniqueRef<LibHac.Fs.Fsa.IFileSystem> uniqueRef = new UniqueRef<LibHac.Fs.Fsa.IFileSystem>(new FileSystemServiceObjectAdapter(ref baseFileSystem));
						if (!uniqueRef.HasValue)
						{
							return ResultFs.AllocationMemoryFailedInCodeA.Log();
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
			return result2.Miss();
		}
	}
}
