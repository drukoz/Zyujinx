using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Diag;
using LibHac.Ncm;
using LibHac.Util;

namespace LibHac.FsSrv.Impl;

/// <summary>
/// Controls access to FS resources for a single process.
/// </summary>
/// <remarks><para>Each process has its own FS permissions. Every time a process tries to access various FS resources
/// or perform certain actions, this class determines if the process has the permissions to do so.</para>
/// <para>Based on nnSdk 13.4.0 (FS 13.1.0)</para></remarks>
public class AccessControl
{
	private Optional<AccessControlBits> _accessBits;

	private LinkedList<ContentOwnerInfo> _contentOwners;

	private LinkedList<SaveDataOwnerInfo> _saveDataOwners;

	private FileSystemServer _fsServer;

	private ref AccessControlGlobals Globals => ref _fsServer.Globals.AccessControl;

	public AccessControl(FileSystemServer fsServer, global::System.ReadOnlySpan<byte> accessControlData, global::System.ReadOnlySpan<byte> accessControlDescriptor)
		: this(fsServer, accessControlData, accessControlDescriptor, GetAccessBitsMask(fsServer.Globals.AccessControl.DebugFlag))
	{
	}

	public unsafe AccessControl(FileSystemServer fsServer, global::System.ReadOnlySpan<byte> accessControlData, global::System.ReadOnlySpan<byte> accessControlDescriptor, ulong accessFlagMask)
	{
		_fsServer = fsServer;
		_contentOwners = new LinkedList<ContentOwnerInfo>();
		_saveDataOwners = new LinkedList<SaveDataOwnerInfo>();
		AccessControlBits value;
		if (accessControlData.IsEmpty || accessControlDescriptor.IsEmpty)
		{
			value = new AccessControlBits(0uL);
			_accessBits = value;
			return;
		}
		Abort.DoAbortUnless(accessControlData.Length >= global::System.Runtime.CompilerServices.Unsafe.SizeOf<AccessControlDataHeader>());
		Abort.DoAbortUnless(accessControlDescriptor.Length >= global::System.Runtime.CompilerServices.Unsafe.SizeOf<AccessControlDescriptor>());
		ref readonly AccessControlDataHeader reference = ref SpanHelpers.AsReadOnlyStruct<AccessControlDataHeader>(accessControlData);
		ref readonly AccessControlDescriptor reference2 = ref SpanHelpers.AsReadOnlyStruct<AccessControlDescriptor>(accessControlDescriptor);
		if (reference.Version == 0 || reference.Version != reference2.Version)
		{
			value = new AccessControlBits(0uL);
			_accessBits = value;
			return;
		}
		value = new AccessControlBits(reference2.AccessFlags & accessFlagMask & reference.AccessFlags);
		_accessBits = value;
		Abort.DoAbortUnless(accessControlData.Length >= reference.ContentOwnerInfoOffset + reference.ContentOwnerInfoSize);
		Abort.DoAbortUnless(accessControlDescriptor.Length >= global::System.Runtime.CompilerServices.Unsafe.SizeOf<AccessControlDescriptor>() + reference2.ContentOwnerIdCount * 8);
		if (reference.ContentOwnerInfoSize > 0)
		{
			int num = BinaryPrimitives.ReadInt32LittleEndian(accessControlData.Slice(reference.ContentOwnerInfoOffset));
			global::System.ReadOnlySpan<ulong> readOnlySpan = MemoryMarshal.Cast<byte, ulong>(accessControlDescriptor.Slice(global::System.Runtime.CompilerServices.Unsafe.SizeOf<AccessControlDescriptor>(), reference2.ContentOwnerIdCount * 8));
			global::System.ReadOnlySpan<ulong> readOnlySpan2 = MemoryMarshal.Cast<byte, ulong>(accessControlData.Slice(reference.ContentOwnerInfoOffset + 4, num * 8));
			Abort.DoAbortUnless(reference.ContentOwnerInfoSize == 4 + num * 8);
			global::System.ReadOnlySpan<ulong> readOnlySpan3 = readOnlySpan2;
			for (int i = 0; i < readOnlySpan3.Length; i++)
			{
				ulong num2 = *(ulong*)readOnlySpan3[i];
				if ((readOnlySpan.Length <= 0) ? ((reference2.ContentOwnerIdMin == 0L && reference2.ContentOwnerIdMax == 0L) || (num2 >= reference2.ContentOwnerIdMin && num2 <= reference2.ContentOwnerIdMax)) : (MemoryExtensions.IndexOf<ulong>(readOnlySpan, num2) != -1))
				{
					_contentOwners.AddFirst(new ContentOwnerInfo(num2));
				}
			}
		}
		Abort.DoAbortUnless(accessControlData.Length >= reference.SaveDataOwnerInfoOffset + reference.SaveDataOwnerInfoSize);
		Abort.DoAbortUnless(accessControlDescriptor.Length >= global::System.Runtime.CompilerServices.Unsafe.SizeOf<AccessControlDescriptor>() + reference2.ContentOwnerIdCount * 8 + reference2.SaveDataOwnerIdCount * 8);
		if (reference.SaveDataOwnerInfoSize <= 0)
		{
			return;
		}
		int num3 = BinaryPrimitives.ReadInt32LittleEndian(accessControlData.Slice(reference.SaveDataOwnerInfoOffset));
		int num4 = global::System.Runtime.CompilerServices.Unsafe.SizeOf<AccessControlDescriptor>() + reference2.ContentOwnerIdCount * 8;
		global::System.ReadOnlySpan<ulong> readOnlySpan4 = MemoryMarshal.Cast<byte, ulong>(accessControlDescriptor.Slice(num4, reference2.SaveDataOwnerIdCount * 8));
		global::System.ReadOnlySpan<Accessibility> readOnlySpan5 = MemoryMarshal.Cast<byte, Accessibility>(accessControlData.Slice(reference.SaveDataOwnerInfoOffset + 4, num3));
		int num5 = Alignment.AlignUp<int>(reference.SaveDataOwnerInfoOffset + 4 + num3, 4uL);
		global::System.ReadOnlySpan<ulong> readOnlySpan6 = MemoryMarshal.Cast<byte, ulong>(accessControlData.Slice(num5, num3 * 8));
		Abort.DoAbortUnless(reference.SaveDataOwnerInfoSize == num5 - reference.SaveDataOwnerInfoOffset + num3 * 8);
		for (int j = 0; j < readOnlySpan6.Length; j++)
		{
			Accessibility accessibility = *(Accessibility*)readOnlySpan5[j];
			ulong num6 = *(ulong*)readOnlySpan6[j];
			if ((readOnlySpan4.Length <= 0) ? ((reference2.SaveDataOwnerIdMin == 0L && reference2.SaveDataOwnerIdMax == 0L) || (num6 >= reference2.SaveDataOwnerIdMin && num6 <= reference2.SaveDataOwnerIdMax)) : (MemoryExtensions.IndexOf<ulong>(readOnlySpan4, num6) != -1))
			{
				_saveDataOwners.AddFirst(new SaveDataOwnerInfo(num6, accessibility));
			}
		}
	}

