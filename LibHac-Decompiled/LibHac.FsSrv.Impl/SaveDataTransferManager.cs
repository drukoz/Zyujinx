using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Common.FixedArrays;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.FsSrv.Sf;
using LibHac.Sf;

namespace LibHac.FsSrv.Impl;

public class SaveDataTransferManager : ISaveDataTransferManager, global::System.IDisposable
{
	private SharedRef<ISaveDataTransferCoreInterface> _transferCoreInterface;

	private SaveDataTransferCryptoConfiguration _cryptoConfig;

	private bool _isTokenSet;

	private Array16<byte> _challengeData;

	private Array16<byte> _transferAesKeySeed;

	private Array16<byte> _iv;

	private int _openedExporterCount;

	private int _openedImporterCount;

	public SaveDataTransferManager(SaveDataTransferCryptoConfiguration cryptoConfig, [In][RequiresLocation] ref SharedRef<ISaveDataTransferCoreInterface> transferCoreInterface)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public void Dispose()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result GetChallenge(OutBuffer outChallengeBuffer)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result SetToken(InBuffer tokenBuffer)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result OpenSaveDataExporter(ref SharedRef<ISaveDataExporter> outExporter, SaveDataSpaceId spaceId, ulong saveDataId)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result OpenSaveDataImporter(ref SharedRef<ISaveDataImporter> outImporter, out long outRequiredSize, InBuffer initialData, in UserId userId, SaveDataSpaceId spaceId)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result OpenSaveDataConcatenationFile(ref SharedRef<LibHac.Fs.Fsa.IFile> outFile, ref UniqueRef<SaveDataMacUpdater> outMacUpdater, in SaveDataInfo saveDataInfo, OpenMode openMode, bool isTemporaryTransferSave)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	Result ISaveDataTransferManager.OpenSaveDataImporter(ref SharedRef<ISaveDataImporter> outImporter, out long requiredSize, InBuffer initialData, in UserId userId, SaveDataSpaceId spaceId)
	{
		return OpenSaveDataImporter(ref outImporter, out requiredSize, initialData, in userId, spaceId);
	}
}
