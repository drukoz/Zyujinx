using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Common.FixedArrays;
using LibHac.Fs;
using LibHac.Fs.Impl;
using LibHac.FsSrv.Sf;
using LibHac.Os;
using LibHac.Sf;
using LibHac.Util;

namespace LibHac.FsSrv.Impl;

public class SaveDataDivisionExporter : Prohibitee, LibHac.FsSrv.Sf.ISaveDataDivisionExporter, global::System.IDisposable
{
	private SdkMutex _mutex;

	private SaveDataTransferCryptoConfiguration _cryptoConfig;

	private Optional<KeySeed> _keySeed;

	private SharedRef<IChunkEncryptorFactory> _encryptorFactory;

	private InitialDataVersion2Detail.Content _initialData;

	private InitialDataVersion2Detail _encryptedInitialData;

	private InitialDataAad _initialDataAad;

	private SaveDataSpaceId _saveDataSpaceId;

	private ulong _saveDataId;

	private InitialDataVersion2Detail.Hash _thumbnailHash;

	private ApplicationId _applicationId;

	private bool _isExportComplete;

	private bool _isReportAvailable;

	private bool _isDiffExport;

	private Array64<bool> _isChunkComplete;

	private bool _isInitialDataComplete;

	private SaveDataChunkDiffInfo _chunkDiffInfo;

	private Array64<AesIv> _chunkIvs;

	private AesIv _outerInitialDataIv;

	private SharedRef<SaveDataInternalStorageAccessor> _internalStorageAccessor;

	private SharedRef<ChunkSizeCalculator> _chunkSizeCalculator;

	private bool _hasOuterInitialDataMac;

	private SaveDataTransferCryptoConfiguration.KeyIndex _outerInitialDataMacKeyIndex;

	private InitialDataMac _initialDataMac;

	private int _outerInitialDataMacKeyGeneration;

	private bool _isCompressionEnabled;

	private SaveDataTransferCryptoConfiguration.Attributes _attribute;

	public SaveDataDivisionExporter(SaveDataTransferCryptoConfiguration cryptoConfig, in Optional<KeySeed> keySeed, [In][RequiresLocation] ref SharedRef<IChunkEncryptorFactory> encryptorFactory, SaveDataSpaceId spaceId, ulong saveDataId, SaveDataPorterManager porterManager, bool isDiffExport, bool isCompressionEnabled, SaveDataTransferCryptoConfiguration.Attributes attribute)
		: base(porterManager)
	{
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public override void Dispose()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result InitializeCommon(ISaveDataTransferCoreInterface coreInterface, in Optional<InitialDataVersion2Detail.Content> initialData)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result InitializeForFullExport(ISaveDataTransferCoreInterface coreInterface)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result InitializeForFullExportWithOuterInitialDataMac(ISaveDataTransferCoreInterface coreInterface, SaveDataTransferCryptoConfiguration.KeyIndex keyIndex, int keyGeneration)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result InitializeForDiffExport(ISaveDataTransferCoreInterface coreInterface, Box<InitialDataVersion2Detail.Content> initialData, in InitialDataVersion2Detail initialDataEncrypted)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result ResumeExport(in ExportContextDetail.Content exportContext)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result SetDivisionCountCore(int divisionCount)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result SetDivisionCount(int divisionCount)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result OpenSaveDataDiffChunkIterator(ref SharedRef<LibHac.FsSrv.Sf.ISaveDataChunkIterator> outIterator)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result OpenSaveDataChunkExporter(ref SharedRef<LibHac.FsSrv.Sf.ISaveDataChunkExporter> outExporter, uint chunkId)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result ReportAesGcmInfo(ushort chunkId, in AesMac mac, long chunkSize)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result ReportInitialDataCompletion()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result ReportInitialDataMac(in AesMac mac)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result CheckPullCompletion(bool noCheckInitialDataCompletion)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result GetKeySeed(out KeySeed outKeySeed)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result GetInitialDataMac(out InitialDataMac outInitialDataMac)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result GetInitialDataMacKeyGeneration(out int outKeyGeneration)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result FinalizeExport()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result CancelExport()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result SuspendExport(OutBuffer outExportContext)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result GetImportInitialDataAad(out InitialDataAad outInitialDataAad)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result SetExportInitialDataAad(in InitialDataAad initialDataAad)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private InitialDataMac CalculateInitialDataMac(in InitialDataVersion2Detail.Content initialData)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result ReadSaveDataExtraData(OutBuffer outExtraData)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result GetReportInfo(out ExportReportInfo outReportInfo)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public override void Invalidate()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private void InvalidateCore()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public override ApplicationId GetApplicationId()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public UniqueLock<SdkMutex> GetScopedLock()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private ref readonly AesIv GetIv(ushort chunkId)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private bool IsPorterValid()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	Result LibHac.FsSrv.Sf.ISaveDataDivisionExporter.SetExportInitialDataAad(in InitialDataAad initialDataAad)
	{
		return SetExportInitialDataAad(in initialDataAad);
	}
}
