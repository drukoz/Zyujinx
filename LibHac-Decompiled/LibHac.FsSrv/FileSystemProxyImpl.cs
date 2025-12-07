using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.FsSrv.Impl;
using LibHac.FsSrv.Sf;
using LibHac.FsSystem;
using LibHac.Ncm;
using LibHac.Sf;
using LibHac.Spl;

namespace LibHac.FsSrv;

/// <summary>
/// Dispatches calls to the various file system service objects.
/// </summary>
/// <remarks>Based on nnSdk 17.5.0 (FS 17.0.0)</remarks>
public class FileSystemProxyImpl : IFileSystemProxy, global::System.IDisposable, IFileSystemProxyForLoader
{
	private readonly FileSystemProxyCoreImpl _fsProxyCore;

	private SharedRef<NcaFileSystemService> _ncaFsService;

	private SharedRef<SaveDataFileSystemService> _saveFsService;

	private ulong _currentProcess;

	private readonly FileSystemServer _fsServer;

	private ref FileSystemProxyImplGlobals Globals => ref _fsServer.Globals.FileSystemProxyImpl;

	internal FileSystemProxyImpl(FileSystemServer server)
	{
		_fsServer = server;
		_fsProxyCore = Globals.FileSystemProxyCoreImpl.Value;
		_currentProcess = 18446744073709551615uL;
	}

	public void Dispose()
	{
		_ncaFsService.Destroy();
		_saveFsService.Destroy();
	}

	private Result GetProgramInfo(out ProgramInfo programInfo)
	{
		return new ProgramRegistryImpl(_fsServer).GetProgramInfo(out programInfo, _currentProcess);
	}

	private Result GetNcaFileSystemService(out NcaFileSystemService ncaFsService)
	{
		if (!_ncaFsService.HasValue)
		{
			UnsafeHelpers.SkipParamInit<NcaFileSystemService>(out ncaFsService);
			return ResultFs.PreconditionViolation.Log();
		}
		ncaFsService = _ncaFsService.Get;
		return Result.Success;
	}

	private Result GetSaveDataFileSystemService(out SaveDataFileSystemService saveFsService)
	{
		if (!_saveFsService.HasValue)
		{
			UnsafeHelpers.SkipParamInit<SaveDataFileSystemService>(out saveFsService);
			return ResultFs.PreconditionViolation.Log();
		}
		saveFsService = _saveFsService.Get;
		return Result.Success;
	}

	private BaseStorageService GetBaseStorageService()
	{
		return new BaseStorageService(Globals.BaseStorageServiceImpl, _currentProcess);
	}

	private BaseFileSystemService GetBaseFileSystemService()
	{
		return new BaseFileSystemService(Globals.BaseFileSystemServiceImpl, _currentProcess);
	}

	private AccessFailureManagementService GetAccessFailureManagementService()
	{
		return new AccessFailureManagementService(Globals.AccessFailureManagementServiceImpl, _currentProcess);
	}

	private TimeService GetTimeService()
	{
		return new TimeService(Globals.TimeServiceImpl, _currentProcess);
	}

	private StatusReportService GetStatusReportService()
	{
		return new StatusReportService(Globals.StatusReportServiceImpl);
	}

	private ProgramIndexRegistryService GetProgramIndexRegistryService()
	{
		return new ProgramIndexRegistryService(_fsServer, Globals.ProgramRegistryServiceImpl, _currentProcess);
	}

	private AccessLogService GetAccessLogService()
	{
		return new AccessLogService(Globals.AccessLogServiceImpl, _currentProcess);
	}

	private DebugConfigurationService GetDebugConfigurationService()
	{
		return new DebugConfigurationService(_fsServer, Globals.DebugConfigurationServiceImpl, _currentProcess);
	}

	public Result OpenFileSystemWithIdObsolete(ref SharedRef<LibHac.FsSrv.Sf.IFileSystem> outFileSystem, [In][RequiresLocation] ref FspPath path, ulong programId, FileSystemProxyType fsType)
	{
		NcaFileSystemService ncaFsService;
		Result ncaFileSystemService = GetNcaFileSystemService(out ncaFsService);
		if (ncaFileSystemService.IsFailure())
		{
			return ncaFileSystemService.Miss();
		}
		return ncaFsService.OpenFileSystemWithId(ref outFileSystem, in path, ContentAttributes.None, programId, fsType).Ret();
	}

	public Result OpenFileSystemWithId(ref SharedRef<LibHac.FsSrv.Sf.IFileSystem> outFileSystem, [In][RequiresLocation] ref FspPath path, ContentAttributes attributes, ulong programId, FileSystemProxyType fsType)
	{
		NcaFileSystemService ncaFsService;
		Result ncaFileSystemService = GetNcaFileSystemService(out ncaFsService);
		if (ncaFileSystemService.IsFailure())
		{
			return ncaFileSystemService.Miss();
		}
		return ncaFsService.OpenFileSystemWithId(ref outFileSystem, in path, attributes, programId, fsType).Ret();
	}

	public Result OpenFileSystemWithPatch(ref SharedRef<LibHac.FsSrv.Sf.IFileSystem> outFileSystem, ProgramId programId, FileSystemProxyType fsType)
	{
		NcaFileSystemService ncaFsService;
		Result ncaFileSystemService = GetNcaFileSystemService(out ncaFsService);
		if (ncaFileSystemService.IsFailure())
		{
			return ncaFileSystemService.Miss();
		}
		return ncaFsService.OpenFileSystemWithPatch(ref outFileSystem, programId, fsType).Ret();
	}

	public Result OpenCodeFileSystem(ref SharedRef<LibHac.FsSrv.Sf.IFileSystem> outFileSystem, OutBuffer outVerificationData, [In][RequiresLocation] ref FspPath path, ContentAttributes attributes, ProgramId programId)
	{
		NcaFileSystemService ncaFsService;
		Result ncaFileSystemService = GetNcaFileSystemService(out ncaFsService);
		if (ncaFileSystemService.IsFailure())
		{
			return ncaFileSystemService.Miss();
		}
		return ncaFsService.OpenCodeFileSystem(ref outFileSystem, outVerificationData, ref path, attributes, programId).Ret();
	}

	public Result SetCurrentProcess(ulong processId)
	{
		_currentProcess = processId;
		using SharedRef<NcaFileSystemService> sharedRef = NcaFileSystemService.CreateShared(Globals.NcaFileSystemServiceImpl, processId);
		_ncaFsService.SetByMove(ref sharedRef.Ref);
		using SharedRef<SaveDataFileSystemService> sharedRef2 = SaveDataFileSystemService.CreateShared(Globals.SaveDataFileSystemServiceImpl, processId);
		_saveFsService.SetByMove(ref sharedRef2.Ref);
		return Result.Success;
	}

	public Result GetFreeSpaceSizeForSaveData(out long freeSpaceSize, SaveDataSpaceId spaceId)
	{
		UnsafeHelpers.SkipParamInit<long>(out freeSpaceSize);
		SaveDataFileSystemService saveFsService;
		Result saveDataFileSystemService = GetSaveDataFileSystemService(out saveFsService);
		if (saveDataFileSystemService.IsFailure())
		{
			return saveDataFileSystemService.Miss();
		}
		return saveFsService.GetFreeSpaceSizeForSaveData(out freeSpaceSize, spaceId).Ret();
	}

	public Result OpenDataFileSystemByCurrentProcess(ref SharedRef<LibHac.FsSrv.Sf.IFileSystem> outFileSystem)
	{
		NcaFileSystemService ncaFsService;
		Result ncaFileSystemService = GetNcaFileSystemService(out ncaFsService);
		if (ncaFileSystemService.IsFailure())
		{
			return ncaFileSystemService.Miss();
		}
		return ncaFsService.OpenDataFileSystemByCurrentProcess(ref outFileSystem).Ret();
	}

	public Result OpenDataFileSystemByProgramId(ref SharedRef<LibHac.FsSrv.Sf.IFileSystem> outFileSystem, ProgramId programId)
	{
		NcaFileSystemService ncaFsService;
		Result ncaFileSystemService = GetNcaFileSystemService(out ncaFsService);
		if (ncaFileSystemService.IsFailure())
		{
			return ncaFileSystemService.Miss();
		}
		return ncaFsService.OpenDataFileSystemByProgramId(ref outFileSystem, programId).Ret();
	}

