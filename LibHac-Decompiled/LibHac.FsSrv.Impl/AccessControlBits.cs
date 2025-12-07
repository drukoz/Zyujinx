using System;
using System.Runtime.CompilerServices;

namespace LibHac.FsSrv.Impl;

public readonly struct AccessControlBits
{
	[Flags]
	public enum Bits : ulong
	{
		None = 0uL,
		ApplicationInfo = 1uL,
		BootModeControl = 2uL,
		Calibration = 4uL,
		SystemSaveData = 8uL,
		GameCard = 0x10uL,
		SaveDataBackUp = 0x20uL,
		SaveDataManagement = 0x40uL,
		BisAllRaw = 0x80uL,
		GameCardRaw = 0x100uL,
		GameCardPrivate = 0x200uL,
		SetTime = 0x400uL,
		ContentManager = 0x800uL,
		ImageManager = 0x1000uL,
		CreateSaveData = 0x2000uL,
		SystemSaveDataManagement = 0x4000uL,
		BisFileSystem = 0x8000uL,
		SystemUpdate = 0x10000uL,
		SaveDataMeta = 0x20000uL,
		DeviceSaveData = 0x40000uL,
		SettingsControl = 0x80000uL,
		SystemData = 0x100000uL,
		SdCard = 0x200000uL,
		Host = 0x400000uL,
		FillBis = 0x800000uL,
		CorruptSaveData = 0x1000000uL,
		SaveDataForDebug = 0x2000000uL,
		FormatSdCard = 0x4000000uL,
		GetRightsId = 0x8000000uL,
		RegisterExternalKey = 0x10000000uL,
		RegisterUpdatePartition = 0x20000000uL,
		SaveDataTransfer = 0x40000000uL,
		DeviceDetection = 0x80000000uL,
		AccessFailureResolution = 0x100000000uL,
		SaveDataTransferVersion2 = 0x200000000uL,
		RegisterProgramIndexMapInfo = 0x400000000uL,
		CreateOwnSaveData = 0x800000000uL,
		MoveCacheStorage = 0x1000000000uL,
		DeviceTreeBlob = 0x2000000000uL,
		NotifyErrorContextServiceReady = 0x4000000000uL,
		Debug = 0x4000000000000000uL,
		FullPermission = 9223372036854775808uL
	}

	public readonly ulong Value;

	public AccessControlBits(ulong value)
	{
		Value = value;
	}

	[MethodImpl(256)]
	private bool Has(Bits bits)
	{
		return (Value & (0x8000000000000000uL | (ulong)bits)) != 0;
	}

	public bool CanAbandonAccessFailure()
	{
		return Has(Bits.AccessFailureResolution);
	}

	public bool CanChallengeCardExistence()
	{
		return Has(Bits.GameCard);
	}

	public bool CanControlMmcPatrol()
	{
		return Has(Bits.None);
	}

	public bool CanCorruptSaveData()
	{
		return Has(Bits.CorruptSaveData | Bits.Debug);
	}

	public bool CanCorruptSystemSaveData()
	{
		return Has(Bits.SaveDataBackUp | Bits.SaveDataManagement | Bits.CorruptSaveData);
	}

	public bool CanCreateOthersSystemSaveData()
	{
		return Has(Bits.SaveDataBackUp);
	}

	public bool CanCreateOwnSaveData()
	{
		return Has(Bits.CreateOwnSaveData);
	}

	public bool CanCreateSaveData()
	{
		return Has(Bits.SaveDataBackUp | Bits.CreateSaveData);
	}

	public bool CanCreateSaveDataWithHashSalt()
	{
		return Has(Bits.None);
	}

	public bool CanCreateSystemSaveData()
	{
		return Has(Bits.SystemSaveData | Bits.SaveDataBackUp);
	}

	public bool CanDebugSaveData()
	{
		return Has(Bits.SaveDataForDebug | Bits.Debug);
	}

	public bool CanDeleteOwnSaveData()
	{
		return Has(Bits.CreateOwnSaveData);
	}

	public bool CanDeleteSaveData()
	{
		return Has(Bits.SaveDataBackUp | Bits.SaveDataManagement);
	}

	public bool CanDeleteSystemSaveData()
	{
		return Has(Bits.SystemSaveData | Bits.SaveDataBackUp | Bits.SystemSaveDataManagement);
	}

	public bool CanEraseMmc()
	{
		return Has(Bits.BisAllRaw);
	}

	public bool CanExtendOthersSystemSaveData()
	{
		return Has(Bits.SaveDataBackUp);
	}

	public bool CanExtendOwnSaveData()
	{
		return Has(Bits.CreateOwnSaveData);
	}

	public bool CanExtendSaveData()
	{
		return Has(Bits.SaveDataBackUp | Bits.CreateSaveData);
	}

	public bool CanExtendSystemSaveData()
	{
		return Has(Bits.SystemSaveData | Bits.SaveDataBackUp);
	}

	public bool CanFillBis()
	{
		return Has(Bits.FillBis | Bits.Debug);
	}

	public bool CanFinalizeGameCardDriver()
	{
		return Has(Bits.GameCardPrivate);
	}

	public bool CanFindOwnSaveDataWithFilter()
	{
		return Has(Bits.CreateOwnSaveData);
	}

	public bool CanFormatSdCard()
	{
		return Has(Bits.FormatSdCard);
	}

	public bool CanGetAccessFailureDetectionEvent()
	{
		return Has(Bits.AccessFailureResolution);
	}

	public bool CanGetGameCardAsicInfo()
	{
		return Has(Bits.GameCardPrivate);
	}

	public bool CanGetGameCardDeviceCertificate()
	{
		return Has(Bits.GameCard);
	}

	public bool CanGetGameCardIdSet()
	{
		return Has(Bits.GameCard);
	}

	public bool CanGetProgramId()
	{
		return Has(Bits.GetRightsId);
	}

	public bool CanGetRightsId()
	{
		return Has(Bits.GetRightsId);
	}

	public bool CanGetSaveDataCommitId()
	{
		return Has(Bits.SaveDataBackUp | Bits.SaveDataTransferVersion2);
	}

	public bool CanInvalidateBisCache()
	{
		return Has(Bits.BisAllRaw);
	}

	public bool CanIsAccessFailureDetected()
	{
		return Has(Bits.AccessFailureResolution);
	}

	public bool CanListAccessibleSaveDataOwnerId()
	{
		return Has(Bits.CreateSaveData | Bits.SaveDataTransfer | Bits.SaveDataTransferVersion2);
	}

	public bool CanMountAllBaseFileSystemRead()
	{
		return Has(Bits.None);
	}

	public bool CanMountAllBaseFileSystemWrite()
	{
		return Has(Bits.None);
	}

	public bool CanMountApplicationPackageRead()
	{
		return Has(Bits.ApplicationInfo | Bits.ContentManager);
	}

	public bool CanMountBisCalibrationFileRead()
	{
		return Has(Bits.Calibration | Bits.BisAllRaw);
	}

	public bool CanMountBisCalibrationFileWrite()
	{
		return Has(Bits.Calibration | Bits.BisAllRaw);
	}

	public bool CanMountBisSafeModeRead()
	{
		return Has(Bits.BisAllRaw);
	}

	public bool CanMountBisSafeModeWrite()
	{
		return Has(Bits.BisAllRaw);
	}

	public bool CanMountBisSystemProperEncryptionRead()
	{
		return Has(Bits.BisAllRaw);
	}

	public bool CanMountBisSystemProperEncryptionWrite()
	{
		return Has(Bits.BisAllRaw);
	}

	public bool CanMountBisSystemProperPartitionRead()
	{
		return Has(Bits.BisAllRaw | Bits.BisFileSystem);
	}

	public bool CanMountBisSystemProperPartitionWrite()
	{
		return Has(Bits.BisAllRaw | Bits.BisFileSystem);
	}

	public bool CanMountBisSystemRead()
	{
		return Has(Bits.BisAllRaw | Bits.BisFileSystem);
	}

	public bool CanMountBisSystemWrite()
	{
		return Has(Bits.BisAllRaw | Bits.BisFileSystem);
	}

	public bool CanMountBisUserRead()
	{
		return Has(Bits.BisAllRaw | Bits.BisFileSystem);
	}

	public bool CanMountBisUserWrite()
	{
		return Has(Bits.BisAllRaw | Bits.BisFileSystem);
	}

	public bool CanMountCloudBackupWorkStorageRead()
	{
		return Has(Bits.SaveDataTransferVersion2);
	}

	public bool CanMountCloudBackupWorkStorageWrite()
	{
		return Has(Bits.SaveDataTransferVersion2);
	}

	public bool CanMountContentControlRead()
	{
		return Has(Bits.ApplicationInfo | Bits.ContentManager);
	}

	public bool CanMountContentDataRead()
	{
		return Has(Bits.ApplicationInfo | Bits.ContentManager);
	}

	public bool CanMountContentManualRead()
	{
		return Has(Bits.ApplicationInfo | Bits.ContentManager);
	}

	public bool CanMountContentMetaRead()
	{
		return Has(Bits.ApplicationInfo | Bits.ContentManager);
	}

	public bool CanMountContentStorageRead()
	{
		return Has(Bits.ContentManager);
	}

	public bool CanMountContentStorageWrite()
	{
		return Has(Bits.ContentManager);
	}

	public bool CanMountCustomStorage0Read()
	{
		return Has(Bits.None);
	}

	public bool CanMountCustomStorage0Write()
	{
		return Has(Bits.None);
	}

	public bool CanMountDeviceSaveDataRead()
	{
		return Has(Bits.SaveDataBackUp | Bits.DeviceSaveData);
	}

	public bool CanMountDeviceSaveDataWrite()
	{
		return Has(Bits.SaveDataBackUp | Bits.DeviceSaveData);
	}

	public bool CanMountGameCardRead()
	{
		return Has(Bits.GameCard);
	}

	public bool CanMountHostRead()
	{
		return Has(Bits.Host | Bits.Debug);
	}

	public bool CanMountHostWrite()
	{
		return Has(Bits.Host | Bits.Debug);
	}

	public bool CanMountImageAndVideoStorageRead()
	{
		return Has(Bits.ImageManager);
	}

	public bool CanMountImageAndVideoStorageWrite()
	{
		return Has(Bits.ImageManager);
	}

	public bool CanMountLogoRead()
	{
		return Has(Bits.ApplicationInfo | Bits.ContentManager);
	}

	public bool CanMountOthersSaveDataRead()
	{
		return Has(Bits.SaveDataBackUp);
	}

	public bool CanMountOthersSaveDataWrite()
	{
		return Has(Bits.SaveDataBackUp);
	}

	public bool CanMountOthersSystemSaveDataRead()
	{
		return Has(Bits.SaveDataBackUp);
	}

	public bool CanMountOthersSystemSaveDataWrite()
	{
		return Has(Bits.SaveDataBackUp);
	}

	public bool CanMountRegisteredUpdatePartitionRead()
	{
		return Has(Bits.SystemUpdate);
	}

	public bool CanMountSaveDataStorageRead()
	{
		return Has(Bits.None);
	}

	public bool CanMountSaveDataStorageWrite()
	{
		return Has(Bits.None);
	}

	public bool CanMountSdCardRead()
	{
		return Has(Bits.SdCard | Bits.Debug);
	}

	public bool CanMountSdCardWrite()
	{
		return Has(Bits.SdCard | Bits.Debug);
	}

	public bool CanMountSystemDataPrivateRead()
	{
		return Has(Bits.SystemSaveData | Bits.SystemData);
	}

	public bool CanMountSystemSaveDataRead()
	{
		return Has(Bits.SystemSaveData | Bits.SaveDataBackUp);
	}

	public bool CanMountSystemSaveDataWrite()
	{
		return Has(Bits.SystemSaveData | Bits.SaveDataBackUp);
	}

	public bool CanMountTemporaryDirectoryRead()
	{
		return Has(Bits.Debug);
	}

	public bool CanMountTemporaryDirectoryWrite()
	{
		return Has(Bits.Debug);
	}

	public bool CanNotifyErrorContextServiceReady()
	{
		return Has(Bits.NotifyErrorContextServiceReady);
	}

	public bool CanNotifySystemDataUpdateEvent()
	{
		return Has(Bits.SystemUpdate);
	}

	public bool CanOpenAccessFailureDetectionEventNotifier()
	{
		return Has(Bits.AccessFailureResolution);
	}

	public bool CanOpenBisPartitionBootConfigAndPackage2Part1Read()
	{
		return Has(Bits.BisAllRaw | Bits.SystemUpdate);
	}

	public bool CanOpenBisPartitionBootConfigAndPackage2Part1Write()
	{
		return Has(Bits.BisAllRaw | Bits.SystemUpdate);
	}

	public bool CanOpenBisPartitionBootConfigAndPackage2Part2Read()
	{
		return Has(Bits.BisAllRaw | Bits.SystemUpdate);
	}

	public bool CanOpenBisPartitionBootConfigAndPackage2Part2Write()
	{
		return Has(Bits.BisAllRaw | Bits.SystemUpdate);
	}

	public bool CanOpenBisPartitionBootConfigAndPackage2Part3Read()
	{
		return Has(Bits.BisAllRaw | Bits.SystemUpdate);
	}

	public bool CanOpenBisPartitionBootConfigAndPackage2Part3Write()
	{
		return Has(Bits.BisAllRaw | Bits.SystemUpdate);
	}

	public bool CanOpenBisPartitionBootConfigAndPackage2Part4Read()
	{
		return Has(Bits.BisAllRaw | Bits.SystemUpdate);
	}

	public bool CanOpenBisPartitionBootConfigAndPackage2Part4Write()
	{
		return Has(Bits.BisAllRaw | Bits.SystemUpdate);
	}

	public bool CanOpenBisPartitionBootConfigAndPackage2Part5Read()
	{
		return Has(Bits.BisAllRaw | Bits.SystemUpdate);
	}

	public bool CanOpenBisPartitionBootConfigAndPackage2Part5Write()
	{
		return Has(Bits.BisAllRaw | Bits.SystemUpdate);
	}

	public bool CanOpenBisPartitionBootConfigAndPackage2Part6Read()
	{
		return Has(Bits.BisAllRaw | Bits.SystemUpdate);
	}

	public bool CanOpenBisPartitionBootConfigAndPackage2Part6Write()
	{
		return Has(Bits.BisAllRaw | Bits.SystemUpdate);
	}

	public bool CanOpenBisPartitionBootPartition1RootRead()
	{
		return Has(Bits.BootModeControl | Bits.BisAllRaw | Bits.SystemUpdate);
	}

	public bool CanOpenBisPartitionBootPartition1RootWrite()
	{
		return Has(Bits.BootModeControl | Bits.BisAllRaw | Bits.SystemUpdate);
	}

	public bool CanOpenBisPartitionBootPartition2RootRead()
	{
		return Has(Bits.BisAllRaw | Bits.SystemUpdate);
	}

	public bool CanOpenBisPartitionBootPartition2RootWrite()
	{
		return Has(Bits.BisAllRaw | Bits.SystemUpdate);
	}

	public bool CanOpenBisPartitionCalibrationBinaryRead()
	{
		return Has(Bits.Calibration | Bits.BisAllRaw);
	}

	public bool CanOpenBisPartitionCalibrationBinaryWrite()
	{
		return Has(Bits.Calibration | Bits.BisAllRaw);
	}

	public bool CanOpenBisPartitionCalibrationFileRead()
	{
		return Has(Bits.Calibration | Bits.BisAllRaw);
	}

	public bool CanOpenBisPartitionCalibrationFileWrite()
	{
		return Has(Bits.Calibration | Bits.BisAllRaw);
	}

	public bool CanOpenBisPartitionSafeModeRead()
	{
		return Has(Bits.BisAllRaw);
	}

	public bool CanOpenBisPartitionSafeModeWrite()
	{
		return Has(Bits.BisAllRaw);
	}

	public bool CanOpenBisPartitionSystemProperEncryptionRead()
	{
		return Has(Bits.BisAllRaw);
	}

	public bool CanOpenBisPartitionSystemProperEncryptionWrite()
	{
		return Has(Bits.BisAllRaw);
	}

	public bool CanOpenBisPartitionSystemProperPartitionRead()
	{
		return Has(Bits.BisAllRaw);
	}

	public bool CanOpenBisPartitionSystemProperPartitionWrite()
	{
		return Has(Bits.BisAllRaw);
	}

	public bool CanOpenBisPartitionSystemRead()
	{
		return Has(Bits.BisAllRaw);
	}

	public bool CanOpenBisPartitionSystemWrite()
	{
		return Has(Bits.BisAllRaw);
	}

	public bool CanOpenBisPartitionUserDataRootRead()
	{
		return Has(Bits.BisAllRaw);
	}

	public bool CanOpenBisPartitionUserDataRootWrite()
	{
		return Has(Bits.BisAllRaw);
	}

	public bool CanOpenBisPartitionUserRead()
	{
		return Has(Bits.BisAllRaw);
	}

	public bool CanOpenBisPartitionUserWrite()
	{
		return Has(Bits.BisAllRaw);
	}

	public bool CanOpenBisWiper()
	{
		return Has(Bits.ContentManager);
	}

	public bool CanOpenDataStorageByPath()
	{
		return Has(Bits.None);
	}

	public bool CanOpenGameCardDetectionEventNotifier()
	{
		return Has(Bits.GameCard | Bits.GameCardRaw | Bits.DeviceDetection);
	}

	public bool CanOpenGameCardStorageRead()
	{
		return Has(Bits.GameCardRaw);
	}

	public bool CanOpenGameCardStorageWrite()
	{
		return Has(Bits.GameCardRaw);
	}

	public bool CanOpenOwnSaveDataTransferProhibiter()
	{
		return Has(Bits.CreateOwnSaveData);
	}

	public bool CanOpenSaveDataInfoReader()
	{
		return Has(Bits.SaveDataBackUp | Bits.SaveDataManagement);
	}

	public bool CanOpenSaveDataInfoReaderForInternal()
	{
		return Has(Bits.SaveDataManagement);
	}

	public bool CanOpenSaveDataInfoReaderForSystem()
	{
		return Has(Bits.SaveDataBackUp | Bits.SystemSaveDataManagement);
	}

	public bool CanOpenSaveDataInternalStorageRead()
	{
		return Has(Bits.None);
	}

	public bool CanOpenSaveDataInternalStorageWrite()
	{
		return Has(Bits.None);
	}

	public bool CanOpenSaveDataMetaFile()
	{
		return Has(Bits.SaveDataMeta);
	}

	public bool CanOpenSaveDataMover()
	{
		return Has(Bits.MoveCacheStorage);
	}

	public bool CanOpenSaveDataTransferManager()
	{
		return Has(Bits.SaveDataTransfer);
	}

	public bool CanOpenSaveDataTransferManagerForRepair()
	{
		return Has(Bits.SaveDataBackUp);
	}

	public bool CanOpenSaveDataTransferManagerForSaveDataRepair()
	{
		return Has(Bits.SaveDataTransferVersion2);
	}

	public bool CanOpenSaveDataTransferManagerForSaveDataRepairTool()
	{
		return Has(Bits.None);
	}

	public bool CanOpenSaveDataTransferManagerVersion2()
	{
		return Has(Bits.SaveDataTransferVersion2);
	}

	public bool CanOpenSaveDataTransferProhibiter()
	{
		return Has(Bits.CreateSaveData | Bits.SaveDataTransferVersion2);
	}

	public bool CanOpenSdCardDetectionEventNotifier()
	{
		return Has(Bits.SdCard | Bits.DeviceDetection);
	}

	public bool CanOpenSdCardStorageRead()
	{
		return Has(Bits.SdCard | Bits.Debug);
	}

	public bool CanOpenSdCardStorageWrite()
	{
		return Has(Bits.SdCard | Bits.Debug);
	}

	public bool CanOpenSystemDataUpdateEventNotifier()
	{
		return Has(Bits.SystemSaveData | Bits.SystemData);
	}

	public bool CanOverrideSaveDataTransferTokenSignVerificationKey()
	{
		return Has(Bits.None);
	}

	public bool CanQuerySaveDataInternalStorageTotalSize()
	{
		return Has(Bits.SaveDataTransfer);
	}

	public bool CanReadOwnSaveDataFileSystemExtraData()
	{
		return Has(Bits.CreateOwnSaveData);
	}

	public bool CanReadSaveDataFileSystemExtraData()
	{
		return Has(Bits.SaveDataBackUp | Bits.SaveDataManagement | Bits.SystemSaveDataManagement);
	}

	public bool CanRegisterExternalKey()
	{
		return Has(Bits.RegisterExternalKey);
	}

	public bool CanRegisterProgramIndexMapInfo()
	{
		return Has(Bits.RegisterProgramIndexMapInfo);
	}

	public bool CanRegisterUpdatePartition()
	{
		return Has(Bits.RegisterUpdatePartition);
	}

	public bool CanResolveAccessFailure()
	{
		return Has(Bits.AccessFailureResolution);
	}

	public bool CanSetCurrentPosixTime()
	{
		return Has(Bits.SetTime);
	}

	public bool CanSetDebugConfiguration()
	{
		return Has(Bits.None);
	}

	public bool CanSetEncryptionSeed()
	{
		return Has(Bits.ContentManager);
	}

	public bool CanSetGlobalAccessLogMode()
	{
		return Has(Bits.SettingsControl);
	}

	public bool CanSetSdCardAccessibility()
	{
		return Has(Bits.SdCard);
	}

	public bool CanSetSpeedEmulationMode()
	{
		return Has(Bits.SettingsControl);
	}

	public bool CanSimulateDevice()
	{
		return Has(Bits.Debug);
	}

	public bool CanVerifySaveData()
	{
		return Has(Bits.SaveDataBackUp | Bits.SaveDataManagement);
	}

	public bool CanWriteSaveDataFileSystemExtraDataAll()
	{
		return Has(Bits.None);
	}

	public bool CanWriteSaveDataFileSystemExtraDataCommitId()
	{
		return Has(Bits.SaveDataBackUp);
	}

	public bool CanWriteSaveDataFileSystemExtraDataFlags()
	{
		return Has(Bits.SaveDataBackUp | Bits.SystemSaveDataManagement | Bits.SaveDataTransferVersion2);
	}

	public bool CanWriteSaveDataFileSystemExtraDataTimeStamp()
	{
		return Has(Bits.SaveDataBackUp);
	}
}
