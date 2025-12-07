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
/// Contains functions for mounting BCAT save data.
/// </summary>
/// <remarks>Based on nnSdk 14.3.0</remarks>
[SkipLocalsInit]
public static class BcatSaveData
{
	public static Result MountBcatSaveData(this FileSystemClient fs, U8Span mountName, LibHac.Ncm.ApplicationId applicationId)
	{
		Result result;
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.System))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = Mount(fs, mountName, applicationId);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			global::System.Span<byte> buffer = stackalloc byte[80];
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogName).Append(mountName).Append(AccessLogStrings.LogQuote)
				.Append(AccessLogStrings.LogApplicationId)
				.AppendFormat(applicationId.Value, 'X', 255);
			fs.Impl.OutputAccessLog(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "MountBcatSaveData");
		}
		else
		{
			result = Mount(fs, mountName, applicationId);
		}
		fs.Impl.AbortIfNeeded(result, "MountBcatSaveData");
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
		static Result Mount(FileSystemClient fs, U8Span mountName, LibHac.Ncm.ApplicationId applicationId)
		{
			Result result2 = fs.Impl.CheckMountName(mountName);
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
			result2 = SaveDataAttribute.Make(out var attribute, applicationId, SaveDataType.Bcat, LibHac.Fs.SaveData.InvalidUserId, LibHac.Fs.SaveData.InvalidSystemSaveDataId);
			if (!result2.IsFailure())
			{
				SharedRef<LibHac.FsSrv.Sf.IFileSystem> baseFileSystem = default(SharedRef<LibHac.FsSrv.Sf.IFileSystem>);
				try
				{
					result2 = sharedRef.Get.OpenSaveDataFileSystem(ref baseFileSystem.Ref, SaveDataSpaceId.User, in attribute);
					if (!result2.IsFailure())
					{
						using UniqueRef<LibHac.Fs.Fsa.IFileSystem> uniqueRef = new UniqueRef<LibHac.Fs.Fsa.IFileSystem>(new FileSystemServiceObjectAdapter(ref baseFileSystem));
						if (!uniqueRef.HasValue)
						{
							return ResultFs.AllocationMemoryFailedInBcatSaveDataA.Log();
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