	public Result OpenDataStorageByCurrentProcess(ref SharedRef<LibHac.FsSrv.Sf.IStorage> outStorage)
	{
		NcaFileSystemService ncaFsService;
		Result ncaFileSystemService = GetNcaFileSystemService(out ncaFsService);
		if (ncaFileSystemService.IsFailure())
		{
			return ncaFileSystemService.Miss();
		}
		return ncaFsService.OpenDataStorageByCurrentProcess(ref outStorage).Ret();
	}

	public Result OpenDataStorageByProgramId(ref SharedRef<LibHac.FsSrv.Sf.IStorage> outStorage, ProgramId programId)
	{
		NcaFileSystemService ncaFsService;
		Result ncaFileSystemService = GetNcaFileSystemService(out ncaFsService);
		if (ncaFileSystemService.IsFailure())
		{
			return ncaFileSystemService.Miss();
		}
		return ncaFsService.OpenDataStorageByProgramId(ref outStorage, programId).Ret();
	}

	public Result OpenDataStorageByDataId(ref SharedRef<LibHac.FsSrv.Sf.IStorage> outStorage, DataId dataId, StorageId storageId)
	{
		NcaFileSystemService ncaFsService;
		Result ncaFileSystemService = GetNcaFileSystemService(out ncaFsService);
		if (ncaFileSystemService.IsFailure())
		{
			return ncaFileSystemService.Miss();
		}
		return ncaFsService.OpenDataStorageByDataId(ref outStorage, dataId, storageId).Ret();
	}

	public Result OpenDataFileSystemByDataId(ref SharedRef<LibHac.FsSrv.Sf.IFileSystem> outFileSystem, DataId dataId, StorageId storageId)
	{
		NcaFileSystemService ncaFsService;
		Result ncaFileSystemService = GetNcaFileSystemService(out ncaFsService);
		if (ncaFileSystemService.IsFailure())
		{
			return ncaFileSystemService.Miss();
		}
		return ncaFsService.OpenDataFileSystemByDataId(ref outFileSystem, dataId, storageId).Ret();
	}

	public Result OpenDataStorageByPath(ref SharedRef<LibHac.FsSrv.Sf.IStorage> outStorage, [In][RequiresLocation] ref FspPath path, ContentAttributes attributes, FileSystemProxyType fsType)
	{
		NcaFileSystemService ncaFsService;
		Result ncaFileSystemService = GetNcaFileSystemService(out ncaFsService);
		if (ncaFileSystemService.IsFailure())
		{
			return ncaFileSystemService.Miss();
		}
		return ncaFsService.OpenDataStorageByPath(ref outStorage, in path, attributes, fsType).Ret();
	}

	public Result OpenPatchDataStorageByCurrentProcess(ref SharedRef<LibHac.FsSrv.Sf.IStorage> outStorage)
	{
		return ResultFs.TargetNotFound.Log();
	}

	public Result OpenDataFileSystemWithProgramIndex(ref SharedRef<LibHac.FsSrv.Sf.IFileSystem> outFileSystem, byte programIndex)
	{
		NcaFileSystemService ncaFsService;
		Result ncaFileSystemService = GetNcaFileSystemService(out ncaFsService);
		if (ncaFileSystemService.IsFailure())
		{
			return ncaFileSystemService.Miss();
		}
		return ncaFsService.OpenDataFileSystemWithProgramIndex(ref outFileSystem, programIndex).Ret();
	}

	public Result OpenDataStorageWithProgramIndex(ref SharedRef<LibHac.FsSrv.Sf.IStorage> outStorage, byte programIndex)
	{
		NcaFileSystemService ncaFsService;
		Result ncaFileSystemService = GetNcaFileSystemService(out ncaFsService);
		if (ncaFileSystemService.IsFailure())
		{
			return ncaFileSystemService.Miss();
		}
		return ncaFsService.OpenDataStorageWithProgramIndex(ref outStorage, programIndex).Ret();
	}

	public Result RegisterSaveDataFileSystemAtomicDeletion(InBuffer saveDataIds)
	{
		SaveDataFileSystemService saveFsService;
		Result saveDataFileSystemService = GetSaveDataFileSystemService(out saveFsService);
		if (saveDataFileSystemService.IsFailure())
		{
			return saveDataFileSystemService.Miss();
		}
		return saveFsService.RegisterSaveDataFileSystemAtomicDeletion(saveDataIds).Ret();
	}

	public Result DeleteSaveDataFileSystem(ulong saveDataId)
	{
		SaveDataFileSystemService saveFsService;
		Result saveDataFileSystemService = GetSaveDataFileSystemService(out saveFsService);
		if (saveDataFileSystemService.IsFailure())
		{
			return saveDataFileSystemService.Miss();
		}
		return saveFsService.DeleteSaveDataFileSystem(saveDataId).Ret();
	}

	public Result DeleteSaveDataFileSystemBySaveDataSpaceId(SaveDataSpaceId spaceId, ulong saveDataId)
	{
		SaveDataFileSystemService saveFsService;
		Result saveDataFileSystemService = GetSaveDataFileSystemService(out saveFsService);
		if (saveDataFileSystemService.IsFailure())
		{
			return saveDataFileSystemService.Miss();
		}
		return saveFsService.DeleteSaveDataFileSystemBySaveDataSpaceId(spaceId, saveDataId).Ret();
	}

	public Result DeleteSaveDataFileSystemBySaveDataAttribute(SaveDataSpaceId spaceId, in SaveDataAttribute attribute)
	{
		SaveDataFileSystemService saveFsService;
		Result saveDataFileSystemService = GetSaveDataFileSystemService(out saveFsService);
		if (saveDataFileSystemService.IsFailure())
		{
			return saveDataFileSystemService.Miss();
		}
		return saveFsService.DeleteSaveDataFileSystemBySaveDataAttribute(spaceId, in attribute).Ret();
	}

	public Result UpdateSaveDataMacForDebug(SaveDataSpaceId spaceId, ulong saveDataId)
	{
		SaveDataFileSystemService saveFsService;
		Result saveDataFileSystemService = GetSaveDataFileSystemService(out saveFsService);
		if (saveDataFileSystemService.IsFailure())
		{
			return saveDataFileSystemService.Miss();
		}
		return saveFsService.UpdateSaveDataMacForDebug(spaceId, saveDataId).Ret();
	}

	public Result CreateSaveDataFileSystem(in SaveDataAttribute attribute, in SaveDataCreationInfo creationInfo, in SaveDataMetaInfo metaInfo)
	{
		SaveDataFileSystemService saveFsService;
		Result saveDataFileSystemService = GetSaveDataFileSystemService(out saveFsService);
		if (saveDataFileSystemService.IsFailure())
		{
			return saveDataFileSystemService.Miss();
		}
		return saveFsService.CreateSaveDataFileSystem(in attribute, in creationInfo, in metaInfo).Ret();
	}

	public Result CreateSaveDataFileSystemWithHashSalt(in SaveDataAttribute attribute, in SaveDataCreationInfo creationInfo, in SaveDataMetaInfo metaInfo, in HashSalt hashSalt)
	{
		SaveDataFileSystemService saveFsService;
		Result saveDataFileSystemService = GetSaveDataFileSystemService(out saveFsService);
		if (saveDataFileSystemService.IsFailure())
		{
			return saveDataFileSystemService.Miss();
		}
		return saveFsService.CreateSaveDataFileSystemWithHashSalt(in attribute, in creationInfo, in metaInfo, in hashSalt).Ret();
	}

	public Result CreateSaveDataFileSystemBySystemSaveDataId(in SaveDataAttribute attribute, in SaveDataCreationInfo creationInfo)
	{
		SaveDataFileSystemService saveFsService;
		Result saveDataFileSystemService = GetSaveDataFileSystemService(out saveFsService);
		if (saveDataFileSystemService.IsFailure())
		{
			return saveDataFileSystemService.Miss();
		}
		return saveFsService.CreateSaveDataFileSystemBySystemSaveDataId(in attribute, in creationInfo).Ret();
	}

	public Result CreateSaveDataFileSystemWithCreationInfo2(in SaveDataCreationInfo2 creationInfo)
	{
		SaveDataFileSystemService saveFsService;
		Result saveDataFileSystemService = GetSaveDataFileSystemService(out saveFsService);
		if (saveDataFileSystemService.IsFailure())
		{
			return saveDataFileSystemService.Miss();
		}
		return saveFsService.CreateSaveDataFileSystemWithCreationInfo2(in creationInfo).Ret();
	}

