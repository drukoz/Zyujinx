using System;
using System.Runtime.CompilerServices;
using LibHac.Account;
using LibHac.Common;
using LibHac.Fs.Impl;
using LibHac.Fs.Shim;
using LibHac.Ncm;
using LibHac.Ns;
using LibHac.Util;

namespace LibHac.Fs;

/// <summary>
/// Contains functions for ensuring that an application's save data exists and is the correct size.
/// </summary>
/// <remarks>Based on nnSdk 16.2.0</remarks>
public static class ApplicationSaveDataManagement
{
	private const int LeftoverFreeSpaceRequiredForUserAndDeviceSaves = 16384;

	private const int SaveDataOverheadSize = 16384;

	private const int UserAndDeviceSaveDataOverheadSize = 32768;

	private const int SaveDataBlockSize = 16384;

	private const int SaveDataExtensionSizeAlignment = 1048576;

	private static long RoundUpOccupationSize(long size)
	{
		return Alignment.AlignUp<long>(size, 16384uL);
	}

	private static long CalculateSaveDataExtensionContextFileSize(long saveDataSize, long saveDataJournalSize)
	{
		return RoundUpOccupationSize((saveDataSize + saveDataJournalSize) / 1024 + 1048576);
	}

	private static Result ExtendSaveDataIfNeeded(FileSystemClient fs, ref long outRequiredSize, SaveDataSpaceId spaceId, ulong saveDataId, long saveDataSize, long saveDataJournalSize)
	{
		return Result.Success;
	}

	private static Result CreateSaveData(FileSystemClient fs, ref long inOutRequiredSize, Func<Result> createFunc, long saveDataSize, long saveDataJournalSize, long saveDataBaseSize)
	{
		Result result = createFunc.Invoke();
		if (result.IsSuccess())
		{
			return Result.Success;
		}
		if (result.IsFailure())
		{
			if (ResultFs.UsableSpaceNotEnough.Includes(result))
			{
				result = fs.QuerySaveDataTotalSize(out var totalSize, saveDataSize, saveDataJournalSize);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				inOutRequiredSize += RoundUpOccupationSize(totalSize) + saveDataBaseSize;
			}
			else if (ResultFs.PathAlreadyExists.Includes(result))
			{
				return Result.Success;
			}
			return result.Miss();
		}
		return Result.Success;
	}

	private static Result EnsureAndExtendSaveData(FileSystemClient fs, ref long inOutRequiredSize, in SaveDataFilter filter, Func<Result> createFunc, long saveDataSize, long saveDataJournalSize, long saveDataBaseSize)
	{
		Result result = fs.FindSaveDataWithFilter(out var info, SaveDataSpaceId.User, in filter);
		if (result.IsFailure())
		{
			if (ResultFs.TargetNotFound.Includes(result))
			{
				result = CreateSaveData(fs, ref inOutRequiredSize, createFunc, saveDataSize, saveDataJournalSize, saveDataBaseSize);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				return Result.Success;
			}
			return result.Miss();
		}
		long outRequiredSize = 0L;
		result = ExtendSaveDataIfNeeded(fs, ref outRequiredSize, SaveDataSpaceId.User, info.SaveDataId, saveDataSize, saveDataJournalSize);
		if (result.IsFailure())
		{
			if (ResultFs.UsableSpaceNotEnough.Includes(result))
			{
				inOutRequiredSize += outRequiredSize;
			}
			return result.Miss();
		}
		return Result.Success;
	}

	private static Result CheckSaveDataType(SaveDataType type, in Uid user)
	{
		switch (type)
		{
		case SaveDataType.Account:
			if (user == Uid.InvalidUid)
			{
				return ResultFs.InvalidArgument.Log();
			}
			return Result.Success;
		case SaveDataType.Device:
			if (user == Uid.InvalidUid)
			{
				return ResultFs.InvalidArgument.Log();
			}
			return Result.Success;
		default:
			return ResultFs.InvalidArgument.Log();
		}
	}

