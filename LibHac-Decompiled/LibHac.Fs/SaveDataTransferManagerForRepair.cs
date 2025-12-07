using System;
using LibHac.Common;
using LibHac.FsSrv.Sf;

namespace LibHac.Fs;

public class SaveDataTransferManagerForRepair
{
	private SharedRef<ISaveDataTransferManagerForRepair> _baseInterface;

	private FileSystemClient _fsClient;

	public SaveDataTransferManagerForRepair(FileSystemClient fs)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result OpenSaveDataExporter(ref UniqueRef<ISaveDataDivisionExporter> outExporter, SaveDataSpaceId spaceId, ulong saveDataId)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result OpenSaveDataImporter(ref UniqueRef<ISaveDataDivisionImporter> outImporter, in InitialDataVersion2 initialData, SaveDataSpaceId spaceId)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result GetSaveDataAttribute(out SaveDataAttribute outAttribute, in InitialDataVersion2 initialData)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}
}
