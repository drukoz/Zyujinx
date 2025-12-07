namespace LibHac.FsSystem.Save;

public struct JournalIntegritySaveDataParameters
{
	public uint CountDataBlock;

	public uint CountJournalBlock;

	public long BlockSize;

	public int CountExpandMax;

	public uint Version;

	public bool IsMetaSetVerificationEnabled;
}