	private static Result CheckExtensionSizeUnderMax(SaveDataType type, in ApplicationControlProperty controlProperty, long saveDataSize, long saveDataJournalSize)
	{
		switch (type)
		{
		case SaveDataType.Account:
			if (saveDataSize > controlProperty.UserAccountSaveDataSizeMax || saveDataJournalSize > controlProperty.UserAccountSaveDataJournalSizeMax)
			{
				return ResultFs.ExtensionSizeTooLarge.Log();
			}
			return Result.Success;
		case SaveDataType.Device:
			if (saveDataSize > controlProperty.DeviceSaveDataSizeMax || saveDataJournalSize > controlProperty.DeviceSaveDataJournalSizeMax)
			{
				return ResultFs.ExtensionSizeTooLarge.Log();
			}
			return Result.Success;
		default:
			return ResultFs.InvalidArgument.Log();
		}
	}

	private static Result EnsureApplicationBcatDeliveryCacheStorageImpl(FileSystemClient fs, ref long outRequiredSize, LibHac.Ncm.ApplicationId applicationId, in ApplicationControlProperty controlProperty)
	{
		long inOutRequiredSize = 0L;
		long bcatDeliveryCacheStorageSize = controlProperty.BcatDeliveryCacheStorageSize;
		if (bcatDeliveryCacheStorageSize > 0)
		{
			Optional<ulong> programId = applicationId.Value;
			SaveDataType value = SaveDataType.Bcat;
			Result result = SaveDataFilter.Make(out var filter, programId, value, default(Optional<UserId>), default(Optional<ulong>), default(Optional<ushort>));
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = EnsureAndExtendSaveData(fs, ref inOutRequiredSize, in filter, CreateBcatStorageFunc, bcatDeliveryCacheStorageSize, 2097152L, 16384L);
			if (result.IsFailure())
			{
				return result.Miss();
			}
		}
		if (inOutRequiredSize == 0L)
		{
			outRequiredSize = 0L;
			return Result.Success;
		}
		outRequiredSize = inOutRequiredSize;
		return ResultFs.UsableSpaceNotEnough.Log();
		Result CreateBcatStorageFunc()
		{
			return fs.CreateBcatSaveData(applicationId, bcatDeliveryCacheStorageSize);
		}
	}

	private static Result GetCacheStorageTargetMediaImpl(FileSystemClient fs, out CacheStorageTargetMedia targetMedia, LibHac.Ncm.ApplicationId applicationId)
	{
		UnsafeHelpers.SkipParamInit<CacheStorageTargetMedia>(out targetMedia);
		Result result;
		if (fs.IsSdCardAccessible())
		{
			result = DoesCacheStorageExist(out var exists2, SaveDataSpaceId.SdUser, fs, applicationId);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			if (exists2)
			{
				targetMedia = CacheStorageTargetMedia.SdCard;
				return Result.Success;
			}
		}
		result = DoesCacheStorageExist(out var exists3, SaveDataSpaceId.User, fs, applicationId);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		targetMedia = (exists3 ? CacheStorageTargetMedia.Nand : CacheStorageTargetMedia.None);
		return Result.Success;
		[CompilerGenerated]
		static Result DoesCacheStorageExist(out bool exists, SaveDataSpaceId spaceId, FileSystemClient fs, LibHac.Ncm.ApplicationId applicationId)
		{
			UnsafeHelpers.SkipParamInit<bool>(out exists);
			bool flag = true;
			Optional<ulong> programId = applicationId.Value;
			SaveDataType value = SaveDataType.Cache;
			Result result2 = SaveDataFilter.Make(out var filter, programId, value, default(Optional<UserId>), default(Optional<ulong>), default(Optional<ushort>));
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			result2 = fs.Impl.FindSaveDataWithFilter(out var _, spaceId, in filter);
			if (result2.IsFailure())
			{
				if (!ResultFs.TargetNotFound.Includes(result2))
				{
					return result2.Miss();
				}
				flag = false;
			}
			exists = flag;
			return Result.Success;
		}
	}