	public Result ExtendSaveDataFileSystem(SaveDataSpaceId spaceId, ulong saveDataId, long dataSize, long journalSize)
	{
		SaveDataFileSystemService saveFsService;
		Result saveDataFileSystemService = GetSaveDataFileSystemService(out saveFsService);
		if (saveDataFileSystemService.IsFailure())
		{
			return saveDataFileSystemService.Miss();
		}
		return saveFsService.ExtendSaveDataFileSystem(spaceId, saveDataId, dataSize, journalSize).Ret();
	}

	public Result OpenSaveDataFileSystem(ref SharedRef<LibHac.FsSrv.Sf.IFileSystem> outFileSystem, SaveDataSpaceId spaceId, in SaveDataAttribute attribute)
	{
		SaveDataFileSystemService saveFsService;
		Result saveDataFileSystemService = GetSaveDataFileSystemService(out saveFsService);
		if (saveDataFileSystemService.IsFailure())
		{
			return saveDataFileSystemService.Miss();
		}
		return saveFsService.OpenSaveDataFileSystem(ref outFileSystem, spaceId, in attribute).Ret();
	}

	public Result OpenReadOnlySaveDataFileSystem(ref SharedRef<LibHac.FsSrv.Sf.IFileSystem> outFileSystem, SaveDataSpaceId spaceId, in SaveDataAttribute attribute)
	{
		SaveDataFileSystemService saveFsService;
		Result saveDataFileSystemService = GetSaveDataFileSystemService(out saveFsService);
		if (saveDataFileSystemService.IsFailure())
		{
			return saveDataFileSystemService.Miss();
		}
		return saveFsService.OpenReadOnlySaveDataFileSystem(ref outFileSystem, spaceId, in attribute).Ret();
	}

	public Result OpenSaveDataFileSystemBySystemSaveDataId(ref SharedRef<LibHac.FsSrv.Sf.IFileSystem> outFileSystem, SaveDataSpaceId spaceId, in SaveDataAttribute attribute)
	{
		SaveDataFileSystemService saveFsService;
		Result saveDataFileSystemService = GetSaveDataFileSystemService(out saveFsService);
		if (saveDataFileSystemService.IsFailure())
		{
			return saveDataFileSystemService.Miss();
		}
		return saveFsService.OpenSaveDataFileSystemBySystemSaveDataId(ref outFileSystem, spaceId, in attribute).Ret();
	}

	public Result ReadSaveDataFileSystemExtraData(OutBuffer extraDataBuffer, ulong saveDataId)
	{
		SaveDataFileSystemService saveFsService;
		Result saveDataFileSystemService = GetSaveDataFileSystemService(out saveFsService);
		if (saveDataFileSystemService.IsFailure())
		{
			return saveDataFileSystemService.Miss();
		}
		return saveFsService.ReadSaveDataFileSystemExtraData(extraDataBuffer, saveDataId).Ret();
	}

	public Result ReadSaveDataFileSystemExtraDataBySaveDataAttribute(OutBuffer extraDataBuffer, SaveDataSpaceId spaceId, in SaveDataAttribute attribute)
	{
		SaveDataFileSystemService saveFsService;
		Result saveDataFileSystemService = GetSaveDataFileSystemService(out saveFsService);
		if (saveDataFileSystemService.IsFailure())
		{
			return saveDataFileSystemService.Miss();
		}
		return saveFsService.ReadSaveDataFileSystemExtraDataBySaveDataAttribute(extraDataBuffer, spaceId, in attribute).Ret();
	}

	public Result ReadSaveDataFileSystemExtraDataWithMaskBySaveDataAttribute(OutBuffer extraDataBuffer, SaveDataSpaceId spaceId, in SaveDataAttribute attribute, InBuffer maskBuffer)
	{
		SaveDataFileSystemService saveFsService;
		Result saveDataFileSystemService = GetSaveDataFileSystemService(out saveFsService);
		if (saveDataFileSystemService.IsFailure())
		{
			return saveDataFileSystemService.Miss();
		}
		return saveFsService.ReadSaveDataFileSystemExtraDataWithMaskBySaveDataAttribute(extraDataBuffer, spaceId, in attribute, maskBuffer).Ret();
	}

	public Result ReadSaveDataFileSystemExtraDataBySaveDataSpaceId(OutBuffer extraDataBuffer, SaveDataSpaceId spaceId, ulong saveDataId)
	{
		SaveDataFileSystemService saveFsService;
		Result saveDataFileSystemService = GetSaveDataFileSystemService(out saveFsService);
		if (saveDataFileSystemService.IsFailure())
		{
			return saveDataFileSystemService.Miss();
		}
		return saveFsService.ReadSaveDataFileSystemExtraDataBySaveDataSpaceId(extraDataBuffer, spaceId, saveDataId).Ret();
	}

	public Result WriteSaveDataFileSystemExtraData(ulong saveDataId, SaveDataSpaceId spaceId, InBuffer extraDataBuffer)
	{
		SaveDataFileSystemService saveFsService;
		Result saveDataFileSystemService = GetSaveDataFileSystemService(out saveFsService);
		if (saveDataFileSystemService.IsFailure())
		{
			return saveDataFileSystemService.Miss();
		}
		return saveFsService.WriteSaveDataFileSystemExtraData(saveDataId, spaceId, extraDataBuffer).Ret();
	}

	public Result WriteSaveDataFileSystemExtraDataWithMaskBySaveDataAttribute(in SaveDataAttribute attribute, SaveDataSpaceId spaceId, InBuffer extraDataBuffer, InBuffer maskBuffer)
	{
		SaveDataFileSystemService saveFsService;
		Result saveDataFileSystemService = GetSaveDataFileSystemService(out saveFsService);
		if (saveDataFileSystemService.IsFailure())
		{
			return saveDataFileSystemService.Miss();
		}
		return saveFsService.WriteSaveDataFileSystemExtraDataWithMaskBySaveDataAttribute(in attribute, spaceId, extraDataBuffer, maskBuffer).Ret();
	}

	public Result WriteSaveDataFileSystemExtraDataWithMask(ulong saveDataId, SaveDataSpaceId spaceId, InBuffer extraDataBuffer, InBuffer maskBuffer)
	{
		SaveDataFileSystemService saveFsService;
		Result saveDataFileSystemService = GetSaveDataFileSystemService(out saveFsService);
		if (saveDataFileSystemService.IsFailure())
		{
			return saveDataFileSystemService.Miss();
		}
		return saveFsService.WriteSaveDataFileSystemExtraDataWithMask(saveDataId, spaceId, extraDataBuffer, maskBuffer).Ret();
	}

	public Result OpenImageDirectoryFileSystem(ref SharedRef<LibHac.FsSrv.Sf.IFileSystem> outFileSystem, ImageDirectoryId directoryId)
	{
		return GetBaseFileSystemService().OpenImageDirectoryFileSystem(ref outFileSystem, directoryId).Ret();
	}

	public Result OpenBaseFileSystem(ref SharedRef<LibHac.FsSrv.Sf.IFileSystem> outFileSystem, BaseFileSystemId fileSystemId)
	{
		return GetBaseFileSystemService().OpenBaseFileSystem(ref outFileSystem, fileSystemId).Ret();
	}

	public Result FormatBaseFileSystem(BaseFileSystemId fileSystemId)
	{
		return GetBaseFileSystemService().FormatBaseFileSystem(fileSystemId).Ret();
	}

	public Result OpenBisFileSystem(ref SharedRef<LibHac.FsSrv.Sf.IFileSystem> outFileSystem, [In][RequiresLocation] ref FspPath rootPath, BisPartitionId partitionId)
	{
		return GetBaseFileSystemService().OpenBisFileSystem(ref outFileSystem, ref rootPath, partitionId).Ret();
	}

	public Result OpenBisStorage(ref SharedRef<LibHac.FsSrv.Sf.IStorage> outStorage, BisPartitionId partitionId)
	{
		return GetBaseStorageService().OpenBisStorage(ref outStorage, partitionId).Ret();
	}

	public Result InvalidateBisCache()
	{
		return GetBaseStorageService().InvalidateBisCache().Ret();
	}

	public Result OpenHostFileSystem(ref SharedRef<LibHac.FsSrv.Sf.IFileSystem> outFileSystem, [In][RequiresLocation] ref FspPath path)
	{
		return OpenHostFileSystemWithOption(ref outFileSystem, ref path, MountHostOption.None).Ret();
	}

