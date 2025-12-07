using LibHac.Common.FixedArrays;

namespace LibHac.Fs;

internal static class SaveDataTypesValidity
{
	public static bool IsValid(in SaveDataAttribute attribute)
	{
		if (IsValid(in attribute.Type))
		{
			return IsValid(in attribute.Rank);
		}
		return false;
	}

	public static bool IsValid(in SaveDataCreationInfo creationInfo)
	{
		if (creationInfo.Size >= 0 && creationInfo.JournalSize >= 0 && creationInfo.BlockSize >= 0)
		{
			return IsValid(in creationInfo.SpaceId);
		}
		return false;
	}

	public static bool IsValid(in SaveDataCreationInfo2 creationInfo)
	{
		ref readonly Array2<byte> reserved = ref creationInfo.Reserved1;
		for (int i = 0; i < 2; i++)
		{
			if (_003CPrivateImplementationDetails_003E.InlineArrayElementRefReadOnly<Array2<byte>, byte>(in reserved, i) != 0)
			{
				return false;
			}
		}
		ref readonly Array3<byte> reserved2 = ref creationInfo.Reserved2;
		for (int i = 0; i < 3; i++)
		{
			if (_003CPrivateImplementationDetails_003E.InlineArrayElementRefReadOnly<Array3<byte>, byte>(in reserved2, i) != 0)
			{
				return false;
			}
		}
		reserved2 = ref creationInfo.Reserved3;
		for (int i = 0; i < 3; i++)
		{
			if (_003CPrivateImplementationDetails_003E.InlineArrayElementRefReadOnly<Array3<byte>, byte>(in reserved2, i) != 0)
			{
				return false;
			}
		}
		ref readonly Array356<byte> reserved3 = ref creationInfo.Reserved4;
		for (int i = 0; i < 356; i++)
		{
			if (_003CPrivateImplementationDetails_003E.InlineArrayElementRefReadOnly<Array356<byte>, byte>(in reserved3, i) != 0)
			{
				return false;
			}
		}
		ref readonly Array24<byte> reserved4 = ref creationInfo.Attribute.Reserved;
		for (int i = 0; i < 24; i++)
		{
			if (_003CPrivateImplementationDetails_003E.InlineArrayElementRefReadOnly<Array24<byte>, byte>(in reserved4, i) != 0)
			{
				return false;
			}
		}
		if (IsValid(in creationInfo.Attribute) && creationInfo.Size >= 0 && creationInfo.JournalSize >= 0 && creationInfo.BlockSize >= 0 && IsValid(in creationInfo.SpaceId) && IsValid(in creationInfo.FormatType))
		{
			return IsValid(in creationInfo.MetaType);
		}
		return false;
	}

	public static bool IsValid(in SaveDataMetaInfo metaInfo)
	{
		return IsValid(in metaInfo.Type);
	}

	public static bool IsValid(in SaveDataFilter filter)
	{
		return IsValid(in filter.Attribute);
	}

	public static bool IsValid(in SaveDataType type)
	{
		return type <= SaveDataType.Cache;
	}

	public static bool IsValid(in SaveDataFormatType type)
	{
		return type <= SaveDataFormatType.NoJournal;
	}

	public static bool IsValid(in SaveDataRank rank)
	{
		return rank <= SaveDataRank.Secondary;
	}

	public static bool IsValid(in SaveDataSpaceId spaceId)
	{
		if (spaceId > SaveDataSpaceId.SdUser && spaceId != SaveDataSpaceId.ProperSystem)
		{
			return spaceId == SaveDataSpaceId.SafeMode;
		}
		return true;
	}

	public static bool IsValid(in SaveDataMetaType metaType)
	{
		return metaType <= SaveDataMetaType.ExtensionContext;
	}
}
