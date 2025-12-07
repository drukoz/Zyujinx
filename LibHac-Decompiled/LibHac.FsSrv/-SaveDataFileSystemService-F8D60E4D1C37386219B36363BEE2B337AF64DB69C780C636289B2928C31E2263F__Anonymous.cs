using System;
using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.FsSrv.Impl;
using LibHac.FsSystem;

namespace LibHac.FsSrv;

internal static class _003CSaveDataFileSystemService_003EF8D60E4D1C37386219B36363BEE2B337AF64DB69C780C636289B2928C31E2263F__Anonymous
{
	public static SaveDataSpaceId ConvertToRealSpaceId(SaveDataSpaceId spaceId)
	{
		if (spaceId != SaveDataSpaceId.ProperSystem && spaceId != SaveDataSpaceId.SafeMode)
		{
			return spaceId;
		}
		return SaveDataSpaceId.System;
	}

	public static bool IsStaticSaveDataIdValueRange(ulong id)
	{
		return (id & 0x8000000000000000uL) != 0;
	}

	public static bool IsDirectorySaveDataExtraData(in SaveDataExtraData extraData)
	{
		if (extraData.OwnerId == 0L && extraData.DataSize == 0L)
		{
			return extraData.JournalSize == 0;
		}
		return false;
	}

	public unsafe static void ModifySaveDataExtraData(ref SaveDataExtraData currentExtraData, in SaveDataExtraData extraData, in SaveDataExtraData extraDataMask)
	{
		global::System.Span<byte> span = SpanHelpers.AsByteSpan(ref currentExtraData);
		global::System.ReadOnlySpan<byte> readOnlySpan = SpanHelpers.AsReadOnlyByteSpan(ref extraData);
		global::System.ReadOnlySpan<byte> readOnlySpan2 = SpanHelpers.AsReadOnlyByteSpan(ref extraDataMask);
		for (int i = 0; i < global::System.Runtime.CompilerServices.Unsafe.SizeOf<SaveDataExtraData>(); i++)
		{
			span[i] = (byte)((*(byte*)readOnlySpan[i] & *(byte*)readOnlySpan2[i]) | (span[i] & ~(*(byte*)readOnlySpan2[i])));
		}
	}

	public unsafe static void MaskExtraData(ref SaveDataExtraData extraData, in SaveDataExtraData extraDataMask)
	{
		global::System.Span<byte> span = SpanHelpers.AsByteSpan(ref extraData);
		global::System.ReadOnlySpan<byte> readOnlySpan = SpanHelpers.AsReadOnlyByteSpan(ref extraDataMask);
		for (int i = 0; i < global::System.Runtime.CompilerServices.Unsafe.SizeOf<SaveDataExtraData>(); i++)
		{
			span[i] &= *(byte*)readOnlySpan[i];
		}
	}

	public static StorageLayoutType DecidePossibleStorageFlag(SaveDataType type, SaveDataSpaceId spaceId)
	{
		switch (type)
		{
		case SaveDataType.Bcat:
		case SaveDataType.Cache:
			return StorageLayoutType.NonGameCard;
		case SaveDataType.System:
			if (spaceId == SaveDataSpaceId.SdSystem || spaceId == SaveDataSpaceId.SdUser)
			{
				return StorageLayoutType.SdCard | StorageLayoutType.Usb;
			}
			break;
		}
		return StorageLayoutType.Bis;
	}

	public static SaveDataFormatType GetSaveDataFormatType(in SaveDataAttribute attribute)
	{
		if (!SaveDataProperties.IsJournalingSupported(attribute.Type))
		{
			return SaveDataFormatType.NoJournal;
		}
		return SaveDataFormatType.Normal;
	}

	public static Result CheckOpenSaveDataInfoReaderAccessControl(ProgramInfo programInfo, ulong processId, SaveDataSpaceId spaceId)
	{
		switch (spaceId)
		{
		case SaveDataSpaceId.System:
		case SaveDataSpaceId.SdSystem:
		case SaveDataSpaceId.ProperSystem:
		case SaveDataSpaceId.SafeMode:
			if (!programInfo.AccessControl.CanCall(OperationType.OpenSaveDataInfoReaderForSystem))
			{
				return ResultFs.PermissionDenied.Log();
			}
			break;
		case SaveDataSpaceId.User:
		case SaveDataSpaceId.Temporary:
		case SaveDataSpaceId.SdUser:
			if (!programInfo.AccessControl.CanCall(OperationType.OpenSaveDataInfoReader))
			{
				return ResultFs.PermissionDenied.Log();
			}
			break;
		default:
			return ResultFs.InvalidSaveDataSpaceId.Log();
		}
		return Result.Success;
	}
}
