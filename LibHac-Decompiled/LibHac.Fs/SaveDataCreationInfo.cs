using LibHac.Common;
using LibHac.Common.FixedArrays;

namespace LibHac.Fs;

public struct SaveDataCreationInfo
{
	public long Size;

	public long JournalSize;

	public long BlockSize;

	public ulong OwnerId;

	public SaveDataFlags Flags;

	public SaveDataSpaceId SpaceId;

	public bool IsPseudoSaveData;

	public Array26<byte> Reserved;

	public static Result Make(out SaveDataCreationInfo creationInfo, long size, long journalSize, ulong ownerId, SaveDataFlags flags, SaveDataSpaceId spaceId)
	{
		UnsafeHelpers.SkipParamInit<SaveDataCreationInfo>(out creationInfo);
		SaveDataCreationInfo creationInfo2 = default(SaveDataCreationInfo);
		creationInfo2.Size = size;
		creationInfo2.JournalSize = journalSize;
		creationInfo2.BlockSize = 16384L;
		creationInfo2.OwnerId = ownerId;
		creationInfo2.Flags = flags;
		creationInfo2.SpaceId = spaceId;
		creationInfo2.IsPseudoSaveData = false;
		if (!SaveDataTypesValidity.IsValid(in creationInfo2))
		{
			return ResultFs.InvalidArgument.Log();
		}
		creationInfo = creationInfo2;
		return Result.Success;
	}
}