	public Result OpenHostFileSystemWithOption(ref SharedRef<LibHac.FsSrv.Sf.IFileSystem> outFileSystem, [In][RequiresLocation] ref FspPath path, MountHostOption option)
	{
		Result programInfo2 = GetProgramInfo(out var programInfo);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		Accessibility accessibilityFor = programInfo.AccessControl.GetAccessibilityFor(AccessibilityType.MountHost);
		if (!accessibilityFor.CanRead || !accessibilityFor.CanWrite)
		{
			return ResultFs.PermissionDenied.Log();
		}
		using SharedRef<LibHac.Fs.Fsa.IFileSystem> sharedRef = default(SharedRef<LibHac.Fs.Fsa.IFileSystem>);
		LibHac.Fs.Path path2 = new LibHac.Fs.Path();
		try
		{
			global::System.ReadOnlySpan<byte> span = path.Str;
			if (span.At(0) == 47)
			{
				global::System.ReadOnlySpan<byte> span2 = path.Str;
				if (span2.At(1) != 47)
				{
					programInfo2 = path2.Initialize(path.Str.Slice(1));
					if (programInfo2.IsFailure())
					{
						return programInfo2.Miss();
					}
					goto IL_00d4;
				}
			}
			programInfo2 = path2.InitializeWithReplaceUnc(path.Str);
			if (programInfo2.IsFailure())
			{
				return programInfo2.Miss();
			}
			goto IL_00d4;
			IL_00d4:
			PathFlags flags = default(PathFlags);
			flags.AllowWindowsPath();
			flags.AllowRelativePath();
			flags.AllowEmptyPath();
			programInfo2 = path2.Normalize(flags);
			if (programInfo2.IsFailure())
			{
				return programInfo2.Miss();
			}
			bool openCaseSensitive = ((global::System.Enum)option.Flags).HasFlag((global::System.Enum)MountHostOptionFlag.PseudoCaseSensitive);
			Result result = _fsProxyCore.OpenHostFileSystem(ref sharedRef.Ref, ref path2, openCaseSensitive);
			if (ResultHandlingUtility.IsResultHtcAccessFailed(result))
			{
				return ResultFs.TargetNotFound.LogConverted(result);
			}
			if (result.IsFailure())
			{
				return result.Miss();
			}
			PathFlags defaultPathFlags = FileSystemInterfaceAdapter.GetDefaultPathFlags();
			span = path.Str;
			if (span.At(0) == 0)
			{
				defaultPathFlags.AllowWindowsPath();
			}
			using SharedRef<LibHac.FsSrv.Sf.IFileSystem> sharedRef2 = FileSystemInterfaceAdapter.CreateShared(ref sharedRef.Ref, defaultPathFlags, allowAllOperations: false);
			outFileSystem.SetByMove(ref sharedRef2.Ref);
			return Result.Success;
		}
		finally
		{
			path2.Dispose();
		}
	}

	public Result OpenSdCardFileSystem(ref SharedRef<LibHac.FsSrv.Sf.IFileSystem> outFileSystem)
	{
		return GetBaseFileSystemService().OpenSdCardFileSystem(ref outFileSystem).Ret();
	}

	public Result FormatSdCardFileSystem()
	{
		return GetBaseFileSystemService().FormatSdCardFileSystem().Ret();
	}

	public Result FormatSdCardDryRun()
	{
		return GetBaseFileSystemService().FormatSdCardDryRun().Ret();
	}

	public Result IsExFatSupported(out bool isSupported)
	{
		return GetBaseFileSystemService().IsExFatSupported(out isSupported).Ret();
	}

	public Result OpenGameCardStorage(ref SharedRef<LibHac.FsSrv.Sf.IStorage> outStorage, uint handle, GameCardPartitionRaw partitionId)
	{
		return GetBaseStorageService().OpenGameCardStorage(ref outStorage, handle, partitionId).Ret();
	}

	public Result OpenDeviceOperator(ref SharedRef<IDeviceOperator> outDeviceOperator)
	{
		return GetBaseStorageService().OpenDeviceOperator(ref outDeviceOperator).Ret();
	}

	public Result OpenSdCardDetectionEventNotifier(ref SharedRef<IEventNotifier> outEventNotifier)
	{
		return GetBaseStorageService().OpenSdCardDetectionEventNotifier(ref outEventNotifier).Ret();
	}

	public Result OpenGameCardDetectionEventNotifier(ref SharedRef<IEventNotifier> outEventNotifier)
	{
		return GetBaseStorageService().OpenGameCardDetectionEventNotifier(ref outEventNotifier).Ret();
	}

	public Result SimulateDeviceDetectionEvent(SdmmcPort port, SimulatingDeviceDetectionMode mode, bool signalEvent)
	{
		return GetBaseStorageService().SimulateDeviceDetectionEvent(port, mode, signalEvent).Ret();
	}

	public Result OpenSystemDataUpdateEventNotifier(ref SharedRef<IEventNotifier> outEventNotifier)
	{
		NcaFileSystemService ncaFsService;
		Result ncaFileSystemService = GetNcaFileSystemService(out ncaFsService);
		if (ncaFileSystemService.IsFailure())
		{
			return ncaFileSystemService.Miss();
		}
		return ncaFsService.OpenSystemDataUpdateEventNotifier(ref outEventNotifier).Ret();
	}

	public Result NotifySystemDataUpdateEvent()
	{
		NcaFileSystemService ncaFsService;
		Result ncaFileSystemService = GetNcaFileSystemService(out ncaFsService);
		if (ncaFileSystemService.IsFailure())
		{
			return ncaFileSystemService.Miss();
		}
		return ncaFsService.NotifySystemDataUpdateEvent().Ret();
	}

	public Result OpenSaveDataInfoReader(ref SharedRef<ISaveDataInfoReader> outInfoReader)
	{
		SaveDataFileSystemService saveFsService;
		Result saveDataFileSystemService = GetSaveDataFileSystemService(out saveFsService);
		if (saveDataFileSystemService.IsFailure())
		{
			return saveDataFileSystemService.Miss();
		}
		return saveFsService.OpenSaveDataInfoReader(ref outInfoReader).Ret();
	}

	public Result OpenSaveDataInfoReaderBySaveDataSpaceId(ref SharedRef<ISaveDataInfoReader> outInfoReader, SaveDataSpaceId spaceId)
	{
		SaveDataFileSystemService saveFsService;
		Result saveDataFileSystemService = GetSaveDataFileSystemService(out saveFsService);
		if (saveDataFileSystemService.IsFailure())
		{
			return saveDataFileSystemService.Miss();
		}
		return saveFsService.OpenSaveDataInfoReaderBySaveDataSpaceId(ref outInfoReader, spaceId).Ret();
	}

	public Result OpenSaveDataInfoReaderWithFilter(ref SharedRef<ISaveDataInfoReader> outInfoReader, SaveDataSpaceId spaceId, in SaveDataFilter filter)
	{
		SaveDataFileSystemService saveFsService;
		Result saveDataFileSystemService = GetSaveDataFileSystemService(out saveFsService);
		if (saveDataFileSystemService.IsFailure())
		{
			return saveDataFileSystemService.Miss();
		}
		return saveFsService.OpenSaveDataInfoReaderWithFilter(ref outInfoReader, spaceId, in filter).Ret();
	}

	public Result FindSaveDataWithFilter(out long count, OutBuffer saveDataInfoBuffer, SaveDataSpaceId spaceId, in SaveDataFilter filter)
	{
		UnsafeHelpers.SkipParamInit<long>(out count);
		SaveDataFileSystemService saveFsService;
		Result saveDataFileSystemService = GetSaveDataFileSystemService(out saveFsService);
		if (saveDataFileSystemService.IsFailure())
		{
			return saveDataFileSystemService.Miss();
		}
		return saveFsService.FindSaveDataWithFilter(out count, saveDataInfoBuffer, spaceId, in filter).Ret();
	}

	public Result OpenSaveDataInternalStorageFileSystem(ref SharedRef<LibHac.FsSrv.Sf.IFileSystem> outFileSystem, SaveDataSpaceId spaceId, ulong saveDataId)
	{
		SaveDataFileSystemService saveFsService;
		Result saveDataFileSystemService = GetSaveDataFileSystemService(out saveFsService);
		if (saveDataFileSystemService.IsFailure())
		{
			return saveDataFileSystemService.Miss();
		}
		return saveFsService.OpenSaveDataInternalStorageFileSystem(ref outFileSystem, spaceId, saveDataId).Ret();
	}

