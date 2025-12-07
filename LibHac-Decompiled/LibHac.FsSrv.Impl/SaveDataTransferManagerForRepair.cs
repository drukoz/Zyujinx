using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.FsSrv.Sf;
using LibHac.Sf;

namespace LibHac.FsSrv.Impl;

public class SaveDataTransferManagerForRepair : ISaveDataTransferManagerForRepair, global::System.IDisposable
{
	private SharedRef<ISaveDataTransferCoreInterface> _saveTransferInterface;

	private SaveDataTransferCryptoConfiguration _cryptoConfig;

	private SaveDataPorterManager _porterManager;

	public SaveDataTransferManagerForRepair(SaveDataTransferCryptoConfiguration cryptoConfig, [In][RequiresLocation] ref SharedRef<ISaveDataTransferCoreInterface> coreInterface, SaveDataPorterManager porterManager)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public void Dispose()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result DecryptInitialDataWithExternalKey(out Box<InitialDataVersion2Detail.Content> outInitialDataContent, in InitialDataVersion2Detail initialDataEncrypted)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result OpenSaveDataExporter(ref SharedRef<LibHac.FsSrv.Sf.ISaveDataDivisionExporter> outExporter, SaveDataSpaceId spaceId, ulong saveDataId)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result CreateImporter(ref SharedRef<LibHac.FsSrv.Sf.ISaveDataDivisionImporter> outImporter, in InitialDataVersion2Detail.Content initialDataContent, in InitialDataVersion2Detail initialDataEncrypted, SaveDataSpaceId spaceId)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result OpenSaveDataImporter(ref SharedRef<LibHac.FsSrv.Sf.ISaveDataDivisionImporter> outImporter, InBuffer initialData, SaveDataSpaceId spaceId)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}
}