	private static ulong GetAccessBitsMask(bool isDebugMode)
	{
		if (!isDebugMode)
		{
			return 4611686018427387903uL;
		}
		return 18446744073709551615uL;
	}

	public bool HasContentOwnerId(ulong ownerId)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		Enumerator<ContentOwnerInfo> enumerator = _contentOwners.GetEnumerator();
		try
		{
			while (enumerator.MoveNext())
			{
				if (enumerator.Current.Id == ownerId)
				{
					return true;
				}
			}
		}
		finally
		{
			((global::System.IDisposable)enumerator).Dispose();
		}
		return false;
	}

	public Accessibility GetAccessibilitySaveDataOwnedBy(ulong ownerId)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		Enumerator<SaveDataOwnerInfo> enumerator = _saveDataOwners.GetEnumerator();
		try
		{
			while (enumerator.MoveNext())
			{
				SaveDataOwnerInfo current = enumerator.Current;
				if (current.Id == ownerId)
				{
					return current.Accessibility;
				}
			}
		}
		finally
		{
			((global::System.IDisposable)enumerator).Dispose();
		}
		return new Accessibility(canRead: false, canWrite: false);
	}

	public void ListSaveDataOwnedId(out int outCount, global::System.Span<LibHac.Ncm.ApplicationId> outIds, int startIndex)
	{
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		if (outIds.Length == 0)
		{
			outCount = _saveDataOwners.Count;
			return;
		}
		int num = 0;
		int num2 = 0;
		Enumerator<SaveDataOwnerInfo> enumerator = _saveDataOwners.GetEnumerator();
		try
		{
			while (enumerator.MoveNext())
			{
				SaveDataOwnerInfo current = enumerator.Current;
				if (num < startIndex)
				{
					num++;
					continue;
				}
				if (num2 == outIds.Length)
				{
					break;
				}
				outIds[num2] = new LibHac.Ncm.ApplicationId(current.Id);
				num2++;
			}
		}
		finally
		{
			((global::System.IDisposable)enumerator).Dispose();
		}
		outCount = num2;
	}

	public Accessibility GetAccessibilityFor(AccessibilityType type)
	{
		AccessControlBits value = _accessBits.Value;
		switch (type)
		{
		case AccessibilityType.MountLogo:
			return new Accessibility(value.CanMountLogoRead(), canWrite: false);
		case AccessibilityType.MountContentMeta:
			return new Accessibility(value.CanMountContentMetaRead(), canWrite: false);
		case AccessibilityType.MountContentControl:
			return new Accessibility(value.CanMountContentControlRead(), canWrite: false);
		case AccessibilityType.MountContentManual:
			return new Accessibility(value.CanMountContentManualRead(), canWrite: false);
		case AccessibilityType.MountContentData:
			return new Accessibility(value.CanMountContentDataRead(), canWrite: false);
		case AccessibilityType.MountApplicationPackage:
			return new Accessibility(value.CanMountApplicationPackageRead(), canWrite: false);
		case AccessibilityType.MountSaveDataStorage:
			return new Accessibility(value.CanMountSaveDataStorageRead(), value.CanMountSaveDataStorageWrite());
		case AccessibilityType.MountContentStorage:
			return new Accessibility(value.CanMountContentStorageRead(), value.CanMountContentStorageWrite());
		case AccessibilityType.MountImageAndVideoStorage:
			return new Accessibility(value.CanMountImageAndVideoStorageRead(), value.CanMountImageAndVideoStorageWrite());
		case AccessibilityType.MountCloudBackupWorkStorage:
			return new Accessibility(value.CanMountCloudBackupWorkStorageRead(), value.CanMountCloudBackupWorkStorageWrite());
		case AccessibilityType.MountCustomStorage:
			return new Accessibility(value.CanMountCustomStorage0Read(), value.CanMountCustomStorage0Write());
		case AccessibilityType.MountBisCalibrationFile:
			return new Accessibility(value.CanMountBisCalibrationFileRead(), value.CanMountBisCalibrationFileWrite());
		case AccessibilityType.MountBisSafeMode:
			return new Accessibility(value.CanMountBisSafeModeRead(), value.CanMountBisSafeModeWrite());
		case AccessibilityType.MountBisUser:
			return new Accessibility(value.CanMountBisUserRead(), value.CanMountBisUserWrite());
		case AccessibilityType.MountBisSystem:
			return new Accessibility(value.CanMountBisSystemRead(), value.CanMountBisSystemWrite());
		case AccessibilityType.MountBisSystemProperEncryption:
			return new Accessibility(value.CanMountBisSystemProperEncryptionRead(), value.CanMountBisSystemProperEncryptionWrite());
		case AccessibilityType.MountBisSystemProperPartition:
			return new Accessibility(value.CanMountBisSystemProperPartitionRead(), value.CanMountBisSystemProperPartitionWrite());
		case AccessibilityType.MountSdCard:
			return new Accessibility(value.CanMountSdCardRead(), value.CanMountSdCardWrite());
		case AccessibilityType.MountGameCard:
			return new Accessibility(value.CanMountGameCardRead(), canWrite: false);
		case AccessibilityType.MountDeviceSaveData:
			return new Accessibility(value.CanMountDeviceSaveDataRead(), value.CanMountDeviceSaveDataWrite());
		case AccessibilityType.MountSystemSaveData:
			return new Accessibility(value.CanMountSystemSaveDataRead(), value.CanMountSystemSaveDataWrite());
		case AccessibilityType.MountOthersSaveData:
			return new Accessibility(value.CanMountOthersSaveDataRead(), value.CanMountOthersSaveDataWrite());
		case AccessibilityType.MountOthersSystemSaveData:
			return new Accessibility(value.CanMountOthersSystemSaveDataRead(), value.CanMountOthersSystemSaveDataWrite());
		case AccessibilityType.OpenBisPartitionBootPartition1Root:
			return new Accessibility(value.CanOpenBisPartitionBootPartition1RootRead(), value.CanOpenBisPartitionBootPartition1RootWrite());
		case AccessibilityType.OpenBisPartitionBootPartition2Root:
			return new Accessibility(value.CanOpenBisPartitionBootPartition2RootRead(), value.CanOpenBisPartitionBootPartition2RootWrite());
		case AccessibilityType.OpenBisPartitionUserDataRoot:
			return new Accessibility(value.CanOpenBisPartitionUserDataRootRead(), value.CanOpenBisPartitionUserDataRootWrite());
		case AccessibilityType.OpenBisPartitionBootConfigAndPackage2Part1:
			return new Accessibility(value.CanOpenBisPartitionBootConfigAndPackage2Part1Read(), value.CanOpenBisPartitionBootConfigAndPackage2Part1Write());
		case AccessibilityType.OpenBisPartitionBootConfigAndPackage2Part2:
			return new Accessibility(value.CanOpenBisPartitionBootConfigAndPackage2Part2Read(), value.CanOpenBisPartitionBootConfigAndPackage2Part2Write());
		case AccessibilityType.OpenBisPartitionBootConfigAndPackage2Part3:
			return new Accessibility(value.CanOpenBisPartitionBootConfigAndPackage2Part3Read(), value.CanOpenBisPartitionBootConfigAndPackage2Part3Write());
		case AccessibilityType.OpenBisPartitionBootConfigAndPackage2Part4:
			return new Accessibility(value.CanOpenBisPartitionBootConfigAndPackage2Part4Read(), value.CanOpenBisPartitionBootConfigAndPackage2Part4Write());
		case AccessibilityType.OpenBisPartitionBootConfigAndPackage2Part5:
			return new Accessibility(value.CanOpenBisPartitionBootConfigAndPackage2Part5Read(), value.CanOpenBisPartitionBootConfigAndPackage2Part5Write());
		case AccessibilityType.OpenBisPartitionBootConfigAndPackage2Part6:
			return new Accessibility(value.CanOpenBisPartitionBootConfigAndPackage2Part6Read(), value.CanOpenBisPartitionBootConfigAndPackage2Part6Write());
		case AccessibilityType.OpenBisPartitionCalibrationBinary:
			return new Accessibility(value.CanOpenBisPartitionCalibrationBinaryRead(), value.CanOpenBisPartitionCalibrationBinaryWrite());
		case AccessibilityType.OpenBisPartitionCalibrationFile:
			return new Accessibility(value.CanOpenBisPartitionCalibrationFileRead(), value.CanOpenBisPartitionCalibrationFileWrite());
		case AccessibilityType.OpenBisPartitionSafeMode:
			return new Accessibility(value.CanOpenBisPartitionSafeModeRead(), value.CanOpenBisPartitionSafeModeWrite());
		case AccessibilityType.OpenBisPartitionUser:
			return new Accessibility(value.CanOpenBisPartitionUserRead(), value.CanOpenBisPartitionUserWrite());
		case AccessibilityType.OpenBisPartitionSystem:
			return new Accessibility(value.CanOpenBisPartitionSystemRead(), value.CanOpenBisPartitionSystemWrite());
		case AccessibilityType.OpenBisPartitionSystemProperEncryption:
			return new Accessibility(value.CanOpenBisPartitionSystemProperEncryptionRead(), value.CanOpenBisPartitionSystemProperEncryptionWrite());
		case AccessibilityType.OpenBisPartitionSystemProperPartition:
			return new Accessibility(value.CanOpenBisPartitionSystemProperPartitionRead(), value.CanOpenBisPartitionSystemProperPartitionWrite());
		case AccessibilityType.OpenSdCardStorage:
			return new Accessibility(value.CanOpenSdCardStorageRead(), value.CanOpenSdCardStorageWrite());
		case AccessibilityType.OpenGameCardStorage:
			return new Accessibility(value.CanOpenGameCardStorageRead(), value.CanOpenGameCardStorageWrite());
		case AccessibilityType.MountSystemDataPrivate:
			return new Accessibility(value.CanMountSystemDataPrivateRead(), canWrite: false);
		case AccessibilityType.MountHost:
			return new Accessibility(value.CanMountHostRead(), value.CanMountHostWrite());
		case AccessibilityType.MountRegisteredUpdatePartition:
			return new Accessibility(value.CanMountRegisteredUpdatePartitionRead() && Globals.DebugFlag, canWrite: false);
		case AccessibilityType.MountSaveDataInternalStorage:
			return new Accessibility(value.CanOpenSaveDataInternalStorageRead(), value.CanOpenSaveDataInternalStorageWrite());
		case AccessibilityType.MountTemporaryDirectory:
			return new Accessibility(value.CanMountTemporaryDirectoryRead(), value.CanMountTemporaryDirectoryWrite());
		case AccessibilityType.MountAllBaseFileSystem:
			return new Accessibility(value.CanMountAllBaseFileSystemRead(), value.CanMountAllBaseFileSystemWrite());
		case AccessibilityType.NotMount:
			return new Accessibility(canRead: false, canWrite: false);
		default:
			Abort.UnexpectedDefault("GetAccessibilityFor");
			return default(Accessibility);
		}
	}

	public bool CanCall(OperationType operation)
	{
		AccessControlBits value = _accessBits.Value;
		switch (operation)
		{
		case OperationType.InvalidateBisCache:
			return value.CanInvalidateBisCache();
		case OperationType.EraseMmc:
			return value.CanEraseMmc();
		case OperationType.GetGameCardDeviceCertificate:
			return value.CanGetGameCardDeviceCertificate();
		case OperationType.GetGameCardIdSet:
			return value.CanGetGameCardIdSet();
		case OperationType.FinalizeGameCardDriver:
			return value.CanFinalizeGameCardDriver();
		case OperationType.GetGameCardAsicInfo:
			return value.CanGetGameCardAsicInfo();
		case OperationType.CreateSaveData:
			return value.CanCreateSaveData();
		case OperationType.DeleteSaveData:
			return value.CanDeleteSaveData();
		case OperationType.CreateSystemSaveData:
			return value.CanCreateSystemSaveData();
		case OperationType.CreateOthersSystemSaveData:
			return value.CanCreateOthersSystemSaveData();
		case OperationType.DeleteSystemSaveData:
			return value.CanDeleteSystemSaveData();
		case OperationType.OpenSaveDataInfoReader:
			return value.CanOpenSaveDataInfoReader();
		case OperationType.OpenSaveDataInfoReaderForSystem:
			return value.CanOpenSaveDataInfoReaderForSystem();
		case OperationType.OpenSaveDataInfoReaderForInternal:
			return value.CanOpenSaveDataInfoReaderForInternal();
		case OperationType.OpenSaveDataMetaFile:
			return value.CanOpenSaveDataMetaFile();
		case OperationType.SetCurrentPosixTime:
			return value.CanSetCurrentPosixTime();
		case OperationType.ReadSaveDataFileSystemExtraData:
			return value.CanReadSaveDataFileSystemExtraData();
		case OperationType.SetGlobalAccessLogMode:
			return value.CanSetGlobalAccessLogMode();
		case OperationType.SetSpeedEmulationMode:
			return value.CanSetSpeedEmulationMode();
		case OperationType.FillBis:
			return value.CanFillBis();
		case OperationType.CorruptSaveData:
			return value.CanCorruptSaveData();
		case OperationType.CorruptSystemSaveData:
			return value.CanCorruptSystemSaveData();
		case OperationType.VerifySaveData:
			return value.CanVerifySaveData();
		case OperationType.DebugSaveData:
			return value.CanDebugSaveData();
		case OperationType.FormatSdCard:
			return value.CanFormatSdCard();
		case OperationType.GetRightsId:
			return value.CanGetRightsId();
		case OperationType.RegisterExternalKey:
			return value.CanRegisterExternalKey();
		case OperationType.SetEncryptionSeed:
			return value.CanSetEncryptionSeed();
		case OperationType.WriteSaveDataFileSystemExtraDataTimeStamp:
			return value.CanWriteSaveDataFileSystemExtraDataTimeStamp();
		case OperationType.WriteSaveDataFileSystemExtraDataFlags:
			return value.CanWriteSaveDataFileSystemExtraDataFlags();
		case OperationType.WriteSaveDataFileSystemExtraDataCommitId:
			return value.CanWriteSaveDataFileSystemExtraDataCommitId();
		case OperationType.WriteSaveDataFileSystemExtraDataAll:
			return value.CanWriteSaveDataFileSystemExtraDataAll();
		case OperationType.ExtendSaveData:
			return value.CanExtendSaveData();
		case OperationType.ExtendSystemSaveData:
			return value.CanExtendSystemSaveData();
		case OperationType.ExtendOthersSystemSaveData:
			return value.CanExtendOthersSystemSaveData();
		case OperationType.RegisterUpdatePartition:
			if (value.CanRegisterUpdatePartition())
			{
				return Globals.DebugFlag;
			}
			return false;
		case OperationType.OpenSaveDataTransferManager:
			return value.CanOpenSaveDataTransferManager();
		case OperationType.OpenSaveDataTransferManagerVersion2:
			return value.CanOpenSaveDataTransferManagerVersion2();
		case OperationType.OpenSaveDataTransferManagerForSaveDataRepair:
			return value.CanOpenSaveDataTransferManagerForSaveDataRepair();
		case OperationType.OpenSaveDataTransferManagerForSaveDataRepairTool:
			return value.CanOpenSaveDataTransferManagerForSaveDataRepairTool();
		case OperationType.OpenSaveDataTransferProhibiter:
			return value.CanOpenSaveDataTransferProhibiter();
		case OperationType.OpenSaveDataMover:
			return value.CanOpenSaveDataMover();
		case OperationType.OpenBisWiper:
			return value.CanOpenBisWiper();
		case OperationType.ListAccessibleSaveDataOwnerId:
			return value.CanListAccessibleSaveDataOwnerId();
		case OperationType.ControlMmcPatrol:
			return value.CanControlMmcPatrol();
		case OperationType.OverrideSaveDataTransferTokenSignVerificationKey:
			return value.CanOverrideSaveDataTransferTokenSignVerificationKey();
		case OperationType.OpenSdCardDetectionEventNotifier:
			return value.CanOpenSdCardDetectionEventNotifier();
		case OperationType.OpenGameCardDetectionEventNotifier:
			return value.CanOpenGameCardDetectionEventNotifier();
		case OperationType.OpenSystemDataUpdateEventNotifier:
			return value.CanOpenSystemDataUpdateEventNotifier();
		case OperationType.NotifySystemDataUpdateEvent:
			return value.CanNotifySystemDataUpdateEvent();
		case OperationType.OpenAccessFailureDetectionEventNotifier:
			return value.CanOpenAccessFailureDetectionEventNotifier();
		case OperationType.GetAccessFailureDetectionEvent:
			return value.CanGetAccessFailureDetectionEvent();
		case OperationType.IsAccessFailureDetected:
			return value.CanIsAccessFailureDetected();
		case OperationType.ResolveAccessFailure:
			return value.CanResolveAccessFailure();
		case OperationType.AbandonAccessFailure:
			return value.CanAbandonAccessFailure();
		case OperationType.QuerySaveDataInternalStorageTotalSize:
			return value.CanQuerySaveDataInternalStorageTotalSize();
		case OperationType.GetSaveDataCommitId:
			return value.CanGetSaveDataCommitId();
		case OperationType.SetSdCardAccessibility:
			return value.CanSetSdCardAccessibility();
		case OperationType.SimulateDevice:
			return value.CanSimulateDevice();
		case OperationType.CreateSaveDataWithHashSalt:
			return value.CanCreateSaveDataWithHashSalt();
		case OperationType.RegisterProgramIndexMapInfo:
			return value.CanRegisterProgramIndexMapInfo();
		case OperationType.ChallengeCardExistence:
			return value.CanChallengeCardExistence();
		case OperationType.CreateOwnSaveData:
			return value.CanCreateOwnSaveData();
		case OperationType.DeleteOwnSaveData:
			return value.CanDeleteOwnSaveData();
		case OperationType.ReadOwnSaveDataFileSystemExtraData:
			return value.CanReadOwnSaveDataFileSystemExtraData();
		case OperationType.ExtendOwnSaveData:
			return value.CanExtendOwnSaveData();
		case OperationType.OpenOwnSaveDataTransferProhibiter:
			return value.CanOpenOwnSaveDataTransferProhibiter();
		case OperationType.FindOwnSaveDataWithFilter:
			return value.CanFindOwnSaveDataWithFilter();
		case OperationType.OpenSaveDataTransferManagerForRepair:
			return value.CanOpenSaveDataTransferManagerForRepair();
		case OperationType.SetDebugConfiguration:
			return value.CanSetDebugConfiguration();
		case OperationType.OpenDataStorageByPath:
			return value.CanOpenDataStorageByPath();
		case OperationType.NotifyErrorContextServiceReady:
			return value.CanNotifyErrorContextServiceReady();
		case OperationType.GetProgramId:
			return value.CanGetProgramId();
		default:
			Abort.UnexpectedDefault("CanCall");
			return false;
		}
	}
}