	public Result QuerySaveDataInternalStorageTotalSize(out long size, SaveDataSpaceId spaceId, ulong saveDataId)
	{
		UnsafeHelpers.SkipParamInit<long>(out size);
		SaveDataFileSystemService saveFsService;
		Result saveDataFileSystemService = GetSaveDataFileSystemService(out saveFsService);
		if (saveDataFileSystemService.IsFailure())
		{
			return saveDataFileSystemService.Miss();
		}
		return saveFsService.QuerySaveDataInternalStorageTotalSize(out size, spaceId, saveDataId).Ret();
	}

	public Result GetSaveDataCommitId(out long commitId, SaveDataSpaceId spaceId, ulong saveDataId)
	{
		UnsafeHelpers.SkipParamInit<long>(out commitId);
		SaveDataFileSystemService saveFsService;
		Result saveDataFileSystemService = GetSaveDataFileSystemService(out saveFsService);
		if (saveDataFileSystemService.IsFailure())
		{
			return saveDataFileSystemService.Miss();
		}
		return saveFsService.GetSaveDataCommitId(out commitId, spaceId, saveDataId).Ret();
	}

	public Result OpenSaveDataInfoReaderOnlyCacheStorage(ref SharedRef<ISaveDataInfoReader> outInfoReader)
	{
		SaveDataFileSystemService saveFsService;
		Result saveDataFileSystemService = GetSaveDataFileSystemService(out saveFsService);
		if (saveDataFileSystemService.IsFailure())
		{
			return saveDataFileSystemService.Miss();
		}
		return saveFsService.OpenSaveDataInfoReaderOnlyCacheStorage(ref outInfoReader).Ret();
	}

	public Result OpenSaveDataMetaFile(ref SharedRef<LibHac.FsSrv.Sf.IFile> outFile, SaveDataSpaceId spaceId, in SaveDataAttribute attribute, SaveDataMetaType type)
	{
		SaveDataFileSystemService saveFsService;
		Result saveDataFileSystemService = GetSaveDataFileSystemService(out saveFsService);
		if (saveDataFileSystemService.IsFailure())
		{
			return saveDataFileSystemService.Miss();
		}
		return saveFsService.OpenSaveDataMetaFile(ref outFile, spaceId, in attribute, type).Ret();
	}

	public Result DeleteCacheStorage(ushort index)
	{
		SaveDataFileSystemService saveFsService;
		Result saveDataFileSystemService = GetSaveDataFileSystemService(out saveFsService);
		if (saveDataFileSystemService.IsFailure())
		{
			return saveDataFileSystemService.Miss();
		}
		return saveFsService.DeleteCacheStorage(index).Ret();
	}

	public Result GetCacheStorageSize(out long dataSize, out long journalSize, ushort index)
	{
		UnsafeHelpers.SkipParamInit<long, long>(out dataSize, out journalSize);
		SaveDataFileSystemService saveFsService;
		Result saveDataFileSystemService = GetSaveDataFileSystemService(out saveFsService);
		if (saveDataFileSystemService.IsFailure())
		{
			return saveDataFileSystemService.Miss();
		}
		return saveFsService.GetCacheStorageSize(out dataSize, out journalSize, index).Ret();
	}

	public Result OpenSaveDataTransferManager(ref SharedRef<ISaveDataTransferManager> outTransferManager)
	{
		SaveDataFileSystemService saveFsService;
		Result saveDataFileSystemService = GetSaveDataFileSystemService(out saveFsService);
		if (saveDataFileSystemService.IsFailure())
		{
			return saveDataFileSystemService.Miss();
		}
		return saveFsService.OpenSaveDataTransferManager(ref outTransferManager).Ret();
	}

	public Result OpenSaveDataTransferManagerVersion2(ref SharedRef<ISaveDataTransferManagerWithDivision> outTransferManager)
	{
		SaveDataFileSystemService saveFsService;
		Result saveDataFileSystemService = GetSaveDataFileSystemService(out saveFsService);
		if (saveDataFileSystemService.IsFailure())
		{
			return saveDataFileSystemService.Miss();
		}
		return saveFsService.OpenSaveDataTransferManagerVersion2(ref outTransferManager).Ret();
	}

	public Result OpenSaveDataTransferManagerForSaveDataRepair(ref SharedRef<ISaveDataTransferManagerForSaveDataRepair> outTransferManager)
	{
		SaveDataFileSystemService saveFsService;
		Result saveDataFileSystemService = GetSaveDataFileSystemService(out saveFsService);
		if (saveDataFileSystemService.IsFailure())
		{
			return saveDataFileSystemService.Miss();
		}
		return saveFsService.OpenSaveDataTransferManagerForSaveDataRepair(ref outTransferManager).Ret();
	}

	public Result OpenSaveDataTransferManagerForRepair(ref SharedRef<ISaveDataTransferManagerForRepair> outTransferManager)
	{
		SaveDataFileSystemService saveFsService;
		Result saveDataFileSystemService = GetSaveDataFileSystemService(out saveFsService);
		if (saveDataFileSystemService.IsFailure())
		{
			return saveDataFileSystemService.Miss();
		}
		return saveFsService.OpenSaveDataTransferManagerForRepair(ref outTransferManager).Ret();
	}

	public Result OpenSaveDataTransferProhibiter(ref SharedRef<ISaveDataTransferProhibiter> outProhibiter, LibHac.Ncm.ApplicationId applicationId)
	{
		SaveDataFileSystemService saveFsService;
		Result saveDataFileSystemService = GetSaveDataFileSystemService(out saveFsService);
		if (saveDataFileSystemService.IsFailure())
		{
			return saveDataFileSystemService.Miss();
		}
		return saveFsService.OpenSaveDataTransferProhibiter(ref outProhibiter, applicationId).Ret();
	}

	public Result ListAccessibleSaveDataOwnerId(out int readCount, OutBuffer idBuffer, ProgramId programId, int startIndex, int bufferIdCount)
	{
		UnsafeHelpers.SkipParamInit<int>(out readCount);
		SaveDataFileSystemService saveFsService;
		Result saveDataFileSystemService = GetSaveDataFileSystemService(out saveFsService);
		if (saveDataFileSystemService.IsFailure())
		{
			return saveDataFileSystemService.Miss();
		}
		return saveFsService.ListAccessibleSaveDataOwnerId(out readCount, idBuffer, programId, startIndex, bufferIdCount).Ret();
	}

	public Result OpenSaveDataMover(ref SharedRef<ISaveDataMover> outSaveDataMover, SaveDataSpaceId sourceSpaceId, SaveDataSpaceId destinationSpaceId, NativeHandle workBufferHandle, ulong workBufferSize)
	{
		SaveDataFileSystemService saveFsService;
		Result saveDataFileSystemService = GetSaveDataFileSystemService(out saveFsService);
		if (saveDataFileSystemService.IsFailure())
		{
			return saveDataFileSystemService.Miss();
		}
		return saveFsService.OpenSaveDataMover(ref outSaveDataMover, sourceSpaceId, destinationSpaceId, workBufferHandle, workBufferSize).Ret();
	}

	public Result SetSaveDataSize(long saveDataSize, long saveDataJournalSize)
	{
		return Result.Success;
	}

	public Result SetSaveDataRootPath([In][RequiresLocation] ref FspPath path)
	{
		SaveDataFileSystemService saveFsService;
		Result saveDataFileSystemService = GetSaveDataFileSystemService(out saveFsService);
		if (saveDataFileSystemService.IsFailure())
		{
			return saveDataFileSystemService.Miss();
		}
		return saveFsService.SetSaveDataRootPath(ref path).Ret();
	}

	public Result UnsetSaveDataRootPath()
	{
		SaveDataFileSystemService saveFsService;
		Result saveDataFileSystemService = GetSaveDataFileSystemService(out saveFsService);
		if (saveDataFileSystemService.IsFailure())
		{
			return saveDataFileSystemService.Miss();
		}
		return saveFsService.UnsetSaveDataRootPath().Ret();
	}

	public Result OpenContentStorageFileSystem(ref SharedRef<LibHac.FsSrv.Sf.IFileSystem> outFileSystem, ContentStorageId storageId)
	{
		NcaFileSystemService ncaFsService;
		Result ncaFileSystemService = GetNcaFileSystemService(out ncaFsService);
		if (ncaFileSystemService.IsFailure())
		{
			return ncaFileSystemService.Miss();
		}
		return ncaFsService.OpenContentStorageFileSystem(ref outFileSystem, storageId).Ret();
	}

