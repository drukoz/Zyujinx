using System;
using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Fs.Fsa;
using LibHac.Fs.Impl;
using LibHac.FsSrv.Sf;
using LibHac.Ncm;
using LibHac.Os;
using LibHac.Util;

namespace LibHac.Fs.Shim;

/// <summary>
/// Contains functions for mounting save data and checking if save data already exists or not.
/// </summary>
/// <remarks>Based on nnSdk 14.3.0</remarks>
[SkipLocalsInit]
public static class SaveData
{
	private const long SaveDataTotalSizeMax = 4194304000L;

	private const int SaveDataBlockSize = 16384;

	private static Result OpenSaveDataInternalStorageFileSystemImpl(FileSystemClient fs, ref UniqueRef<LibHac.Fs.Fsa.IFileSystem> outFileSystem, SaveDataSpaceId spaceId, ulong saveDataId)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		SharedRef<LibHac.FsSrv.Sf.IFileSystem> baseFileSystem = default(SharedRef<LibHac.FsSrv.Sf.IFileSystem>);
		try
		{
			Result result = sharedRef.Get.OpenSaveDataInternalStorageFileSystem(ref baseFileSystem.Ref, spaceId, saveDataId);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			using UniqueRef<LibHac.Fs.Fsa.IFileSystem> uniqueRef = new UniqueRef<LibHac.Fs.Fsa.IFileSystem>(new FileSystemServiceObjectAdapter(ref baseFileSystem));
			outFileSystem.Set(ref uniqueRef.Ref);
			return Result.Success;
		}
		finally
		{
			((global::System.IDisposable)baseFileSystem).Dispose();
		}
	}

	private static Result ExtendSaveDataIfNeeded(FileSystemClient fs, UserId userId, long saveDataSize, long saveDataJournalSize)
	{
		ProgramId invalidProgramId = LibHac.Fs.SaveData.InvalidProgramId;
		Optional<ulong> programId = invalidProgramId.Value;
		SaveDataType value = SaveDataType.Account;
		Optional<SaveDataType> saveType = value;
		Optional<UserId> userId2 = userId;
		ulong value2 = LibHac.Fs.SaveData.InvalidSystemSaveDataId;
		Optional<ulong> saveDataId = value2;
		ushort value3 = 0;
		Result result = SaveDataFilter.Make(out var filter, programId, saveType, userId2, saveDataId, value3, SaveDataRank.Primary);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = fs.Impl.FindSaveDataWithFilter(out var saveInfo, SaveDataSpaceId.User, in filter);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		SaveDataSpaceId spaceId = saveInfo.SpaceId;
		ulong saveDataId2 = saveInfo.SaveDataId;
		result = fs.Impl.GetSaveDataAvailableSize(out var availableSize, spaceId, saveDataId2);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = fs.Impl.GetSaveDataJournalSize(out var journalSize, spaceId, saveDataId2);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (availableSize < saveDataSize || journalSize < saveDataJournalSize)
		{
			long saveDataSize2 = Math.Max(saveDataSize, availableSize);
			long journalSize2 = Math.Max(saveDataJournalSize, journalSize);
			result = fs.Impl.ExtendSaveData(spaceId, saveDataId2, saveDataSize2, journalSize2);
			if (result.IsFailure())
			{
				return result.Miss();
			}
		}
		return Result.Success;
	}

	private static Result MountSaveDataImpl(this FileSystemClientImpl fs, U8Span mountName, SaveDataSpaceId spaceId, ProgramId programId, UserId userId, SaveDataType type, bool openReadOnly, ushort index)
	{
		Result result = fs.CheckMountName(mountName);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		using SharedRef<IFileSystemProxy> sharedRef = fs.GetFileSystemProxyServiceObject();
		result = SaveDataAttribute.Make(out var attribute, programId, type, userId, LibHac.Fs.SaveData.InvalidSystemSaveDataId, index);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		SharedRef<LibHac.FsSrv.Sf.IFileSystem> baseFileSystem = default(SharedRef<LibHac.FsSrv.Sf.IFileSystem>);
		try
		{
			if (openReadOnly)
			{
				result = sharedRef.Get.OpenReadOnlySaveDataFileSystem(ref baseFileSystem.Ref, spaceId, in attribute);
				if (result.IsFailure())
				{
					return result.Miss();
				}
			}
			else
			{
				result = sharedRef.Get.OpenSaveDataFileSystem(ref baseFileSystem.Ref, spaceId, in attribute);
				if (result.IsFailure())
				{
					return result.Miss();
				}
			}
			FileSystemServiceObjectAdapter fileSystemServiceObjectAdapter = new FileSystemServiceObjectAdapter(ref baseFileSystem);
			using UniqueRef<LibHac.Fs.Fsa.IFileSystem> uniqueRef = new UniqueRef<LibHac.Fs.Fsa.IFileSystem>(fileSystemServiceObjectAdapter);
			if (!uniqueRef.HasValue)
			{
				return ResultFs.AllocationMemoryFailedNew.Log();
			}
			using UniqueRef<ICommonMountNameGenerator> uniqueRef2 = default(UniqueRef<ICommonMountNameGenerator>);
			result = fs.Fs.Register(mountName, fileSystemServiceObjectAdapter, ref uniqueRef.Ref, ref uniqueRef2.Ref, useDataCache: false, null, usePathCache: true);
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

	public static Result EnsureSaveDataImpl(this FileSystemClientImpl fs, UserId userId, long saveDataSize, long saveDataJournalSize, bool extendIfNeeded)
	{
		if (!Alignment.IsAligned<long>(saveDataSize, 16384uL))
		{
			return ResultFs.InvalidSize.Log();
		}
		if (!Alignment.IsAligned<long>(saveDataJournalSize, 16384uL))
		{
			return ResultFs.InvalidSize.Log();
		}
		if (saveDataSize + saveDataJournalSize > 4194304000u)
		{
			return ResultFs.InvalidSize.Log();
		}
		using SharedRef<IFileSystemProxy> sharedRef = fs.GetFileSystemProxyServiceObject();
		Result result = SaveDataAttribute.Make(out var attribute, LibHac.Fs.SaveData.InvalidProgramId, SaveDataType.Account, userId, LibHac.Fs.SaveData.InvalidSystemSaveDataId);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = SaveDataCreationInfo.Make(out var creationInfo, saveDataSize, saveDataJournalSize, 0uL, SaveDataFlags.None, SaveDataSpaceId.User);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		SaveDataMetaInfo saveDataMetaInfo = default(SaveDataMetaInfo);
		saveDataMetaInfo.Type = SaveDataMetaType.None;
		saveDataMetaInfo.Size = 0;
		SaveDataMetaInfo metaInfo = saveDataMetaInfo;
		result = sharedRef.Get.CreateSaveDataFileSystem(in attribute, in creationInfo, in metaInfo);
		if (result.IsFailure())
		{
			if (!ResultFs.PathAlreadyExists.Includes(result))
			{
				return result.Miss();
			}
			if (extendIfNeeded)
			{
				result = ExtendSaveDataIfNeeded(fs.Fs, userId, saveDataSize, saveDataJournalSize);
				if (result.IsFailure())
				{
					return result.Miss();
				}
			}
		}
		return Result.Success;
	}

	public static Result MountSaveDataImpl(this FileSystemClientImpl fs, U8Span mountName, UserId userId)
	{
		return fs.MountSaveDataImpl(mountName, SaveDataSpaceId.User, ProgramId.InvalidId, userId, SaveDataType.Account, openReadOnly: false, 0);
	}

	public static Result MountSaveData(this FileSystemClient fs, U8Span mountName, UserId userId)
	{
		global::System.Span<byte> buffer = stackalloc byte[96];
		Result result;
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.Application))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = fs.Impl.MountSaveDataImpl(mountName, LibHac.Fs.SaveData.InvalidUserId);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogName).Append(mountName).Append(AccessLogStrings.LogQuote)
				.Append(AccessLogStrings.LogUserId)
				.AppendFormat(userId.Id.High, 'X', 16)
				.AppendFormat(userId.Id.Low, 'X', 16);
			fs.Impl.OutputAccessLog(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "MountSaveData");
		}
		else
		{
			result = fs.Impl.MountSaveDataImpl(mountName, LibHac.Fs.SaveData.InvalidUserId);
		}
		fs.Impl.AbortIfNeeded(result, "MountSaveData");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.Application))
		{
			fs.Impl.EnableFileSystemAccessorAccessLog(mountName);
		}
		return Result.Success;
	}

	public static Result MountSaveData(this FileSystemClient fs, U8Span mountName, LibHac.Ncm.ApplicationId applicationId, UserId userId)
	{
		global::System.Span<byte> buffer = stackalloc byte[144];
		Result result;
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.Application))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = fs.Impl.MountSaveDataImpl(mountName, SaveDataSpaceId.User, applicationId, userId, SaveDataType.Account, openReadOnly: false, 0);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogName).Append(mountName).Append(AccessLogStrings.LogQuote)
				.Append(AccessLogStrings.LogApplicationId)
				.AppendFormat(applicationId.Value, 'X', 255)
				.Append(AccessLogStrings.LogUserId)
				.AppendFormat(userId.Id.High, 'X', 16)
				.AppendFormat(userId.Id.Low, 'X', 16);
			fs.Impl.OutputAccessLog(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "MountSaveData");
		}
		else
		{
			result = fs.Impl.MountSaveDataImpl(mountName, SaveDataSpaceId.User, applicationId, userId, SaveDataType.Account, openReadOnly: false, 0);
		}
		fs.Impl.AbortIfNeeded(result, "MountSaveData");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.Application))
		{
			fs.Impl.EnableFileSystemAccessorAccessLog(mountName);
		}
		return Result.Success;
	}

	public static Result MountSaveDataReadOnly(this FileSystemClient fs, U8Span mountName, LibHac.Ncm.ApplicationId applicationId, UserId userId)
	{
		global::System.Span<byte> buffer = stackalloc byte[144];
		Result result;
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.Application))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = fs.Impl.MountSaveDataImpl(mountName, SaveDataSpaceId.User, applicationId, userId, SaveDataType.Account, openReadOnly: true, 0);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogName).Append(mountName).Append(AccessLogStrings.LogQuote)
				.Append(AccessLogStrings.LogApplicationId)
				.AppendFormat(applicationId.Value, 'X', 255)
				.Append(AccessLogStrings.LogUserId)
				.AppendFormat(userId.Id.High, 'X', 16)
				.AppendFormat(userId.Id.Low, 'X', 16);
			fs.Impl.OutputAccessLog(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "MountSaveDataReadOnly");
		}
		else
		{
			result = fs.Impl.MountSaveDataImpl(mountName, SaveDataSpaceId.User, applicationId, userId, SaveDataType.Account, openReadOnly: true, 0);
		}
		fs.Impl.AbortIfNeeded(result, "MountSaveDataReadOnly");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.Application))
		{
			fs.Impl.EnableFileSystemAccessorAccessLog(mountName);
		}
		return Result.Success;
	}

	public static Result IsSaveDataExisting(this FileSystemClientImpl fs, out bool exists, UserId userId)
	{
		return fs.IsSaveDataExisting(out exists, default(LibHac.Ncm.ApplicationId), userId);
	}

	public static Result IsSaveDataExisting(this FileSystemClientImpl fs, out bool exists, LibHac.Ncm.ApplicationId applicationId, UserId userId)
	{
		return fs.IsSaveDataExisting(out exists, default(LibHac.Ncm.ApplicationId), SaveDataType.Account, userId);
	}

	public static Result IsSaveDataExisting(this FileSystemClientImpl fs, out bool exists, LibHac.Ncm.ApplicationId applicationId, SaveDataType type, UserId userId)
	{
		UnsafeHelpers.SkipParamInit<bool>(out exists);
		using SharedRef<IFileSystemProxy> sharedRef = fs.GetFileSystemProxyServiceObject();
		Result result = SaveDataAttribute.Make(out var attribute, applicationId, type, userId, LibHac.Fs.SaveData.InvalidSystemSaveDataId);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		using SharedRef<LibHac.FsSrv.Sf.IFileSystem> sharedRef2 = default(SharedRef<LibHac.FsSrv.Sf.IFileSystem>);
		result = sharedRef.Get.OpenSaveDataFileSystem(ref sharedRef2.Ref, SaveDataSpaceId.User, in attribute);
		if (result.IsSuccess() || ResultFs.TargetLocked.Includes(result) || ResultFs.SaveDataExtending.Includes(result))
		{
			exists = true;
			return Result.Success;
		}
		if (ResultFs.TargetNotFound.Includes(result))
		{
			exists = false;
			return Result.Success;
		}
		return result.Miss();
	}

	public static Result CleanUpTemporaryStorageImpl(this FileSystemClientImpl fs)
	{
		Result result;
		do
		{
			SaveDataType value = SaveDataType.Temporary;
			result = SaveDataFilter.Make(out var filter, default(Optional<ulong>), value, default(Optional<UserId>), default(Optional<ulong>), default(Optional<ushort>));
			fs.AbortIfNeeded(result, "CleanUpTemporaryStorageImpl");
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = fs.FindSaveDataWithFilter(out var saveInfo, SaveDataSpaceId.Temporary, in filter);
			if (result.IsFailure())
			{
				if (ResultFs.TargetNotFound.Includes(result))
				{
					return Result.Success;
				}
				fs.AbortIfNeeded(result, "CleanUpTemporaryStorageImpl");
				return result.Miss();
			}
			result = fs.DeleteSaveData(SaveDataSpaceId.Temporary, saveInfo.SaveDataId);
			fs.AbortIfNeeded(result, "CleanUpTemporaryStorageImpl");
		}
		while (!result.IsFailure());
		return result.Miss();
	}

	public static Result MountTemporaryStorage(this FileSystemClient fs, U8Span mountName)
	{
		global::System.Span<byte> buffer = stackalloc byte[48];
		Result result;
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.Application))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = fs.Impl.MountSaveDataImpl(mountName, SaveDataSpaceId.Temporary, LibHac.Fs.SaveData.InvalidProgramId, LibHac.Fs.SaveData.InvalidUserId, SaveDataType.Temporary, openReadOnly: false, 0);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogName).Append(mountName).Append(AccessLogStrings.LogQuote);
			fs.Impl.OutputAccessLog(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "MountTemporaryStorage");
		}
		else
		{
			result = fs.Impl.MountSaveDataImpl(mountName, SaveDataSpaceId.Temporary, LibHac.Fs.SaveData.InvalidProgramId, LibHac.Fs.SaveData.InvalidUserId, SaveDataType.Temporary, openReadOnly: false, 0);
		}
		fs.Impl.AbortIfNeeded(result, "MountTemporaryStorage");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.Application))
		{
			fs.Impl.EnableFileSystemAccessorAccessLog(mountName);
		}
		return Result.Success;
	}

	public static Result MountCacheStorage(this FileSystemClient fs, U8Span mountName)
	{
		global::System.Span<byte> buffer = stackalloc byte[48];
		Result result;
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.Application))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = fs.Impl.MountSaveDataImpl(mountName, SaveDataSpaceId.User, LibHac.Fs.SaveData.InvalidProgramId, LibHac.Fs.SaveData.InvalidUserId, SaveDataType.Cache, openReadOnly: false, 0);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogName).Append(mountName).Append(AccessLogStrings.LogQuote);
			fs.Impl.OutputAccessLog(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "MountCacheStorage");
		}
		else
		{
			result = fs.Impl.MountSaveDataImpl(mountName, SaveDataSpaceId.User, LibHac.Fs.SaveData.InvalidProgramId, LibHac.Fs.SaveData.InvalidUserId, SaveDataType.Cache, openReadOnly: false, 0);
		}
		fs.Impl.AbortIfNeeded(result, "MountCacheStorage");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.Application))
		{
			fs.Impl.EnableFileSystemAccessorAccessLog(mountName);
		}
		return Result.Success;
	}

	public static Result MountCacheStorage(this FileSystemClient fs, U8Span mountName, int index)
	{
		global::System.Span<byte> buffer = stackalloc byte[64];
		Result result;
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.Application))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = fs.Impl.MountSaveDataImpl(mountName, SaveDataSpaceId.User, LibHac.Fs.SaveData.InvalidProgramId, LibHac.Fs.SaveData.InvalidUserId, SaveDataType.Cache, openReadOnly: false, (ushort)index);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogName).Append(mountName).Append(AccessLogStrings.LogQuote)
				.Append(AccessLogStrings.LogIndex)
				.AppendFormat(index, 'G', 255);
			fs.Impl.OutputAccessLog(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "MountCacheStorage");
		}
		else
		{
			result = fs.Impl.MountSaveDataImpl(mountName, SaveDataSpaceId.User, LibHac.Fs.SaveData.InvalidProgramId, LibHac.Fs.SaveData.InvalidUserId, SaveDataType.Cache, openReadOnly: false, (ushort)index);
		}
		fs.Impl.AbortIfNeeded(result, "MountCacheStorage");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.Application))
		{
			fs.Impl.EnableFileSystemAccessorAccessLog(mountName);
		}
		return Result.Success;
	}

	public static Result MountCacheStorage(this FileSystemClient fs, U8Span mountName, LibHac.Ncm.ApplicationId applicationId)
	{
		global::System.Span<byte> buffer = stackalloc byte[80];
		Result result;
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.System))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = fs.Impl.MountSaveDataImpl(mountName, SaveDataSpaceId.User, applicationId, LibHac.Fs.SaveData.InvalidUserId, SaveDataType.Cache, openReadOnly: false, 0);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogName).Append(mountName).Append(AccessLogStrings.LogQuote)
				.Append(AccessLogStrings.LogApplicationId)
				.AppendFormat(applicationId.Value, 'X', 255);
			fs.Impl.OutputAccessLog(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "MountCacheStorage");
		}
		else
		{
			result = fs.Impl.MountSaveDataImpl(mountName, SaveDataSpaceId.User, applicationId, LibHac.Fs.SaveData.InvalidUserId, SaveDataType.Cache, openReadOnly: false, 0);
		}
		fs.Impl.AbortIfNeeded(result, "MountCacheStorage");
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

	public static Result MountCacheStorage(this FileSystemClient fs, U8Span mountName, LibHac.Ncm.ApplicationId applicationId, int index)
	{
		global::System.Span<byte> buffer = stackalloc byte[96];
		Result result;
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.System))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = fs.Impl.MountSaveDataImpl(mountName, SaveDataSpaceId.User, applicationId, LibHac.Fs.SaveData.InvalidUserId, SaveDataType.Cache, openReadOnly: false, (ushort)index);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogName).Append(mountName).Append(AccessLogStrings.LogQuote)
				.Append(AccessLogStrings.LogApplicationId)
				.AppendFormat(applicationId.Value, 'X', 255)
				.Append(AccessLogStrings.LogIndex)
				.AppendFormat(index, 'G', 255);
			fs.Impl.OutputAccessLog(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "MountCacheStorage");
		}
		else
		{
			result = fs.Impl.MountSaveDataImpl(mountName, SaveDataSpaceId.User, applicationId, LibHac.Fs.SaveData.InvalidUserId, SaveDataType.Cache, openReadOnly: false, (ushort)index);
		}
		fs.Impl.AbortIfNeeded(result, "MountCacheStorage");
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

	public static Result OpenSaveDataInternalStorageFileSystem(this FileSystemClient fs, ref UniqueRef<LibHac.Fs.Fsa.IFileSystem> outFileSystem, SaveDataSpaceId spaceId, ulong saveDataId)
	{
		Result result = OpenSaveDataInternalStorageFileSystemImpl(fs, ref outFileSystem, spaceId, saveDataId);
		fs.Impl.AbortIfNeeded(result, "OpenSaveDataInternalStorageFileSystem");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public static Result MountSaveDataInternalStorage(this FileSystemClient fs, U8Span mountName, SaveDataSpaceId spaceId, ulong saveDataId)
	{
		Result result = Operate(fs, mountName, spaceId, saveDataId);
		fs.Impl.AbortIfNeeded(result, "MountSaveDataInternalStorage");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
		[CompilerGenerated]
		static Result Operate(FileSystemClient fs, U8Span mountName, SaveDataSpaceId spaceId, ulong saveDataId)
		{
			Result result2 = fs.Impl.CheckMountName(mountName);
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			using UniqueRef<LibHac.Fs.Fsa.IFileSystem> uniqueRef = default(UniqueRef<LibHac.Fs.Fsa.IFileSystem>);
			result2 = OpenSaveDataInternalStorageFileSystemImpl(fs, ref uniqueRef.Ref, spaceId, saveDataId);
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			return fs.Register(mountName, ref uniqueRef.Ref);
		}
	}
}
