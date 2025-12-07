using System;
using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Fs.Fsa;
using LibHac.Fs.Impl;
using LibHac.FsSrv.Sf;
using LibHac.Os;

namespace LibHac.Fs.Shim;

/// <summary>
/// Contains functions for mounting system save data file systems.
/// </summary>
/// <remarks>Based on nnSdk 14.3.0</remarks>
[SkipLocalsInit]
public static class SystemSaveData
{
	public static Result MountSystemSaveData(this FileSystemClient fs, U8Span mountName, ulong saveDataId)
	{
		return fs.MountSystemSaveData(mountName, saveDataId, LibHac.Fs.SaveData.InvalidUserId);
	}

	public static Result MountSystemSaveData(this FileSystemClient fs, U8Span mountName, ulong saveDataId, UserId userId)
	{
		return fs.MountSystemSaveData(mountName, SaveDataSpaceId.System, saveDataId, userId);
	}

	public static Result MountSystemSaveData(this FileSystemClient fs, U8Span mountName, SaveDataSpaceId spaceId, ulong saveDataId)
	{
		return fs.MountSystemSaveData(mountName, spaceId, saveDataId, LibHac.Fs.SaveData.InvalidUserId);
	}

	public static Result MountSystemSaveData(this FileSystemClient fs, U8Span mountName, SaveDataSpaceId spaceId, ulong saveDataId, UserId userId)
	{
		global::System.Span<byte> buffer = stackalloc byte[144];
		Result result;
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.System))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = Mount(fs, mountName, spaceId, saveDataId, userId);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			IdString idString = default(IdString);
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogName).Append(mountName).Append(AccessLogStrings.LogSaveDataSpaceId)
				.Append(idString.ToString(spaceId))
				.Append(AccessLogStrings.LogSaveDataId)
				.AppendFormat(saveDataId, 'X', 255)
				.Append(AccessLogStrings.LogUserId)
				.AppendFormat(userId.Id.High, 'X', 16)
				.AppendFormat(userId.Id.Low, 'X', 16);
			fs.Impl.OutputAccessLog(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "MountSystemSaveData");
		}
		else
		{
			result = Mount(fs, mountName, spaceId, saveDataId, userId);
		}
		fs.Impl.AbortIfNeeded(result, "MountSystemSaveData");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.System))
		{
			fs.Impl.EnableFileSystemAccessorAccessLog(mountName);
		}
		return result;
		[CompilerGenerated]
		static Result Mount(FileSystemClient fs, U8Span mountName, SaveDataSpaceId spaceId, ulong saveDataId, UserId userId)
		{
			Result result2 = fs.Impl.CheckMountName(mountName);
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
			result2 = SaveDataAttribute.Make(out var attribute, LibHac.Fs.SaveData.InvalidProgramId, SaveDataType.System, userId, saveDataId);
			if (!result2.IsFailure())
			{
				SharedRef<LibHac.FsSrv.Sf.IFileSystem> baseFileSystem = default(SharedRef<LibHac.FsSrv.Sf.IFileSystem>);
				try
				{
					result2 = sharedRef.Get.OpenSaveDataFileSystemBySystemSaveDataId(ref baseFileSystem.Ref, spaceId, in attribute);
					if (!result2.IsFailure())
					{
						FileSystemServiceObjectAdapter fileSystemServiceObjectAdapter = new FileSystemServiceObjectAdapter(ref baseFileSystem);
						using UniqueRef<LibHac.Fs.Fsa.IFileSystem> uniqueRef = new UniqueRef<LibHac.Fs.Fsa.IFileSystem>(fileSystemServiceObjectAdapter);
						if (!uniqueRef.HasValue)
						{
							return ResultFs.AllocationMemoryFailedInSystemSaveDataA.Log();
						}
						if (spaceId == SaveDataSpaceId.System)
						{
							using (UniqueRef<ICommonMountNameGenerator> uniqueRef2 = default(UniqueRef<ICommonMountNameGenerator>))
							{
								return fs.Register(mountName, fileSystemServiceObjectAdapter, ref uniqueRef.Ref, ref uniqueRef2.Ref, useDataCache: false, null, usePathCache: false);
							}
						}
						return fs.Register(mountName, ref uniqueRef.Ref);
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