	private static Result TryCreateCacheStorage(this FileSystemClient fs, ref long outRequiredSize, SaveDataSpaceId spaceId, LibHac.Ncm.ApplicationId applicationId, ulong saveDataOwnerId, ushort index, long cacheStorageSize, long cacheStorageJournalSize, bool allowExisting)
	{
		long outRequiredSize2 = 0L;
		Optional<ulong> programId = applicationId.Value;
		SaveDataType value = SaveDataType.Cache;
		Result result = SaveDataFilter.Make(out var filter, programId, value, default(Optional<UserId>), default(Optional<ulong>), index);
		fs.Impl.AbortIfNeeded(result, "TryCreateCacheStorage");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		bool flag = true;
		result = fs.Impl.FindSaveDataWithFilter(out var saveInfo, spaceId, in filter);
		if (result.IsFailure())
		{
			if (!ResultFs.TargetNotFound.Includes(result))
			{
				fs.Impl.AbortIfNeeded(result, "TryCreateCacheStorage");
				return result.Miss();
			}
			flag = false;
		}
		if (flag)
		{
			if (!allowExisting)
			{
				result = ResultFs.AlreadyExists.Value;
				fs.Impl.AbortIfNeeded(result, "TryCreateCacheStorage");
				return result.Miss();
			}
			result = ExtendSaveDataIfNeeded(fs, ref outRequiredSize2, spaceId, saveInfo.SaveDataId, cacheStorageSize, cacheStorageJournalSize);
			if (result.IsFailure() && !ResultFs.UsableSpaceNotEnough.Includes(result))
			{
				if (ResultFs.SaveDataExtending.Includes(result))
				{
					result = ResultFs.SaveDataCorrupted.LogConverted(result);
					fs.Impl.AbortIfNeeded(result, "TryCreateCacheStorage");
					return result.Miss();
				}
				result.Miss();
				fs.Impl.AbortIfNeeded(result, "TryCreateCacheStorage");
				return result;
			}
		}
		else
		{
			result = CreateSaveData(fs, ref outRequiredSize2, CreateCacheFunc, cacheStorageSize, cacheStorageJournalSize, 16384L);
			fs.Impl.AbortIfNeeded(result, "TryCreateCacheStorage");
			if (result.IsFailure())
			{
				return result.Miss();
			}
		}
		outRequiredSize = outRequiredSize2;
		return Result.Success;
		Result CreateCacheFunc()
		{
			return fs.CreateCacheStorage(applicationId, spaceId, saveDataOwnerId, index, cacheStorageSize, cacheStorageJournalSize, SaveDataFlags.None);
		}
	}

