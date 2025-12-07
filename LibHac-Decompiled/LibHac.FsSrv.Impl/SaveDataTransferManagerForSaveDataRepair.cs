using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Common.FixedArrays;
using LibHac.Fs;
using LibHac.Fs.Impl;
using LibHac.FsSrv.Sf;
using LibHac.Sf;
using LibHac.Util;

namespace LibHac.FsSrv.Impl;

public static class SaveDataTransferManagerForSaveDataRepair
{
	public struct KeyPackageV0
	{
		public struct Content
		{
			public InitialDataMac InitialDataMacBeforeRepair;

			public byte KeyGenerationBeforeRepair;

			public InitialDataMac InitialDataMacAfterRepair;

			public byte KeyGenerationAfterRepair;

			public Array2<AesKey> Keys;

			public AesIv Iv;

			public AesMac Mac;

			public Array8<byte> Reserved70;

			public LibHac.Fs.SaveDataTransferManagerVersion2.Challenge ChallengeData;

			public Array120<byte> Reserved88;
		}

		public uint Version;

		public Array4<byte> Reserved4;

		public byte KeyGeneration;

		public Array7<byte> Reserved9;

		public AesIv Iv;

		public AesMac Mac;

		public Array80<byte> Reserved30;

		public Content PackageContent;

		public Array256<byte> Signature;
	}
}
public class SaveDataTransferManagerForSaveDataRepair<TPolicy> : ISaveDataTransferManagerForSaveDataRepair, global::System.IDisposable where TPolicy : struct, ISaveDataTransferManagerForSaveDataRepairPolicy
{
	private SharedRef<ISaveDataTransferCoreInterface> _transferInterface;

	private SaveDataTransferCryptoConfiguration _cryptoConfig;

	private bool _isKeyPackageSet;

	private LibHac.Fs.SaveDataTransferManagerVersion2.Challenge _challengeData;

	private Optional<AesKey> _kek;

	private SaveDataTransferManagerForSaveDataRepair.KeyPackageV0.Content _keyPackage;

	private SaveDataPorterManager _porterManager;

	private bool _canOpenPorterWithKey;

	public SaveDataTransferManagerForSaveDataRepair(SaveDataTransferCryptoConfiguration cryptoConfig, [In][RequiresLocation] ref SharedRef<ISaveDataTransferCoreInterface> coreInterface, SaveDataPorterManager porterManager, bool canOpenPorterWithKey)
	{
		_transferInterface = SharedRef<ISaveDataTransferCoreInterface>.CreateCopy(ref coreInterface);
		_cryptoConfig = cryptoConfig;
		_isKeyPackageSet = false;
		_kek = default(Optional<AesKey>);
		_porterManager = porterManager;
		_canOpenPorterWithKey = canOpenPorterWithKey;
		_cryptoConfig.GenerateRandomData(_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array16<byte>, byte>(ref _challengeData.Value, 16));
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

	public Result SetKeyPackage(InBuffer keyPackage)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result DecryptAndVerifyInitialDataWithExternalKey(ref InitialDataVersion2Detail.Content outInitialDataDecrypted, in InitialDataVersion2Detail initialDataEncrypted, SaveDataTransferCryptoConfiguration.KeyIndex keyIndex, int keyGeneration, in InitialDataMac expectedMac, in AesKey key)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result DecryptInitialDataWithExternalKey(ref InitialDataVersion2Detail.Content outInitialDataDecrypted, in InitialDataVersion2Detail initialDataEncrypted, in AesKey key)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result OpenSaveDataExporterAndGetEncryptedKey(ref SharedRef<LibHac.FsSrv.Sf.ISaveDataDivisionExporter> outExporter, OutBuffer outEncryptedKey, SaveDataSpaceId spaceId, ulong saveDataId)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result PrepareOpenSaveDataImporter(OutBuffer outEncryptedKey)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result DecryptAndVerifyKeyPackage(out AesKey outKeyBeforeRepair, out AesKey outKeyAfterRepair)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result CreateImporter(ref SharedRef<LibHac.FsSrv.Sf.ISaveDataDivisionImporter> outImporter, in InitialDataVersion2Detail.Content initialDataContent, in InitialDataVersion2Detail initialDataEncrypted, in AesKey key, UserId userId, SaveDataSpaceId spaceId)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result OpenSaveDataImporterForSaveDataAfterRepair(ref SharedRef<LibHac.FsSrv.Sf.ISaveDataDivisionImporter> outImporter, InBuffer initialDataBeforeRepair, InBuffer initialDataAfterRepair, UserId userId, SaveDataSpaceId spaceId)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result OpenSaveDataImporterForSaveDataBeforeRepair(ref SharedRef<LibHac.FsSrv.Sf.ISaveDataDivisionImporter> outImporter, InBuffer initialData, UserId userId, SaveDataSpaceId spaceId)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result OpenSaveDataExporterWithKey(ref SharedRef<LibHac.FsSrv.Sf.ISaveDataDivisionExporter> outExporter, InBuffer key, SaveDataSpaceId spaceId, ulong saveDataId)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result OpenSaveDataImporterWithKey(ref SharedRef<LibHac.FsSrv.Sf.ISaveDataDivisionImporter> outImporter, InBuffer key, InBuffer initialData, UserId userId, ulong saveDataSpaceId)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}
}
