using LibHac.Common;
using LibHac.Ncm;
using LibHac.Util;

namespace LibHac.Fs;

public struct SaveDataFilter
{
	public bool FilterByProgramId;

	public bool FilterBySaveDataType;

	public bool FilterByUserId;

	public bool FilterBySaveDataId;

	public bool FilterByIndex;

	public SaveDataRank Rank;

	public SaveDataAttribute Attribute;

	public static Result Make(out SaveDataFilter filter, Optional<ulong> programId, Optional<SaveDataType> saveType, Optional<UserId> userId, Optional<ulong> saveDataId, Optional<ushort> index)
	{
		return Make(out filter, programId, saveType, userId, saveDataId, index, SaveDataRank.Primary);
	}

	public static Result Make(out SaveDataFilter filter, Optional<ulong> programId, Optional<SaveDataType> saveType, Optional<UserId> userId, Optional<ulong> saveDataId, Optional<ushort> index, SaveDataRank rank)
	{
		UnsafeHelpers.SkipParamInit<SaveDataFilter>(out filter);
		SaveDataFilter filter2 = Make(programId, saveType, userId, saveDataId, index, rank);
		if (!SaveDataTypesValidity.IsValid(in filter2))
		{
			return ResultFs.InvalidArgument.Log();
		}
		filter = filter2;
		return Result.Success;
	}

	public static SaveDataFilter Make(Optional<ulong> programId, Optional<SaveDataType> saveType, Optional<UserId> userId, Optional<ulong> saveDataId, Optional<ushort> index)
	{
		return Make(programId, saveType, userId, saveDataId, index, SaveDataRank.Primary);
	}

	public static SaveDataFilter Make(Optional<ulong> programId, Optional<SaveDataType> saveType, Optional<UserId> userId, Optional<ulong> saveDataId, Optional<ushort> index, SaveDataRank rank)
	{
		SaveDataFilter result = default(SaveDataFilter);
		if (programId.HasValue)
		{
			result.FilterByProgramId = true;
			result.Attribute.ProgramId = new ProgramId(programId.Value);
		}
		if (saveType.HasValue)
		{
			result.FilterBySaveDataType = true;
			result.Attribute.Type = saveType.Value;
		}
		if (userId.HasValue)
		{
			result.FilterByUserId = true;
			result.Attribute.UserId = userId.Value;
		}
		if (saveDataId.HasValue)
		{
			result.FilterBySaveDataId = true;
			result.Attribute.StaticSaveDataId = saveDataId.Value;
		}
		if (index.HasValue)
		{
			result.FilterByIndex = true;
			result.Attribute.Index = index.Value;
		}
		result.Rank = rank;
		return result;
	}
}
