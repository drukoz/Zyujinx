using LibHac.Common.FixedArrays;

namespace LibHac.Fs;

public struct SaveDataExtraData
{
	public SaveDataAttribute Attribute;

	public ulong OwnerId;

	public long TimeStamp;

	public SaveDataFlags Flags;

	public SaveDataFormatType FormatType;

	public long DataSize;

	public long JournalSize;

	public long CommitId;

	public Array400<byte> Reserved;
}
