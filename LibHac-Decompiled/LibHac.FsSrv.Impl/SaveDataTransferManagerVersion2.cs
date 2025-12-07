using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Common.FixedArrays;
using LibHac.Fs;
using LibHac.FsSrv.Sf;
using LibHac.Ncm;
using LibHac.Sf;

namespace LibHac.FsSrv.Impl;

public class SaveDataTransferManagerVersion2 : ISaveDataTransferManagerWithDivision, global::System.IDisposable
{
	private SharedRef<ISaveDataTransferCoreInterface> _transferInterface;

	private SaveDataTransferCryptoConfiguration _cryptoConfig;

	private bool _isKeySeedPackageSet;

	private Array16<byte> _challengeData;

	private KeySeedPackageV0.Content _keySeedPackage;

	private SaveDataPorterManager _porterManager;

	private SaveDataTransferCryptoConfiguration.Attributes _attribute;

	public SaveDataTransferManagerVersion2(SaveDataTransferCryptoConfiguration cryptoConfig, [In][RequiresLocation] ref SharedRef<ISaveDataTransferCoreInterface> transferInterface, SaveDataPorterManager porterManager)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public void Dispose()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result GetChallenge(OutBuffer challenge)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result SetKeySeedPackage(InBuffer keySeedPackage)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result OpenSaveDataExporter(ref SharedRef<LibHac.FsSrv.Sf.ISaveDataDivisionExporter> outExporter, SaveDataSpaceId spaceId, ulong saveDataId)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result OpenSaveDataExporterForDiffExport(ref SharedRef<LibHac.FsSrv.Sf.ISaveDataDivisionExporter> outExporter, InBuffer initialData, SaveDataSpaceId spaceId, ulong saveDataId)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result OpenSaveDataExporterByContext(ref SharedRef<LibHac.FsSrv.Sf.ISaveDataDivisionExporter> outExporter, InBuffer exportContext)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result OpenSaveDataImporterDeprecated(ref SharedRef<LibHac.FsSrv.Sf.ISaveDataDivisionImporter> outImporter, InBuffer initialData, in UserId userId, SaveDataSpaceId spaceId)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result OpenSaveDataImporterForDiffImport(ref SharedRef<LibHac.FsSrv.Sf.ISaveDataDivisionImporter> outImporter, InBuffer initialData, SaveDataSpaceId spaceId, ulong saveDataId)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result OpenSaveDataImporterForDuplicateDiffImport(ref SharedRef<LibHac.FsSrv.Sf.ISaveDataDivisionImporter> outImporter, InBuffer initialData, SaveDataSpaceId spaceId, ulong saveDataId)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result OpenSaveDataImporter(ref SharedRef<LibHac.FsSrv.Sf.ISaveDataDivisionImporter> outImporter, InBuffer initialData, in SaveDataCreationInfo2 creationInfo, SaveDataSpaceId spaceId, bool useSwap)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result OpenSaveDataImporterByContext(ref SharedRef<LibHac.FsSrv.Sf.ISaveDataDivisionImporter> outImporter, InBuffer importContext)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result CancelSuspendingImport(LibHac.Ncm.ApplicationId applicationId, in UserId userId)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result CancelSuspendingImportByAttribute(in SaveDataAttribute attribute)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result SwapSecondary(in SaveDataAttribute attribute, bool doSwap, long primaryCommitId)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result DecryptAndVerifyInitialData(out Box<InitialDataVersion2Detail.Content> outInitialDataContent, in InitialDataVersion2Detail initialDataEncrypted)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	Result ISaveDataTransferManagerWithDivision.OpenSaveDataImporterDeprecated(ref SharedRef<LibHac.FsSrv.Sf.ISaveDataDivisionImporter> outImporter, InBuffer initialData, in UserId userId, SaveDataSpaceId spaceId)
	{
		return OpenSaveDataImporterDeprecated(ref outImporter, initialData, in userId, spaceId);
	}

	Result ISaveDataTransferManagerWithDivision.OpenSaveDataImporter(ref SharedRef<LibHac.FsSrv.Sf.ISaveDataDivisionImporter> outImporter, InBuffer initialData, in SaveDataCreationInfo2 creationInfo, SaveDataSpaceId spaceId, bool useSwap)
	{
		return OpenSaveDataImporter(ref outImporter, initialData, in creationInfo, spaceId, useSwap);
	}

	Result ISaveDataTransferManagerWithDivision.CancelSuspendingImport(LibHac.Ncm.ApplicationId applicationId, in UserId userId)
	{
		return CancelSuspendingImport(applicationId, in userId);
	}

	Result ISaveDataTransferManagerWithDivision.CancelSuspendingImportByAttribute(in SaveDataAttribute attribute)
	{
		return CancelSuspendingImportByAttribute(in attribute);
	}

	Result ISaveDataTransferManagerWithDivision.SwapSecondary(in SaveDataAttribute attribute, bool doSwap, long primaryCommitId)
	{
		return SwapSecondary(in attribute, doSwap, primaryCommitId);
	}
}
