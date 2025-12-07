using System;
using System.Runtime.CompilerServices;
using LibHac.Diag;
using LibHac.Fs;

namespace LibHac.FsSrv.Impl;

public static class SaveDataProperties
{
	public const long DefaultSaveDataBlockSize = 16384L;

	public const long BcatSaveDataJournalSize = 2097152L;

	private static global::System.ReadOnlySpan<ulong> ObsoleteSystemSaveDataIdList => RuntimeHelpers.CreateSpan<ulong>((RuntimeFieldHandle)/*OpCode not supported: LdMemberToken*/);

	private static global::System.ReadOnlySpan<ulong> SystemSaveDataIdWipingExceptionList => RuntimeHelpers.CreateSpan<ulong>((RuntimeFieldHandle)/*OpCode not supported: LdMemberToken*/);

	public static bool IsJournalingSupported(SaveDataFormatType type)
	{
		switch (type)
		{
		case SaveDataFormatType.Normal:
			return true;
		case SaveDataFormatType.NoJournal:
			return false;
		default:
			Abort.UnexpectedDefault("IsJournalingSupported");
			return false;
		}
	}

	public static bool IsJournalingSupported(SaveDataType type)
	{
		switch (type)
		{
		case SaveDataType.System:
		case SaveDataType.Account:
		case SaveDataType.Bcat:
		case SaveDataType.Device:
		case SaveDataType.Cache:
			return true;
		case SaveDataType.Temporary:
			return false;
		default:
			Abort.UnexpectedDefault("IsJournalingSupported");
			return false;
		}
	}

	public static bool IsMultiCommitSupported(SaveDataType type)
	{
		switch (type)
		{
		case SaveDataType.System:
		case SaveDataType.Account:
		case SaveDataType.Device:
			return true;
		case SaveDataType.Bcat:
		case SaveDataType.Temporary:
		case SaveDataType.Cache:
			return false;
		default:
			Abort.UnexpectedDefault("IsMultiCommitSupported");
			return false;
		}
	}

	public static bool IsSharedOpenNeeded(SaveDataType type)
	{
		switch (type)
		{
		case SaveDataType.System:
		case SaveDataType.Bcat:
		case SaveDataType.Temporary:
		case SaveDataType.Cache:
			return false;
		case SaveDataType.Account:
		case SaveDataType.Device:
			return true;
		default:
			Abort.UnexpectedDefault("IsSharedOpenNeeded");
			return false;
		}
	}

	public static bool CanUseIndexerReservedArea(SaveDataType type)
	{
		switch (type)
		{
		case SaveDataType.System:
			return true;
		case SaveDataType.Account:
		case SaveDataType.Bcat:
		case SaveDataType.Device:
		case SaveDataType.Temporary:
		case SaveDataType.Cache:
			return false;
		default:
			Abort.UnexpectedDefault("CanUseIndexerReservedArea");
			return false;
		}
	}

	public static bool IsSystemSaveData(SaveDataType type)
	{
		switch (type)
		{
		case SaveDataType.System:
			return true;
		case SaveDataType.Account:
		case SaveDataType.Bcat:
		case SaveDataType.Device:
		case SaveDataType.Temporary:
		case SaveDataType.Cache:
			return false;
		default:
			Abort.UnexpectedDefault("IsSystemSaveData");
			return false;
		}
	}

	public unsafe static bool IsObsoleteSystemSaveData(in SaveDataInfo info)
	{
		global::System.ReadOnlySpan<ulong> obsoleteSystemSaveDataIdList = ObsoleteSystemSaveDataIdList;
		for (int i = 0; i < obsoleteSystemSaveDataIdList.Length; i++)
		{
			ulong num = *(ulong*)obsoleteSystemSaveDataIdList[i];
			if (info.StaticSaveDataId == num)
			{
				return true;
			}
		}
		return false;
	}

	public unsafe static bool IsWipingNeededAtCleanUp(in SaveDataInfo info)
	{
		switch (info.Type)
		{
		case SaveDataType.Account:
		case SaveDataType.Bcat:
		case SaveDataType.Device:
		case SaveDataType.Temporary:
		case SaveDataType.Cache:
			return true;
		default:
			Abort.UnexpectedDefault("IsWipingNeededAtCleanUp");
			break;
		case SaveDataType.System:
			break;
		}
		global::System.ReadOnlySpan<ulong> systemSaveDataIdWipingExceptionList = SystemSaveDataIdWipingExceptionList;
		for (int i = 0; i < systemSaveDataIdWipingExceptionList.Length; i++)
		{
			ulong num = *(ulong*)systemSaveDataIdWipingExceptionList[i];
			if (info.StaticSaveDataId == num)
			{
				return false;
			}
		}
		return true;
	}

	public static bool IsValidSpaceIdForSaveDataMover(SaveDataType type, SaveDataSpaceId spaceId)
	{
		switch (type)
		{
		case SaveDataType.System:
		case SaveDataType.Account:
		case SaveDataType.Bcat:
		case SaveDataType.Device:
		case SaveDataType.Temporary:
			return false;
		case SaveDataType.Cache:
			if (spaceId != SaveDataSpaceId.User)
			{
				return spaceId == SaveDataSpaceId.SdUser;
			}
			return true;
		default:
			Abort.UnexpectedDefault("IsValidSpaceIdForSaveDataMover");
			return false;
		}
	}

	public static bool IsReconstructible(SaveDataType type, SaveDataSpaceId spaceId)
	{
		switch (spaceId)
		{
		case SaveDataSpaceId.System:
		case SaveDataSpaceId.User:
		case SaveDataSpaceId.ProperSystem:
		case SaveDataSpaceId.SafeMode:
			switch (type)
			{
			case SaveDataType.System:
			case SaveDataType.Account:
			case SaveDataType.Device:
				return false;
			case SaveDataType.Bcat:
			case SaveDataType.Temporary:
			case SaveDataType.Cache:
				return true;
			default:
				Abort.UnexpectedDefault("IsReconstructible");
				return false;
			}
		case SaveDataSpaceId.SdSystem:
		case SaveDataSpaceId.Temporary:
		case SaveDataSpaceId.SdUser:
			return true;
		default:
			Abort.UnexpectedDefault("IsReconstructible");
			return false;
		}
	}
}