	public Result OpenCustomStorageFileSystem(ref SharedRef<LibHac.FsSrv.Sf.IFileSystem> outFileSystem, CustomStorageId storageId)
	{
		using (new ScopedStorageLayoutTypeSetter(StorageLayoutType.NonGameCard))
		{
			Result programInfo2 = GetProgramInfo(out var programInfo);
			if (programInfo2.IsFailure())
			{
				return programInfo2.Miss();
			}
			AccessibilityType type = ((storageId > CustomStorageId.SdCard) ? AccessibilityType.NotMount : AccessibilityType.MountCustomStorage);
			Accessibility accessibilityFor = programInfo.AccessControl.GetAccessibilityFor(type);
			if (!accessibilityFor.CanRead || !accessibilityFor.CanWrite)
			{
				return ResultFs.PermissionDenied.Log();
			}
			SharedRef<LibHac.Fs.Fsa.IFileSystem> baseFileSystem = default(SharedRef<LibHac.Fs.Fsa.IFileSystem>);
			try
			{
				programInfo2 = _fsProxyCore.OpenCustomStorageFileSystem(ref baseFileSystem.Ref, storageId);
				if (programInfo2.IsFailure())
				{
					return programInfo2.Miss();
				}
				SharedRef<LibHac.Fs.Fsa.IFileSystem> baseFileSystem2 = new SharedRef<LibHac.Fs.Fsa.IFileSystem>(new StorageLayoutTypeSetFileSystem(ref baseFileSystem, StorageLayoutType.NonGameCard));
				try
				{
					SharedRef<LibHac.Fs.Fsa.IFileSystem> baseFileSystem3 = new SharedRef<LibHac.Fs.Fsa.IFileSystem>(new AsynchronousAccessFileSystem(ref baseFileSystem2));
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
					((global::System.IDisposable)baseFileSystem2).Dispose();
				}
			}
			finally
			{
				((global::System.IDisposable)baseFileSystem).Dispose();
			}
		}
	}

	public Result OpenGameCardFileSystem(ref SharedRef<LibHac.FsSrv.Sf.IFileSystem> outFileSystem, uint handle, GameCardPartition partitionId)
	{
		return GetBaseFileSystemService().OpenGameCardFileSystem(ref outFileSystem, handle, partitionId).Ret();
	}

	public Result IsArchivedProgram(out bool isArchived, ulong processId)
	{
		UnsafeHelpers.SkipParamInit<bool>(out isArchived);
		NcaFileSystemService ncaFsService;
		Result ncaFileSystemService = GetNcaFileSystemService(out ncaFsService);
		if (ncaFileSystemService.IsFailure())
		{
			return ncaFileSystemService.Miss();
		}
		return ncaFsService.IsArchivedProgram(out isArchived, processId).Ret();
	}

	public Result QuerySaveDataTotalSize(out long totalSize, long dataSize, long journalSize)
	{
		UnsafeHelpers.SkipParamInit<long>(out totalSize);
		SaveDataFileSystemService saveFsService;
		Result saveDataFileSystemService = GetSaveDataFileSystemService(out saveFsService);
		if (saveDataFileSystemService.IsFailure())
		{
			return saveDataFileSystemService.Miss();
		}
		return saveFsService.QuerySaveDataTotalSize(out totalSize, dataSize, journalSize).Ret();
	}

	public Result SetCurrentPosixTimeWithTimeDifference(long currentTime, int timeDifference)
	{
		return GetTimeService().SetCurrentPosixTimeWithTimeDifference(currentTime, timeDifference).Ret();
	}

	public Result GetRightsId(out RightsId rightsId, ProgramId programId, StorageId storageId)
	{
		UnsafeHelpers.SkipParamInit<RightsId>(out rightsId);
		NcaFileSystemService ncaFsService;
		Result ncaFileSystemService = GetNcaFileSystemService(out ncaFsService);
		if (ncaFileSystemService.IsFailure())
		{
			return ncaFileSystemService.Miss();
		}
		return ncaFsService.GetRightsId(out rightsId, programId, storageId).Ret();
	}

	public Result GetRightsIdAndKeyGenerationByPath(out RightsId rightsId, out byte keyGeneration, [In][RequiresLocation] ref FspPath path, ContentAttributes attributes)
	{
		UnsafeHelpers.SkipParamInit<RightsId, byte>(out rightsId, out keyGeneration);
		NcaFileSystemService ncaFsService;
		Result ncaFileSystemService = GetNcaFileSystemService(out ncaFsService);
		if (ncaFileSystemService.IsFailure())
		{
			return ncaFileSystemService.Miss();
		}
		return ncaFsService.GetRightsIdAndKeyGenerationByPath(out rightsId, out keyGeneration, ref path, attributes).Ret();
	}

	public Result GetProgramId(out ProgramId outProgramId, [In][RequiresLocation] ref FspPath path, ContentAttributes attributes)
	{
		UnsafeHelpers.SkipParamInit<ProgramId>(out outProgramId);
		NcaFileSystemService ncaFsService;
		Result ncaFileSystemService = GetNcaFileSystemService(out ncaFsService);
		if (ncaFileSystemService.IsFailure())
		{
			return ncaFileSystemService.Miss();
		}
		return ncaFsService.GetProgramId(out outProgramId, ref path, attributes).Ret();
	}

	public Result RegisterExternalKey(in RightsId rightsId, in AccessKey externalKey)
	{
		NcaFileSystemService ncaFsService;
		Result ncaFileSystemService = GetNcaFileSystemService(out ncaFsService);
		if (ncaFileSystemService.IsFailure())
		{
			return ncaFileSystemService.Miss();
		}
		return ncaFsService.RegisterExternalKey(in rightsId, in externalKey).Ret();
	}

	public Result UnregisterExternalKey(in RightsId rightsId)
	{
		NcaFileSystemService ncaFsService;
		Result ncaFileSystemService = GetNcaFileSystemService(out ncaFsService);
		if (ncaFileSystemService.IsFailure())
		{
			return ncaFileSystemService.Miss();
		}
		return ncaFsService.UnregisterExternalKey(in rightsId).Ret();
	}

	public Result UnregisterAllExternalKey()
	{
		NcaFileSystemService ncaFsService;
		Result ncaFileSystemService = GetNcaFileSystemService(out ncaFsService);
		if (ncaFileSystemService.IsFailure())
		{
			return ncaFileSystemService.Miss();
		}
		return ncaFsService.UnregisterAllExternalKey().Ret();
	}

	public Result SetSdCardEncryptionSeed(in EncryptionSeed seed)
	{
		Result programInfo2 = GetProgramInfo(out var programInfo);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		if (!programInfo.AccessControl.CanCall(OperationType.SetEncryptionSeed))
		{
			return ResultFs.PermissionDenied.Log();
		}
		programInfo2 = _fsProxyCore.SetSdCardEncryptionSeed(in seed);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		programInfo2 = GetSaveDataFileSystemService(out var saveFsService);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		programInfo2 = saveFsService.SetSdCardEncryptionSeed(in seed);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		programInfo2 = GetNcaFileSystemService(out var ncaFsService);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		return ncaFsService.SetSdCardEncryptionSeed(in seed).Ret();
	}

	public Result GetAndClearErrorInfo(out FileSystemProxyErrorInfo errorInfo)
	{
		return GetStatusReportService().GetAndClearFileSystemProxyErrorInfo(out errorInfo).Ret();
	}

	public Result RegisterProgramIndexMapInfo(InBuffer programIndexMapInfoBuffer, int programCount)
	{
		return GetProgramIndexRegistryService().RegisterProgramIndexMapInfo(programIndexMapInfoBuffer, programCount).Ret();
	}

	public Result VerifySaveDataFileSystemBySaveDataSpaceId(SaveDataSpaceId spaceId, ulong saveDataId, OutBuffer readBuffer)
	{
		SaveDataFileSystemService saveFsService;
		Result saveDataFileSystemService = GetSaveDataFileSystemService(out saveFsService);
		if (saveDataFileSystemService.IsFailure())
		{
			return saveDataFileSystemService.Miss();
		}
		return saveFsService.VerifySaveDataFileSystemBySaveDataSpaceId(spaceId, saveDataId, readBuffer).Ret();
	}

