using System;
using LibHac.Account;
using LibHac.Common;
using LibHac.Common.FixedArrays;
using LibHac.FsSrv.Sf;

namespace LibHac.Fs;

public class SaveDataTransferManagerForSaveDataRepair
{
	public struct KeyPackageV0
	{
		public Array640<byte> Data;
	}

	private SharedRef<ISaveDataTransferManagerForSaveDataRepair> _baseInterface;

	private FileSystemClient _fsClient;

	public Result OpenSaveDataImporter(ref UniqueRef<ISaveDataDivisionImporter> outImporter, in InitialDataVersion2 initialDataBeforeRepair, in InitialDataVersion2 initialDataAfterRepair, in Uid user, SaveDataSpaceId spaceId)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result OpenSaveDataImporter(ref UniqueRef<ISaveDataDivisionImporter> outImporter, in InitialDataVersion2 initialDataBeforeRepair, in Uid user, SaveDataSpaceId spaceId)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result OpenSaveDataImporterWithKey(ref UniqueRef<ISaveDataDivisionExporter> outExporter, in AesKey key, in InitialDataVersion2 initialData, in Uid user, SaveDataSpaceId spaceId)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public SaveDataTransferManagerForSaveDataRepair(FileSystemClient fs)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result GetChallenge(out SaveDataTransferManagerVersion2.Challenge outChallenge)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result SetKeyPackage(in KeyPackageV0 keyPackage)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result OpenSaveDataExporterAndGetEncryptedKey(ref UniqueRef<ISaveDataDivisionExporter> outExporter, out RsaEncryptedKey outEncryptedKey, SaveDataSpaceId spaceId, ulong saveDataId)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result PrepareOpenSaveDataImporter(out RsaEncryptedKey outEncryptedKey)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result OpenSaveDataImporter(ref UniqueRef<ISaveDataDivisionImporter> outImporter, in InitialDataVersion2 initialDataBeforeRepair, in InitialDataVersion2 initialDataAfterRepair, in UserId userId, SaveDataSpaceId spaceId)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result OpenSaveDataImporter(ref UniqueRef<ISaveDataDivisionImporter> outImporter, in InitialDataVersion2 initialData, in UserId userId, SaveDataSpaceId spaceId)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result OpenDeviceSaveDataImporter(ref UniqueRef<ISaveDataDivisionImporter> outImporter, in InitialDataVersion2 initialDataBeforeRepair, in InitialDataVersion2 initialDataAfterRepair, SaveDataSpaceId spaceId)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result OpenDeviceSaveDataImporter(ref UniqueRef<ISaveDataDivisionImporter> outImporter, in InitialDataVersion2 initialDataBeforeRepair, SaveDataSpaceId spaceId)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result OpenSaveDataExporterWithKey(ref UniqueRef<ISaveDataDivisionExporter> outExporter, in AesKey key, SaveDataSpaceId spaceId, ulong saveDataId)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result OpenSaveDataImporterWithKey(ref UniqueRef<ISaveDataDivisionExporter> outExporter, in AesKey key, in InitialDataVersion2 initialData, in UserId userId, SaveDataSpaceId spaceId)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}
}
