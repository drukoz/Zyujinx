using LibHac.Common;
using LibHac.Common.FixedArrays;

namespace LibHac.Fs;

public struct SaveDataCreationInfo2
{
	internal const uint SaveDataCreationInfo2Version = 65536u;

	public uint Version;

	public SaveDataAttribute Attribute;

	public long Size;

	public long JournalSize;

	public long BlockSize;

	public ulong OwnerId;

	public SaveDataFlags Flags;

	public SaveDataSpaceId SpaceId;

	public SaveDataFormatType FormatType;

	public Array2<byte> Reserved1;

	public bool IsHashSaltEnabled;

	public Array3<byte> Reserved2;

	public HashSalt HashSalt;

	public SaveDataMetaType MetaType;

	public Array3<byte> Reserved3;

	public int MetaSize;

	public Array356<byte> Reserved4;

	public static Result Make(out SaveDataCreationInfo2 creationInfo, in SaveDataAttribute attribute, long size, long journalSize, long blockSize, ulong ownerId, SaveDataFlags flags, SaveDataSpaceId spaceId, SaveDataFormatType formatType)
	{
		UnsafeHelpers.SkipParamInit<SaveDataCreationInfo2>(out creationInfo);
		SaveDataCreationInfo2 creationInfo2 = default(SaveDataCreationInfo2);
		creationInfo2.Version = 65536u;
		creationInfo2.Attribute = attribute;
		creationInfo2.Size = size;
		creationInfo2.JournalSize = journalSize;
		creationInfo2.BlockSize = blockSize;
		creationInfo2.OwnerId = ownerId;
		creationInfo2.Flags = flags;
		creationInfo2.SpaceId = spaceId;
		creationInfo2.FormatType = formatType;
		if (!SaveDataTypesValidity.IsValid(in creationInfo2))
		{
			return ResultFs.InvalidArgument.Log();
		}
		creationInfo = creationInfo2;
		return Result.Success;
	}
}
