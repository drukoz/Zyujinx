using System;
using LibHac.Common;
using LibHac.Common.FixedArrays;
using LibHac.Ncm;

namespace LibHac.Fs;

public struct SaveDataAttribute : IEquatable<SaveDataAttribute>, IComparable<SaveDataAttribute>
{
	public ProgramId ProgramId;

	public UserId UserId;

	public ulong StaticSaveDataId;

	public SaveDataType Type;

	public SaveDataRank Rank;

	public ushort Index;

	public Array24<byte> Reserved;

	public static Result Make(out SaveDataAttribute attribute, ProgramId programId, SaveDataType type, UserId userId, ulong staticSaveDataId)
	{
		return Make(out attribute, programId, type, userId, staticSaveDataId, 0, SaveDataRank.Primary);
	}

	public static Result Make(out SaveDataAttribute attribute, ProgramId programId, SaveDataType type, UserId userId, ulong staticSaveDataId, ushort index)
	{
		return Make(out attribute, programId, type, userId, staticSaveDataId, index, SaveDataRank.Primary);
	}

	public static Result Make(out SaveDataAttribute attribute, ProgramId programId, SaveDataType type, UserId userId, ulong staticSaveDataId, ushort index, SaveDataRank rank)
	{
		UnsafeHelpers.SkipParamInit<SaveDataAttribute>(out attribute);
		SaveDataAttribute attribute2 = default(SaveDataAttribute);
		attribute2.ProgramId = programId;
		attribute2.Type = type;
		attribute2.UserId = userId;
		attribute2.StaticSaveDataId = staticSaveDataId;
		attribute2.Index = index;
		attribute2.Rank = rank;
		if (!SaveDataTypesValidity.IsValid(in attribute2))
		{
			return ResultFs.InvalidArgument.Log();
		}
		attribute = attribute2;
		return Result.Success;
	}

	public override readonly bool Equals(object obj)
	{
		if (obj is SaveDataAttribute other)
		{
			return Equals(other);
		}
		return false;
	}

	public readonly bool Equals(SaveDataAttribute other)
	{
		if (ProgramId == other.ProgramId && Type == other.Type && UserId.Equals(other.UserId) && StaticSaveDataId == other.StaticSaveDataId && Index == other.Index)
		{
			return Rank == other.Rank;
		}
		return false;
	}

	public static bool operator ==(SaveDataAttribute left, SaveDataAttribute right)
	{
		return left.Equals(right);
	}

	public static bool operator !=(SaveDataAttribute left, SaveDataAttribute right)
	{
		return !(left == right);
	}

	public override readonly int GetHashCode()
	{
		return HashCode.Combine<ProgramId, SaveDataType, UserId, ulong, SaveDataRank, ushort>(ProgramId, Type, UserId, StaticSaveDataId, Rank, Index);
	}

	public readonly int CompareTo(SaveDataAttribute other)
	{
		int num = ProgramId.CompareTo(other.ProgramId);
		if (num != 0)
		{
			return num;
		}
		int num2 = ((int)Type).CompareTo((int)other.Type);
		if (num2 != 0)
		{
			return num2;
		}
		int num3 = UserId.CompareTo(other.UserId);
		if (num3 != 0)
		{
			return num3;
		}
		int num4 = StaticSaveDataId.CompareTo(other.StaticSaveDataId);
		if (num4 != 0)
		{
			return num4;
		}
		int num5 = Index.CompareTo(other.Index);
		if (num5 != 0)
		{
			return num5;
		}
		return ((int)Rank).CompareTo((int)other.Rank);
	}
}