	public Result VerifySaveDataFileSystem(ulong saveDataId, OutBuffer readBuffer)
	{
		return VerifySaveDataFileSystemBySaveDataSpaceId(SaveDataSpaceId.System, saveDataId, readBuffer).Ret();
	}

	public Result CorruptSaveDataFileSystemByOffset(SaveDataSpaceId spaceId, ulong saveDataId, long offset)
	{
		SaveDataFileSystemService saveFsService;
		Result saveDataFileSystemService = GetSaveDataFileSystemService(out saveFsService);
		if (saveDataFileSystemService.IsFailure())
		{
			return saveDataFileSystemService.Miss();
		}
		return saveFsService.CorruptSaveDataFileSystemByOffset(spaceId, saveDataId, offset).Ret();
	}

	public Result CorruptSaveDataFileSystemBySaveDataSpaceId(SaveDataSpaceId spaceId, ulong saveDataId)
	{
		Result result = CorruptSaveDataFileSystemByOffset(spaceId, saveDataId, 0L);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return CorruptSaveDataFileSystemByOffset(spaceId, saveDataId, 16384L).Ret();
	}

	public Result CorruptSaveDataFileSystem(ulong saveDataId)
	{
		return CorruptSaveDataFileSystemBySaveDataSpaceId(SaveDataSpaceId.System, saveDataId).Ret();
	}

	public Result CreatePaddingFile(long size)
	{
		return GetBaseFileSystemService().CreatePaddingFile(size).Ret();
	}

	public Result DeleteAllPaddingFiles()
	{
		return GetBaseFileSystemService().DeleteAllPaddingFiles().Ret();
	}

	public Result DisableAutoSaveDataCreation()
	{
		return Result.Success;
	}

	public Result SetGlobalAccessLogMode(GlobalAccessLogMode mode)
	{
		return GetAccessLogService().SetAccessLogMode(mode).Ret();
	}

	public Result GetGlobalAccessLogMode(out GlobalAccessLogMode mode)
	{
		return GetAccessLogService().GetAccessLogMode(out mode).Ret();
	}

	public Result GetProgramIndexForAccessLog(out int programIndex, out int programCount)
	{
		return GetProgramIndexRegistryService().GetProgramIndex(out programIndex, out programCount).Ret();
	}

	public Result OutputAccessLogToSdCard(InBuffer textBuffer)
	{
		return GetAccessLogService().OutputAccessLogToSdCard(textBuffer).Ret();
	}

	public Result OutputMultiProgramTagAccessLog()
	{
		return GetAccessLogService().OutputMultiProgramTagAccessLog().Ret();
	}

	public Result OutputApplicationInfoAccessLog(in ApplicationInfo applicationInfo)
	{
		return GetAccessLogService().OutputApplicationInfoAccessLog(in applicationInfo).Ret();
	}

	public Result FlushAccessLogOnSdCard()
	{
		return GetAccessLogService().FlushAccessLogOnSdCard().Ret();
	}

	public Result RegisterUpdatePartition()
	{
		NcaFileSystemService ncaFsService;
		Result ncaFileSystemService = GetNcaFileSystemService(out ncaFsService);
		if (ncaFileSystemService.IsFailure())
		{
			return ncaFileSystemService.Miss();
		}
		return ncaFsService.RegisterUpdatePartition().Ret();
	}

	public Result OpenRegisteredUpdatePartition(ref SharedRef<LibHac.FsSrv.Sf.IFileSystem> outFileSystem)
	{
		NcaFileSystemService ncaFsService;
		Result ncaFileSystemService = GetNcaFileSystemService(out ncaFsService);
		if (ncaFileSystemService.IsFailure())
		{
			return ncaFileSystemService.Miss();
		}
		return ncaFsService.OpenRegisteredUpdatePartition(ref outFileSystem).Ret();
	}

	public Result GetAndClearMemoryReportInfo(out MemoryReportInfo reportInfo)
	{
		return GetStatusReportService().GetAndClearMemoryReportInfo(out reportInfo).Ret();
	}

	public Result GetFsStackUsage(out uint stackUsage, FsStackUsageThreadType threadType)
	{
		return GetStatusReportService().GetFsStackUsage(out stackUsage, threadType).Ret();
	}

	public Result OverrideSaveDataTransferTokenSignVerificationKey(InBuffer key)
	{
		SaveDataFileSystemService saveFsService;
		Result saveDataFileSystemService = GetSaveDataFileSystemService(out saveFsService);
		if (saveDataFileSystemService.IsFailure())
		{
			return saveDataFileSystemService.Miss();
		}
		return saveFsService.OverrideSaveDataTransferTokenSignVerificationKey(key).Ret();
	}

	public Result SetSdCardAccessibility(bool isAccessible)
	{
		SaveDataFileSystemService saveFsService;
		Result saveDataFileSystemService = GetSaveDataFileSystemService(out saveFsService);
		if (saveDataFileSystemService.IsFailure())
		{
			return saveDataFileSystemService.Miss();
		}
		return saveFsService.SetSdCardAccessibility(isAccessible).Ret();
	}

	public Result IsSdCardAccessible(out bool isAccessible)
	{
		UnsafeHelpers.SkipParamInit<bool>(out isAccessible);
		SaveDataFileSystemService saveFsService;
		Result saveDataFileSystemService = GetSaveDataFileSystemService(out saveFsService);
		if (saveDataFileSystemService.IsFailure())
		{
			return saveDataFileSystemService.Miss();
		}
		return saveFsService.IsSdCardAccessible(out isAccessible).Ret();
	}

	public Result OpenAccessFailureDetectionEventNotifier(ref SharedRef<IEventNotifier> outEventNotifier, ulong processId, bool notifyOnDeepRetry)
	{
		return GetAccessFailureManagementService().OpenAccessFailureDetectionEventNotifier(ref outEventNotifier, processId, notifyOnDeepRetry).Ret();
	}

	public Result GetAccessFailureDetectionEvent(out NativeHandle eventHandle)
	{
		return GetAccessFailureManagementService().GetAccessFailureDetectionEvent(out eventHandle).Ret();
	}

	public Result IsAccessFailureDetected(out bool isDetected, ulong processId)
	{
		return GetAccessFailureManagementService().IsAccessFailureDetected(out isDetected, processId).Ret();
	}

	public Result ResolveAccessFailure(ulong processId)
	{
		return GetAccessFailureManagementService().ResolveAccessFailure(processId).Ret();
	}

	public Result AbandonAccessFailure(ulong processId)
	{
		return GetAccessFailureManagementService().AbandonAccessFailure(processId).Ret();
	}

	public Result OpenMultiCommitManager(ref SharedRef<IMultiCommitManager> outCommitManager)
	{
		SaveDataFileSystemService saveFsService;
		Result saveDataFileSystemService = GetSaveDataFileSystemService(out saveFsService);
		if (saveDataFileSystemService.IsFailure())
		{
			return saveDataFileSystemService.Miss();
		}
		return saveFsService.OpenMultiCommitManager(ref outCommitManager).Ret();
	}

	public Result OpenBisWiper(ref SharedRef<IWiper> outBisWiper, NativeHandle transferMemoryHandle, ulong transferMemorySize)
	{
		return GetBaseFileSystemService().OpenBisWiper(ref outBisWiper, transferMemoryHandle, transferMemorySize).Ret();
	}

	public Result RegisterDebugConfiguration(uint key, long value)
	{
		return GetDebugConfigurationService().Register(key, value).Ret();
	}

	public Result UnregisterDebugConfiguration(uint key)
	{
		return GetDebugConfigurationService().Unregister(key).Ret();
	}

	public Result NotifyErrorContextServiceReady(bool isReady)
	{
		ProgramInfo programInfo;
		Result programInfo2 = GetProgramInfo(out programInfo);
		if (programInfo2.IsFailure())
		{
			return programInfo2.Miss();
		}
		if (!programInfo.AccessControl.CanCall(OperationType.NotifyErrorContextServiceReady))
		{
			return ResultFs.PermissionDenied.Log();
		}
		_fsServer.Hos.Fs.Impl.SetErrorContextEnabled(isReady);
		return Result.Success;
	}

	Result IFileSystemProxy.OpenFileSystemWithIdObsolete(ref SharedRef<LibHac.FsSrv.Sf.IFileSystem> outFileSystem, [In][RequiresLocation] ref FspPath path, ulong programId, FileSystemProxyType fsType)
	{
		return OpenFileSystemWithIdObsolete(ref outFileSystem, ref path, programId, fsType);
	}

