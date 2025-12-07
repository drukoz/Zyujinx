using System;
using System.Runtime.CompilerServices;
using LibHac.Account;
using LibHac.Common;
using LibHac.Common.FixedArrays;
using LibHac.Diag;
using LibHac.Fs.Impl;
using LibHac.Fs.Shim;
using LibHac.FsSrv.Sf;
using LibHac.Ncm;
using LibHac.Sf;
using LibHac.Util;

namespace LibHac.Fs;

/// <summary>
/// An adapter for interacting with an <see cref="T:LibHac.FsSrv.Sf.ISaveDataTransferManagerWithDivision" />
/// IPC service object.
/// </summary>
/// <remarks>Based on nnSdk 14.3.0</remarks>
public class SaveDataTransferManagerVersion2 : global::System.IDisposable
{
	public struct Challenge
	{
		public Array16<byte> Value;
	}

	public struct SaveDataTag
	{
		public Array64<byte> Value;
	}

	public struct KeySeedPackage
	{
		public Array512<byte> Value;
	}

	private SharedRef<ISaveDataTransferManagerWithDivision> _baseInterface;

	private FileSystemClient _fsClient;

	public Result OpenSaveDataImporter(ref UniqueRef<ISaveDataDivisionImporter> outImporter, in InitialDataVersion2 initialData, in Uid user, SaveDataSpaceId spaceId, bool useSwap)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result OpenSaveDataImporter(ref UniqueRef<ISaveDataDivisionImporter> outImporter, in InitialDataVersion2 initialData, ulong staticSaveDataId, in Uid user, ulong ownerId)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result OpenSaveDataFullImporter(ref UniqueRef<ISaveDataDivisionImporter> outImporter, in InitialDataVersion2 initialData, in Uid user, SaveDataSpaceId spaceId)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static SaveDataTag MakeUserAccountSaveDataTag(LibHac.Ncm.ApplicationId applicationId, in Uid user)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result CancelSuspendingImport(LibHac.Ncm.ApplicationId applicationId, in Uid user)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public SaveDataTransferManagerVersion2(FileSystemClient fs)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		Result result = sharedRef.Get.OpenSaveDataTransferManagerVersion2(ref _baseInterface);
		fs.Impl.LogResultErrorMessage(result, ".ctor");
		Abort.DoAbortUnless(result.IsSuccess());
		_fsClient = fs;
	}

	public void Dispose()
	{
		_baseInterface.Destroy();
	}

	public Result GetChallenge(out Challenge outChallenge)
	{
		UnsafeHelpers.SkipParamInit<Challenge>(out outChallenge);
		Result challenge = _baseInterface.Get.GetChallenge(OutBuffer.FromStruct(ref outChallenge));
		_fsClient.Impl.LogResultErrorMessage(challenge, "GetChallenge");
		if (challenge.IsFailure())
		{
			return challenge.Miss();
		}
		return Result.Success;
	}

	public Result SetKeySeedPackage(in KeySeedPackage keySeedPackage)
	{
		Result result = _baseInterface.Get.SetKeySeedPackage(InBuffer.FromStruct(ref keySeedPackage));
		_fsClient.Impl.LogResultErrorMessage(result, "SetKeySeedPackage");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public Result OpenSaveDataFullExporter(ref UniqueRef<ISaveDataDivisionExporter> outExporter, SaveDataSpaceId spaceId, ulong saveDataId)
	{
		SharedRef<LibHac.FsSrv.Sf.ISaveDataDivisionExporter> baseInterface = default(SharedRef<LibHac.FsSrv.Sf.ISaveDataDivisionExporter>);
		try
		{
			Result result = _baseInterface.Get.OpenSaveDataExporter(ref baseInterface.Ref, spaceId, saveDataId);
			_fsClient.Impl.LogResultErrorMessage(result, "OpenSaveDataFullExporter");
			if (result.IsFailure())
			{
				return result.Miss();
			}
			outExporter.Reset(new SaveDataExporterVersion2(_fsClient, ref baseInterface));
			return Result.Success;
		}
		finally
		{
			((global::System.IDisposable)baseInterface).Dispose();
		}
	}

	public Result OpenSaveDataDiffExporter(ref UniqueRef<ISaveDataDivisionExporter> outExporter, in InitialDataVersion2 initialData, SaveDataSpaceId spaceId, ulong saveDataId)
	{
		SharedRef<LibHac.FsSrv.Sf.ISaveDataDivisionExporter> baseInterface = default(SharedRef<LibHac.FsSrv.Sf.ISaveDataDivisionExporter>);
		try
		{
			Result result = _baseInterface.Get.OpenSaveDataExporterForDiffExport(ref baseInterface.Ref, InBuffer.FromStruct(ref initialData), spaceId, saveDataId);
			_fsClient.Impl.LogResultErrorMessage(result, "OpenSaveDataDiffExporter");
			if (result.IsFailure())
			{
				return result.Miss();
			}
			outExporter.Reset(new SaveDataExporterVersion2(_fsClient, ref baseInterface));
			return Result.Success;
		}
		finally
		{
			((global::System.IDisposable)baseInterface).Dispose();
		}
	}

	public Result OpenSaveDataExporterByContext(ref UniqueRef<ISaveDataDivisionExporter> outExporter, ISaveDataDivisionExporter.ExportContext exportContext)
	{
		SharedRef<LibHac.FsSrv.Sf.ISaveDataDivisionExporter> baseInterface = default(SharedRef<LibHac.FsSrv.Sf.ISaveDataDivisionExporter>);
		try
		{
			Result result = _baseInterface.Get.OpenSaveDataExporterByContext(ref baseInterface.Ref, InBuffer.FromStruct(ref exportContext));
			_fsClient.Impl.LogResultErrorMessage(result, "OpenSaveDataExporterByContext");
			if (result.IsFailure())
			{
				return result.Miss();
			}
			outExporter.Reset(new SaveDataExporterVersion2(_fsClient, ref baseInterface));
			return Result.Success;
		}
		finally
		{
			((global::System.IDisposable)baseInterface).Dispose();
		}
	}

	public Result OpenSaveDataFullImporter(ref UniqueRef<ISaveDataDivisionImporter> outImporter, in InitialDataVersion2 initialData, in UserId userId, SaveDataSpaceId spaceId)
	{
		SharedRef<LibHac.FsSrv.Sf.ISaveDataDivisionImporter> baseInterface = default(SharedRef<LibHac.FsSrv.Sf.ISaveDataDivisionImporter>);
		try
		{
			Result result = _baseInterface.Get.OpenSaveDataImporterDeprecated(ref baseInterface.Ref, InBuffer.FromStruct(ref initialData), in userId, spaceId);
			_fsClient.Impl.LogResultErrorMessage(result, "OpenSaveDataFullImporter");
			if (result.IsFailure())
			{
				return result.Miss();
			}
			outImporter.Reset(new SaveDataImporterVersion2(_fsClient, ref baseInterface));
			return Result.Success;
		}
		finally
		{
			((global::System.IDisposable)baseInterface).Dispose();
		}
	}

	public Result OpenSaveDataDiffImporter(ref UniqueRef<ISaveDataDivisionImporter> outImporter, in InitialDataVersion2 initialData, SaveDataSpaceId spaceId, ulong saveDataId)
	{
		SharedRef<LibHac.FsSrv.Sf.ISaveDataDivisionImporter> baseInterface = default(SharedRef<LibHac.FsSrv.Sf.ISaveDataDivisionImporter>);
		try
		{
			Result result = _baseInterface.Get.OpenSaveDataImporterForDiffImport(ref baseInterface.Ref, InBuffer.FromStruct(ref initialData), spaceId, saveDataId);
			_fsClient.Impl.LogResultErrorMessage(result, "OpenSaveDataDiffImporter");
			if (result.IsFailure())
			{
				return result.Miss();
			}
			outImporter.Reset(new SaveDataImporterVersion2(_fsClient, ref baseInterface));
			return Result.Success;
		}
		finally
		{
			((global::System.IDisposable)baseInterface).Dispose();
		}
	}

	public Result OpenSaveDataDuplicateDiffImporter(ref UniqueRef<ISaveDataDivisionImporter> outImporter, in InitialDataVersion2 initialData, SaveDataSpaceId spaceId, ulong saveDataId)
	{
		SharedRef<LibHac.FsSrv.Sf.ISaveDataDivisionImporter> baseInterface = default(SharedRef<LibHac.FsSrv.Sf.ISaveDataDivisionImporter>);
		try
		{
			Result result = _baseInterface.Get.OpenSaveDataImporterForDuplicateDiffImport(ref baseInterface.Ref, InBuffer.FromStruct(ref initialData), spaceId, saveDataId);
			_fsClient.Impl.LogResultErrorMessage(result, "OpenSaveDataDuplicateDiffImporter");
			if (result.IsFailure())
			{
				return result.Miss();
			}
			outImporter.Reset(new SaveDataImporterVersion2(_fsClient, ref baseInterface));
			return Result.Success;
		}
		finally
		{
			((global::System.IDisposable)baseInterface).Dispose();
		}
	}

	public Result OpenSaveDataImporterImpl(ref UniqueRef<ISaveDataDivisionImporter> outImporter, in InitialDataVersion2 initialData, ulong staticSaveDataId, in UserId userId, ulong ownerId, SaveDataSpaceId spaceId, bool useSwap)
	{
		SharedRef<LibHac.FsSrv.Sf.ISaveDataDivisionImporter> baseInterface = default(SharedRef<LibHac.FsSrv.Sf.ISaveDataDivisionImporter>);
		try
		{
			SaveDataCreationInfo2 creationInfo = default(SaveDataCreationInfo2);
			creationInfo.Attribute.StaticSaveDataId = staticSaveDataId;
			creationInfo.Attribute.UserId = userId;
			creationInfo.OwnerId = ownerId;
			Result result = _baseInterface.Get.OpenSaveDataImporter(ref baseInterface.Ref, InBuffer.FromStruct(ref initialData), in creationInfo, spaceId, useSwap);
			_fsClient.Impl.LogResultErrorMessage(result, "OpenSaveDataImporterImpl");
			if (result.IsFailure())
			{
				return result.Miss();
			}
			outImporter.Reset(new SaveDataImporterVersion2(_fsClient, ref baseInterface));
			return Result.Success;
		}
		finally
		{
			((global::System.IDisposable)baseInterface).Dispose();
		}
	}

	public Result OpenSaveDataImporter(ref UniqueRef<ISaveDataDivisionImporter> outImporter, in InitialDataVersion2 initialData, SaveDataSpaceId spaceId, bool useSwap)
	{
		ulong invalidSystemSaveDataId = SaveData.InvalidSystemSaveDataId;
		UserId userId = SaveData.InvalidUserId;
		return OpenSaveDataImporterImpl(ref outImporter, in initialData, invalidSystemSaveDataId, in userId, 0uL, spaceId, useSwap);
	}

	public Result OpenSaveDataImporterByContext(ref UniqueRef<ISaveDataDivisionImporter> outImporter, in ISaveDataDivisionImporter.ImportContext importContext)
	{
		SharedRef<LibHac.FsSrv.Sf.ISaveDataDivisionImporter> baseInterface = default(SharedRef<LibHac.FsSrv.Sf.ISaveDataDivisionImporter>);
		try
		{
			Result result = _baseInterface.Get.OpenSaveDataImporterByContext(ref baseInterface.Ref, InBuffer.FromStruct(ref importContext));
			_fsClient.Impl.LogResultErrorMessage(result, "OpenSaveDataImporterByContext");
			if (result.IsFailure())
			{
				return result.Miss();
			}
			outImporter.Reset(new SaveDataImporterVersion2(_fsClient, ref baseInterface));
			return Result.Success;
		}
		finally
		{
			((global::System.IDisposable)baseInterface).Dispose();
		}
	}

	public static SaveDataTag MakeUserAccountSaveDataTag(LibHac.Ncm.ApplicationId applicationId, in UserId userId)
	{
		Abort.DoAbortUnless(SaveDataAttribute.Make(out var attribute, applicationId, SaveDataType.Account, userId, SaveData.InvalidSystemSaveDataId, 0, SaveDataRank.Primary).IsSuccess());
		return global::System.Runtime.CompilerServices.Unsafe.As<SaveDataAttribute, SaveDataTag>(ref attribute);
	}

	public static SaveDataTag MakeDeviceSaveDataTag(LibHac.Ncm.ApplicationId applicationId)
	{
		Abort.DoAbortUnless(SaveDataAttribute.Make(out var attribute, applicationId, SaveDataType.Device, SaveData.InvalidUserId, SaveData.InvalidSystemSaveDataId, 0, SaveDataRank.Primary).IsSuccess());
		return global::System.Runtime.CompilerServices.Unsafe.As<SaveDataAttribute, SaveDataTag>(ref attribute);
	}

	public Result CancelSuspendingImport(in SaveDataTag tag)
	{
		ref SaveDataAttribute attribute = ref global::System.Runtime.CompilerServices.Unsafe.As<SaveDataTag, SaveDataAttribute>(ref global::System.Runtime.CompilerServices.Unsafe.AsRef<SaveDataTag>(ref tag));
		Result result = _baseInterface.Get.CancelSuspendingImportByAttribute(in attribute);
		_fsClient.Impl.LogResultErrorMessage(result, "CancelSuspendingImport");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public Result CancelSuspendingImport(LibHac.Ncm.ApplicationId applicationId, in UserId userId)
	{
		Result result = _baseInterface.Get.CancelSuspendingImport(applicationId, in userId);
		_fsClient.Impl.LogResultErrorMessage(result, "CancelSuspendingImport");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public Result SwapSecondary(in SaveDataTag tag, Optional<long> primaryCommitId)
	{
		long primaryCommitId2 = (primaryCommitId.HasValue ? primaryCommitId.Value : 0);
		bool hasValue = primaryCommitId.HasValue;
		ref SaveDataAttribute attribute = ref global::System.Runtime.CompilerServices.Unsafe.As<SaveDataTag, SaveDataAttribute>(ref global::System.Runtime.CompilerServices.Unsafe.AsRef<SaveDataTag>(ref tag));
		Result result = _baseInterface.Get.SwapSecondary(in attribute, hasValue, primaryCommitId2);
		_fsClient.Impl.LogResultErrorMessage(result, "SwapSecondary");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}
}
