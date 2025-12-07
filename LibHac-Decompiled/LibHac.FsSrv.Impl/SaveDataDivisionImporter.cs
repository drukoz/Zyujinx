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

public class SaveDataDivisionImporter : Prohibitee, LibHac.FsSrv.Sf.ISaveDataDivisionImporter, global::System.IDisposable
{
	public enum Mode
	{
		None,
		Swap,
		Diff
	}

	public enum State
	{
		NotInitialized,
		Initializing,
		Initialized,
		Paused,
		Complete,
		Suspended
	}

	private SdkMutex _mutex;

	private SaveDataTransferCryptoConfiguration _cryptoConfig;

	private SharedRef<ISaveDataTransferCoreInterface> _transferInterface;

	private SharedRef<IChunkDecryptorFactory> _decryptorFactory;

	private InitialDataVersion2Detail.Content _initialData;

	private InitialDataVersion2Detail.Content _originalInitialData;

	private InitialDataVersion2Detail _originalInitialDataEncrypted;

	private SaveDataSpaceId _saveDataSpaceId;

	private SaveDataCreationInfo2 _creationInfo;

	private ulong _sourceSaveDataId;

	private ulong _destSaveDataId;

	private long _zeroCommitIdSource;

	private long _zeroCommitIdDest;

	private ulong _timestamp;

	private InitialDataVersion2Detail.Hash _thumbnailHash;

	private ApplicationId _applicationId;

	private State _state;

	private bool _isPorterInvalidated;

	private Mode _mode;

	private Array64<bool> _isChunkComplete;

	private SaveDataChunkDiffInfo _chunkDiffInfo;

	private SharedRef<SaveDataInternalStorageAccessor> _internalStorageAccessor;

	private SharedRef<ChunkSizeCalculator> _chunkSizeCalculator;

	private Optional<StorageDuplicator> _storageDuplicator;

	private ImportReportInfo _reportInfo;

	private bool _isCompressionEnabled;

	private bool _isLargeBufferEnabled;

	public SaveDataDivisionImporter([In][RequiresLocation] ref SharedRef<ISaveDataTransferCoreInterface> transferCoreInterface, in InitialDataVersion2Detail.Content initialData, in InitialDataVersion2Detail initialDataEncrypted, SaveDataTransferCryptoConfiguration cryptoConfig, [In][RequiresLocation] ref SharedRef<IChunkDecryptorFactory> decryptorFactory, SaveDataSpaceId spaceId, in SaveDataCreationInfo2 creationInfo, SaveDataPorterManager porterManager, bool isCompressionEnabled, bool isLargeBufferEnabled)
		: base(porterManager)
	{
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public SaveDataDivisionImporter([In][RequiresLocation] ref SharedRef<ISaveDataTransferCoreInterface> transferCoreInterface, in InitialDataVersion2Detail.Content initialData, in InitialDataVersion2Detail initialDataEncrypted, SaveDataTransferCryptoConfiguration cryptoConfig, [In][RequiresLocation] ref SharedRef<IChunkDecryptorFactory> decryptorFactory, SaveDataSpaceId spaceId, ulong sourceSaveDataId, SaveDataPorterManager porterManager, bool useSwap)
		: base(porterManager)
	{
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public SaveDataDivisionImporter([In][RequiresLocation] ref SharedRef<ISaveDataTransferCoreInterface> transferCoreInterface, in InitialDataVersion2Detail.Content initialData, in InitialDataVersion2Detail initialDataEncrypted, SaveDataTransferCryptoConfiguration cryptoConfig, [In][RequiresLocation] ref SharedRef<IChunkDecryptorFactory> decryptorFactory, SaveDataSpaceId spaceId, ulong sourceSaveDataId, ulong destSaveDataId, SaveDataPorterManager porterManager, Mode mode)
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

	public new Result Initialize()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result ResumeImport(in ImportContextDetail.Content importContext)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result InitializeImport(out long outRemaining, long sizeToProcess)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result ReportCompletion(ushort chunkId, bool isComplete)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result FinalizeImport()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result FinalizeImportWithoutSwap()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result FinalizeImport(bool noSwap)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result CancelImport()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result GetImportContext(OutBuffer outImportContext)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result SuspendImport()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result OpenSaveDataDiffChunkIterator(ref SharedRef<LibHac.FsSrv.Sf.ISaveDataChunkIterator> outIterator)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result OpenSaveDataChunkImporter(ref SharedRef<LibHac.FsSrv.Sf.ISaveDataChunkImporter> outImporter, uint chunkId)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result GetImportInitialDataAad(out InitialDataAad outInitialDataAad)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result CreateDstSaveData(bool isSecondarySave, in HashSalt hashSalt)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result ReadSaveDataExtraData(OutBuffer outExtraData)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result GetReportInfo(out ImportReportInfo outReportInfo)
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

	private bool IsPorterValid()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private bool IsDiffMode()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private bool IsSwapMode()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}
}