	Result IFileSystemProxy.OpenFileSystemWithId(ref SharedRef<LibHac.FsSrv.Sf.IFileSystem> outFileSystem, [In][RequiresLocation] ref FspPath path, ContentAttributes attributes, ulong programId, FileSystemProxyType fsType)
	{
		return OpenFileSystemWithId(ref outFileSystem, ref path, attributes, programId, fsType);
	}

	Result IFileSystemProxy.OpenBisFileSystem(ref SharedRef<LibHac.FsSrv.Sf.IFileSystem> outFileSystem, [In][RequiresLocation] ref FspPath rootPath, BisPartitionId partitionId)
	{
		return OpenBisFileSystem(ref outFileSystem, ref rootPath, partitionId);
	}

	Result IFileSystemProxy.OpenHostFileSystem(ref SharedRef<LibHac.FsSrv.Sf.IFileSystem> outFileSystem, [In][RequiresLocation] ref FspPath path)
	{
		return OpenHostFileSystem(ref outFileSystem, ref path);
	}

	Result IFileSystemProxy.CreateSaveDataFileSystem(in SaveDataAttribute attribute, in SaveDataCreationInfo creationInfo, in SaveDataMetaInfo metaInfo)
	{
		return CreateSaveDataFileSystem(in attribute, in creationInfo, in metaInfo);
	}

	Result IFileSystemProxy.CreateSaveDataFileSystemBySystemSaveDataId(in SaveDataAttribute attribute, in SaveDataCreationInfo creationInfo)
	{
		return CreateSaveDataFileSystemBySystemSaveDataId(in attribute, in creationInfo);
	}

	Result IFileSystemProxy.DeleteSaveDataFileSystemBySaveDataAttribute(SaveDataSpaceId spaceId, in SaveDataAttribute attribute)
	{
		return DeleteSaveDataFileSystemBySaveDataAttribute(spaceId, in attribute);
	}

	Result IFileSystemProxy.CreateSaveDataFileSystemWithHashSalt(in SaveDataAttribute attribute, in SaveDataCreationInfo creationInfo, in SaveDataMetaInfo metaInfo, in HashSalt hashSalt)
	{
		return CreateSaveDataFileSystemWithHashSalt(in attribute, in creationInfo, in metaInfo, in hashSalt);
	}

	Result IFileSystemProxy.OpenHostFileSystemWithOption(ref SharedRef<LibHac.FsSrv.Sf.IFileSystem> outFileSystem, [In][RequiresLocation] ref FspPath path, MountHostOption option)
	{
		return OpenHostFileSystemWithOption(ref outFileSystem, ref path, option);
	}

	Result IFileSystemProxy.CreateSaveDataFileSystemWithCreationInfo2(in SaveDataCreationInfo2 creationInfo)
	{
		return CreateSaveDataFileSystemWithCreationInfo2(in creationInfo);
	}

	Result IFileSystemProxy.OpenSaveDataFileSystem(ref SharedRef<LibHac.FsSrv.Sf.IFileSystem> outFileSystem, SaveDataSpaceId spaceId, in SaveDataAttribute attribute)
	{
		return OpenSaveDataFileSystem(ref outFileSystem, spaceId, in attribute);
	}

	Result IFileSystemProxy.OpenSaveDataFileSystemBySystemSaveDataId(ref SharedRef<LibHac.FsSrv.Sf.IFileSystem> outFileSystem, SaveDataSpaceId spaceId, in SaveDataAttribute attribute)
	{
		return OpenSaveDataFileSystemBySystemSaveDataId(ref outFileSystem, spaceId, in attribute);
	}

	Result IFileSystemProxy.OpenReadOnlySaveDataFileSystem(ref SharedRef<LibHac.FsSrv.Sf.IFileSystem> outFileSystem, SaveDataSpaceId spaceId, in SaveDataAttribute attribute)
	{
		return OpenReadOnlySaveDataFileSystem(ref outFileSystem, spaceId, in attribute);
	}

	Result IFileSystemProxy.FindSaveDataWithFilter(out long count, OutBuffer saveDataInfoBuffer, SaveDataSpaceId spaceId, in SaveDataFilter filter)
	{
		return FindSaveDataWithFilter(out count, saveDataInfoBuffer, spaceId, in filter);
	}

	Result IFileSystemProxy.OpenSaveDataInfoReaderWithFilter(ref SharedRef<ISaveDataInfoReader> outInfoReader, SaveDataSpaceId spaceId, in SaveDataFilter filter)
	{
		return OpenSaveDataInfoReaderWithFilter(ref outInfoReader, spaceId, in filter);
	}

	Result IFileSystemProxy.ReadSaveDataFileSystemExtraDataBySaveDataAttribute(OutBuffer extraDataBuffer, SaveDataSpaceId spaceId, in SaveDataAttribute attribute)
	{
		return ReadSaveDataFileSystemExtraDataBySaveDataAttribute(extraDataBuffer, spaceId, in attribute);
	}

	Result IFileSystemProxy.WriteSaveDataFileSystemExtraDataWithMaskBySaveDataAttribute(in SaveDataAttribute attribute, SaveDataSpaceId spaceId, InBuffer extraDataBuffer, InBuffer maskBuffer)
	{
		return WriteSaveDataFileSystemExtraDataWithMaskBySaveDataAttribute(in attribute, spaceId, extraDataBuffer, maskBuffer);
	}

	Result IFileSystemProxy.ReadSaveDataFileSystemExtraDataWithMaskBySaveDataAttribute(OutBuffer extraDataBuffer, SaveDataSpaceId spaceId, in SaveDataAttribute attribute, InBuffer maskBuffer)
	{
		return ReadSaveDataFileSystemExtraDataWithMaskBySaveDataAttribute(extraDataBuffer, spaceId, in attribute, maskBuffer);
	}

	Result IFileSystemProxy.OpenSaveDataMetaFile(ref SharedRef<LibHac.FsSrv.Sf.IFile> outFile, SaveDataSpaceId spaceId, in SaveDataAttribute attribute, SaveDataMetaType type)
	{
		return OpenSaveDataMetaFile(ref outFile, spaceId, in attribute, type);
	}

	Result IFileSystemProxy.OpenDataStorageByPath(ref SharedRef<LibHac.FsSrv.Sf.IStorage> outStorage, [In][RequiresLocation] ref FspPath path, ContentAttributes attributes, FileSystemProxyType fsType)
	{
		return OpenDataStorageByPath(ref outStorage, ref path, attributes, fsType);
	}

	Result IFileSystemProxy.RegisterExternalKey(in RightsId rightsId, in AccessKey externalKey)
	{
		return RegisterExternalKey(in rightsId, in externalKey);
	}

	Result IFileSystemProxy.GetRightsIdAndKeyGenerationByPath(out RightsId rightsId, out byte keyGeneration, [In][RequiresLocation] ref FspPath path, ContentAttributes attributes)
	{
		return GetRightsIdAndKeyGenerationByPath(out rightsId, out keyGeneration, ref path, attributes);
	}

	Result IFileSystemProxy.UnregisterExternalKey(in RightsId rightsId)
	{
		return UnregisterExternalKey(in rightsId);
	}

	Result IFileSystemProxy.GetProgramId(out ProgramId outProgramId, [In][RequiresLocation] ref FspPath path, ContentAttributes attributes)
	{
		return GetProgramId(out outProgramId, ref path, attributes);
	}

	Result IFileSystemProxy.SetSdCardEncryptionSeed(in EncryptionSeed seed)
	{
		return SetSdCardEncryptionSeed(in seed);
	}

	Result IFileSystemProxy.SetSaveDataRootPath([In][RequiresLocation] ref FspPath path)
	{
		return SetSaveDataRootPath(ref path);
	}

	Result IFileSystemProxy.OutputApplicationInfoAccessLog(in ApplicationInfo applicationInfo)
	{
		return OutputApplicationInfoAccessLog(in applicationInfo);
	}

	Result IFileSystemProxyForLoader.OpenCodeFileSystem(ref SharedRef<LibHac.FsSrv.Sf.IFileSystem> outFileSystem, OutBuffer outVerificationData, [In][RequiresLocation] ref FspPath path, ContentAttributes attributes, ProgramId programId)
	{
		return OpenCodeFileSystem(ref outFileSystem, outVerificationData, ref path, attributes, programId);
	}
}
