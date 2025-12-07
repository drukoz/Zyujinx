using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using LibHac.Common;
using LibHac.Common.FixedArrays;
using LibHac.Diag;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.Fs.Save;
using LibHac.Fs.Shim;
using LibHac.FsSrv.Impl;
using LibHac.FsSrv.Sf;
using LibHac.FsSystem;
using LibHac.Kvdb;
using LibHac.Ncm;
using LibHac.Os;
using LibHac.Sf;
using LibHac.Util;

namespace LibHac.FsSrv;

/// <summary>
/// Handles save-data-related calls for <see cref="T:LibHac.FsSrv.FileSystemProxyImpl" />.
/// </summary>
/// <remarks>FS will have one instance of this class for every connected process.
/// The FS permissions of the calling process are checked on every function call.
/// <br />Based on nnSdk 17.5.0 (FS 17.0.0)</remarks>
internal class SaveDataFileSystemService : ISaveDataTransferCoreInterface, global::System.IDisposable, ISaveDataMultiCommitCoreInterface
{
	private const int OpenEntrySemaphoreCount = 256;

	private const int SaveMountSemaphoreCount = 10;

	private const int SaveDataBlockSize = 16384;

	private const ulong UnspecifiedSaveDataId = 18446744073709551615uL;

	private WeakRef<SaveDataFileSystemService> _selfReference;

	private SaveDataFileSystemServiceImpl _serviceImpl;

	private ulong _processId;

	private LibHac.Fs.Path.Stored _saveDataRootPath;

	private SemaphoreAdapter _openEntryCountSemaphore;

	private SemaphoreAdapter _saveDataMountCountSemaphore;

	private HorizonClient Hos => _serviceImpl.Hos;

	private SharedRef<SaveDataFileSystemService> GetSharedFromThis()
	{
		return SharedRef<SaveDataFileSystemService>.Create(ref _selfReference);
	}

	private SharedRef<ISaveDataTransferCoreInterface> GetSaveDataTransferCoreInterfaceFromThis()
	{
		return SharedRef<ISaveDataTransferCoreInterface>.Create(ref _selfReference);
	}

	private SharedRef<ISaveDataMultiCommitCoreInterface> GetSharedMultiCommitInterfaceFromThis()
	{
		return SharedRef<ISaveDataMultiCommitCoreInterface>.Create(ref _selfReference);
	}

	public static SharedRef<SaveDataFileSystemService> CreateShared(SaveDataFileSystemServiceImpl serviceImpl, ulong processId)
	{
		SaveDataFileSystemService saveDataFileSystemService = new SaveDataFileSystemService(serviceImpl, processId);
		SharedRef<SaveDataFileSystemService> other = new SharedRef<SaveDataFileSystemService>(saveDataFileSystemService);
		try
		{
			saveDataFileSystemService._selfReference.Set(ref other);
			return SharedRef<SaveDataFileSystemService>.CreateMove(ref other.Ref);
		}
		finally
		{
			((global::System.IDisposable)other).Dispose();
		}
	}

	private SaveDataFileSystemService(SaveDataFileSystemServiceImpl serviceImpl, ulong processId)
	{
		_serviceImpl = serviceImpl;
		_processId = processId;
		LibHac.Fs.Path path = new LibHac.Fs.Path();
		try
		{
			_openEntryCountSemaphore = new SemaphoreAdapter(256, 256);
			_saveDataMountCountSemaphore = new SemaphoreAdapter(10, 10);
			path.InitializeAsEmpty().IgnoreResult();
			_saveDataRootPath.Initialize(ref path).IgnoreResult();
		}
		finally
		{
			path.Dispose();
		}
	}

	public void Dispose()
	{
		_saveDataMountCountSemaphore.Dispose();
		_openEntryCountSemaphore.Dispose();
		_saveDataRootPath.Dispose();
		_selfReference.Destroy();
	}

	private Result GetProgramInfo(out ProgramInfo programInfo)
	{
		return new ProgramRegistryImpl(_serviceImpl.FsServer).GetProgramInfo(out programInfo, _processId).Ret();
	}

	private Result GetProgramInfoByProgramId(out ProgramInfo programInfo, ulong programId)
	{
		return new ProgramRegistryImpl(_serviceImpl.FsServer).GetProgramInfoByProgramId(out programInfo, programId).Ret();
	}

	public Result GetFreeSpaceSizeForSaveData(out long outFreeSpaceSize, SaveDataSpaceId spaceId)
	{
		UnsafeHelpers.SkipParamInit<long>(out outFreeSpaceSize);
		using (new ScopedStorageLayoutTypeSetter(StorageLayoutType.NonGameCard))
		{
			using SharedRef<LibHac.Fs.Fsa.IFileSystem> sharedRef = default(SharedRef<LibHac.Fs.Fsa.IFileSystem>);
			Result result = _serviceImpl.OpenSaveDataDirectoryFileSystem(ref sharedRef.Ref, spaceId, 18446744073709551615uL);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			LibHac.Fs.Path path = new LibHac.Fs.Path();
			try
			{
				result = PathFunctions.SetUpFixedPath(ref path.Ref(), (global::System.ReadOnlySpan<byte>)new byte[1] { 47 });
				if (result.IsFailure())
				{
					return result.Miss();
				}
				sharedRef.Get.GetFreeSpaceSize(out var freeSpace, ref path);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				outFreeSpaceSize = freeSpace;
				return Result.Success;
			}
			finally
			{
				path.Dispose();
			}
		}
	}

	public unsafe Result RegisterSaveDataFileSystemAtomicDeletion(InBuffer saveDataIds)
	{
		using (new ScopedStorageLayoutTypeSetter(StorageLayoutType.Bis))
		{
			Result programInfo2 = GetProgramInfo(out var programInfo);
			if (programInfo2.IsFailure())
			{
				return programInfo2.Miss();
			}
			AccessControl accessControl = programInfo.AccessControl;
			if (!accessControl.CanCall(OperationType.DeleteSaveData) || !accessControl.CanCall(OperationType.DeleteSystemSaveData))
			{
				return ResultFs.PermissionDenied.Log();
			}
			bool flag = false;
			using UniqueRef<SaveDataIndexerAccessor> uniqueRef = default(UniqueRef<SaveDataIndexerAccessor>);
			programInfo2 = OpenSaveDataIndexerAccessor(ref uniqueRef.Ref, SaveDataSpaceId.System);
			if (programInfo2.IsFailure())
			{
				return programInfo2.Miss();
			}
			global::System.ReadOnlySpan<ulong> readOnlySpan = saveDataIds.AsSpan<ulong>();
			try
			{
				for (int i = 0; i < readOnlySpan.Length; i++)
				{
					programInfo2 = uniqueRef.Get.GetInterface().SetState(*(ulong*)readOnlySpan[i], SaveDataState.MarkedForDeletion);
					if (programInfo2.IsFailure())
					{
						return programInfo2.Miss();
					}
				}
				programInfo2 = uniqueRef.Get.GetInterface().Commit();
				if (programInfo2.IsFailure())
				{
					return programInfo2.Miss();
				}
				flag = true;
				return Result.Success;
			}
			finally
			{
				if (!flag && uniqueRef.Get.GetInterface().Rollback().IsFailure())
				{
					Hos.Diag.Impl.LogImpl(Log.EmptyModuleName, LogSeverity.Info, (global::System.ReadOnlySpan<byte>)new byte[50]
					{
						91, 102, 115, 93, 32, 69, 114, 114, 111, 114,
						58, 32, 70, 97, 105, 108, 101, 100, 32, 116,
						111, 32, 114, 111, 108, 108, 98, 97, 99, 107,
						32, 115, 97, 118, 101, 32, 100, 97, 116, 97,
						32, 105, 110, 100, 101, 120, 101, 114, 46, 10
					}, 719, "/_/src/LibHac/FsSrv/SaveDataFileSystemService.cs", "RegisterSaveDataFileSystemAtomicDeletion");
				}
			}
		}
	}

	private Result DeleteSaveDataFileSystemCore(SaveDataSpaceId spaceId, ulong saveDataId, bool wipeSaveFile)
	{
		Result result = _serviceImpl.DeleteAllSaveDataMetas(saveDataId, spaceId);
		if (result.IsFailure() && !ResultFs.PathNotFound.Includes(result))
		{
			return result.Miss();
		}
		LibHac.Fs.Path saveDataRootPath = _saveDataRootPath.DangerousGetPath();
		try
		{
			result = _serviceImpl.DeleteSaveDataFileSystem(spaceId, saveDataId, wipeSaveFile, ref saveDataRootPath);
			if (result.IsFailure() && !ResultFs.PathNotFound.Includes(result))
			{
				return result.Miss();
			}
			return Result.Success;
		}
		finally
		{
			saveDataRootPath.Dispose();
		}
	}

	public Result DeleteSaveDataFileSystem(ulong saveDataId)
	{
		using (new ScopedStorageLayoutTypeSetter(StorageLayoutType.Bis))
		{
			return DeleteSaveDataFileSystemCommon(SaveDataSpaceId.System, saveDataId).Ret();
		}
	}

	public Result DeleteSaveDataFileSystemBySaveDataSpaceId(SaveDataSpaceId spaceId, ulong saveDataId)
	{
		using (new ScopedStorageLayoutTypeSetter(StorageLayoutType.NonGameCard))
		{
			return DeleteSaveDataFileSystemBySaveDataSpaceIdCore(spaceId, saveDataId).Ret();
		}
	}

	private Result DeleteSaveDataFileSystemBySaveDataSpaceIdCore(SaveDataSpaceId spaceId, ulong saveDataId)
	{
		if (saveDataId != LibHac.Fs.SaveData.SaveIndexerId)
		{
			using UniqueRef<SaveDataIndexerAccessor> uniqueRef = default(UniqueRef<SaveDataIndexerAccessor>);
			Result result = OpenSaveDataIndexerAccessor(ref uniqueRef.Ref, spaceId);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = uniqueRef.Get.GetInterface().GetValue(out var value, saveDataId);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			if (value.SpaceId != _003CSaveDataFileSystemService_003EF8D60E4D1C37386219B36363BEE2B337AF64DB69C780C636289B2928C31E2263F__Anonymous.ConvertToRealSpaceId(spaceId))
			{
				return ResultFs.TargetNotFound.Log();
			}
		}
		return DeleteSaveDataFileSystemCommon(spaceId, saveDataId).Ret();
	}

	public Result DeleteSaveDataFileSystemBySaveDataAttribute(SaveDataSpaceId spaceId, in SaveDataAttribute attribute)
	{
		using (new ScopedStorageLayoutTypeSetter(StorageLayoutType.NonGameCard))
		{
			SaveDataInfo info;
			Result saveDataInfo = GetSaveDataInfo(out info, spaceId, attribute);
			if (saveDataInfo.IsFailure())
			{
				return saveDataInfo;
			}
			return DeleteSaveDataFileSystemBySaveDataSpaceIdCore(spaceId, info.SaveDataId).Ret();
		}
	}

	private Result DeleteSaveDataFileSystemCommon(SaveDataSpaceId spaceId, ulong saveDataId)
	{
		Result programInfo2 = GetProgramInfo(out var programInfo);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		SaveDataSpaceId targetSpaceId;
		SaveDataAttribute key;
		using (UniqueRef<SaveDataIndexerAccessor> uniqueRef = default(UniqueRef<SaveDataIndexerAccessor>))
		{
			if (saveDataId != LibHac.Fs.SaveData.SaveIndexerId)
			{
				programInfo2 = OpenSaveDataIndexerAccessor(ref uniqueRef.Ref, spaceId);
				if (programInfo2.IsFailure())
				{
					return programInfo2.Miss();
				}
				if (spaceId == SaveDataSpaceId.ProperSystem || spaceId == SaveDataSpaceId.SafeMode)
				{
					targetSpaceId = spaceId;
				}
				else
				{
					programInfo2 = uniqueRef.Get.GetInterface().GetValue(out var value, saveDataId);
					if (programInfo2.IsFailure())
					{
						return programInfo2.Miss();
					}
					targetSpaceId = value.SpaceId;
				}
				programInfo2 = uniqueRef.Get.GetInterface().GetKey(out key, saveDataId);
				if (programInfo2.IsFailure())
				{
					return programInfo2.Miss();
				}
				programInfo2 = _003CSaveDataFileSystemService_003EF8D60E4D1C37386219B36363BEE2B337AF64DB69C780C636289B2928C31E2263F__SaveDataAccessibilityChecker.CheckDelete(spaceId, in key, programInfo, _processId, ReadExtraData);
				if (programInfo2.IsFailure())
				{
					return programInfo2.Miss();
				}
				programInfo2 = uniqueRef.Get.GetInterface().SetState(saveDataId, SaveDataState.Processing);
				if (programInfo2.IsFailure())
				{
					return programInfo2.Miss();
				}
				programInfo2 = uniqueRef.Get.GetInterface().Commit();
				if (programInfo2.IsFailure())
				{
					return programInfo2.Miss();
				}
			}
			else
			{
				if (!_serviceImpl.FsServer.IsCurrentProcess(_processId))
				{
					return ResultFs.PermissionDenied.Log();
				}
				targetSpaceId = spaceId;
			}
			programInfo2 = DeleteSaveDataFileSystemCore(targetSpaceId, saveDataId, wipeSaveFile: false);
			if (programInfo2.IsFailure())
			{
				return programInfo2.Miss();
			}
			if (saveDataId != LibHac.Fs.SaveData.SaveIndexerId)
			{
				programInfo2 = uniqueRef.Get.GetInterface().Delete(saveDataId);
				if (programInfo2.IsFailure())
				{
					return programInfo2.Miss();
				}
				programInfo2 = uniqueRef.Get.GetInterface().Commit();
				if (programInfo2.IsFailure())
				{
					return programInfo2.Miss();
				}
			}
			return Result.Success;
		}
		Result ReadExtraData(out SaveDataExtraData data)
		{
			LibHac.Fs.Path saveDataRootPath = _saveDataRootPath.DangerousGetPath();
			try
			{
				return _serviceImpl.ReadSaveDataFileSystemExtraData(out data, targetSpaceId, saveDataId, key.Type, ref saveDataRootPath);
			}
			finally
			{
				saveDataRootPath.Dispose();
			}
		}
	}

