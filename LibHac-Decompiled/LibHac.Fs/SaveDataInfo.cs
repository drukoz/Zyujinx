using LibHac.Common.FixedArrays;
using LibHac.Ncm;

namespace LibHac.Fs;

public struct SaveDataInfo
{
	public ulong SaveDataId;

	public SaveDataSpaceId SpaceId;

	public SaveDataType Type;

	public UserId UserId;

	public ulong StaticSaveDataId;

	public ProgramId ProgramId;

	public long Size;

	public ushort Index;

	public SaveDataRank Rank;

	public SaveDataState State;

	public Array36<byte> Reserved;
}