	private static Result EnsureApplicationCacheStorageImpl(this FileSystemClient fs, ref long outRequiredSize, out CacheStorageTargetMedia outTargetMedia, LibHac.Ncm.ApplicationId applicationId, ulong saveDataOwnerId, ushort index, long cacheStorageSize, long cacheStorageJournalSize, bool allowExisting)
	{
		outTargetMedia = CacheStorageTargetMedia.SdCard;
		long inOutRequiredSize = 0L;
		Result cacheStorageTargetMediaImpl = GetCacheStorageTargetMediaImpl(fs, out var targetMedia, applicationId);
		if (cacheStorageTargetMediaImpl.IsFailure())
		{
			return cacheStorageTargetMediaImpl.Miss();
		}
		switch (targetMedia)
		{
		case CacheStorageTargetMedia.SdCard:
			outTargetMedia = CacheStorageTargetMedia.SdCard;
			cacheStorageTargetMediaImpl = fs.TryCreateCacheStorage(ref inOutRequiredSize, SaveDataSpaceId.SdUser, applicationId, saveDataOwnerId, index, cacheStorageSize, cacheStorageJournalSize, allowExisting);
			if (cacheStorageTargetMediaImpl.IsFailure())
			{
				return cacheStorageTargetMediaImpl.Miss();
			}
			break;
		case CacheStorageTargetMedia.Nand:
			outTargetMedia = CacheStorageTargetMedia.Nand;
			cacheStorageTargetMediaImpl = fs.TryCreateCacheStorage(ref inOutRequiredSize, SaveDataSpaceId.User, applicationId, saveDataOwnerId, index, cacheStorageSize, cacheStorageJournalSize, allowExisting);
			if (cacheStorageTargetMediaImpl.IsFailure())
			{
				return cacheStorageTargetMediaImpl.Miss();
			}
			break;
		default:
		{
			bool flag = fs.IsSdCardAccessible();
			if (flag)
			{
				outTargetMedia = CacheStorageTargetMedia.SdCard;
				cacheStorageTargetMediaImpl = CreateSaveData(fs, ref inOutRequiredSize, CreateStorageOnSdCard, cacheStorageSize, cacheStorageJournalSize, 16384L);
				if (cacheStorageTargetMediaImpl.IsFailure())
				{
					return cacheStorageTargetMediaImpl.Miss();
				}
				if (inOutRequiredSize != 0L)
				{
					flag = false;
				}
			}
			if (!flag)
			{
				inOutRequiredSize = 0L;
				outTargetMedia = CacheStorageTargetMedia.Nand;
				cacheStorageTargetMediaImpl = CreateSaveData(fs, ref inOutRequiredSize, CreateStorageOnNand, cacheStorageSize, cacheStorageJournalSize, 16384L);
				if (cacheStorageTargetMediaImpl.IsFailure())
				{
					return cacheStorageTargetMediaImpl.Miss();
				}
				if (inOutRequiredSize != 0L)
				{
					outTargetMedia = CacheStorageTargetMedia.None;
				}
			}
			break;
		}
		}
		outRequiredSize = inOutRequiredSize;
		if (inOutRequiredSize != 0L)
		{
			return ResultFs.UsableSpaceNotEnough.Log();
		}
		return Result.Success;
		Result CreateStorageOnNand()
		{
			return fs.CreateCacheStorage(applicationId, SaveDataSpaceId.User, saveDataOwnerId, index, cacheStorageSize, cacheStorageSize, SaveDataFlags.None);
		}
		Result CreateStorageOnSdCard()
		{
			return fs.CreateCacheStorage(applicationId, SaveDataSpaceId.SdUser, saveDataOwnerId, index, cacheStorageSize, cacheStorageJournalSize, SaveDataFlags.None);
		}
	}

	public static Result EnsureApplicationDeviceSaveData(this FileSystemClientImpl fs, out long outRequiredSize, LibHac.Ncm.ApplicationId applicationId, long saveDataSize, long saveDataJournalSize)
	{
		UnsafeHelpers.SkipParamInit<long>(out outRequiredSize);
		long inOutRequiredSize = 0L;
		Optional<ulong> programId = applicationId.Value;
		SaveDataType value = SaveDataType.Device;
		Result result = SaveDataFilter.Make(out var filter, programId, value, default(Optional<UserId>), default(Optional<ulong>), default(Optional<ushort>));
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = EnsureAndExtendSaveData(fs.Fs, ref inOutRequiredSize, in filter, CreateSave, saveDataSize, saveDataJournalSize, 16384L);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		outRequiredSize = inOutRequiredSize;
		return Result.Success;
		Result CreateSave()
		{
			return fs.CreateDeviceSaveData(applicationId, applicationId.Value, saveDataSize, saveDataJournalSize, SaveDataFlags.None);
		}
	}

	public static Result GetCacheStorageTargetMedia(this FileSystemClient fs, out CacheStorageTargetMedia targetMedia, LibHac.Ncm.ApplicationId applicationId)
	{
		Result cacheStorageTargetMediaImpl = GetCacheStorageTargetMediaImpl(fs, out targetMedia, applicationId);
		fs.Impl.AbortIfNeeded(cacheStorageTargetMediaImpl, "GetCacheStorageTargetMedia");
		if (cacheStorageTargetMediaImpl.IsFailure())
		{
			return cacheStorageTargetMediaImpl.Miss();
		}
		return Result.Success;
	}

