using System;
using LibHac.Account;
using LibHac.Common;
using LibHac.FsSrv.Sf;

namespace LibHac.Fs;

public class SaveDataTransferManager
{
	private SharedRef<ISaveDataTransferManager> _baseInterface;

	private FileSystemClient _fsClient;

	public Result OpenSaveDataImporter(ref UniqueRef<SaveDataImporter> outImporter, out long outRequiredSize, global::System.ReadOnlySpan<byte> initialData, in Uid user, SaveDataSpaceId spaceId)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public SaveDataTransferManager()
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result GetChallenge(global::System.Span<byte> outChallengeBuffer)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result SetToken(global::System.ReadOnlySpan<byte> token)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result OpenSaveDataExporter(ref UniqueRef<SaveDataExporter> outExporter, SaveDataSpaceId spaceId, ulong saveDataId)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result OpenSaveDataImporter(ref UniqueRef<SaveDataImporter> outImporter, out long outRequiredSize, global::System.ReadOnlySpan<byte> initialData, in UserId userId, SaveDataSpaceId spaceId)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}
}