	public Result SwapSaveDataKeyAndState(SaveDataSpaceId spaceId, ulong saveDataId1, ulong saveDataId2)
	{
		using UniqueRef<SaveDataIndexerAccessor> uniqueRef = default(UniqueRef<SaveDataIndexerAccessor>);
		Result result = OpenSaveDataIndexerAccessor(ref uniqueRef.Ref, spaceId);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = uniqueRef.Get.GetInterface().GetKey(out var key, saveDataId1);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = uniqueRef.Get.GetInterface().GetValue(out var value, saveDataId1);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = uniqueRef.Get.GetInterface().GetKey(out var key2, saveDataId2);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = uniqueRef.Get.GetInterface().GetValue(out var value2, saveDataId2);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		SaveDataState state = value2.State;
		value2.State = value.State;
		value.State = state;
		result = uniqueRef.Get.GetInterface().SetValue(in key2, in value);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = uniqueRef.Get.GetInterface().SetValue(in key, in value2);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = uniqueRef.Get.GetInterface().Commit();
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public Result SetSaveDataState(SaveDataSpaceId spaceId, ulong saveDataId, SaveDataState state)
	{
		using UniqueRef<SaveDataIndexerAccessor> uniqueRef = default(UniqueRef<SaveDataIndexerAccessor>);
		Result result = OpenSaveDataIndexerAccessor(ref uniqueRef.Ref, spaceId);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = uniqueRef.Get.GetInterface().SetState(saveDataId, state);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = uniqueRef.Get.GetInterface().Commit();
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public Result SetSaveDataRank(SaveDataSpaceId spaceId, ulong saveDataId, SaveDataRank rank)
	{
		using UniqueRef<SaveDataIndexerAccessor> uniqueRef = default(UniqueRef<SaveDataIndexerAccessor>);
		Result result = OpenSaveDataIndexerAccessor(ref uniqueRef.Ref, spaceId);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		bool flag = false;
		try
		{
			result = uniqueRef.Get.GetInterface().GetKey(out var key, saveDataId);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = uniqueRef.Get.GetInterface().GetValue(out var value, saveDataId);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			if (rank == key.Rank)
			{
				flag = true;
				return Result.Success;
			}
			SaveDataAttribute key2 = key;
			key2.Rank = rank;
			result = uniqueRef.Get.GetInterface().Publish(out var _, in key2);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = uniqueRef.Get.GetInterface().Delete(saveDataId);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = uniqueRef.Get.GetInterface().SetValue(in key2, in value);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = uniqueRef.Get.GetInterface().Commit();
			if (result.IsFailure())
			{
				return result.Miss();
			}
			flag = true;
			return Result.Success;
		}
		finally
		{
			if (!flag && uniqueRef.Get.GetInterface().Rollback().IsFailure())
			{
				Hos.Diag.Impl.LogImpl(Log.EmptyModuleName, LogSeverity.Info, (global::System.ReadOnlySpan<byte>)new byte[50]
				{
					91, 102, 115, 93, 32, 69, 114, 114, 111, 114,
					58, 32, 70, 97, 105, 108, 101, 100, 32, 116,
					111, 32, 114, 111, 108, 108, 98, 97, 99, 107,
					32, 115, 97, 118, 101, 32, 100, 97, 116, 97,
					32, 105, 110, 100, 101, 120, 101, 114, 46, 10
				}, 959, "/_/src/LibHac/FsSrv/SaveDataFileSystemService.cs", "SetSaveDataRank");
			}
		}
	}

	public Result FinalizeSaveDataCreation(ulong saveDataId, SaveDataSpaceId spaceId)
	{
		if (saveDataId == LibHac.Fs.SaveData.SaveIndexerId)
		{
			return ResultFs.InvalidArgument.Log();
		}
		using (new ScopedStorageLayoutTypeSetter(StorageLayoutType.NonGameCard))
		{
			using UniqueRef<SaveDataIndexerAccessor> uniqueRef = default(UniqueRef<SaveDataIndexerAccessor>);
			Result result = OpenSaveDataIndexerAccessor(ref uniqueRef.Ref, spaceId);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = uniqueRef.Get.GetInterface().GetKey(out var key, saveDataId);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			LibHac.Fs.Path path = _saveDataRootPath.DangerousGetPath();
			try
			{
				result = _serviceImpl.ReadSaveDataFileSystemExtraData(out var extraData, spaceId, saveDataId, key.Type, ref path.Ref());
				if (result.IsFailure())
				{
					return result.Miss();
				}
				extraData.Attribute.UserId = key.UserId;
				extraData.Attribute.Rank = SaveDataRank.Primary;
				result = _serviceImpl.WriteSaveDataFileSystemExtraData(spaceId, saveDataId, in extraData, ref path.Ref(), key.Type, updateTimeStamp: false);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				result = uniqueRef.Get.GetInterface().SetState(saveDataId, SaveDataState.Normal);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				result = uniqueRef.Get.GetInterface().Commit();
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
	}

	public Result CancelSaveDataCreation(ulong saveDataId, SaveDataSpaceId spaceId)
	{
		using (new ScopedStorageLayoutTypeSetter(StorageLayoutType.NonGameCard))
		{
			if (saveDataId == LibHac.Fs.SaveData.SaveIndexerId)
			{
				return ResultFs.InvalidArgument.Log();
			}
			Result result = DeleteSaveDataFileSystemCore(spaceId, saveDataId, wipeSaveFile: false);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			using UniqueRef<SaveDataIndexerAccessor> uniqueRef = default(UniqueRef<SaveDataIndexerAccessor>);
			result = OpenSaveDataIndexerAccessor(ref uniqueRef.Ref, spaceId);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = uniqueRef.Get.GetInterface().GetValue(out var value, saveDataId);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			if (value.SpaceId != _003CSaveDataFileSystemService_003EF8D60E4D1C37386219B36363BEE2B337AF64DB69C780C636289B2928C31E2263F__Anonymous.ConvertToRealSpaceId(spaceId))
			{
				return ResultFs.TargetNotFound.Log();
			}
			result = uniqueRef.Get.GetInterface().Delete(saveDataId);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = uniqueRef.Get.GetInterface().Commit();
			if (result.IsFailure())
			{
				return result.Miss();
			}
			return Result.Success;
		}
	}

	public unsafe Result SetSaveDataRootPath([In][RequiresLocation] ref FspPath path)
	{
		Result programInfo2 = GetProgramInfo(out var programInfo);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		if (!programInfo.AccessControl.CanCall(OperationType.DebugSaveData))
		{
			return ResultFs.PermissionDenied.Log();
		}
		LibHac.Fs.Path path2 = new LibHac.Fs.Path();
		try
		{
			if (*(byte*)path.Str[0] == 0)
			{
				programInfo2 = path2.Initialize((global::System.ReadOnlySpan<byte>)new byte[1] { 46 });
				if (programInfo2.IsFailure())
				{
					return programInfo2.Miss();
				}
			}
			else
			{
				programInfo2 = path2.InitializeWithReplaceUnc(path.Str);
				if (programInfo2.IsFailure())
				{
					return programInfo2.Miss();
				}
			}
			PathFlags flags = default(PathFlags);
			flags.AllowWindowsPath();
			flags.AllowRelativePath();
			flags.AllowEmptyPath();
			programInfo2 = path2.Normalize(flags);
			if (programInfo2.IsFailure())
			{
				return programInfo2.Miss();
			}
			_saveDataRootPath.Initialize(ref path2);
			return Result.Success;
		}
		finally
		{
			path2.Dispose();
		}
	}

	public Result UnsetSaveDataRootPath()
	{
		Result programInfo2 = GetProgramInfo(out var programInfo);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		if (!programInfo.AccessControl.CanCall(OperationType.DebugSaveData))
		{
			return ResultFs.PermissionDenied.Log();
		}
		LibHac.Fs.Path path = new LibHac.Fs.Path();
		try
		{
			programInfo2 = path.InitializeAsEmpty();
			if (programInfo2.IsFailure())
			{
				return programInfo2.Miss();
			}
			_saveDataRootPath.Initialize(ref path);
			return Result.Success;
		}
		finally
		{
			path.Dispose();
		}
	}

	public Result UpdateSaveDataMacForDebug(SaveDataSpaceId spaceId, ulong saveDataId)
	{
		if (saveDataId == LibHac.Fs.SaveData.SaveIndexerId)
		{
			return ResultFs.InvalidArgument.Log();
		}
		return ResultFs.NotImplemented.Log();
	}

	public Result OpenSaveDataFile(ref SharedRef<LibHac.Fs.Fsa.IFile> outFile, SaveDataSpaceId spaceId, ulong saveDataId, OpenMode openMode)
	{
		StorageLayoutType storageFlag = StorageLayoutType.NonGameCard;
		using (new ScopedStorageLayoutTypeSetter(storageFlag))
		{
			using SharedRef<LibHac.Fs.Fsa.IFile> sharedRef = default(SharedRef<LibHac.Fs.Fsa.IFile>);
			Result result = _serviceImpl.OpenSaveDataFile(ref sharedRef.Ref, spaceId, saveDataId, openMode);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			using SharedRef<LibHac.Fs.Fsa.IFile> sharedRef2 = new SharedRef<LibHac.Fs.Fsa.IFile>(new StorageLayoutTypeSetFile(ref sharedRef.Ref, storageFlag));
			outFile.SetByMove(ref sharedRef2.Ref);
			return Result.Success;
		}
	}

	public Result CheckSaveDataFile(ulong saveDataId, SaveDataSpaceId spaceId)
	{
		using (new ScopedStorageLayoutTypeSetter(StorageLayoutType.NonGameCard))
		{
			Result result = _serviceImpl.RecoverSaveDataFileSystemMasterHeader(spaceId, saveDataId);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			return Result.Success;
		}
	}

	private Result CreateSaveDataFileSystemCore(in SaveDataAttribute attribute, in SaveDataCreationInfo creationInfo, in SaveDataMetaInfo metaInfo, in Optional<HashSalt> hashSalt, bool leaveUnfinalized)
	{
		Result result = SaveDataCreationInfo2.Make(out var creationInfo2, in attribute, creationInfo.Size, creationInfo.JournalSize, creationInfo.BlockSize, creationInfo.OwnerId, creationInfo.Flags, creationInfo.SpaceId, _003CSaveDataFileSystemService_003EF8D60E4D1C37386219B36363BEE2B337AF64DB69C780C636289B2928C31E2263F__Anonymous.GetSaveDataFormatType(in attribute));
		if (result.IsFailure())
		{
			return result.Miss();
		}
		creationInfo2.IsHashSaltEnabled = hashSalt.HasValue;
		if (hashSalt.HasValue)
		{
			creationInfo2.HashSalt = hashSalt.ValueRo;
		}
		creationInfo2.MetaType = metaInfo.Type;
		creationInfo2.MetaSize = metaInfo.Size;
		result = CreateSaveDataFileSystemCore(in creationInfo2, leaveUnfinalized);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	private Result CreateSaveDataFileSystemCore(in SaveDataCreationInfo2 creationInfo, bool leaveUnfinalized)
	{
		ulong saveDataId = 0uL;
		bool flag = false;
		bool flag2 = false;
		StorageLayoutType storageFlag = _003CSaveDataFileSystemService_003EF8D60E4D1C37386219B36363BEE2B337AF64DB69C780C636289B2928C31E2263F__Anonymous.DecidePossibleStorageFlag(creationInfo.Attribute.Type, creationInfo.SpaceId);
		using (new ScopedStorageLayoutTypeSetter(storageFlag))
		{
			using UniqueRef<SaveDataIndexerAccessor> uniqueRef = default(UniqueRef<SaveDataIndexerAccessor>);
			try
			{
				if (creationInfo.Attribute.StaticSaveDataId == LibHac.Fs.SaveData.SaveIndexerId)
				{
					saveDataId = LibHac.Fs.SaveData.SaveIndexerId;
					if (_serviceImpl.DoesSaveDataEntityExist(out var exists, creationInfo.SpaceId, saveDataId).IsSuccess() && exists)
					{
						return ResultFs.PathAlreadyExists.Log();
					}
					flag = true;
				}
				else
				{
					Result result2 = OpenSaveDataIndexerAccessor(ref uniqueRef.Ref, creationInfo.SpaceId);
					if (result2.IsFailure())
					{
						return result2.Miss();
					}
					flag2 = true;
					SaveDataAttribute key = creationInfo.Attribute;
					if (creationInfo.Attribute.StaticSaveDataId != 0L && creationInfo.Attribute.UserId == LibHac.Fs.SaveData.InvalidUserId)
					{
						saveDataId = creationInfo.Attribute.StaticSaveDataId;
						result2 = uniqueRef.Get.GetInterface().PutStaticSaveDataIdIndex(in key);
					}
					else
					{
						if (!SaveDataProperties.CanUseIndexerReservedArea(creationInfo.Attribute.Type) && uniqueRef.Get.GetInterface().IsRemainedReservedOnly())
						{
							return ResultKvdb.OutOfKeyResource.Log();
						}
						result2 = uniqueRef.Get.GetInterface().Publish(out saveDataId, in key);
					}
					if (!result2.IsSuccess())
					{
						if (ResultFs.AlreadyExists.Includes(result2))
						{
							if (creationInfo.MetaType == SaveDataMetaType.Thumbnail)
							{
								Result result3 = uniqueRef.Get.GetInterface().Get(out var value, in key);
								if (result3.IsFailure())
								{
									return result3.Miss();
								}
								result3 = CreateEmptyThumbnailFile(creationInfo.SpaceId, value.SaveDataId);
								if (result3.IsFailure() && !ResultFs.PathAlreadyExists.Includes(result3))
								{
									return result3.Miss();
								}
							}
							return ResultFs.PathAlreadyExists.LogConverted(result2);
						}
						return result2.Miss();
					}
					flag = true;
					result2 = uniqueRef.Get.GetInterface().SetState(saveDataId, SaveDataState.Processing);
					if (result2.IsFailure())
					{
						return result2.Miss();
					}
					result2 = uniqueRef.Get.GetInterface().SetSpaceId(saveDataId, _003CSaveDataFileSystemService_003EF8D60E4D1C37386219B36363BEE2B337AF64DB69C780C636289B2928C31E2263F__Anonymous.ConvertToRealSpaceId(creationInfo.SpaceId));
					if (result2.IsFailure())
					{
						return result2.Miss();
					}
					result2 = QuerySaveDataTotalSize(out var outTotalSize, creationInfo.Size, creationInfo.JournalSize);
					if (result2.IsFailure())
					{
						return result2.Miss();
					}
					result2 = uniqueRef.Get.GetInterface().SetSize(saveDataId, outTotalSize);
					if (result2.IsFailure())
					{
						return result2.Miss();
					}
					result2 = uniqueRef.Get.GetInterface().Commit();
					if (result2.IsFailure())
					{
						Hos.Diag.Impl.LogImpl(Log.EmptyModuleName, LogSeverity.Info, (global::System.ReadOnlySpan<byte>)new byte[49]
						{
							91, 102, 115, 93, 32, 69, 114, 114, 111, 114,
							32, 58, 32, 70, 97, 105, 108, 101, 100, 32,
							116, 111, 32, 99, 111, 109, 109, 105, 116, 32,
							115, 97, 118, 101, 32, 100, 97, 116, 97, 32,
							105, 110, 100, 101, 120, 101, 114, 46, 10
						}, 1224, "/_/src/LibHac/FsSrv/SaveDataFileSystemService.cs", "CreateSaveDataFileSystemCore");
						return result2.Miss();
					}
					if (result2.IsFailure())
					{
						if (ResultFs.AlreadyExists.Includes(result2))
						{
							return ResultFs.PathAlreadyExists.LogConverted(result2);
						}
						return result2;
					}
				}
				LibHac.Fs.Path saveDataRootPath = _saveDataRootPath.DangerousGetPath();
				try
				{
					Result result2 = _serviceImpl.CreateSaveDataFileSystem(saveDataId, in creationInfo, ref saveDataRootPath, skipFormat: false);
					if (result2.IsFailure())
					{
						if (!ResultFs.PathAlreadyExists.Includes(result2))
						{
							return result2.Miss();
						}
						result2 = DeleteSaveDataFileSystemCore(creationInfo.SpaceId, saveDataId, wipeSaveFile: false);
						if (result2.IsFailure())
						{
							return result2.Miss();
						}
						result2 = _serviceImpl.CreateSaveDataFileSystem(saveDataId, in creationInfo, ref saveDataRootPath, skipFormat: false);
						if (result2.IsFailure())
						{
							return result2.Miss();
						}
					}
					if (creationInfo.MetaType != 0)
					{
						result2 = _serviceImpl.CreateSaveDataMeta(saveDataId, creationInfo.SpaceId, creationInfo.MetaType, creationInfo.MetaSize);
						if (result2.IsFailure())
						{
							return result2.Miss();
						}
						if (creationInfo.MetaType == SaveDataMetaType.Thumbnail)
						{
							using UniqueRef<LibHac.Fs.Fsa.IFile> uniqueRef2 = default(UniqueRef<LibHac.Fs.Fsa.IFile>);
							result2 = _serviceImpl.OpenSaveDataMeta(ref uniqueRef2.Ref, saveDataId, creationInfo.SpaceId, creationInfo.MetaType);
							if (result2.IsFailure())
							{
								return result2.Miss();
							}
							global::System.ReadOnlySpan<byte> source = global::System.Span<byte>.op_Implicit(stackalloc byte[32]);
							LibHac.Fs.Fsa.IFile get = uniqueRef2.Get;
							long offset = 0L;
							WriteOption option = WriteOption.Flush;
							result2 = get.Write(offset, source, in option);
							if (result2.IsFailure())
							{
								return result2.Miss();
							}
						}
					}
					if (leaveUnfinalized)
					{
						flag = false;
						return Result.Success;
					}
					if (creationInfo.Attribute.StaticSaveDataId != LibHac.Fs.SaveData.SaveIndexerId)
					{
						result2 = uniqueRef.Get.GetInterface().SetState(saveDataId, SaveDataState.Normal);
						if (result2.IsFailure())
						{
							return result2.Miss();
						}
						result2 = uniqueRef.Get.GetInterface().Commit();
						if (result2.IsFailure())
						{
							return result2.Miss();
						}
					}
					flag = false;
					return Result.Success;
				}
				finally
				{
					saveDataRootPath.Dispose();
				}
			}
			finally
			{
				if (flag)
				{
					Result result2 = DeleteSaveDataFileSystemCore(creationInfo.SpaceId, saveDataId, wipeSaveFile: false);
					if (result2.IsFailure())
					{
						Hos.Diag.Impl.LogImpl(Log.EmptyModuleName, LogSeverity.Info, global::System.ReadOnlySpan<byte>.op_Implicit(GetRollbackErrorMessage(result2)), 1332, "/_/src/LibHac/FsSrv/SaveDataFileSystemService.cs", "CreateSaveDataFileSystemCore");
					}
					if (flag2 && saveDataId != LibHac.Fs.SaveData.SaveIndexerId)
					{
						result2 = uniqueRef.Get.GetInterface().GetValue(out var value2, saveDataId);
						if (result2.IsSuccess() && value2.SpaceId == creationInfo.SpaceId)
						{
							uniqueRef.Get.GetInterface().Delete(saveDataId);
							if (result2.IsFailure() && !ResultFs.TargetNotFound.Includes(result2))
							{
								Hos.Diag.Impl.LogImpl(Log.EmptyModuleName, LogSeverity.Info, global::System.ReadOnlySpan<byte>.op_Implicit(GetRollbackErrorMessage(result2)), 1344, "/_/src/LibHac/FsSrv/SaveDataFileSystemService.cs", "CreateSaveDataFileSystemCore");
							}
							uniqueRef.Get.GetInterface().Commit();
							if (result2.IsFailure())
							{
								Hos.Diag.Impl.LogImpl(Log.EmptyModuleName, LogSeverity.Info, global::System.ReadOnlySpan<byte>.op_Implicit(GetRollbackErrorMessage(result2)), 1350, "/_/src/LibHac/FsSrv/SaveDataFileSystemService.cs", "CreateSaveDataFileSystemCore");
							}
						}
					}
				}
			}
		}
		[CompilerGenerated]
		static byte[] GetRollbackErrorMessage(Result result)
		{
			string text = $"[fs] Error : Failed to rollback save data creation. ({result.Value:x})\n";
			return Encoding.UTF8.GetBytes(text);
		}
	}

	public Result GetSaveDataInfo(out SaveDataInfo info, SaveDataSpaceId spaceId, SaveDataAttribute attribute)
	{
		UnsafeHelpers.SkipParamInit<SaveDataInfo>(out info);
		using (new ScopedStorageLayoutTypeSetter(StorageLayoutType.NonGameCard))
		{
			using UniqueRef<SaveDataIndexerAccessor> uniqueRef = default(UniqueRef<SaveDataIndexerAccessor>);
			Result result = OpenSaveDataIndexerAccessor(ref uniqueRef.Ref, spaceId);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = uniqueRef.Get.GetInterface().Get(out var value, in attribute);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			SaveDataIndexer.GenerateSaveDataInfo(out info, in attribute, in value);
			return Result.Success;
		}
	}

	public Result QuerySaveDataTotalSize(out long outTotalSize, long dataSize, long journalSize)
	{
		UnsafeHelpers.SkipParamInit<long>(out outTotalSize);
		if (dataSize < 0 || journalSize < 0)
		{
			return ResultFs.InvalidSize.Log();
		}
		long totalSize;
		Result result = _serviceImpl.QuerySaveDataTotalSize(out totalSize, 16384L, dataSize, journalSize);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		outTotalSize = totalSize;
		return Result.Success;
	}

	public Result CreateSaveDataFileSystem(in SaveDataAttribute attribute, in SaveDataCreationInfo creationInfo, in SaveDataMetaInfo metaInfo)
	{
		Result result = SaveDataCreationInfo2.Make(out var creationInfo2, in attribute, creationInfo.Size, creationInfo.JournalSize, creationInfo.BlockSize, creationInfo.OwnerId, creationInfo.Flags, creationInfo.SpaceId, _003CSaveDataFileSystemService_003EF8D60E4D1C37386219B36363BEE2B337AF64DB69C780C636289B2928C31E2263F__Anonymous.GetSaveDataFormatType(in attribute));
		if (result.IsFailure())
		{
			return result.Miss();
		}
		creationInfo2.IsHashSaltEnabled = false;
		creationInfo2.MetaType = metaInfo.Type;
		creationInfo2.MetaSize = metaInfo.Size;
		result = CreateSaveDataFileSystemWithCreationInfo2(in creationInfo2);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public Result CreateSaveDataFileSystemWithHashSalt(in SaveDataAttribute attribute, in SaveDataCreationInfo creationInfo, in SaveDataMetaInfo metaInfo, in HashSalt hashSalt)
	{
		Result result = SaveDataCreationInfo2.Make(out var creationInfo2, in attribute, creationInfo.Size, creationInfo.JournalSize, creationInfo.BlockSize, creationInfo.OwnerId, creationInfo.Flags, creationInfo.SpaceId, _003CSaveDataFileSystemService_003EF8D60E4D1C37386219B36363BEE2B337AF64DB69C780C636289B2928C31E2263F__Anonymous.GetSaveDataFormatType(in attribute));
		if (result.IsFailure())
		{
			return result.Miss();
		}
		creationInfo2.IsHashSaltEnabled = true;
		creationInfo2.HashSalt = hashSalt;
		creationInfo2.MetaType = metaInfo.Type;
		creationInfo2.MetaSize = metaInfo.Size;
		result = CreateSaveDataFileSystemWithCreationInfo2(in creationInfo2);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public Result CreateSaveDataFileSystemWithCreationInfo2(in SaveDataCreationInfo2 creationInfo)
	{
		StorageLayoutType storageFlag = _003CSaveDataFileSystemService_003EF8D60E4D1C37386219B36363BEE2B337AF64DB69C780C636289B2928C31E2263F__Anonymous.DecidePossibleStorageFlag(creationInfo.Attribute.Type, creationInfo.SpaceId);
		using (new ScopedStorageLayoutTypeSetter(storageFlag))
		{
			Result programInfo2 = GetProgramInfo(out var programInfo);
			if (programInfo2.IsFailure())
			{
				return programInfo2.Miss();
			}
			if (creationInfo.IsHashSaltEnabled && !programInfo.AccessControl.CanCall(OperationType.CreateSaveDataWithHashSalt))
			{
				return ResultFs.PermissionDenied.Log();
			}
			ProgramId programId = ResolveDefaultSaveDataReferenceProgramId(programInfo.ProgramId);
			programInfo2 = _003CSaveDataFileSystemService_003EF8D60E4D1C37386219B36363BEE2B337AF64DB69C780C636289B2928C31E2263F__SaveDataAccessibilityChecker.CheckCreate(creationInfo.SpaceId, in creationInfo.Attribute, creationInfo.OwnerId, programInfo, _processId, programId);
			if (programInfo2.IsFailure())
			{
				return programInfo2.Miss();
			}
			if (creationInfo.Attribute.Type == SaveDataType.Account && creationInfo.Attribute.UserId == LibHac.Fs.SaveData.InvalidUserId)
			{
				SaveDataCreationInfo2 creationInfo2 = creationInfo;
				if (creationInfo2.Attribute.ProgramId == ProgramId.InvalidId)
				{
					creationInfo2.Attribute.ProgramId = ResolveDefaultSaveDataReferenceProgramId(programInfo.ProgramId);
				}
				if (creationInfo2.OwnerId == 0L)
				{
					creationInfo2.OwnerId = ResolveDefaultSaveDataReferenceProgramId(programInfo.ProgramId).Value;
				}
				programInfo2 = CreateSaveDataFileSystemCore(in creationInfo2, leaveUnfinalized: false);
				if (programInfo2.IsFailure())
				{
					return programInfo2.Miss();
				}
			}
			else
			{
				programInfo2 = CreateSaveDataFileSystemCore(in creationInfo, leaveUnfinalized: false);
				if (programInfo2.IsFailure())
				{
					return programInfo2.Miss();
				}
			}
			return Result.Success;
		}
	}

	public Result CreateSaveDataFileSystemBySystemSaveDataId(in SaveDataAttribute attribute, in SaveDataCreationInfo creationInfo)
	{
		StorageLayoutType storageFlag = _003CSaveDataFileSystemService_003EF8D60E4D1C37386219B36363BEE2B337AF64DB69C780C636289B2928C31E2263F__Anonymous.DecidePossibleStorageFlag(attribute.Type, creationInfo.SpaceId);
		using (new ScopedStorageLayoutTypeSetter(storageFlag))
		{
			Result programInfo2 = GetProgramInfo(out var programInfo);
			if (programInfo2.IsFailure())
			{
				return programInfo2.Miss();
			}
			if (!_003CSaveDataFileSystemService_003EF8D60E4D1C37386219B36363BEE2B337AF64DB69C780C636289B2928C31E2263F__Anonymous.IsStaticSaveDataIdValueRange(attribute.StaticSaveDataId))
			{
				return ResultFs.InvalidArgument.Log();
			}
			ulong ownerId = ((creationInfo.OwnerId == 0L) ? programInfo.ProgramIdValue : creationInfo.OwnerId);
			programInfo2 = _003CSaveDataFileSystemService_003EF8D60E4D1C37386219B36363BEE2B337AF64DB69C780C636289B2928C31E2263F__SaveDataAccessibilityChecker.CheckCreate(creationInfo.SpaceId, in attribute, ownerId, programInfo, _processId, programInfo.ProgramId);
			if (programInfo2.IsFailure())
			{
				return programInfo2.Miss();
			}
			programInfo2 = SaveDataCreationInfo2.Make(out var creationInfo2, in attribute, creationInfo.Size, creationInfo.JournalSize, creationInfo.BlockSize, ownerId, creationInfo.Flags, creationInfo.SpaceId, _003CSaveDataFileSystemService_003EF8D60E4D1C37386219B36363BEE2B337AF64DB69C780C636289B2928C31E2263F__Anonymous.GetSaveDataFormatType(in attribute));
			if (programInfo2.IsFailure())
			{
				return programInfo2.Miss();
			}
			creationInfo2.IsHashSaltEnabled = false;
			creationInfo2.MetaType = SaveDataMetaType.None;
			creationInfo2.MetaSize = 0;
			programInfo2 = CreateSaveDataFileSystemCore(in creationInfo2, leaveUnfinalized: false);
			if (programInfo2.IsFailure())
			{
				return programInfo2.Miss();
			}
			return Result.Success;
		}
	}

	public Result ExtendSaveDataFileSystem(SaveDataSpaceId spaceId, ulong saveDataId, long dataSize, long journalSize)
	{
		Result programInfo2 = GetProgramInfo(out var programInfo);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		SaveDataAttribute key;
		using (UniqueRef<SaveDataIndexerAccessor> uniqueRef = default(UniqueRef<SaveDataIndexerAccessor>))
		{
			programInfo2 = OpenSaveDataIndexerAccessor(ref uniqueRef.Ref, spaceId);
			if (programInfo2.IsFailure())
			{
				return programInfo2.Miss();
			}
			programInfo2 = uniqueRef.Get.GetInterface().GetKey(out key, saveDataId);
			if (programInfo2.IsFailure())
			{
				return programInfo2.Miss();
			}
			programInfo2 = _003CSaveDataFileSystemService_003EF8D60E4D1C37386219B36363BEE2B337AF64DB69C780C636289B2928C31E2263F__SaveDataAccessibilityChecker.CheckExtend(spaceId, in key, programInfo, _processId, ReadExtraData);
			if (programInfo2.IsFailure())
			{
				return programInfo2.Miss();
			}
			programInfo2 = uniqueRef.Get.GetInterface().GetValue(out var value, saveDataId);
			if (programInfo2.IsFailure())
			{
				return programInfo2.Miss();
			}
			switch (value.State)
			{
			case SaveDataState.Processing:
			case SaveDataState.MarkedForDeletion:
			case SaveDataState.Extending:
				return ResultFs.TargetLocked.Log();
			case SaveDataState.State2:
				return ResultFs.SaveDataCorrupted.Log();
			default:
				return ResultFs.InvalidSaveDataState.Log();
			case SaveDataState.Normal:
				programInfo2 = uniqueRef.Get.GetInterface().SetState(saveDataId, SaveDataState.Extending);
				if (programInfo2.IsFailure())
				{
					return programInfo2.Miss();
				}
				programInfo2 = uniqueRef.Get.GetInterface().Commit();
				if (programInfo2.IsFailure())
				{
					return programInfo2.Miss();
				}
				break;
			}
		}
		using (UniqueRef<SaveDataIndexerAccessor> uniqueRef2 = default(UniqueRef<SaveDataIndexerAccessor>))
		{
			programInfo2 = OpenSaveDataIndexerAccessor(ref uniqueRef2.Ref, spaceId);
			if (programInfo2.IsFailure())
			{
				return programInfo2.Miss();
			}
			programInfo2 = uniqueRef2.Get.GetInterface().GetKey(out key, saveDataId);
			if (programInfo2.IsFailure())
			{
				return programInfo2.Miss();
			}
		}
		LibHac.Fs.Path saveDataRootPath = _saveDataRootPath.DangerousGetPath();
		try
		{
			long extendedTotalSize;
			Result result = _serviceImpl.StartExtendSaveDataFileSystem(out extendedTotalSize, saveDataId, spaceId, key.Type, dataSize, journalSize, ref saveDataRootPath);
			if (result.IsFailure())
			{
				using (UniqueRef<SaveDataIndexerAccessor> uniqueRef3 = default(UniqueRef<SaveDataIndexerAccessor>))
				{
					programInfo2 = OpenSaveDataIndexerAccessor(ref uniqueRef3.Ref, spaceId);
					if (programInfo2.IsFailure())
					{
						return programInfo2.Miss();
					}
					if (uniqueRef3.Get.GetInterface().GetValue(out var value2, saveDataId).IsSuccess())
					{
						_serviceImpl.RevertExtendSaveDataFileSystem(saveDataId, spaceId, value2.Size, ref saveDataRootPath);
					}
					if (uniqueRef3.Get.GetInterface().SetState(saveDataId, SaveDataState.Normal).IsSuccess())
					{
						uniqueRef3.Get.GetInterface().Commit().IgnoreResult();
					}
					return result.Miss();
				}
			}
			using (UniqueRef<SaveDataIndexerAccessor> uniqueRef4 = default(UniqueRef<SaveDataIndexerAccessor>))
			{
				programInfo2 = OpenSaveDataIndexerAccessor(ref uniqueRef4.Ref, spaceId);
				if (programInfo2.IsFailure())
				{
					return programInfo2.Miss();
				}
				Result result2 = uniqueRef4.Get.GetInterface().SetSize(saveDataId, extendedTotalSize);
				if (result2.IsFailure())
				{
					Array80<byte> buffer = default(Array80<byte>);
					global::System.Runtime.CompilerServices.Unsafe.SkipInit<Array80<byte>>(ref buffer);
					U8StringBuilder sb = new U8StringBuilder(_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array80<byte>, byte>(ref buffer, 80), autoExpand: true);
					_ = ref sb.Append((global::System.ReadOnlySpan<byte>)new byte[37]
					{
						91, 102, 115, 93, 32, 70, 97, 105, 108, 101,
						100, 32, 116, 111, 32, 115, 101, 116, 32, 115,
						105, 122, 101, 32, 111, 102, 32, 115, 97, 118,
						101, 32, 100, 97, 116, 97, 32
					}).AppendFormat(saveDataId, 'x', 16).Append((global::System.ReadOnlySpan<byte>)new byte[2] { 32, 40 })
						.AppendFormat(result2.Value, 'x', 255)
						.Append((global::System.ReadOnlySpan<byte>)new byte[2] { 41, 10 });
					Hos.Diag.Impl.LogImpl(Log.EmptyModuleName, LogSeverity.Info, global::System.Span<byte>.op_Implicit(sb.Buffer), 1618, "/_/src/LibHac/FsSrv/SaveDataFileSystemService.cs", "ExtendSaveDataFileSystem");
				}
				programInfo2 = uniqueRef4.Get.GetInterface().Commit();
				if (programInfo2.IsFailure())
				{
					return programInfo2.Miss();
				}
			}
			programInfo2 = _serviceImpl.FinishExtendSaveDataFileSystem(saveDataId, spaceId);
			if (programInfo2.IsFailure())
			{
				return programInfo2.Miss();
			}
			using (UniqueRef<SaveDataIndexerAccessor> uniqueRef5 = default(UniqueRef<SaveDataIndexerAccessor>))
			{
				programInfo2 = OpenSaveDataIndexerAccessor(ref uniqueRef5.Ref, spaceId);
				if (programInfo2.IsFailure())
				{
					return programInfo2.Miss();
				}
				programInfo2 = uniqueRef5.Get.GetInterface().SetState(saveDataId, SaveDataState.Normal);
				if (programInfo2.IsFailure())
				{
					return programInfo2.Miss();
				}
				programInfo2 = uniqueRef5.Get.GetInterface().Commit();
				if (programInfo2.IsFailure())
				{
					return programInfo2.Miss();
				}
			}
			return Result.Success;
		}
		finally
		{
			saveDataRootPath.Dispose();
		}
		Result ReadExtraData(out SaveDataExtraData data)
		{
			LibHac.Fs.Path saveDataRootPath2 = _saveDataRootPath.DangerousGetPath();
			try
			{
				return _serviceImpl.ReadSaveDataFileSystemExtraData(out data, spaceId, saveDataId, key.Type, ref saveDataRootPath2);
			}
			finally
			{
				saveDataRootPath2.Dispose();
			}
		}
	}

	public Result OpenSaveDataFileSystemCore(ref SharedRef<LibHac.Fs.Fsa.IFileSystem> outFileSystem, out ulong outSaveDataId, SaveDataSpaceId spaceId, in SaveDataAttribute attribute, bool openReadOnly, bool cacheExtraData)
	{
		UnsafeHelpers.SkipParamInit<ulong>(out outSaveDataId);
		UniqueRef<SaveDataIndexerAccessor> accessor = default(UniqueRef<SaveDataIndexerAccessor>);
		ulong saveDataId;
		try
		{
			SaveDataAttribute key = attribute;
			if (attribute.StaticSaveDataId == LibHac.Fs.SaveData.SaveIndexerId)
			{
				saveDataId = attribute.StaticSaveDataId;
			}
			else
			{
				Result result = OpenSaveDataIndexerAccessor(ref accessor.Ref, spaceId);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				result = accessor.Get.GetInterface().Get(out var value, in key);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				if (value.SpaceId != _003CSaveDataFileSystemService_003EF8D60E4D1C37386219B36363BEE2B337AF64DB69C780C636289B2928C31E2263F__Anonymous.ConvertToRealSpaceId(spaceId))
				{
					return ResultFs.TargetNotFound.Log();
				}
				if (value.State == SaveDataState.Extending)
				{
					return ResultFs.SaveDataExtending.Log();
				}
				saveDataId = value.SaveDataId;
			}
			LibHac.Fs.Path saveDataRootPath = _saveDataRootPath.DangerousGetPath();
			try
			{
				Result result2 = _serviceImpl.OpenSaveDataFileSystem(ref outFileSystem, spaceId, saveDataId, ref saveDataRootPath, openReadOnly, attribute.Type, cacheExtraData);
				if (!result2.IsSuccess())
				{
					if (ResultFs.PathNotFound.Includes(result2))
					{
						Result result3 = RemoveSaveIndexerEntry();
						if (result3.IsFailure())
						{
							return result3.Miss();
						}
						return ResultFs.TargetNotFound.LogConverted(result2);
					}
					if (ResultFs.TargetNotFound.Includes(result2))
					{
						Result result4 = RemoveSaveIndexerEntry();
						if (result4.IsFailure())
						{
							return result4.Miss();
						}
						return result2.Rethrow();
					}
					return result2.Miss();
				}
				outSaveDataId = saveDataId;
				return Result.Success;
			}
			finally
			{
				saveDataRootPath.Dispose();
			}
		}
		finally
		{
			((global::System.IDisposable)accessor).Dispose();
		}
		[CompilerGenerated]
		Result RemoveSaveIndexerEntry()
		{
			if (saveDataId != LibHac.Fs.SaveData.SaveIndexerId)
			{
				accessor.Get.GetInterface().Delete(saveDataId).IgnoreResult();
				accessor.Get.GetInterface().Commit().IgnoreResult();
			}
			return Result.Success;
		}
	}

	private Result OpenUserSaveDataFileSystemCore(ref SharedRef<LibHac.FsSrv.Sf.IFileSystem> outFileSystem, SaveDataSpaceId spaceId, in SaveDataAttribute attribute, ProgramInfo programInfo, bool openReadOnly)
	{
		StorageLayoutType storageFlag = _003CSaveDataFileSystemService_003EF8D60E4D1C37386219B36363BEE2B337AF64DB69C780C636289B2928C31E2263F__Anonymous.DecidePossibleStorageFlag(attribute.Type, spaceId);
		ulong saveDataId;
		SaveDataType type;
		using (new ScopedStorageLayoutTypeSetter(storageFlag))
		{
			using UniqueRef<IUniqueLock> uniqueRef = default(UniqueRef<IUniqueLock>);
			Result result = TryAcquireSaveDataMountCountSemaphore(ref uniqueRef.Ref);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			LibHac.Fs.Path saveDataRootPath = _saveDataRootPath.DangerousGetPath();
			try
			{
				bool flag = !_serviceImpl.IsAllowedDirectorySaveData(spaceId, ref saveDataRootPath);
				SharedRef<LibHac.Fs.Fsa.IFileSystem> baseFileSystem = default(SharedRef<LibHac.Fs.Fsa.IFileSystem>);
				try
				{
					result = OpenSaveDataFileSystemCore(ref baseFileSystem.Ref, out saveDataId, spaceId, in attribute, openReadOnly, cacheExtraData: true);
					if (result.IsFailure())
					{
						return result.Miss();
					}
					type = attribute.Type;
					result = _003CSaveDataFileSystemService_003EF8D60E4D1C37386219B36363BEE2B337AF64DB69C780C636289B2928C31E2263F__SaveDataAccessibilityChecker.CheckOpen(spaceId, in attribute, programInfo, _processId, ReadExtraData);
					if (result.IsFailure())
					{
						return result.Miss();
					}
					SharedRef<LibHac.Fs.Fsa.IFileSystem> baseFileSystem2 = new SharedRef<LibHac.Fs.Fsa.IFileSystem>(new StorageLayoutTypeSetFileSystem(ref baseFileSystem, storageFlag));
					try
					{
						SharedRef<LibHac.Fs.Fsa.IFileSystem> baseFileSystem3 = default(SharedRef<LibHac.Fs.Fsa.IFileSystem>);
						try
						{
							if (flag)
							{
								baseFileSystem3.Reset(new AsynchronousAccessFileSystem(ref baseFileSystem2));
							}
							else
							{
								baseFileSystem3.SetByMove(ref baseFileSystem2.Ref);
							}
							SharedRef<SaveDataFileSystemService> saveService = GetSharedFromThis();
							try
							{
								SharedRef<IEntryOpenCountSemaphoreManager> entryCountSemaphore = new SharedRef<IEntryOpenCountSemaphoreManager>(new _003CSaveDataFileSystemService_003EF8D60E4D1C37386219B36363BEE2B337AF64DB69C780C636289B2928C31E2263F__SaveDataOpenCountAdapter(ref saveService));
								try
								{
									SharedRef<LibHac.Fs.Fsa.IFileSystem> baseFileSystem4 = new SharedRef<LibHac.Fs.Fsa.IFileSystem>(new OpenCountFileSystem(ref baseFileSystem3, ref entryCountSemaphore, ref uniqueRef.Ref));
									try
									{
										PathFlags defaultPathFlags = FileSystemInterfaceAdapter.GetDefaultPathFlags();
										defaultPathFlags.AllowBackslash();
										defaultPathFlags.AllowInvalidCharacter();
										using SharedRef<LibHac.FsSrv.Sf.IFileSystem> sharedRef = FileSystemInterfaceAdapter.CreateShared(ref baseFileSystem4, defaultPathFlags, allowAllOperations: false);
										outFileSystem.SetByMove(ref sharedRef.Ref);
										return Result.Success;
									}
									finally
									{
										((global::System.IDisposable)baseFileSystem4).Dispose();
									}
								}
								finally
								{
									((global::System.IDisposable)entryCountSemaphore).Dispose();
								}
							}
							finally
							{
								((global::System.IDisposable)saveService).Dispose();
							}
						}
						finally
						{
							((global::System.IDisposable)baseFileSystem3).Dispose();
						}
					}
					finally
					{
						((global::System.IDisposable)baseFileSystem2).Dispose();
					}
				}
				finally
				{
					((global::System.IDisposable)baseFileSystem).Dispose();
				}
			}
			finally
			{
				saveDataRootPath.Dispose();
			}
		}
		Result ReadExtraData(out SaveDataExtraData data)
		{
			LibHac.Fs.Path saveDataRootPath2 = _saveDataRootPath.DangerousGetPath();
			try
			{
				return _serviceImpl.ReadSaveDataFileSystemExtraData(out data, spaceId, saveDataId, type, ref saveDataRootPath2);
			}
			finally
			{
				saveDataRootPath2.Dispose();
			}
		}
	}

	private Result OpenUserSaveDataFileSystem(ref SharedRef<LibHac.FsSrv.Sf.IFileSystem> outFileSystem, SaveDataSpaceId spaceId, in SaveDataAttribute attribute, bool openReadOnly)
	{
		Result programInfo2 = GetProgramInfo(out var programInfo);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		programInfo2 = _003CSaveDataFileSystemService_003EF8D60E4D1C37386219B36363BEE2B337AF64DB69C780C636289B2928C31E2263F__SaveDataAccessibilityChecker.CheckOpenPre(spaceId, in attribute, programInfo, _processId);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		SaveDataAttribute attribute2;
		if (attribute.ProgramId.Value == 0L)
		{
			ProgramId programId = ResolveDefaultSaveDataReferenceProgramId(programInfo.ProgramId);
			programInfo2 = SaveDataAttribute.Make(out attribute2, programId, attribute.Type, attribute.UserId, attribute.StaticSaveDataId, attribute.Index);
			if (programInfo2.IsFailure())
			{
				return programInfo2.Miss();
			}
		}
		else
		{
			attribute2 = attribute;
		}
		SaveDataSpaceId spaceId2;
		if (attribute2.Type == SaveDataType.Cache)
		{
			programInfo2 = GetCacheStorageSpaceId(out spaceId2, attribute2.ProgramId.Value);
			if (programInfo2.IsFailure())
			{
				return programInfo2.Miss();
			}
		}
		else
		{
			spaceId2 = spaceId;
		}
		return OpenUserSaveDataFileSystemCore(ref outFileSystem, spaceId2, in attribute2, programInfo, openReadOnly).Ret();
	}

	public Result OpenSaveDataFileSystem(ref SharedRef<LibHac.FsSrv.Sf.IFileSystem> outFileSystem, SaveDataSpaceId spaceId, in SaveDataAttribute attribute)
	{
		return OpenUserSaveDataFileSystem(ref outFileSystem, spaceId, in attribute, openReadOnly: false).Ret();
	}

	public Result OpenReadOnlySaveDataFileSystem(ref SharedRef<LibHac.FsSrv.Sf.IFileSystem> outGileSystem, SaveDataSpaceId spaceId, in SaveDataAttribute attribute)
	{
		return OpenUserSaveDataFileSystem(ref outGileSystem, spaceId, in attribute, openReadOnly: true).Ret();
	}

	public Result OpenSaveDataFileSystemBySystemSaveDataId(ref SharedRef<LibHac.FsSrv.Sf.IFileSystem> outFileSystem, SaveDataSpaceId spaceId, in SaveDataAttribute attribute)
	{
		if (!_003CSaveDataFileSystemService_003EF8D60E4D1C37386219B36363BEE2B337AF64DB69C780C636289B2928C31E2263F__Anonymous.IsStaticSaveDataIdValueRange(attribute.StaticSaveDataId))
		{
			return ResultFs.InvalidArgument.Log();
		}
		Result programInfo2 = GetProgramInfo(out var programInfo);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		StorageLayoutType storageFlag = _003CSaveDataFileSystemService_003EF8D60E4D1C37386219B36363BEE2B337AF64DB69C780C636289B2928C31E2263F__Anonymous.DecidePossibleStorageFlag(attribute.Type, spaceId);
		ulong saveDataId;
		SaveDataType type;
		using (new ScopedStorageLayoutTypeSetter(storageFlag))
		{
			Accessibility accessibilityFor = programInfo.AccessControl.GetAccessibilityFor(AccessibilityType.MountSystemSaveData);
			if (!accessibilityFor.CanRead || !accessibilityFor.CanWrite)
			{
				return ResultFs.PermissionDenied.Log();
			}
			LibHac.Fs.Path saveDataRootPath = _saveDataRootPath.DangerousGetPath();
			try
			{
				bool flag = !_serviceImpl.IsAllowedDirectorySaveData(spaceId, ref saveDataRootPath);
				SharedRef<LibHac.Fs.Fsa.IFileSystem> baseFileSystem = default(SharedRef<LibHac.Fs.Fsa.IFileSystem>);
				try
				{
					programInfo2 = OpenSaveDataFileSystemCore(ref baseFileSystem.Ref, out saveDataId, spaceId, in attribute, openReadOnly: false, cacheExtraData: true);
					if (programInfo2.IsFailure())
					{
						return programInfo2.Miss();
					}
					type = attribute.Type;
					programInfo2 = _003CSaveDataFileSystemService_003EF8D60E4D1C37386219B36363BEE2B337AF64DB69C780C636289B2928C31E2263F__SaveDataAccessibilityChecker.CheckOpen(spaceId, in attribute, programInfo, _processId, ReadExtraData);
					if (programInfo2.IsFailure())
					{
						return programInfo2.Miss();
					}
					SharedRef<LibHac.Fs.Fsa.IFileSystem> baseFileSystem2 = new SharedRef<LibHac.Fs.Fsa.IFileSystem>(new StorageLayoutTypeSetFileSystem(ref baseFileSystem, storageFlag));
					try
					{
						SharedRef<LibHac.Fs.Fsa.IFileSystem> baseFileSystem3 = default(SharedRef<LibHac.Fs.Fsa.IFileSystem>);
						try
						{
							if (flag)
							{
								baseFileSystem3.Reset(new AsynchronousAccessFileSystem(ref baseFileSystem2));
							}
							else
							{
								baseFileSystem3.SetByMove(ref baseFileSystem2.Ref);
							}
							SharedRef<SaveDataFileSystemService> saveService = GetSharedFromThis();
							try
							{
								SharedRef<IEntryOpenCountSemaphoreManager> entryCountSemaphore = new SharedRef<IEntryOpenCountSemaphoreManager>(new _003CSaveDataFileSystemService_003EF8D60E4D1C37386219B36363BEE2B337AF64DB69C780C636289B2928C31E2263F__SaveDataOpenCountAdapter(ref saveService));
								try
								{
									SharedRef<LibHac.Fs.Fsa.IFileSystem> baseFileSystem4 = new SharedRef<LibHac.Fs.Fsa.IFileSystem>(new OpenCountFileSystem(ref baseFileSystem3, ref entryCountSemaphore));
									try
									{
										PathFlags defaultPathFlags = FileSystemInterfaceAdapter.GetDefaultPathFlags();
										defaultPathFlags.AllowBackslash();
										defaultPathFlags.AllowInvalidCharacter();
										using SharedRef<LibHac.FsSrv.Sf.IFileSystem> sharedRef = FileSystemInterfaceAdapter.CreateShared(ref baseFileSystem4, defaultPathFlags, allowAllOperations: false);
										outFileSystem.SetByMove(ref sharedRef.Ref);
										return Result.Success;
									}
									finally
									{
										((global::System.IDisposable)baseFileSystem4).Dispose();
									}
								}
								finally
								{
									((global::System.IDisposable)entryCountSemaphore).Dispose();
								}
							}
							finally
							{
								((global::System.IDisposable)saveService).Dispose();
							}
						}
						finally
						{
							((global::System.IDisposable)baseFileSystem3).Dispose();
						}
					}
					finally
					{
						((global::System.IDisposable)baseFileSystem2).Dispose();
					}
				}
				finally
				{
					((global::System.IDisposable)baseFileSystem).Dispose();
				}
			}
			finally
			{
				saveDataRootPath.Dispose();
			}
		}
		Result ReadExtraData(out SaveDataExtraData data)
		{
			LibHac.Fs.Path saveDataRootPath2 = _saveDataRootPath.DangerousGetPath();
			try
			{
				return _serviceImpl.ReadSaveDataFileSystemExtraData(out data, spaceId, saveDataId, type, ref saveDataRootPath2).Ret();
			}
			finally
			{
				saveDataRootPath2.Dispose();
			}
		}
	}

	private Result ReadSaveDataFileSystemExtraDataCore(out SaveDataExtraData outExtraData, SaveDataSpaceId spaceId, ulong saveDataId, bool isTemporarySaveData)
	{
		UnsafeHelpers.SkipParamInit<SaveDataExtraData>(out outExtraData);
		using (new ScopedStorageLayoutTypeSetter(StorageLayoutType.NonGameCard))
		{
			using UniqueRef<SaveDataIndexerAccessor> uniqueRef = default(UniqueRef<SaveDataIndexerAccessor>);
			Result result = OpenSaveDataIndexerAccessor(ref uniqueRef.Ref, spaceId);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = uniqueRef.Get.GetInterface().GetKey(out var key, saveDataId);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			LibHac.Fs.Path saveDataRootPath = _saveDataRootPath.DangerousGetPath();
			try
			{
				return _serviceImpl.ReadSaveDataFileSystemExtraData(out outExtraData, spaceId, saveDataId, key.Type, ref saveDataRootPath).Ret();
			}
			finally
			{
				saveDataRootPath.Dispose();
			}
		}
	}

	private Result ReadSaveDataFileSystemExtraDataCore(out SaveDataExtraData outExtraData, Optional<SaveDataSpaceId> spaceId, ulong saveDataId, in SaveDataExtraData extraDataMask)
	{
		UnsafeHelpers.SkipParamInit<SaveDataExtraData>(out outExtraData);
		SaveDataSpaceId resolvedSpaceId;
		SaveDataAttribute key;
		using (new ScopedStorageLayoutTypeSetter(StorageLayoutType.NonGameCard))
		{
			Result programInfo2 = GetProgramInfo(out var programInfo);
			if (programInfo2.IsFailure())
			{
				return programInfo2.Miss();
			}
			if (!spaceId.HasValue)
			{
				using UniqueRef<SaveDataIndexerAccessor> uniqueRef = default(UniqueRef<SaveDataIndexerAccessor>);
				if (_003CSaveDataFileSystemService_003EF8D60E4D1C37386219B36363BEE2B337AF64DB69C780C636289B2928C31E2263F__Anonymous.IsStaticSaveDataIdValueRange(saveDataId))
				{
					programInfo2 = OpenSaveDataIndexerAccessor(ref uniqueRef.Ref, SaveDataSpaceId.System);
					if (programInfo2.IsFailure())
					{
						return programInfo2.Miss();
					}
				}
				else
				{
					programInfo2 = OpenSaveDataIndexerAccessor(ref uniqueRef.Ref, SaveDataSpaceId.User);
					if (programInfo2.IsFailure())
					{
						return programInfo2.Miss();
					}
				}
				programInfo2 = uniqueRef.Get.GetInterface().GetValue(out var value, saveDataId);
				if (programInfo2.IsFailure())
				{
					return programInfo2.Miss();
				}
				resolvedSpaceId = value.SpaceId;
				programInfo2 = uniqueRef.Get.GetInterface().GetKey(out key, saveDataId);
				if (programInfo2.IsFailure())
				{
					return programInfo2.Miss();
				}
			}
			else
			{
				using UniqueRef<SaveDataIndexerAccessor> uniqueRef2 = default(UniqueRef<SaveDataIndexerAccessor>);
				programInfo2 = OpenSaveDataIndexerAccessor(ref uniqueRef2.Ref, spaceId.ValueRo);
				if (programInfo2.IsFailure())
				{
					return programInfo2.Miss();
				}
				programInfo2 = uniqueRef2.Get.GetInterface().GetValue(out var _, saveDataId);
				if (programInfo2.IsFailure())
				{
					return programInfo2.Miss();
				}
				resolvedSpaceId = spaceId.Value;
				programInfo2 = uniqueRef2.Get.GetInterface().GetKey(out key, saveDataId);
				if (programInfo2.IsFailure())
				{
					return programInfo2.Miss();
				}
			}
			programInfo2 = _003CSaveDataFileSystemService_003EF8D60E4D1C37386219B36363BEE2B337AF64DB69C780C636289B2928C31E2263F__SaveDataAccessibilityChecker.CheckReadExtraData(resolvedSpaceId, in key, in extraDataMask, programInfo, _processId, ReadExtraData);
			if (programInfo2.IsFailure())
			{
				return programInfo2.Miss();
			}
			LibHac.Fs.Path saveDataRootPath = _saveDataRootPath.DangerousGetPath();
			try
			{
				programInfo2 = _serviceImpl.ReadSaveDataFileSystemExtraData(out var extraData, resolvedSpaceId, saveDataId, key.Type, ref saveDataRootPath);
				if (programInfo2.IsFailure())
				{
					return programInfo2.Miss();
				}
				_003CSaveDataFileSystemService_003EF8D60E4D1C37386219B36363BEE2B337AF64DB69C780C636289B2928C31E2263F__Anonymous.MaskExtraData(ref extraData, in extraDataMask);
				outExtraData = extraData;
				return Result.Success;
			}
			finally
			{
				saveDataRootPath.Dispose();
			}
		}
		Result ReadExtraData(out SaveDataExtraData data)
		{
			LibHac.Fs.Path saveDataRootPath2 = _saveDataRootPath.DangerousGetPath();
			try
			{
				return _serviceImpl.ReadSaveDataFileSystemExtraData(out data, resolvedSpaceId, saveDataId, key.Type, ref saveDataRootPath2);
			}
			finally
			{
				saveDataRootPath2.Dispose();
			}
		}
	}

	public Result ReadSaveDataFileSystemExtraData(OutBuffer extraData, ulong saveDataId)
	{
		if (extraData.Size != global::System.Runtime.CompilerServices.Unsafe.SizeOf<SaveDataExtraData>())
		{
			return ResultFs.InvalidArgument.Log();
		}
		if (extraData.IsNull)
		{
			return ResultFs.NullptrArgument.Log();
		}
		SaveDataExtraData reference = default(SaveDataExtraData);
		global::System.Runtime.CompilerServices.Unsafe.SkipInit<SaveDataExtraData>(ref reference);
		SpanHelpers.AsByteSpan(ref reference).Fill((byte)255);
		return ReadSaveDataFileSystemExtraDataCore(out extraData.As<SaveDataExtraData>(), default(Optional<SaveDataSpaceId>), saveDataId, in reference).Ret();
	}

	public Result ReadSaveDataFileSystemExtraDataBySaveDataAttribute(OutBuffer extraData, SaveDataSpaceId spaceId, in SaveDataAttribute attribute)
	{
		if (extraData.Size != global::System.Runtime.CompilerServices.Unsafe.SizeOf<SaveDataExtraData>())
		{
			return ResultFs.InvalidArgument.Log();
		}
		if (extraData.IsNull)
		{
			return ResultFs.NullptrArgument.Log();
		}
		ref SaveDataExtraData outExtraData = ref extraData.As<SaveDataExtraData>();
		Result programInfo2 = GetProgramInfo(out var programInfo);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		SaveDataAttribute attribute2 = attribute;
		if (attribute2.ProgramId == LibHac.Fs.SaveData.AutoResolveCallerProgramId)
		{
			attribute2.ProgramId = ResolveDefaultSaveDataReferenceProgramId(programInfo.ProgramId);
		}
		programInfo2 = GetSaveDataInfo(out var info, spaceId, attribute2);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		SaveDataExtraData reference = default(SaveDataExtraData);
		global::System.Runtime.CompilerServices.Unsafe.SkipInit<SaveDataExtraData>(ref reference);
		SpanHelpers.AsByteSpan(ref reference).Fill((byte)255);
		return ReadSaveDataFileSystemExtraDataCore(out outExtraData, spaceId, info.SaveDataId, in reference).Ret();
	}

	public Result ReadSaveDataFileSystemExtraDataBySaveDataSpaceId(OutBuffer extraData, SaveDataSpaceId spaceId, ulong saveDataId)
	{
		if (extraData.Size != global::System.Runtime.CompilerServices.Unsafe.SizeOf<SaveDataExtraData>())
		{
			return ResultFs.InvalidArgument.Log();
		}
		if (extraData.IsNull)
		{
			return ResultFs.NullptrArgument.Log();
		}
		ref SaveDataExtraData outExtraData = ref extraData.As<SaveDataExtraData>();
		SaveDataExtraData reference = default(SaveDataExtraData);
		global::System.Runtime.CompilerServices.Unsafe.SkipInit<SaveDataExtraData>(ref reference);
		SpanHelpers.AsByteSpan(ref reference).Fill((byte)255);
		return ReadSaveDataFileSystemExtraDataCore(out outExtraData, spaceId, saveDataId, in reference).Ret();
	}

	public Result ReadSaveDataFileSystemExtraDataWithMaskBySaveDataAttribute(OutBuffer extraData, SaveDataSpaceId spaceId, in SaveDataAttribute attribute, InBuffer extraDataMask)
	{
		if (extraDataMask.Size != global::System.Runtime.CompilerServices.Unsafe.SizeOf<SaveDataExtraData>())
		{
			return ResultFs.InvalidArgument.Log();
		}
		if (extraDataMask.IsNull)
		{
			return ResultFs.NullptrArgument.Log();
		}
		if (extraData.Size != global::System.Runtime.CompilerServices.Unsafe.SizeOf<SaveDataExtraData>())
		{
			return ResultFs.InvalidArgument.Log();
		}
		if (extraData.IsNull)
		{
			return ResultFs.NullptrArgument.Log();
		}
		ref readonly SaveDataExtraData extraDataMask2 = ref extraDataMask.As<SaveDataExtraData>();
		ref SaveDataExtraData outExtraData = ref extraData.As<SaveDataExtraData>();
		Result programInfo2 = GetProgramInfo(out var programInfo);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		SaveDataAttribute attribute2 = attribute;
		if (attribute2.ProgramId == LibHac.Fs.SaveData.AutoResolveCallerProgramId)
		{
			attribute2.ProgramId = ResolveDefaultSaveDataReferenceProgramId(programInfo.ProgramId);
		}
		programInfo2 = GetSaveDataInfo(out var info, spaceId, attribute2);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		return ReadSaveDataFileSystemExtraDataCore(out outExtraData, spaceId, info.SaveDataId, in extraDataMask2).Ret();
	}

	private Result WriteSaveDataFileSystemExtraDataCore(SaveDataSpaceId spaceId, ulong saveDataId, in SaveDataExtraData extraData, SaveDataType saveType, bool updateTimeStamp)
	{
		using (new ScopedStorageLayoutTypeSetter(StorageLayoutType.NonGameCard))
		{
			LibHac.Fs.Path saveDataRootPath = _saveDataRootPath.DangerousGetPath();
			try
			{
				return _serviceImpl.WriteSaveDataFileSystemExtraData(spaceId, saveDataId, in extraData, ref saveDataRootPath, saveType, updateTimeStamp).Ret();
			}
			finally
			{
				saveDataRootPath.Dispose();
			}
		}
	}

	private Result WriteSaveDataFileSystemExtraDataWithMaskCore(ulong saveDataId, SaveDataSpaceId spaceId, in SaveDataExtraData extraData, in SaveDataExtraData extraDataMask)
	{
		SaveDataAttribute key;
		using (new ScopedStorageLayoutTypeSetter(StorageLayoutType.NonGameCard))
		{
			Result programInfo2 = GetProgramInfo(out var programInfo);
			if (programInfo2.IsFailure())
			{
				return programInfo2.Miss();
			}
			using UniqueRef<SaveDataIndexerAccessor> uniqueRef = default(UniqueRef<SaveDataIndexerAccessor>);
			programInfo2 = OpenSaveDataIndexerAccessor(ref uniqueRef.Ref, spaceId);
			if (programInfo2.IsFailure())
			{
				return programInfo2.Miss();
			}
			programInfo2 = uniqueRef.Get.GetInterface().GetKey(out key, saveDataId);
			if (programInfo2.IsFailure())
			{
				return programInfo2.Miss();
			}
			SaveDataType type = key.Type;
			programInfo2 = _003CSaveDataFileSystemService_003EF8D60E4D1C37386219B36363BEE2B337AF64DB69C780C636289B2928C31E2263F__SaveDataAccessibilityChecker.CheckWriteExtraData(spaceId, in key, in extraDataMask, programInfo, _processId, ReadExtraData);
			if (programInfo2.IsFailure())
			{
				return programInfo2.Miss();
			}
			LibHac.Fs.Path saveDataRootPath = _saveDataRootPath.DangerousGetPath();
			try
			{
				programInfo2 = _serviceImpl.ReadSaveDataFileSystemExtraData(out var extraData2, spaceId, saveDataId, type, ref saveDataRootPath);
				if (programInfo2.IsFailure())
				{
					return programInfo2.Miss();
				}
				_003CSaveDataFileSystemService_003EF8D60E4D1C37386219B36363BEE2B337AF64DB69C780C636289B2928C31E2263F__Anonymous.ModifySaveDataExtraData(ref extraData2, in extraData, in extraDataMask);
				return _serviceImpl.WriteSaveDataFileSystemExtraData(spaceId, saveDataId, in extraData2, ref saveDataRootPath, type, updateTimeStamp: false).Ret();
			}
			finally
			{
				saveDataRootPath.Dispose();
			}
		}
		Result ReadExtraData(out SaveDataExtraData data)
		{
			LibHac.Fs.Path saveDataRootPath2 = _saveDataRootPath.DangerousGetPath();
			try
			{
				return _serviceImpl.ReadSaveDataFileSystemExtraData(out data, spaceId, saveDataId, key.Type, ref saveDataRootPath2);
			}
			finally
			{
				saveDataRootPath2.Dispose();
			}
		}
	}

	public Result WriteSaveDataFileSystemExtraData(ulong saveDataId, SaveDataSpaceId spaceId, InBuffer extraData)
	{
		if (extraData.Size != global::System.Runtime.CompilerServices.Unsafe.SizeOf<SaveDataExtraData>())
		{
			return ResultFs.InvalidArgument.Log();
		}
		if (extraData.IsNull)
		{
			return ResultFs.NullptrArgument.Log();
		}
		ref readonly SaveDataExtraData extraData2 = ref extraData.As<SaveDataExtraData>();
		SaveDataExtraData extraDataMask = default(SaveDataExtraData);
		extraDataMask.Flags = (SaveDataFlags)(-1);
		return WriteSaveDataFileSystemExtraDataWithMaskCore(saveDataId, spaceId, in extraData2, in extraDataMask).Ret();
	}

	public Result WriteSaveDataFileSystemExtraDataWithMaskBySaveDataAttribute(in SaveDataAttribute attribute, SaveDataSpaceId spaceId, InBuffer extraData, InBuffer extraDataMask)
	{
		Result programInfo2 = GetProgramInfo(out var programInfo);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		SaveDataAttribute attribute2 = attribute;
		if (attribute2.ProgramId == LibHac.Fs.SaveData.AutoResolveCallerProgramId)
		{
			attribute2.ProgramId = ResolveDefaultSaveDataReferenceProgramId(programInfo.ProgramId);
		}
		programInfo2 = GetSaveDataInfo(out var info, spaceId, attribute2);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		return WriteSaveDataFileSystemExtraDataWithMask(info.SaveDataId, spaceId, extraData, extraDataMask).Ret();
	}

	public Result WriteSaveDataFileSystemExtraDataWithMask(ulong saveDataId, SaveDataSpaceId spaceId, InBuffer extraData, InBuffer extraDataMask)
	{
		if (extraData.Size != global::System.Runtime.CompilerServices.Unsafe.SizeOf<SaveDataExtraData>())
		{
			return ResultFs.InvalidArgument.Log();
		}
		if (extraData.IsNull)
		{
			return ResultFs.NullptrArgument.Log();
		}
		if (extraDataMask.Size != global::System.Runtime.CompilerServices.Unsafe.SizeOf<SaveDataExtraData>())
		{
			return ResultFs.InvalidArgument.Log();
		}
		if (extraDataMask.IsNull)
		{
			return ResultFs.NullptrArgument.Log();
		}
		return WriteSaveDataFileSystemExtraDataWithMaskCore(saveDataId, spaceId, in extraData.As<SaveDataExtraData>(), in extraDataMask.As<SaveDataExtraData>()).Ret();
	}

	public Result OpenSaveDataInfoReader(ref SharedRef<ISaveDataInfoReader> outInfoReader)
	{
		using (new ScopedStorageLayoutTypeSetter(StorageLayoutType.Bis))
		{
			Result programInfo2 = GetProgramInfo(out var programInfo);
			if (programInfo2.IsFailure())
			{
				return programInfo2.Miss();
			}
			if (!programInfo.AccessControl.CanCall(OperationType.OpenSaveDataInfoReader))
			{
				return ResultFs.PermissionDenied.Log();
			}
			if (!programInfo.AccessControl.CanCall(OperationType.OpenSaveDataInfoReaderForSystem))
			{
				return ResultFs.PermissionDenied.Log();
			}
			using SharedRef<SaveDataInfoReaderImpl> sharedRef = default(SharedRef<SaveDataInfoReaderImpl>);
			using (UniqueRef<SaveDataIndexerAccessor> uniqueRef = default(UniqueRef<SaveDataIndexerAccessor>))
			{
				programInfo2 = OpenSaveDataIndexerAccessor(ref uniqueRef.Ref, SaveDataSpaceId.System);
				if (programInfo2.IsFailure())
				{
					return programInfo2.Miss();
				}
				programInfo2 = uniqueRef.Get.GetInterface().OpenSaveDataInfoReader(ref sharedRef.Ref);
				if (programInfo2.IsFailure())
				{
					return programInfo2.Miss();
				}
			}
			outInfoReader.SetByMove(ref sharedRef.Ref);
			return Result.Success;
		}
	}

	public Result OpenSaveDataInfoReaderBySaveDataSpaceId(ref SharedRef<ISaveDataInfoReader> outInfoReader, SaveDataSpaceId spaceId)
	{
		using (new ScopedStorageLayoutTypeSetter(StorageLayoutType.NonGameCard))
		{
			Result programInfo2 = GetProgramInfo(out var programInfo);
			if (programInfo2.IsFailure())
			{
				return programInfo2.Miss();
			}
			programInfo2 = _003CSaveDataFileSystemService_003EF8D60E4D1C37386219B36363BEE2B337AF64DB69C780C636289B2928C31E2263F__Anonymous.CheckOpenSaveDataInfoReaderAccessControl(programInfo, _processId, spaceId);
			if (programInfo2.IsFailure())
			{
				return programInfo2.Miss();
			}
			using UniqueRef<SaveDataInfoFilterReader> uniqueRef2 = default(UniqueRef<SaveDataInfoFilterReader>);
			using (UniqueRef<SaveDataIndexerAccessor> uniqueRef = default(UniqueRef<SaveDataIndexerAccessor>))
			{
				programInfo2 = OpenSaveDataIndexerAccessor(ref uniqueRef.Ref, spaceId);
				if (programInfo2.IsFailure())
				{
					return programInfo2.Miss();
				}
				SharedRef<SaveDataInfoReaderImpl> reader = default(SharedRef<SaveDataInfoReaderImpl>);
				try
				{
					programInfo2 = uniqueRef.Get.GetInterface().OpenSaveDataInfoReader(ref reader.Ref);
					if (programInfo2.IsFailure())
					{
						return programInfo2.Miss();
					}
					SaveDataSpaceId value = _003CSaveDataFileSystemService_003EF8D60E4D1C37386219B36363BEE2B337AF64DB69C780C636289B2928C31E2263F__Anonymous.ConvertToRealSpaceId(spaceId);
					SaveDataInfoFilter infoFilter = new SaveDataInfoFilter(value, default(Optional<ProgramId>), default(Optional<SaveDataType>), default(Optional<UserId>), default(Optional<ulong>), default(Optional<ushort>), 0);
					uniqueRef2.Reset(new SaveDataInfoFilterReader(ref reader, in infoFilter));
				}
				finally
				{
					((global::System.IDisposable)reader).Dispose();
				}
			}
			outInfoReader.Set(ref uniqueRef2.Ref);
			return Result.Success;
		}
	}

	public Result OpenSaveDataInfoReaderWithFilter(ref SharedRef<ISaveDataInfoReader> outInfoReader, SaveDataSpaceId spaceId, in SaveDataFilter filter)
	{
		using (new ScopedStorageLayoutTypeSetter(StorageLayoutType.NonGameCard))
		{
			Result programInfo2 = GetProgramInfo(out var programInfo);
			if (programInfo2.IsFailure())
			{
				return programInfo2.Miss();
			}
			if (!programInfo.AccessControl.CanCall(OperationType.OpenSaveDataInfoReaderForInternal))
			{
				return ResultFs.PermissionDenied.Log();
			}
			programInfo2 = _003CSaveDataFileSystemService_003EF8D60E4D1C37386219B36363BEE2B337AF64DB69C780C636289B2928C31E2263F__Anonymous.CheckOpenSaveDataInfoReaderAccessControl(programInfo, _processId, spaceId);
			if (programInfo2.IsFailure())
			{
				return programInfo2.Miss();
			}
			using UniqueRef<SaveDataInfoFilterReader> uniqueRef2 = default(UniqueRef<SaveDataInfoFilterReader>);
			using (UniqueRef<SaveDataIndexerAccessor> uniqueRef = default(UniqueRef<SaveDataIndexerAccessor>))
			{
				programInfo2 = OpenSaveDataIndexerAccessor(ref uniqueRef.Ref, spaceId);
				if (programInfo2.IsFailure())
				{
					return programInfo2.Miss();
				}
				SharedRef<SaveDataInfoReaderImpl> reader = default(SharedRef<SaveDataInfoReaderImpl>);
				try
				{
					programInfo2 = uniqueRef.Get.GetInterface().OpenSaveDataInfoReader(ref reader.Ref);
					if (programInfo2.IsFailure())
					{
						return programInfo2.Miss();
					}
					SaveDataInfoFilter infoFilter = new SaveDataInfoFilter(_003CSaveDataFileSystemService_003EF8D60E4D1C37386219B36363BEE2B337AF64DB69C780C636289B2928C31E2263F__Anonymous.ConvertToRealSpaceId(spaceId), in filter);
					uniqueRef2.Reset(new SaveDataInfoFilterReader(ref reader, in infoFilter));
				}
				finally
				{
					((global::System.IDisposable)reader).Dispose();
				}
			}
			outInfoReader.Set(ref uniqueRef2.Ref);
			return Result.Success;
		}
	}

	private Result FindSaveDataWithFilterImpl(out long count, out SaveDataInfo info, SaveDataSpaceId spaceId, in SaveDataInfoFilter infoFilter)
	{
		UnsafeHelpers.SkipParamInit<long, SaveDataInfo>(out count, out info);
		SharedRef<SaveDataInfoReaderImpl> reader = default(SharedRef<SaveDataInfoReaderImpl>);
		try
		{
			using UniqueRef<SaveDataIndexerAccessor> uniqueRef = default(UniqueRef<SaveDataIndexerAccessor>);
			Result result = OpenSaveDataIndexerAccessor(ref uniqueRef.Ref, spaceId);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = uniqueRef.Get.GetInterface().OpenSaveDataInfoReader(ref reader.Ref);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			using UniqueRef<SaveDataInfoFilterReader> uniqueRef2 = new UniqueRef<SaveDataInfoFilterReader>(new SaveDataInfoFilterReader(ref reader, in infoFilter));
			return uniqueRef2.Get.Read(out count, new OutBuffer(SpanHelpers.AsByteSpan(ref info))).Ret();
		}
		finally
		{
			((global::System.IDisposable)reader).Dispose();
		}
	}

	public Result FindSaveDataWithFilter(out long count, OutBuffer saveDataInfoBuffer, SaveDataSpaceId spaceId, in SaveDataFilter filter)
	{
		UnsafeHelpers.SkipParamInit<long>(out count);
		if (saveDataInfoBuffer.Size != global::System.Runtime.CompilerServices.Unsafe.SizeOf<SaveDataInfo>())
		{
			return ResultFs.InvalidArgument.Log();
		}
		if (saveDataInfoBuffer.IsNull)
		{
			return ResultFs.NullptrArgument.Log();
		}
		using (new ScopedStorageLayoutTypeSetter(StorageLayoutType.NonGameCard))
		{
			Result programInfo2 = GetProgramInfo(out var programInfo);
			if (programInfo2.IsFailure())
			{
				return programInfo2.Miss();
			}
			programInfo2 = _003CSaveDataFileSystemService_003EF8D60E4D1C37386219B36363BEE2B337AF64DB69C780C636289B2928C31E2263F__Anonymous.CheckOpenSaveDataInfoReaderAccessControl(programInfo, _processId, spaceId);
			if (programInfo2.IsFailure())
			{
				if (!ResultFs.PermissionDenied.Includes(programInfo2))
				{
					return programInfo2.Miss();
				}
				programInfo2 = _003CSaveDataFileSystemService_003EF8D60E4D1C37386219B36363BEE2B337AF64DB69C780C636289B2928C31E2263F__SaveDataAccessibilityChecker.CheckFind(spaceId, in filter, programInfo, _processId);
				if (programInfo2.IsFailure())
				{
					return programInfo2.Miss();
				}
			}
			SaveDataFilter filter2 = filter;
			if (filter.Attribute.ProgramId == ProgramId.InvalidId)
			{
				filter2.Attribute.ProgramId = ResolveDefaultSaveDataReferenceProgramId(programInfo.ProgramId);
			}
			SaveDataInfoFilter infoFilter = new SaveDataInfoFilter(_003CSaveDataFileSystemService_003EF8D60E4D1C37386219B36363BEE2B337AF64DB69C780C636289B2928C31E2263F__Anonymous.ConvertToRealSpaceId(spaceId), in filter2);
			programInfo2 = FindSaveDataWithFilterImpl(out var count2, out saveDataInfoBuffer.As<SaveDataInfo>(), spaceId, in infoFilter);
			if (programInfo2.IsFailure())
			{
				return programInfo2.Miss();
			}
			count = count2;
			return Result.Success;
		}
	}

	private Result CreateEmptyThumbnailFile(SaveDataSpaceId spaceId, ulong saveDataId)
	{
		Result result = _serviceImpl.CreateSaveDataMeta(saveDataId, spaceId, SaveDataMetaType.Thumbnail, 262240L);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		using UniqueRef<LibHac.Fs.Fsa.IFile> uniqueRef = default(UniqueRef<LibHac.Fs.Fsa.IFile>);
		result = _serviceImpl.OpenSaveDataMeta(ref uniqueRef.Ref, saveDataId, spaceId, SaveDataMetaType.Thumbnail);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		Hash hash = default(Hash);
		LibHac.Fs.Fsa.IFile get = uniqueRef.Get;
		long offset = 0L;
		global::System.ReadOnlySpan<byte> source = _003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array32<byte>, byte>(in hash.Value, 32);
		WriteOption option = WriteOption.Flush;
		result = get.Write(offset, source, in option);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	private Result OpenSaveDataInternalStorageFileSystemCore(ref SharedRef<LibHac.Fs.Fsa.IFileSystem> outFileSystem, SaveDataSpaceId spaceId, ulong saveDataId, bool isTemporaryTransferSave)
	{
		using (new ScopedStorageLayoutTypeSetter(StorageLayoutType.NonGameCard))
		{
			ulong saveDataId2;
			bool isReconstructible;
			using (UniqueRef<SaveDataIndexerAccessor> uniqueRef = default(UniqueRef<SaveDataIndexerAccessor>))
			{
				Result result = OpenSaveDataIndexerAccessor(ref uniqueRef.Ref, spaceId);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				result = uniqueRef.Get.GetInterface().GetValue(out var value, saveDataId);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				if (value.SpaceId != _003CSaveDataFileSystemService_003EF8D60E4D1C37386219B36363BEE2B337AF64DB69C780C636289B2928C31E2263F__Anonymous.ConvertToRealSpaceId(spaceId))
				{
					return ResultFs.TargetNotFound.Log();
				}
				if (value.State == SaveDataState.Extending)
				{
					return ResultFs.SaveDataExtending.Log();
				}
				saveDataId2 = value.SaveDataId;
				result = uniqueRef.Get.GetInterface().GetKey(out var key, saveDataId);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				isReconstructible = SaveDataProperties.IsReconstructible(key.Type, value.SpaceId);
			}
			SharedRef<LibHac.Fs.Fsa.IFileSystem> baseFileSystem = default(SharedRef<LibHac.Fs.Fsa.IFileSystem>);
			try
			{
				LibHac.Fs.Path saveDataRootPath = _saveDataRootPath.DangerousGetPath();
				try
				{
					Result result = _serviceImpl.OpenSaveDataInternalStorageFileSystem(ref baseFileSystem.Ref, spaceId, saveDataId2, ref saveDataRootPath, isTemporaryTransferSave, isReconstructible);
					if (result.IsFailure())
					{
						return result.Miss();
					}
					using SharedRef<LibHac.Fs.Fsa.IFileSystem> sharedRef = new SharedRef<LibHac.Fs.Fsa.IFileSystem>(new StorageLayoutTypeSetFileSystem(ref baseFileSystem, StorageLayoutType.NonGameCard));
					outFileSystem.SetByMove(ref sharedRef.Ref);
					return Result.Success;
				}
				finally
				{
					saveDataRootPath.Dispose();
				}
			}
			finally
			{
				((global::System.IDisposable)baseFileSystem).Dispose();
			}
		}
	}

	public Result OpenSaveDataInternalStorageFileSystem(ref SharedRef<LibHac.FsSrv.Sf.IFileSystem> outFileSystem, SaveDataSpaceId spaceId, ulong saveDataId)
	{
		Result programInfo2 = GetProgramInfo(out var programInfo);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		Accessibility accessibilityFor = programInfo.AccessControl.GetAccessibilityFor(AccessibilityType.MountSaveDataInternalStorage);
		if (!accessibilityFor.CanRead || !accessibilityFor.CanWrite)
		{
			return ResultFs.PermissionDenied.Log();
		}
		using UniqueRef<IUniqueLock> uniqueRef = default(UniqueRef<IUniqueLock>);
		programInfo2 = TryAcquireSaveDataMountCountSemaphore(ref uniqueRef.Ref);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		ulong saveDataId2;
		using (UniqueRef<SaveDataIndexerAccessor> uniqueRef2 = default(UniqueRef<SaveDataIndexerAccessor>))
		{
			programInfo2 = OpenSaveDataIndexerAccessor(ref uniqueRef2.Ref, spaceId);
			if (programInfo2.IsFailure())
			{
				return programInfo2.Miss();
			}
			programInfo2 = uniqueRef2.Get.GetInterface().GetValue(out var value, saveDataId);
			if (programInfo2.IsFailure())
			{
				return programInfo2.Miss();
			}
			if (value.SpaceId != _003CSaveDataFileSystemService_003EF8D60E4D1C37386219B36363BEE2B337AF64DB69C780C636289B2928C31E2263F__Anonymous.ConvertToRealSpaceId(spaceId))
			{
				return ResultFs.TargetNotFound.Log();
			}
			if (value.State == SaveDataState.Extending)
			{
				return ResultFs.SaveDataExtending.Log();
			}
			saveDataId2 = value.SaveDataId;
		}
		SharedRef<LibHac.Fs.Fsa.IFileSystem> baseFileSystem = default(SharedRef<LibHac.Fs.Fsa.IFileSystem>);
		try
		{
			programInfo2 = OpenSaveDataInternalStorageFileSystemCore(ref baseFileSystem.Ref, spaceId, saveDataId2, isTemporaryTransferSave: false);
			if (programInfo2.IsFailure())
			{
				return programInfo2.Miss();
			}
			SharedRef<LibHac.Fs.Fsa.IFileSystem> baseFileSystem2 = new SharedRef<LibHac.Fs.Fsa.IFileSystem>(new AsynchronousAccessFileSystem(ref baseFileSystem));
			try
			{
				SharedRef<SaveDataFileSystemService> saveService = GetSharedFromThis();
				try
				{
					SharedRef<IEntryOpenCountSemaphoreManager> entryCountSemaphore = new SharedRef<IEntryOpenCountSemaphoreManager>(new _003CSaveDataFileSystemService_003EF8D60E4D1C37386219B36363BEE2B337AF64DB69C780C636289B2928C31E2263F__SaveDataOpenCountAdapter(ref saveService));
					try
					{
						SharedRef<LibHac.Fs.Fsa.IFileSystem> baseFileSystem3 = new SharedRef<LibHac.Fs.Fsa.IFileSystem>(new OpenCountFileSystem(ref baseFileSystem2, ref entryCountSemaphore, ref uniqueRef.Ref));
						try
						{
							using SharedRef<LibHac.FsSrv.Sf.IFileSystem> sharedRef = FileSystemInterfaceAdapter.CreateShared(ref baseFileSystem3, allowAllOperations: false);
							outFileSystem.SetByMove(ref sharedRef.Ref);
							return Result.Success;
						}
						finally
						{
							((global::System.IDisposable)baseFileSystem3).Dispose();
						}
					}
					finally
					{
						((global::System.IDisposable)entryCountSemaphore).Dispose();
					}
				}
				finally
				{
					((global::System.IDisposable)saveService).Dispose();
				}
			}
			finally
			{
				((global::System.IDisposable)baseFileSystem2).Dispose();
			}
		}
		finally
		{
			((global::System.IDisposable)baseFileSystem).Dispose();
		}
	}

	public Result QuerySaveDataInternalStorageTotalSize(out long outTotalSize, SaveDataSpaceId spaceId, ulong saveDataId)
	{
		UnsafeHelpers.SkipParamInit<long>(out outTotalSize);
		Result programInfo2 = GetProgramInfo(out var programInfo);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		if (!programInfo.AccessControl.CanCall(OperationType.QuerySaveDataInternalStorageTotalSize))
		{
			return ResultFs.PermissionDenied.Log();
		}
		using SharedRef<LibHac.Fs.Fsa.IFileSystem> sharedRef = default(SharedRef<LibHac.Fs.Fsa.IFileSystem>);
		programInfo2 = OpenSaveDataInternalStorageFileSystemCore(ref sharedRef.Ref, spaceId, saveDataId, isTemporaryTransferSave: false);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		_003CSaveDataFileSystemService_003EF8D60E4D1C37386219B36363BEE2B337AF64DB69C780C636289B2928C31E2263F__SpanArray3<byte> _003CSaveDataFileSystemService_003EF8D60E4D1C37386219B36363BEE2B337AF64DB69C780C636289B2928C31E2263F__SpanArray4 = new _003CSaveDataFileSystemService_003EF8D60E4D1C37386219B36363BEE2B337AF64DB69C780C636289B2928C31E2263F__SpanArray3<byte>(InternalStorageFileNames.InternalStorageFileNameSaveDataControlArea, InternalStorageFileNames.InternalStorageFileNameAllocationTableMeta, InternalStorageFileNames.InternalStorageFileNameRawSaveDataWithZeroFree);
		long num = 0L;
		for (int i = 0; i < _003CSaveDataFileSystemService_003EF8D60E4D1C37386219B36363BEE2B337AF64DB69C780C636289B2928C31E2263F__SpanArray4.Length; i++)
		{
			using InternalStorageFilePath internalStorageFilePath = new InternalStorageFilePath();
			programInfo2 = internalStorageFilePath.Initialize(new U8Span(_003CSaveDataFileSystemService_003EF8D60E4D1C37386219B36363BEE2B337AF64DB69C780C636289B2928C31E2263F__SpanArray4[i]));
			if (programInfo2.IsFailure())
			{
				return programInfo2.Miss();
			}
			using UniqueRef<LibHac.Fs.Fsa.IFile> uniqueRef = default(UniqueRef<LibHac.Fs.Fsa.IFile>);
			programInfo2 = sharedRef.Get.OpenFile(ref uniqueRef.Ref, ref internalStorageFilePath.GetPath(), OpenMode.Read);
			if (programInfo2.IsFailure())
			{
				return programInfo2.Miss();
			}
			programInfo2 = uniqueRef.Get.GetSize(out var size);
			if (programInfo2.IsFailure())
			{
				return programInfo2.Miss();
			}
			num += size;
		}
		outTotalSize = num;
		return Result.Success;
	}

	public Result GetSaveDataCommitId(out long commitId, SaveDataSpaceId spaceId, ulong saveDataId)
	{
		UnsafeHelpers.SkipParamInit<long>(out commitId);
		Result programInfo2 = GetProgramInfo(out var programInfo);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		if (!programInfo.AccessControl.CanCall(OperationType.GetSaveDataCommitId))
		{
			return ResultFs.PermissionDenied.Log();
		}
		SaveDataExtraData value = default(SaveDataExtraData);
		global::System.Runtime.CompilerServices.Unsafe.SkipInit<SaveDataExtraData>(ref value);
		programInfo2 = ReadSaveDataFileSystemExtraDataBySaveDataSpaceId(OutBuffer.FromStruct(ref value), spaceId, saveDataId);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		commitId = LibHac.FsSrv.Impl.Utility.ConvertZeroCommitId(in value);
		return Result.Success;
	}

	public Result OpenSaveDataInfoReaderOnlyCacheStorage(ref SharedRef<ISaveDataInfoReader> outInfoReader)
	{
		using (new ScopedStorageLayoutTypeSetter(StorageLayoutType.NonGameCard))
		{
			SaveDataSpaceId spaceId;
			Result cacheStorageSpaceId = GetCacheStorageSpaceId(out spaceId);
			if (cacheStorageSpaceId.IsFailure())
			{
				if (!ResultFs.TargetNotFound.Includes(cacheStorageSpaceId))
				{
					return cacheStorageSpaceId.Miss();
				}
				spaceId = SaveDataSpaceId.User;
			}
			return OpenSaveDataInfoReaderOnlyCacheStorage(ref outInfoReader, spaceId).Ret();
		}
	}

	private Result OpenSaveDataInfoReaderOnlyCacheStorage(ref SharedRef<ISaveDataInfoReader> outInfoReader, SaveDataSpaceId spaceId)
	{
		using (new ScopedStorageLayoutTypeSetter(StorageLayoutType.NonGameCard))
		{
			Result programInfo2 = GetProgramInfo(out var programInfo);
			if (programInfo2.IsFailure())
			{
				return programInfo2.Miss();
			}
			if (spaceId != SaveDataSpaceId.User && spaceId != SaveDataSpaceId.SdUser)
			{
				return ResultFs.InvalidSaveDataSpaceId.Log();
			}
			using UniqueRef<SaveDataInfoFilterReader> uniqueRef2 = default(UniqueRef<SaveDataInfoFilterReader>);
			SharedRef<SaveDataInfoReaderImpl> reader = default(SharedRef<SaveDataInfoReaderImpl>);
			try
			{
				using UniqueRef<SaveDataIndexerAccessor> uniqueRef = default(UniqueRef<SaveDataIndexerAccessor>);
				programInfo2 = OpenSaveDataIndexerAccessor(ref uniqueRef.Ref, spaceId);
				if (programInfo2.IsFailure())
				{
					return programInfo2.Miss();
				}
				programInfo2 = uniqueRef.Get.GetInterface().OpenSaveDataInfoReader(ref reader.Ref);
				if (programInfo2.IsFailure())
				{
					return programInfo2.Miss();
				}
				ProgramId value = ResolveDefaultSaveDataReferenceProgramId(programInfo.ProgramId);
				SaveDataSpaceId value2 = _003CSaveDataFileSystemService_003EF8D60E4D1C37386219B36363BEE2B337AF64DB69C780C636289B2928C31E2263F__Anonymous.ConvertToRealSpaceId(spaceId);
				Optional<SaveDataSpaceId> spaceId2 = value2;
				Optional<ProgramId> programId = value;
				SaveDataType value3 = SaveDataType.Cache;
				SaveDataInfoFilter infoFilter = new SaveDataInfoFilter(spaceId2, programId, value3, default(Optional<UserId>), default(Optional<ulong>), default(Optional<ushort>), 0);
				uniqueRef2.Reset(new SaveDataInfoFilterReader(ref reader, in infoFilter));
			}
			finally
			{
				((global::System.IDisposable)reader).Dispose();
			}
			outInfoReader.Set(ref uniqueRef2.Ref);
			return Result.Success;
		}
	}

	private Result OpenSaveDataMetaFileRaw(ref SharedRef<LibHac.Fs.Fsa.IFile> outFile, SaveDataSpaceId spaceId, ulong saveDataId, SaveDataMetaType metaType, OpenMode mode)
	{
		using (new ScopedStorageLayoutTypeSetter(StorageLayoutType.Bis))
		{
			SharedRef<LibHac.Fs.Fsa.IFileSystem> baseFileSystem = default(SharedRef<LibHac.Fs.Fsa.IFileSystem>);
			try
			{
				Result result = _serviceImpl.OpenSaveDataMetaDirectoryFileSystem(ref baseFileSystem.Ref, spaceId, saveDataId);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				using SharedRef<LibHac.Fs.Fsa.IFileSystem> sharedRef = new SharedRef<LibHac.Fs.Fsa.IFileSystem>(new StorageLayoutTypeSetFileSystem(ref baseFileSystem, StorageLayoutType.Bis));
				Array15<byte> buffer = default(Array15<byte>);
				global::System.Runtime.CompilerServices.Unsafe.SkipInit<Array15<byte>>(ref buffer);
				LibHac.Fs.Path path = new LibHac.Fs.Path();
				try
				{
					result = PathFunctions.SetUpFixedPathSaveMetaName(ref path.Ref(), _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array15<byte>, byte>(ref buffer, 15), (uint)metaType);
					if (result.IsFailure())
					{
						return result.Miss();
					}
					if (metaType == SaveDataMetaType.Thumbnail)
					{
						result = sharedRef.Get.GetEntryType(out var _, ref path);
						if (result.IsFailure())
						{
							if (!ResultFs.TargetNotFound.Includes(result))
							{
								return result.Miss();
							}
							CreateEmptyThumbnailFile(spaceId, saveDataId).IgnoreResult();
						}
					}
					using UniqueRef<LibHac.Fs.Fsa.IFile> uniqueRef = default(UniqueRef<LibHac.Fs.Fsa.IFile>);
					result = sharedRef.Get.OpenFile(ref uniqueRef.Ref, ref path, mode);
					if (result.IsFailure())
					{
						return result.Miss();
					}
					outFile.Set(ref uniqueRef.Ref);
					return Result.Success;
				}
				finally
				{
					path.Dispose();
				}
			}
			finally
			{
				((global::System.IDisposable)baseFileSystem).Dispose();
			}
		}
	}

	public Result OpenSaveDataMetaFile(ref SharedRef<LibHac.FsSrv.Sf.IFile> outFile, SaveDataSpaceId spaceId, in SaveDataAttribute attribute, SaveDataMetaType metaType)
	{
		StorageLayoutType storageFlag = _003CSaveDataFileSystemService_003EF8D60E4D1C37386219B36363BEE2B337AF64DB69C780C636289B2928C31E2263F__Anonymous.DecidePossibleStorageFlag(attribute.Type, spaceId);
		using (new ScopedStorageLayoutTypeSetter(storageFlag))
		{
			Result programInfo2 = GetProgramInfo(out var programInfo);
			if (programInfo2.IsFailure())
			{
				return programInfo2.Miss();
			}
			if (!programInfo.AccessControl.CanCall(OperationType.OpenSaveDataMetaFile))
			{
				return ResultFs.PermissionDenied.Log();
			}
			ulong saveDataId;
			using (UniqueRef<SaveDataIndexerAccessor> uniqueRef = default(UniqueRef<SaveDataIndexerAccessor>))
			{
				programInfo2 = OpenSaveDataIndexerAccessor(ref uniqueRef.Ref, spaceId);
				if (programInfo2.IsFailure())
				{
					return programInfo2.Miss();
				}
				SaveDataAttribute key = attribute;
				programInfo2 = uniqueRef.Get.GetInterface().Get(out var value, in key);
				if (programInfo2.IsFailure())
				{
					return programInfo2.Miss();
				}
				saveDataId = value.SaveDataId;
			}
			SharedRef<LibHac.Fs.Fsa.IFileSystem> baseFileSystem = default(SharedRef<LibHac.Fs.Fsa.IFileSystem>);
			try
			{
				programInfo2 = _serviceImpl.OpenSaveDataMetaDirectoryFileSystem(ref baseFileSystem.Ref, spaceId, saveDataId);
				if (programInfo2.IsFailure())
				{
					return programInfo2.Miss();
				}
				SharedRef<LibHac.Fs.Fsa.IFileSystem> baseFileSystem2 = new SharedRef<LibHac.Fs.Fsa.IFileSystem>(new StorageLayoutTypeSetFileSystem(ref baseFileSystem, storageFlag));
				try
				{
					SharedRef<LibHac.Fs.Fsa.IFileSystem> baseFileSystem3 = new SharedRef<LibHac.Fs.Fsa.IFileSystem>(new AsynchronousAccessFileSystem(ref baseFileSystem2));
					try
					{
						using SharedRef<LibHac.FsSrv.Sf.IFileSystem> sharedRef = FileSystemInterfaceAdapter.CreateShared(ref baseFileSystem3, allowAllOperations: false);
						LibHac.FsSrv.Sf.Path reference = default(LibHac.FsSrv.Sf.Path);
						global::System.Runtime.CompilerServices.Unsafe.SkipInit<LibHac.FsSrv.Sf.Path>(ref reference);
						U8StringBuilder sb = new U8StringBuilder(SpanHelpers.AsByteSpan(ref reference));
						_ = ref sb.Append(47).AppendFormat((uint)metaType, 'x', 8).Append((global::System.ReadOnlySpan<byte>)new byte[5] { 46, 109, 101, 116, 97 });
						using SharedRef<ISaveDataTransferProhibiter> sharedRef2 = default(SharedRef<ISaveDataTransferProhibiter>);
						if (metaType == SaveDataMetaType.Thumbnail)
						{
							programInfo2 = sharedRef.Get.GetEntryType(out var _, ref reference);
							if (programInfo2.IsFailure())
							{
								if (!ResultFs.TargetNotFound.Includes(programInfo2))
								{
									return programInfo2.Miss();
								}
								CreateEmptyThumbnailFile(spaceId, saveDataId).IgnoreResult();
							}
							programInfo2 = OpenSaveDataTransferProhibiterCore(ref sharedRef2.Ref, new LibHac.Ncm.ApplicationId(attribute.ProgramId.Value));
							if (programInfo2.IsFailure())
							{
								return programInfo2.Miss();
							}
						}
						using SharedRef<LibHac.FsSrv.Sf.IFile> sharedRef3 = default(SharedRef<LibHac.FsSrv.Sf.IFile>);
						sharedRef.Get.OpenFile(ref sharedRef3.Ref, ref reference, 3u);
						if (programInfo2.IsFailure())
						{
							return programInfo2.Miss();
						}
						outFile.SetByMove(ref sharedRef3.Ref);
						return Result.Success;
					}
					finally
					{
						((global::System.IDisposable)baseFileSystem3).Dispose();
					}
				}
				finally
				{
					((global::System.IDisposable)baseFileSystem2).Dispose();
				}
			}
			finally
			{
				((global::System.IDisposable)baseFileSystem).Dispose();
			}
		}
	}

	private Result GetCacheStorageSpaceId(out SaveDataSpaceId spaceId)
	{
		UnsafeHelpers.SkipParamInit<SaveDataSpaceId>(out spaceId);
		ProgramInfo programInfo;
		Result programInfo2 = GetProgramInfo(out programInfo);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		ulong value = ResolveDefaultSaveDataReferenceProgramId(programInfo.ProgramId).Value;
		return GetCacheStorageSpaceId(out spaceId, value).Ret();
	}

	private Result GetCacheStorageSpaceId(out SaveDataSpaceId spaceId, ulong programId)
	{
		UnsafeHelpers.SkipParamInit<SaveDataSpaceId>(out spaceId);
		Result result;
		if (_serviceImpl.IsSdCardAccessible())
		{
			result = DoesCacheStorageExist(out var exists2, SaveDataSpaceId.SdUser);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			if (exists2)
			{
				spaceId = SaveDataSpaceId.SdUser;
				return Result.Success;
			}
		}
		result = DoesCacheStorageExist(out var exists3, SaveDataSpaceId.User);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (exists3)
		{
			spaceId = SaveDataSpaceId.User;
			return Result.Success;
		}
		return ResultFs.TargetNotFound.Log();
		[CompilerGenerated]
		Result DoesCacheStorageExist(out bool exists, SaveDataSpaceId saveSpaceId)
		{
			UnsafeHelpers.SkipParamInit<bool>(out exists);
			SaveDataSpaceId value = _003CSaveDataFileSystemService_003EF8D60E4D1C37386219B36363BEE2B337AF64DB69C780C636289B2928C31E2263F__Anonymous.ConvertToRealSpaceId(saveSpaceId);
			Optional<SaveDataSpaceId> spaceId2 = value;
			ProgramId value2 = new ProgramId(programId);
			Optional<ProgramId> programId2 = value2;
			SaveDataType value3 = SaveDataType.Cache;
			SaveDataInfoFilter infoFilter = new SaveDataInfoFilter(spaceId2, programId2, value3, default(Optional<UserId>), default(Optional<ulong>), default(Optional<ushort>), 0);
			long count;
			SaveDataInfo info;
			Result result2 = FindSaveDataWithFilterImpl(out count, out info, saveSpaceId, in infoFilter);
			if (result2.IsFailure())
			{
				return result2;
			}
			exists = count != 0;
			return Result.Success;
		}
	}

	private Result FindCacheStorage(out SaveDataInfo saveInfo, out SaveDataSpaceId spaceId, ushort index)
	{
		UnsafeHelpers.SkipParamInit<SaveDataInfo>(out saveInfo);
		Result cacheStorageSpaceId = GetCacheStorageSpaceId(out spaceId);
		if (cacheStorageSpaceId.IsFailure())
		{
			return cacheStorageSpaceId.Miss();
		}
		cacheStorageSpaceId = GetProgramInfo(out var programInfo);
		if (cacheStorageSpaceId.IsFailure())
		{
			return cacheStorageSpaceId.Miss();
		}
		ProgramId value = ResolveDefaultSaveDataReferenceProgramId(programInfo.ProgramId);
		SaveDataSpaceId value2 = _003CSaveDataFileSystemService_003EF8D60E4D1C37386219B36363BEE2B337AF64DB69C780C636289B2928C31E2263F__Anonymous.ConvertToRealSpaceId(spaceId);
		Optional<SaveDataSpaceId> spaceId2 = value2;
		Optional<ProgramId> programId = value;
		SaveDataType value3 = SaveDataType.Cache;
		SaveDataInfoFilter infoFilter = new SaveDataInfoFilter(spaceId2, programId, value3, default(Optional<UserId>), default(Optional<ulong>), index, 0);
		cacheStorageSpaceId = FindSaveDataWithFilterImpl(out var count, out var info, spaceId, in infoFilter);
		if (cacheStorageSpaceId.IsFailure())
		{
			return cacheStorageSpaceId.Miss();
		}
		if (count == 0L)
		{
			return ResultFs.TargetNotFound.Log();
		}
		saveInfo = info;
		return Result.Success;
	}

	public Result DeleteCacheStorage(ushort index)
	{
		using (new ScopedStorageLayoutTypeSetter(StorageLayoutType.NonGameCard))
		{
			Result result = FindCacheStorage(out var saveInfo, out var spaceId, index);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = Hos.Fs.DeleteSaveData(spaceId, saveInfo.SaveDataId);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			return Result.Success;
		}
	}

	public Result GetCacheStorageSize(out long usableDataSize, out long journalSize, ushort index)
	{
		UnsafeHelpers.SkipParamInit<long, long>(out usableDataSize, out journalSize);
		using (new ScopedStorageLayoutTypeSetter(StorageLayoutType.NonGameCard))
		{
			Result result = FindCacheStorage(out var saveInfo, out var spaceId, index);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			LibHac.Fs.Path saveDataRootPath = _saveDataRootPath.DangerousGetPath();
			try
			{
				result = _serviceImpl.ReadSaveDataFileSystemExtraData(out var extraData, spaceId, saveInfo.SaveDataId, saveInfo.Type, ref saveDataRootPath);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				usableDataSize = extraData.DataSize;
				journalSize = extraData.JournalSize;
				return Result.Success;
			}
			finally
			{
				saveDataRootPath.Dispose();
			}
		}
	}

	public Result OpenSaveDataTransferManager(ref SharedRef<ISaveDataTransferManager> outManager)
	{
		ProgramInfo programInfo;
		Result programInfo2 = GetProgramInfo(out programInfo);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		if (!programInfo.AccessControl.CanCall(OperationType.OpenSaveDataTransferManager))
		{
			return ResultFs.PermissionDenied.Log();
		}
		SharedRef<ISaveDataTransferCoreInterface> transferCoreInterface = GetSaveDataTransferCoreInterfaceFromThis();
		try
		{
			using SharedRef<ISaveDataTransferManager> sharedRef = new SharedRef<ISaveDataTransferManager>(new LibHac.FsSrv.Impl.SaveDataTransferManager(_serviceImpl.GetSaveDataTransferCryptoConfiguration(), ref transferCoreInterface));
			if (!sharedRef.HasValue)
			{
				return ResultFs.AllocationMemoryFailedInFileSystemProxyImplA.Log();
			}
			outManager.SetByMove(ref sharedRef.Ref);
			return Result.Success;
		}
		finally
		{
			((global::System.IDisposable)transferCoreInterface).Dispose();
		}
	}

	public Result OpenSaveDataTransferManagerVersion2(ref SharedRef<ISaveDataTransferManagerWithDivision> outManager)
	{
		ProgramInfo programInfo;
		Result programInfo2 = GetProgramInfo(out programInfo);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		if (!programInfo.AccessControl.CanCall(OperationType.OpenSaveDataTransferManagerVersion2))
		{
			return ResultFs.PermissionDenied.Log();
		}
		SharedRef<ISaveDataTransferCoreInterface> transferInterface = GetSaveDataTransferCoreInterfaceFromThis();
		try
		{
			using SharedRef<ISaveDataTransferManagerWithDivision> sharedRef = new SharedRef<ISaveDataTransferManagerWithDivision>(new LibHac.FsSrv.Impl.SaveDataTransferManagerVersion2(_serviceImpl.GetSaveDataTransferCryptoConfiguration(), ref transferInterface, _serviceImpl.GetSaveDataPorterManager()));
			if (!sharedRef.HasValue)
			{
				return ResultFs.AllocationMemoryFailedInFileSystemProxyImplA.Log();
			}
			outManager.SetByMove(ref sharedRef.Ref);
			return Result.Success;
		}
		finally
		{
			((global::System.IDisposable)transferInterface).Dispose();
		}
	}

	public Result OpenSaveDataTransferManagerForSaveDataRepair(ref SharedRef<ISaveDataTransferManagerForSaveDataRepair> outManager)
	{
		ProgramInfo programInfo;
		Result programInfo2 = GetProgramInfo(out programInfo);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		AccessControl accessControl = programInfo.AccessControl;
		if (!accessControl.CanCall(OperationType.OpenSaveDataTransferManagerForSaveDataRepair))
		{
			return ResultFs.PermissionDenied.Log();
		}
		bool canOpenPorterWithKey = accessControl.CanCall(OperationType.OpenSaveDataTransferManagerForSaveDataRepairTool);
		SharedRef<ISaveDataTransferCoreInterface> coreInterface = GetSaveDataTransferCoreInterfaceFromThis();
		try
		{
			using SharedRef<ISaveDataTransferManagerForSaveDataRepair> sharedRef = new SharedRef<ISaveDataTransferManagerForSaveDataRepair>(new SaveDataTransferManagerForSaveDataRepair<SaveDataTransferManagerForSaveDataRepairPolicyV0>(_serviceImpl.GetSaveDataTransferCryptoConfiguration(), ref coreInterface, _serviceImpl.GetSaveDataPorterManager(), canOpenPorterWithKey));
			if (!sharedRef.HasValue)
			{
				return ResultFs.AllocationMemoryFailedInFileSystemProxyImplA.Log();
			}
			outManager.SetByMove(ref sharedRef.Ref);
			return Result.Success;
		}
		finally
		{
			((global::System.IDisposable)coreInterface).Dispose();
		}
	}

	public Result OpenSaveDataTransferManagerForRepair(ref SharedRef<ISaveDataTransferManagerForRepair> outManager)
	{
		ProgramInfo programInfo;
		Result programInfo2 = GetProgramInfo(out programInfo);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		if (!programInfo.AccessControl.CanCall(OperationType.OpenSaveDataTransferManagerForRepair))
		{
			return ResultFs.PermissionDenied.Log();
		}
		SharedRef<ISaveDataTransferCoreInterface> coreInterface = GetSaveDataTransferCoreInterfaceFromThis();
		try
		{
			using SharedRef<ISaveDataTransferManagerForRepair> sharedRef = new SharedRef<ISaveDataTransferManagerForRepair>(new LibHac.FsSrv.Impl.SaveDataTransferManagerForRepair(_serviceImpl.GetSaveDataTransferCryptoConfiguration(), ref coreInterface, _serviceImpl.GetSaveDataPorterManager()));
			if (!sharedRef.HasValue)
			{
				return ResultFs.AllocationMemoryFailedInFileSystemProxyImplA.Log();
			}
			outManager.SetByMove(ref sharedRef.Ref);
			return Result.Success;
		}
		finally
		{
			((global::System.IDisposable)coreInterface).Dispose();
		}
	}

	private Result OpenSaveDataTransferProhibiterCore(ref SharedRef<ISaveDataTransferProhibiter> outProhibiter, LibHac.Ncm.ApplicationId applicationId)
	{
		using SharedRef<SaveDataPorterProhibiter> sharedRef = new SharedRef<SaveDataPorterProhibiter>(new SaveDataPorterProhibiter(_serviceImpl.GetSaveDataPorterManager(), applicationId));
		if (!sharedRef.HasValue)
		{
			return ResultFs.AllocationMemoryFailedInFileSystemProxyImplA.Log();
		}
		_serviceImpl.GetSaveDataPorterManager().RegisterProhibiter(sharedRef.Get);
		outProhibiter.SetByMove(ref sharedRef.Ref);
		return Result.Success;
	}

	public Result OpenSaveDataTransferProhibiter(ref SharedRef<ISaveDataTransferProhibiter> outProhibiter, LibHac.Ncm.ApplicationId applicationId)
	{
		Result programInfo2 = GetProgramInfo(out var programInfo);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		programInfo2 = _003CSaveDataFileSystemService_003EF8D60E4D1C37386219B36363BEE2B337AF64DB69C780C636289B2928C31E2263F__SaveDataAccessibilityChecker.CheckOpenProhibiter(SaveDataSpaceId.User, applicationId, programInfo, _processId);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		return OpenSaveDataTransferProhibiterCore(ref outProhibiter, applicationId).Ret();
	}

	public bool IsProhibited(ref UniqueLock<SdkMutex> outLock, ApplicationId applicationId)
	{
		return _serviceImpl.GetSaveDataPorterManager().IsProhibited(ref outLock, applicationId);
	}

	public Result OpenSaveDataMover(ref SharedRef<LibHac.FsSrv.Sf.ISaveDataMover> outSaveMover, SaveDataSpaceId sourceSpaceId, SaveDataSpaceId destinationSpaceId, NativeHandle workBufferHandle, ulong workBufferSize)
	{
		ProgramInfo programInfo;
		Result programInfo2 = GetProgramInfo(out programInfo);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		if (!programInfo.AccessControl.CanCall(OperationType.OpenSaveDataMover))
		{
			return ResultFs.PermissionDenied.Log();
		}
		SharedRef<ISaveDataTransferCoreInterface> transferInterface = GetSaveDataTransferCoreInterfaceFromThis();
		try
		{
			using SharedRef<LibHac.FsSrv.Sf.ISaveDataMover> sharedRef = new SharedRef<LibHac.FsSrv.Sf.ISaveDataMover>(new LibHac.FsSrv.Impl.SaveDataMover(ref transferInterface, sourceSpaceId, destinationSpaceId, workBufferHandle, workBufferSize));
			outSaveMover.SetByMove(ref sharedRef.Ref);
			return Result.Success;
		}
		finally
		{
			((global::System.IDisposable)transferInterface).Dispose();
		}
	}

	public Result SetSdCardEncryptionSeed(in EncryptionSeed seed)
	{
		return _serviceImpl.SetSdCardEncryptionSeed(in seed).Ret();
	}

	public Result ListAccessibleSaveDataOwnerId(out int readCount, OutBuffer idBuffer, ProgramId programId, int startIndex, int bufferIdCount)
	{
		UnsafeHelpers.SkipParamInit<int>(out readCount);
		if (startIndex < 0)
		{
			return ResultFs.InvalidOffset.Log();
		}
		global::System.Span<LibHac.Ncm.ApplicationId> span = global::System.Span<LibHac.Ncm.ApplicationId>.Empty;
		if (bufferIdCount > 0)
		{
			if (idBuffer.IsNull)
			{
				return ResultFs.NullptrArgument.Log();
			}
			span = idBuffer.AsSpan<LibHac.Ncm.ApplicationId>();
			if (span.Length < bufferIdCount)
			{
				return ResultFs.InvalidSize.Log();
			}
		}
		Result programInfo2 = GetProgramInfo(out var programInfo);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		if (!programInfo.AccessControl.CanCall(OperationType.ListAccessibleSaveDataOwnerId))
		{
			return ResultFs.PermissionDenied.Log();
		}
		programInfo2 = GetProgramInfoByProgramId(out var programInfo3, programId.Value);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		programInfo3.AccessControl.ListSaveDataOwnedId(out readCount, span.Slice(0, bufferIdCount), startIndex);
		return Result.Success;
	}

	private ProgramId ResolveDefaultSaveDataReferenceProgramId(ProgramId programId)
	{
		return _serviceImpl.ResolveDefaultSaveDataReferenceProgramId(programId);
	}

	public Result VerifySaveDataFileSystemBySaveDataSpaceId(SaveDataSpaceId spaceId, ulong saveDataId, OutBuffer workBuffer)
	{
		Result programInfo2 = GetProgramInfo(out var programInfo);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		if (!programInfo.AccessControl.CanCall(OperationType.VerifySaveData))
		{
			return ResultFs.PermissionDenied.Log();
		}
		using (new ScopedStorageLayoutTypeSetter(StorageLayoutType.NonGameCard))
		{
			try
			{
				SaveDataIndexerValue value;
				SaveDataType type;
				using (UniqueRef<SaveDataIndexerAccessor> uniqueRef = default(UniqueRef<SaveDataIndexerAccessor>))
				{
					programInfo2 = OpenSaveDataIndexerAccessor(ref uniqueRef.Ref, spaceId);
					if (programInfo2.IsFailure())
					{
						return programInfo2.Miss();
					}
					programInfo2 = uniqueRef.Get.GetInterface().GetValue(out value, saveDataId);
					if (programInfo2.IsFailure())
					{
						return programInfo2.Miss();
					}
					programInfo2 = uniqueRef.Get.GetInterface().GetKey(out var key, saveDataId);
					if (programInfo2.IsFailure())
					{
						return programInfo2.Miss();
					}
					type = key.Type;
				}
				using SharedRef<LibHac.Fs.Fsa.IFileSystem> sharedRef = default(SharedRef<LibHac.Fs.Fsa.IFileSystem>);
				LibHac.Fs.Path saveDataRootPath = _saveDataRootPath.DangerousGetPath();
				try
				{
					programInfo2 = _serviceImpl.OpenSaveDataFileSystem(ref sharedRef.Ref, value.SpaceId, saveDataId, ref saveDataRootPath, openReadOnly: false, type, cacheExtraData: true);
					if (programInfo2.IsFailure())
					{
						return programInfo2.Miss();
					}
					programInfo2 = LibHac.FsSystem.Utility.VerifyDirectoryRecursively(sharedRef.Get, workBuffer.Buffer);
					if (programInfo2.IsFailure())
					{
						return programInfo2.Miss();
					}
					return Result.Success;
				}
				finally
				{
					saveDataRootPath.Dispose();
				}
			}
			finally
			{
				workBuffer.Buffer.Clear();
			}
		}
	}

	public Result CorruptSaveDataFileSystemByOffset(SaveDataSpaceId spaceId, ulong saveDataId, long offset)
	{
		using (new ScopedStorageLayoutTypeSetter(StorageLayoutType.NonGameCard))
		{
			Result programInfo2 = GetProgramInfo(out var programInfo);
			if (programInfo2.IsFailure())
			{
				return programInfo2.Miss();
			}
			AccessControl accessControl = programInfo.AccessControl;
			if (!accessControl.CanCall(OperationType.CorruptSaveData))
			{
				return ResultFs.PermissionDenied.Log();
			}
			SaveDataIndexerValue value;
			using (UniqueRef<SaveDataIndexerAccessor> uniqueRef = default(UniqueRef<SaveDataIndexerAccessor>))
			{
				programInfo2 = OpenSaveDataIndexerAccessor(ref uniqueRef.Ref, spaceId);
				if (programInfo2.IsFailure())
				{
					return programInfo2.Miss();
				}
				programInfo2 = uniqueRef.Get.GetInterface().GetValue(out value, saveDataId);
				if (programInfo2.IsFailure())
				{
					return programInfo2.Miss();
				}
			}
			if (value.SpaceId != SaveDataSpaceId.User && value.SpaceId != SaveDataSpaceId.SdUser && !accessControl.CanCall(OperationType.CorruptSystemSaveData))
			{
				return ResultFs.PermissionDenied.Log();
			}
			LibHac.Fs.Path saveDataRootPath = _saveDataRootPath.DangerousGetPath();
			try
			{
				return _serviceImpl.CorruptSaveDataFileSystem(value.SpaceId, saveDataId, offset, ref saveDataRootPath).Ret();
			}
			finally
			{
				saveDataRootPath.Dispose();
			}
		}
	}

	public Result CleanUpSaveData()
	{
		using (new ScopedStorageLayoutTypeSetter(StorageLayoutType.Bis))
		{
			using UniqueRef<SaveDataIndexerAccessor> uniqueRef = default(UniqueRef<SaveDataIndexerAccessor>);
			Result result = OpenSaveDataIndexerAccessor(ref uniqueRef.Ref, SaveDataSpaceId.System);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			return CleanUpSaveData(uniqueRef.Get).Ret();
		}
	}

	private Result CleanUpSaveData(SaveDataIndexerAccessor accessor)
	{
		try
		{
			using SharedRef<SaveDataInfoReaderImpl> sharedRef = default(SharedRef<SaveDataInfoReaderImpl>);
			Result result = accessor.GetInterface().OpenSaveDataInfoReader(ref sharedRef.Ref);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			LibHac.Fs.Path saveDataRootPath = _saveDataRootPath.DangerousGetPath();
			try
			{
				SaveDataInfo value = default(SaveDataInfo);
				global::System.Runtime.CompilerServices.Unsafe.SkipInit<SaveDataInfo>(ref value);
				Array80<byte> buffer = default(Array80<byte>);
				while (true)
				{
					result = sharedRef.Get.Read(out var readCount, OutBuffer.FromStruct(ref value));
					if (result.IsFailure())
					{
						return result.Miss();
					}
					if (readCount == 0L)
					{
						break;
					}
					result = accessor.GetInterface().GetValue(out var value2, value.SaveDataId);
					if (result.IsFailure())
					{
						return result.Miss();
					}
					if (value2.State != SaveDataState.Processing && value2.State != SaveDataState.MarkedForDeletion && !SaveDataProperties.IsObsoleteSystemSaveData(in value))
					{
						continue;
					}
					bool flag = SaveDataProperties.IsWipingNeededAtCleanUp(in value);
					if (!flag)
					{
						flag = !_serviceImpl.ReadSaveDataFileSystemExtraData(out var extraData, value2.SpaceId, value.SaveDataId, value.Type, ref saveDataRootPath).IsSuccess() || ((global::System.Enum)extraData.Flags).HasFlag((global::System.Enum)SaveDataFlags.NeedsSecureDelete);
					}
					Result result2 = DeleteSaveDataFileSystemCore(value2.SpaceId, value.SaveDataId, flag);
					if (result2.IsSuccess())
					{
						result = accessor.GetInterface().Delete(value.SaveDataId);
						if (result.IsFailure())
						{
							return result.Miss();
						}
						continue;
					}
					global::System.Runtime.CompilerServices.Unsafe.SkipInit<Array80<byte>>(ref buffer);
					U8StringBuilder sb = new U8StringBuilder(_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array80<byte>, byte>(ref buffer, 80), autoExpand: true);
					_ = ref sb.Append((global::System.ReadOnlySpan<byte>)new byte[32]
					{
						91, 102, 115, 93, 32, 70, 97, 105, 108, 101,
						100, 32, 116, 111, 32, 100, 101, 108, 101, 116,
						101, 32, 115, 97, 118, 101, 32, 100, 97, 116,
						97, 32
					}).AppendFormat(value.SaveDataId, 'x', 16).Append((global::System.ReadOnlySpan<byte>)new byte[2] { 32, 40 })
						.AppendFormat(result2.Value, 'x', 255)
						.Append((global::System.ReadOnlySpan<byte>)new byte[2] { 41, 10 });
					Hos.Diag.Impl.LogImpl(Log.EmptyModuleName, LogSeverity.Info, global::System.Span<byte>.op_Implicit(sb.Buffer), 3168, "/_/src/LibHac/FsSrv/SaveDataFileSystemService.cs", "CleanUpSaveData");
				}
				return Result.Success;
			}
			finally
			{
				saveDataRootPath.Dispose();
			}
		}
		finally
		{
			accessor.GetInterface().Commit().IgnoreResult();
		}
	}

	public Result CompleteSaveDataExtension()
	{
		using (new ScopedStorageLayoutTypeSetter(StorageLayoutType.Bis))
		{
			using UniqueRef<SaveDataIndexerAccessor> uniqueRef = default(UniqueRef<SaveDataIndexerAccessor>);
			Result result = OpenSaveDataIndexerAccessor(ref uniqueRef.Ref, SaveDataSpaceId.System);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			return CompleteSaveDataExtension(uniqueRef.Get).Ret();
		}
	}

	private Result CompleteSaveDataExtension(SaveDataIndexerAccessor accessor)
	{
		using SharedRef<SaveDataInfoReaderImpl> sharedRef = default(SharedRef<SaveDataInfoReaderImpl>);
		Result result = accessor.GetInterface().OpenSaveDataInfoReader(ref sharedRef.Ref);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		LibHac.Fs.Path saveDataRootPath = _saveDataRootPath.DangerousGetPath();
		try
		{
			SaveDataInfo value = default(SaveDataInfo);
			global::System.Runtime.CompilerServices.Unsafe.SkipInit<SaveDataInfo>(ref value);
			while (true)
			{
				result = sharedRef.Get.Read(out var readCount, OutBuffer.FromStruct(ref value));
				if (result.IsFailure())
				{
					return result.Miss();
				}
				if (readCount == 0L)
				{
					break;
				}
				result = accessor.GetInterface().GetValue(out var value2, value.SaveDataId);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				if (value2.State != SaveDataState.Extending || value.Type == SaveDataType.Temporary)
				{
					continue;
				}
				long extendedTotalSize;
				Result result2 = _serviceImpl.ResumeExtendSaveDataFileSystem(out extendedTotalSize, value.SaveDataId, value.SpaceId, value.Type, ref saveDataRootPath);
				if (result2.IsSuccess())
				{
					result = accessor.GetInterface().SetSize(value.SaveDataId, extendedTotalSize);
					if (result.IsFailure())
					{
						return result.Miss();
					}
					result = accessor.GetInterface().Commit();
					if (result.IsFailure())
					{
						return result.Miss();
					}
				}
				_serviceImpl.FinishExtendSaveDataFileSystem(value.SaveDataId, value.SpaceId).IgnoreResult();
				accessor.GetInterface().SetState(value.SaveDataId, SaveDataState.Normal);
				if (result2.IsFailure())
				{
					return result2.Miss();
				}
				result = accessor.GetInterface().Commit();
				if (result.IsFailure())
				{
					return result.Miss();
				}
			}
			return Result.Success;
		}
		finally
		{
			saveDataRootPath.Dispose();
		}
	}

	public Result CleanUpTemporaryStorage()
	{
		using (new ScopedStorageLayoutTypeSetter(StorageLayoutType.Bis))
		{
			using SharedRef<LibHac.Fs.Fsa.IFileSystem> sharedRef = default(SharedRef<LibHac.Fs.Fsa.IFileSystem>);
			Result result = _serviceImpl.OpenSaveDataDirectoryFileSystem(ref sharedRef.Ref, SaveDataSpaceId.Temporary, 18446744073709551615uL);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			LibHac.Fs.Path path = new LibHac.Fs.Path();
			try
			{
				result = PathFunctions.SetUpFixedPath(ref path.Ref(), (global::System.ReadOnlySpan<byte>)new byte[1] { 47 });
				if (result.IsFailure())
				{
					return result.Miss();
				}
				result = sharedRef.Get.CleanDirectoryRecursively(ref path);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				_serviceImpl.ResetTemporaryStorageIndexer();
				return Result.Success;
			}
			finally
			{
				path.Dispose();
			}
		}
	}

	public unsafe Result FixSaveData()
	{
		Result result = Result.Success;
		using (new ScopedStorageLayoutTypeSetter(StorageLayoutType.Bis))
		{
			global::System.ReadOnlySpan<ulong> readOnlySpan = RuntimeHelpers.CreateSpan<ulong>((RuntimeFieldHandle)/*OpCode not supported: LdMemberToken*/);
			for (int i = 0; i < readOnlySpan.Length; i++)
			{
				ulong saveDataId2 = *(ulong*)readOnlySpan[i];
				Result result2 = FixNcmSystemDataOwnerId(saveDataId2);
				if (!ResultFs.TargetNotFound.Includes(result2) && result2.IsFailure())
				{
					result = result2;
				}
			}
			if (result.IsFailure())
			{
				return result.Miss();
			}
			return Result.Success;
		}
		[CompilerGenerated]
		Result FixNcmSystemDataOwnerId(ulong saveDataId)
		{
			LibHac.Fs.Path saveDataRootPath = _saveDataRootPath.DangerousGetPath();
			try
			{
				Result result3 = _serviceImpl.ReadSaveDataFileSystemExtraData(out var extraData, SaveDataSpaceId.System, saveDataId, SaveDataType.System, ref saveDataRootPath);
				if (result3.IsFailure())
				{
					return result3.Miss();
				}
				if (extraData.OwnerId != 0L)
				{
					Array100<byte> buffer = default(Array100<byte>);
					global::System.Runtime.CompilerServices.Unsafe.SkipInit<Array100<byte>>(ref buffer);
					U8StringBuilder sb = new U8StringBuilder(_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array100<byte>, byte>(ref buffer, 100), autoExpand: true);
					_ = ref sb.Append((global::System.ReadOnlySpan<byte>)new byte[47]
					{
						91, 102, 115, 93, 32, 70, 105, 120, 32, 105,
						110, 99, 111, 114, 114, 101, 99, 116, 32, 111,
						119, 110, 101, 114, 73, 100, 32, 111, 102, 32,
						110, 99, 109, 32, 115, 121, 115, 116, 101, 109,
						32, 100, 97, 116, 97, 58, 32
					}).AppendFormat(extraData.OwnerId, 'x', 255).Append((global::System.ReadOnlySpan<byte>)new byte[4] { 32, 45, 62, 32 })
						.AppendFormat(0uL, 'x', 255)
						.Append((global::System.ReadOnlySpan<byte>)new byte[2] { 41, 10 });
					extraData.OwnerId = 0uL;
					result3 = _serviceImpl.WriteSaveDataFileSystemExtraData(SaveDataSpaceId.System, saveDataId, in extraData, ref saveDataRootPath, SaveDataType.System, updateTimeStamp: false);
					if (result3.IsFailure())
					{
						return result3.Miss();
					}
				}
				return Result.Success;
			}
			finally
			{
				saveDataRootPath.Dispose();
			}
		}
	}

	public Result OpenMultiCommitManager(ref SharedRef<IMultiCommitManager> outCommitManager)
	{
		SharedRef<ISaveDataMultiCommitCoreInterface> multiCommitInterface = GetSharedMultiCommitInterfaceFromThis();
		try
		{
			outCommitManager.Reset(new MultiCommitManager(_serviceImpl.FsServer, ref multiCommitInterface));
			return Result.Success;
		}
		finally
		{
			((global::System.IDisposable)multiCommitInterface).Dispose();
		}
	}

	public Result OpenMultiCommitContext(ref SharedRef<LibHac.Fs.Fsa.IFileSystem> outContextFileSystem)
	{
		Result result = SaveDataAttribute.Make(out var attribute, new ProgramId(0uL), SaveDataType.System, LibHac.Fs.SaveData.InvalidUserId, 9223372036854775809uL, 0);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		using SharedRef<LibHac.Fs.Fsa.IFileSystem> sharedRef = default(SharedRef<LibHac.Fs.Fsa.IFileSystem>);
		result = OpenSaveDataFileSystemCore(ref sharedRef.Ref, out var _, SaveDataSpaceId.System, in attribute, openReadOnly: false, cacheExtraData: true);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		outContextFileSystem.SetByMove(ref sharedRef.Ref);
		return Result.Success;
	}

	public Result RecoverMultiCommit()
	{
		return MultiCommitManager.Recover(_serviceImpl.FsServer, this, _serviceImpl).Ret();
	}

	public Result IsProvisionallyCommittedSaveData(out bool isProvisionallyCommitted, in SaveDataInfo saveInfo)
	{
		return _serviceImpl.IsProvisionallyCommittedSaveData(out isProvisionallyCommitted, in saveInfo).Ret();
	}

	public Result RecoverProvisionallyCommittedSaveData(in SaveDataInfo saveInfo, bool doRollback)
	{
		ulong staticSaveDataId = (_003CSaveDataFileSystemService_003EF8D60E4D1C37386219B36363BEE2B337AF64DB69C780C636289B2928C31E2263F__Anonymous.IsStaticSaveDataIdValueRange(saveInfo.SaveDataId) ? saveInfo.SaveDataId : LibHac.Fs.SaveData.InvalidSystemSaveDataId);
		Result result = SaveDataAttribute.Make(out var attribute, saveInfo.ProgramId, saveInfo.Type, saveInfo.UserId, staticSaveDataId, saveInfo.Index);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		using SharedRef<LibHac.Fs.Fsa.IFileSystem> sharedRef = default(SharedRef<LibHac.Fs.Fsa.IFileSystem>);
		result = OpenSaveDataFileSystemCore(ref sharedRef.Ref, out var _, saveInfo.SpaceId, in attribute, openReadOnly: false, cacheExtraData: false);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (!doRollback)
		{
			result = sharedRef.Get.Commit();
			if (result.IsFailure())
			{
				return result.Miss();
			}
		}
		else
		{
			result = sharedRef.Get.Rollback();
			if (result.IsFailure())
			{
				return result.Miss();
			}
		}
		return Result.Success;
	}

	public Result TryAcquireSaveDataEntryOpenCountSemaphore(ref UniqueRef<IUniqueLock> outSemaphoreLock)
	{
		using SharedRef<SaveDataFileSystemService> sharedRef = GetSharedFromThis();
		Result result = LibHac.FsSystem.Utility.MakeUniqueLockWithPin(ref outSemaphoreLock, _openEntryCountSemaphore, ref sharedRef.Ref);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	private Result TryAcquireSaveDataMountCountSemaphore(ref UniqueRef<IUniqueLock> outSemaphoreLock)
	{
		using SharedRef<SaveDataFileSystemService> sharedRef = GetSharedFromThis();
		Result result = LibHac.FsSystem.Utility.MakeUniqueLockWithPin(ref outSemaphoreLock, _saveDataMountCountSemaphore, ref sharedRef.Ref);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public Result OverrideSaveDataTransferTokenSignVerificationKey(InBuffer key)
	{
		ProgramInfo programInfo;
		Result programInfo2 = GetProgramInfo(out programInfo);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		if (!programInfo.AccessControl.CanCall(OperationType.OverrideSaveDataTransferTokenSignVerificationKey))
		{
			return ResultFs.PermissionDenied.Log();
		}
		if (key.Size == 0)
		{
			_serviceImpl.GetSaveDataTransferCryptoConfiguration().ResetConfiguration.Invoke();
			return Result.Success;
		}
		SaveDataTransferCryptoConfiguration saveDataTransferCryptoConfiguration = _serviceImpl.GetSaveDataTransferCryptoConfiguration();
		if (key.Size != saveDataTransferCryptoConfiguration.TokenSigningKeyModulus.Length)
		{
			return ResultFs.InvalidSize.Log();
		}
		if (key.Size != saveDataTransferCryptoConfiguration.KeySeedPackageSigningKeyModulus.Length)
		{
			return ResultFs.InvalidSize.Log();
		}
		key.Buffer.CopyTo(saveDataTransferCryptoConfiguration.TokenSigningKeyModulus);
		key.Buffer.CopyTo(saveDataTransferCryptoConfiguration.KeySeedPackageSigningKeyModulus);
		if (key.Size != saveDataTransferCryptoConfiguration.KekEncryptionKeyModulus.Length)
		{
			return ResultFs.InvalidSize.Log();
		}
		if (key.Size != saveDataTransferCryptoConfiguration.KeyPackageSigningModulus.Length)
		{
			return ResultFs.InvalidSize.Log();
		}
		key.Buffer.CopyTo(saveDataTransferCryptoConfiguration.KekEncryptionKeyModulus);
		key.Buffer.CopyTo(saveDataTransferCryptoConfiguration.KeyPackageSigningModulus);
		return Result.Success;
	}

	public Result SetSdCardAccessibility(bool isAccessible)
	{
		ProgramInfo programInfo;
		Result programInfo2 = GetProgramInfo(out programInfo);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		if (!programInfo.AccessControl.CanCall(OperationType.SetSdCardAccessibility))
		{
			return ResultFs.PermissionDenied.Log();
		}
		_serviceImpl.SetSdCardAccessibility(isAccessible);
		return Result.Success;
	}

	public Result IsSdCardAccessible(out bool isAccessible)
	{
		isAccessible = _serviceImpl.IsSdCardAccessible();
		return Result.Success;
	}

	private Result OpenSaveDataIndexerAccessor(ref UniqueRef<SaveDataIndexerAccessor> outAccessor, SaveDataSpaceId spaceId)
	{
		using UniqueRef<SaveDataIndexerAccessor> uniqueRef = default(UniqueRef<SaveDataIndexerAccessor>);
		bool isInitialOpen;
		Result result = _serviceImpl.OpenSaveDataIndexerAccessor(ref uniqueRef.Ref, out isInitialOpen, spaceId);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (isInitialOpen)
		{
			Array80<byte> buffer = default(Array80<byte>);
			global::System.Runtime.CompilerServices.Unsafe.SkipInit<Array80<byte>>(ref buffer);
			Result result2 = CleanUpSaveData(uniqueRef.Get);
			if (result2.IsFailure())
			{
				U8StringBuilder sb = new U8StringBuilder(_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array80<byte>, byte>(ref buffer, 80), autoExpand: true);
				_ = ref sb.Append((global::System.ReadOnlySpan<byte>)new byte[35]
				{
					91, 102, 115, 93, 32, 70, 97, 105, 108, 101,
					100, 32, 116, 111, 32, 99, 108, 101, 97, 110,
					32, 117, 112, 32, 115, 97, 118, 101, 32, 100,
					97, 116, 97, 32, 40
				}).AppendFormat(result2.Value, 'x', 255).Append((global::System.ReadOnlySpan<byte>)new byte[2] { 41, 10 });
				Hos.Diag.Impl.LogImpl(Log.EmptyModuleName, LogSeverity.Info, global::System.Span<byte>.op_Implicit(sb.Buffer), 3452, "/_/src/LibHac/FsSrv/SaveDataFileSystemService.cs", "OpenSaveDataIndexerAccessor");
			}
			result2 = CompleteSaveDataExtension(uniqueRef.Get);
			if (result2.IsFailure())
			{
				U8StringBuilder sb2 = new U8StringBuilder(_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array80<byte>, byte>(ref buffer, 80), autoExpand: true);
				_ = ref sb2.Append((global::System.ReadOnlySpan<byte>)new byte[45]
				{
					91, 102, 115, 93, 32, 70, 97, 105, 108, 101,
					100, 32, 116, 111, 32, 99, 111, 109, 112, 108,
					101, 116, 101, 32, 115, 97, 118, 101, 32, 100,
					97, 116, 97, 32, 101, 120, 116, 101, 110, 115,
					105, 111, 110, 32, 40
				}).AppendFormat(result2.Value, 'x', 255).Append((global::System.ReadOnlySpan<byte>)new byte[2] { 41, 10 });
				Hos.Diag.Impl.LogImpl(Log.EmptyModuleName, LogSeverity.Info, global::System.Span<byte>.op_Implicit(sb2.Buffer), 3460, "/_/src/LibHac/FsSrv/SaveDataFileSystemService.cs", "OpenSaveDataIndexerAccessor");
			}
		}
		outAccessor.Set(ref uniqueRef.Ref);
		return Result.Success;
	}

	Result ISaveDataTransferCoreInterface.CreateSaveDataFileSystemCore(in SaveDataAttribute attribute, in SaveDataCreationInfo creationInfo, in SaveDataMetaInfo metaInfo, in Optional<HashSalt> hashSalt, bool leaveUnfinalized)
	{
		return CreateSaveDataFileSystemCore(in attribute, in creationInfo, in metaInfo, in hashSalt, leaveUnfinalized);
	}

	Result ISaveDataTransferCoreInterface.ReadSaveDataFileSystemExtraDataCore(out SaveDataExtraData outExtraData, SaveDataSpaceId spaceId, ulong saveDataId, bool isTemporarySaveData)
	{
		return ReadSaveDataFileSystemExtraDataCore(out outExtraData, spaceId, saveDataId, isTemporarySaveData);
	}

	Result ISaveDataTransferCoreInterface.WriteSaveDataFileSystemExtraDataCore(SaveDataSpaceId spaceId, ulong saveDataId, in SaveDataExtraData extraData, SaveDataType type, bool updateTimeStamp)
	{
		return WriteSaveDataFileSystemExtraDataCore(spaceId, saveDataId, in extraData, type, updateTimeStamp);
	}

	Result ISaveDataTransferCoreInterface.OpenSaveDataInternalStorageFileSystemCore(ref SharedRef<LibHac.Fs.Fsa.IFileSystem> outFileSystem, SaveDataSpaceId spaceId, ulong saveDataId, bool isTemporaryTransferSave)
	{
		return OpenSaveDataInternalStorageFileSystemCore(ref outFileSystem, spaceId, saveDataId, isTemporaryTransferSave);
	}

	Result ISaveDataTransferCoreInterface.OpenSaveDataMetaFileRaw(ref SharedRef<LibHac.Fs.Fsa.IFile> outFile, SaveDataSpaceId spaceId, ulong saveDataId, SaveDataMetaType metaType, OpenMode mode)
	{
		return OpenSaveDataMetaFileRaw(ref outFile, spaceId, saveDataId, metaType, mode);
	}

	Result ISaveDataTransferCoreInterface.OpenSaveDataIndexerAccessor(ref UniqueRef<SaveDataIndexerAccessor> outAccessor, SaveDataSpaceId spaceId)
	{
		return OpenSaveDataIndexerAccessor(ref outAccessor, spaceId);
	}

	Result ISaveDataTransferCoreInterface.OpenSaveDataFileSystemCore(ref SharedRef<LibHac.Fs.Fsa.IFileSystem> outFileSystem, out ulong outSaveDataId, SaveDataSpaceId spaceId, in SaveDataAttribute attribute, bool openReadOnly, bool cacheExtraData)
	{
		return OpenSaveDataFileSystemCore(ref outFileSystem, out outSaveDataId, spaceId, in attribute, openReadOnly, cacheExtraData);
	}

	Result ISaveDataMultiCommitCoreInterface.IsProvisionallyCommittedSaveData(out bool isProvisionallyCommitted, in SaveDataInfo saveInfo)
	{
		return IsProvisionallyCommittedSaveData(out isProvisionallyCommitted, in saveInfo);
	}

	Result ISaveDataMultiCommitCoreInterface.RecoverProvisionallyCommittedSaveData(in SaveDataInfo saveInfo, bool doRollback)
	{
		return RecoverProvisionallyCommittedSaveData(in saveInfo, doRollback);
	}
}