	public static Result EnsureApplicationCacheStorage(this FileSystemClient fs, out long outRequiredSize, out CacheStorageTargetMedia targetMedia, LibHac.Ncm.ApplicationId applicationId, ulong saveDataOwnerId, ushort index, long cacheStorageSize, long cacheStorageJournalSize, bool allowExisting)
	{
		outRequiredSize = 0L;
		Result result = fs.EnsureApplicationCacheStorageImpl(ref outRequiredSize, out targetMedia, applicationId, saveDataOwnerId, index, cacheStorageSize, cacheStorageJournalSize, allowExisting);
		fs.Impl.AbortIfNeeded(result, "EnsureApplicationCacheStorage");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public static Result EnsureApplicationCacheStorage(this FileSystemClient fs, out long outRequiredSize, LibHac.Ncm.ApplicationId applicationId, in ApplicationControlProperty controlProperty)
	{
		outRequiredSize = 0L;
		CacheStorageTargetMedia outTargetMedia;
		Result result = fs.EnsureApplicationCacheStorageImpl(ref outRequiredSize, out outTargetMedia, applicationId, controlProperty.SaveDataOwnerId, 0, controlProperty.CacheStorageSize, controlProperty.CacheStorageJournalSize, allowExisting: true);
		fs.Impl.AbortIfNeeded(result, "EnsureApplicationCacheStorage");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public static Result EnsureApplicationCacheStorage(this FileSystemClient fs, out long outRequiredSize, out CacheStorageTargetMedia targetMedia, LibHac.Ncm.ApplicationId applicationId, in ApplicationControlProperty controlProperty)
	{
		targetMedia = CacheStorageTargetMedia.None;
		outRequiredSize = 0L;
		if (controlProperty.CacheStorageSize > 0)
		{
			Result result = fs.EnsureApplicationCacheStorageImpl(ref outRequiredSize, out targetMedia, applicationId, controlProperty.SaveDataOwnerId, 0, controlProperty.CacheStorageSize, controlProperty.CacheStorageJournalSize, allowExisting: true);
			fs.Impl.AbortIfNeeded(result, "EnsureApplicationCacheStorage");
			if (result.IsFailure())
			{
				return result.Miss();
			}
		}
		return Result.Success;
	}

	public static Result CreateApplicationCacheStorage(this FileSystemClient fs, out long outRequiredSize, out CacheStorageTargetMedia targetMedia, LibHac.Ncm.ApplicationId applicationId, in ApplicationControlProperty controlProperty, ushort index, long cacheStorageSize, long cacheStorageJournalSize)
	{
		UnsafeHelpers.SkipParamInit<long, CacheStorageTargetMedia>(out outRequiredSize, out targetMedia);
		Result value;
		if (index > controlProperty.CacheStorageIndexMax)
		{
			value = ResultFs.CacheStorageIndexTooLarge.Value;
			fs.Impl.AbortIfNeeded(value, "CreateApplicationCacheStorage");
			return value.Miss();
		}
		if (cacheStorageSize + cacheStorageJournalSize > controlProperty.CacheStorageDataAndJournalSizeMax)
		{
			value = ResultFs.CacheStorageSizeTooLarge.Value;
			fs.Impl.AbortIfNeeded(value, "CreateApplicationCacheStorage");
			return value.Miss();
		}
		value = fs.EnsureApplicationCacheStorageImpl(ref outRequiredSize, out targetMedia, applicationId, controlProperty.SaveDataOwnerId, index, cacheStorageSize, cacheStorageJournalSize, allowExisting: false);
		fs.Impl.AbortIfNeeded(value, "CreateApplicationCacheStorage");
		if (value.IsFailure())
		{
			return value.Miss();
		}
		return Result.Success;
	}

	public static Result CleanUpTemporaryStorage(this FileSystemClient fs)
	{
		Result result = fs.Impl.CleanUpTemporaryStorageImpl();
		fs.Impl.AbortIfNeeded(result, "CleanUpTemporaryStorage");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public static Result EnsureApplicationBcatDeliveryCacheStorage(this FileSystemClient fs, out long outRequiredSize, LibHac.Ncm.ApplicationId applicationId, in ApplicationControlProperty controlProperty)
	{
		outRequiredSize = 0L;
		Result result = EnsureApplicationBcatDeliveryCacheStorageImpl(fs, ref outRequiredSize, applicationId, in controlProperty);
		fs.Impl.AbortIfNeeded(result, "EnsureApplicationBcatDeliveryCacheStorage");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public static Result EnsureApplicationSaveData(this FileSystemClient fs, out long outRequiredSize, LibHac.Ncm.ApplicationId applicationId, in ApplicationControlProperty controlProperty, in Uid user)
	{
		UnsafeHelpers.SkipParamInit<long>(out outRequiredSize);
		Uid uid;
		ulong saveDataOwnerId;
		long accountSaveDataSize;
		long accountSaveJournalSize;
		long deviceSaveDataSize;
		long deviceSaveJournalSize;
		using (UniqueRef<SaveDataTransferProhibiterForCloudBackUp> uniqueRef = default(UniqueRef<SaveDataTransferProhibiterForCloudBackUp>))
		{
			Result result = fs.Impl.OpenSaveDataTransferProhibiterForCloudBackUp(ref uniqueRef.Ref, applicationId);
			fs.Impl.AbortIfNeeded(result, "EnsureApplicationSaveData");
			if (result.IsFailure())
			{
				return result.Miss();
			}
			long inOutRequiredSize = 0L;
			uid = user;
			saveDataOwnerId = controlProperty.SaveDataOwnerId;
			accountSaveDataSize = controlProperty.UserAccountSaveDataSize;
			accountSaveJournalSize = controlProperty.UserAccountSaveDataJournalSize;
			deviceSaveDataSize = controlProperty.DeviceSaveDataSize;
			deviceSaveJournalSize = controlProperty.DeviceSaveDataJournalSize;
			if (user != Uid.InvalidUid && controlProperty.UserAccountSaveDataSize > 0)
			{
				UserId value = global::System.Runtime.CompilerServices.Unsafe.As<Uid, UserId>(ref global::System.Runtime.CompilerServices.Unsafe.AsRef<Uid>(ref user));
				Optional<ulong> programId = applicationId.Value;
				SaveDataType value2 = SaveDataType.Account;
				result = SaveDataFilter.Make(out var filter, programId, value2, value, default(Optional<ulong>), default(Optional<ushort>));
				fs.Impl.AbortIfNeeded(result, "EnsureApplicationSaveData");
				if (result.IsFailure())
				{
					return result.Miss();
				}
				long saveDataBaseSize = RoundUpOccupationSize(new SaveDataMetaPolicy(SaveDataType.Account).GetSaveDataMetaSize()) + 32768;
				result = EnsureAndExtendSaveData(fs, ref inOutRequiredSize, in filter, CreateAccountSaveFunc, accountSaveDataSize, accountSaveJournalSize, saveDataBaseSize);
				fs.Impl.AbortIfNeeded(result, "EnsureApplicationSaveData");
				if (result.IsFailure())
				{
					return result.Miss();
				}
			}
			if (controlProperty.DeviceSaveDataSize > 0)
			{
				Optional<ulong> programId2 = applicationId.Value;
				SaveDataType value2 = SaveDataType.Device;
				result = SaveDataFilter.Make(out var filter2, programId2, value2, default(Optional<UserId>), default(Optional<ulong>), default(Optional<ushort>));
				fs.Impl.AbortIfNeeded(result, "EnsureApplicationSaveData");
				if (result.IsFailure())
				{
					return result.Miss();
				}
				long saveDataBaseSize2 = RoundUpOccupationSize(new SaveDataMetaPolicy(SaveDataType.Device).GetSaveDataMetaSize()) + 32768;
				long inOutRequiredSize2 = 0L;
				result = EnsureAndExtendSaveData(fs, ref inOutRequiredSize2, in filter2, CreateDeviceSaveFunc, deviceSaveDataSize, deviceSaveJournalSize, saveDataBaseSize2);
				fs.Impl.AbortIfNeeded(result, "EnsureApplicationSaveData");
				if (result.IsFailure())
				{
					return result.Miss();
				}
				if (inOutRequiredSize2 == 0L)
				{
					result = fs.Impl.CreateDeviceSaveData(applicationId, saveDataOwnerId, deviceSaveDataSize, deviceSaveJournalSize, SaveDataFlags.None);
					if (result.IsFailure())
					{
						if (ResultFs.PathAlreadyExists.Includes(result))
						{
							result.Catch().Handle();
						}
						else
						{
							if (!ResultFs.UsableSpaceNotEnough.Includes(result))
							{
								fs.Impl.AbortIfNeeded(result, "EnsureApplicationSaveData");
								return result.Miss();
							}
							inOutRequiredSize2 += RoundUpOccupationSize(new SaveDataMetaPolicy(SaveDataType.Device).GetSaveDataMetaSize()) + 16384;
						}
					}
				}
				inOutRequiredSize += inOutRequiredSize2;
			}
			long outRequiredSize2 = 0L;
			result = EnsureApplicationBcatDeliveryCacheStorageImpl(fs, ref outRequiredSize2, applicationId, in controlProperty);
			if (result.IsFailure())
			{
				if (!ResultFs.UsableSpaceNotEnough.Includes(result))
				{
					fs.Impl.AbortIfNeeded(result, "EnsureApplicationSaveData");
					return result.Miss();
				}
				inOutRequiredSize += outRequiredSize2;
			}
			if (controlProperty.TemporaryStorageSize > 0)
			{
				if (inOutRequiredSize == 0L)
				{
					result = fs.Impl.CreateTemporaryStorage(applicationId, saveDataOwnerId, controlProperty.TemporaryStorageSize, SaveDataFlags.None);
					if (result.IsFailure())
					{
						if (ResultFs.UsableSpaceNotEnough.Includes(result))
						{
							result = CalculateRequiredSizeForTemporaryStorage(fs, out var requiredSize2, in controlProperty);
							fs.Impl.AbortIfNeeded(result, "EnsureApplicationSaveData");
							if (result.IsFailure())
							{
								return result.Miss();
							}
							inOutRequiredSize += requiredSize2;
						}
						else
						{
							if (!ResultFs.PathAlreadyExists.Includes(result))
							{
								fs.Impl.AbortIfNeeded(result, "EnsureApplicationSaveData");
								return result.Miss();
							}
							result.Catch().Handle();
						}
					}
				}
				else
				{
					Optional<ulong> programId3 = applicationId.Value;
					SaveDataType value2 = SaveDataType.Temporary;
					result = SaveDataFilter.Make(out var filter3, programId3, value2, default(Optional<UserId>), default(Optional<ulong>), default(Optional<ushort>));
					fs.Impl.AbortIfNeeded(result, "EnsureApplicationSaveData");
					if (result.IsFailure())
					{
						return result.Miss();
					}
					result = fs.Impl.FindSaveDataWithFilter(out var _, SaveDataSpaceId.Temporary, in filter3);
					if (result.IsFailure())
					{
						if (!ResultFs.TargetNotFound.Includes(result))
						{
							fs.Impl.AbortIfNeeded(result, "EnsureApplicationSaveData");
							return result.Miss();
						}
						result = CalculateRequiredSizeForTemporaryStorage(fs, out var requiredSize3, in controlProperty);
						fs.Impl.AbortIfNeeded(result, "EnsureApplicationSaveData");
						if (result.IsFailure())
						{
							return result.Miss();
						}
						inOutRequiredSize += requiredSize3;
					}
				}
			}
			if (inOutRequiredSize == 0L)
			{
				outRequiredSize = 0L;
				return Result.Success;
			}
			outRequiredSize = inOutRequiredSize;
			result = ResultFs.UsableSpaceNotEnough.Log();
			fs.Impl.AbortIfNeeded(result, "EnsureApplicationSaveData");
			return result;
		}
		[CompilerGenerated]
		static Result CalculateRequiredSizeForTemporaryStorage(FileSystemClient fs, out long requiredSize, in ApplicationControlProperty controlProperty)
		{
			UnsafeHelpers.SkipParamInit<long>(out requiredSize);
			long totalSize;
			Result result2 = fs.Impl.QuerySaveDataTotalSize(out totalSize, controlProperty.TemporaryStorageSize, 0L);
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			requiredSize = RoundUpOccupationSize(totalSize) + 16384;
			return Result.Success;
		}
		Result CreateAccountSaveFunc()
		{
			UserId userId = Utility.ConvertAccountUidToFsUserId(uid);
			return fs.Impl.CreateSaveData(applicationId, userId, saveDataOwnerId, accountSaveDataSize, accountSaveJournalSize, SaveDataFlags.None);
		}
		Result CreateDeviceSaveFunc()
		{
			return fs.Impl.CreateDeviceSaveData(applicationId, saveDataOwnerId, deviceSaveDataSize, deviceSaveJournalSize, SaveDataFlags.None);
		}
	}

	public static Result ExtendApplicationSaveData(this FileSystemClient fs, out long outRequiredSize, LibHac.Ncm.ApplicationId applicationId, in ApplicationControlProperty controlProperty, SaveDataType type, in Uid user, long saveDataSize, long saveDataJournalSize)
	{
		UnsafeHelpers.SkipParamInit<long>(out outRequiredSize);
		Result result = CheckSaveDataType(type, in user);
		fs.Impl.AbortIfNeeded(result, "ExtendApplicationSaveData");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		UserId value = global::System.Runtime.CompilerServices.Unsafe.As<Uid, UserId>(ref global::System.Runtime.CompilerServices.Unsafe.AsRef<Uid>(ref user));
		result = SaveDataFilter.Make(out var filter, applicationId.Value, type, value, default(Optional<ulong>), default(Optional<ushort>));
		fs.Impl.AbortIfNeeded(result, "ExtendApplicationSaveData");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = fs.Impl.FindSaveDataWithFilter(out var saveInfo, SaveDataSpaceId.User, in filter);
		fs.Impl.AbortIfNeeded(result, "ExtendApplicationSaveData");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = CheckExtensionSizeUnderMax(type, in controlProperty, saveDataSize, saveDataJournalSize);
		fs.Impl.AbortIfNeeded(result, "ExtendApplicationSaveData");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		long outRequiredSize2 = 0L;
		result = ExtendSaveDataIfNeeded(fs, ref outRequiredSize2, SaveDataSpaceId.User, saveInfo.SaveDataId, saveDataSize, saveDataJournalSize);
		if (result.IsFailure())
		{
			if (ResultFs.UsableSpaceNotEnough.Includes(result))
			{
				outRequiredSize = outRequiredSize2;
				fs.Impl.AbortIfNeeded(result, "ExtendApplicationSaveData");
				return result.Rethrow();
			}
			fs.Impl.AbortIfNeeded(result, "ExtendApplicationSaveData");
			return result.Miss();
		}
		return Result.Success;
	}

	public static Result GetApplicationSaveDataSize(this FileSystemClient fs, out long outSaveDataSize, out long outSaveDataJournalSize, LibHac.Ncm.ApplicationId applicationId, SaveDataType type, in Uid user)
	{
		UnsafeHelpers.SkipParamInit<long, long>(out outSaveDataSize, out outSaveDataJournalSize);
		Result result = CheckSaveDataType(type, in user);
		fs.Impl.AbortIfNeeded(result, "GetApplicationSaveDataSize");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		UserId value = global::System.Runtime.CompilerServices.Unsafe.As<Uid, UserId>(ref global::System.Runtime.CompilerServices.Unsafe.AsRef<Uid>(ref user));
		result = SaveDataFilter.Make(out var filter, applicationId.Value, type, value, default(Optional<ulong>), default(Optional<ushort>));
		fs.Impl.AbortIfNeeded(result, "GetApplicationSaveDataSize");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = fs.Impl.FindSaveDataWithFilter(out var saveInfo, SaveDataSpaceId.User, in filter);
		fs.Impl.AbortIfNeeded(result, "GetApplicationSaveDataSize");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = fs.Impl.GetSaveDataAvailableSize(out var availableSize, saveInfo.SaveDataId);
		fs.Impl.AbortIfNeeded(result, "GetApplicationSaveDataSize");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = fs.Impl.GetSaveDataJournalSize(out var journalSize, saveInfo.SaveDataId);
		fs.Impl.AbortIfNeeded(result, "GetApplicationSaveDataSize");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		outSaveDataSize = availableSize;
		outSaveDataJournalSize = journalSize;
		return Result.Success;
	}
}
