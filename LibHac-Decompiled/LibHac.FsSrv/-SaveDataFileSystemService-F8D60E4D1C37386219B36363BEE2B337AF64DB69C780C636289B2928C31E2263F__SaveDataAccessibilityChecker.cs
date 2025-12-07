using System;
using LibHac.Common;
using LibHac.Fs;
using LibHac.FsSrv.Impl;
using LibHac.Ncm;

namespace LibHac.FsSrv;

internal static class _003CSaveDataFileSystemService_003EF8D60E4D1C37386219B36363BEE2B337AF64DB69C780C636289B2928C31E2263F__SaveDataAccessibilityChecker
{
	public delegate Result ExtraDataReader(out SaveDataExtraData extraData);

	public static Result CheckCreate(SaveDataSpaceId spaceId, in SaveDataAttribute attribute, ulong ownerId, ProgramInfo programInfo, ulong processId, ProgramId programId)
	{
		AccessControl accessControl = programInfo.AccessControl;
		if (SaveDataProperties.IsSystemSaveData(attribute.Type))
		{
			if (ownerId != programInfo.ProgramIdValue)
			{
				Accessibility accessibilitySaveDataOwnedBy = accessControl.GetAccessibilitySaveDataOwnedBy(ownerId);
				if (!accessControl.CanCall(OperationType.CreateOthersSystemSaveData) && (!accessibilitySaveDataOwnedBy.CanWrite || !accessControl.CanCall(OperationType.CreateSystemSaveData)))
				{
					return ResultFs.PermissionDenied.Log();
				}
			}
			else if (!accessControl.CanCall(OperationType.CreateSystemSaveData))
			{
				return ResultFs.PermissionDenied.Log();
			}
		}
		else if (attribute.Type == SaveDataType.Account && attribute.UserId == SaveData.InvalidUserId)
		{
			if (!accessControl.CanCall(OperationType.CreateSaveData) && !accessControl.CanCall(OperationType.DebugSaveData))
			{
				return ResultFs.PermissionDenied.Log();
			}
		}
		else
		{
			Accessibility accessibility;
			Result accessibilityForSaveData = GetAccessibilityForSaveData(out accessibility, programInfo, ownerId);
			if (accessibilityForSaveData.IsFailure())
			{
				return accessibilityForSaveData.Miss();
			}
			bool flag = accessControl.CanCall(OperationType.CreateSaveData);
			if ((accessibility.CanWrite && attribute.ProgramId == programId) || attribute.ProgramId.Value == ownerId)
			{
				flag |= accessControl.CanCall(OperationType.CreateOwnSaveData);
			}
			if (!flag)
			{
				return ResultFs.PermissionDenied.Log();
			}
		}
		return Result.Success;
	}

	public static Result CheckOpenPre(SaveDataSpaceId spaceId, in SaveDataAttribute attribute, ProgramInfo programInfo, ulong processId)
	{
		AccessControl accessControl = programInfo.AccessControl;
		if (attribute.Type == SaveDataType.Device)
		{
			Accessibility accessibilityFor = accessControl.GetAccessibilityFor(AccessibilityType.MountDeviceSaveData);
			if (!accessibilityFor.CanRead || !accessibilityFor.CanWrite)
			{
				return ResultFs.PermissionDenied.Log();
			}
		}
		else if (attribute.Type == SaveDataType.Account && !(attribute.UserId != SaveData.InvalidUserId) && !accessControl.CanCall(OperationType.DebugSaveData))
		{
			return ResultFs.PermissionDenied.Log();
		}
		return Result.Success;
	}

	public static Result CheckOpen(SaveDataSpaceId spaceId, in SaveDataAttribute attribute, ProgramInfo programInfo, ulong processId, ExtraDataReader readExtraData)
	{
		AccessControl accessControl = programInfo.AccessControl;
		Accessibility accessibility;
		Result accessibilityForSaveData = GetAccessibilityForSaveData(out accessibility, programInfo, readExtraData);
		if (accessibilityForSaveData.IsFailure())
		{
			return accessibilityForSaveData.Miss();
		}
		if (accessibility.CanRead || accessibility.CanWrite)
		{
			return Result.Success;
		}
		accessibility = ((!SaveDataProperties.IsSystemSaveData(attribute.Type)) ? accessControl.GetAccessibilityFor(AccessibilityType.MountOthersSaveData) : accessControl.GetAccessibilityFor(AccessibilityType.MountOthersSystemSaveData));
		if (accessibility.CanRead && accessibility.CanWrite)
		{
			return Result.Success;
		}
		return ResultFs.PermissionDenied.Log();
	}

	public static Result CheckDelete(SaveDataSpaceId spaceId, in SaveDataAttribute attribute, ProgramInfo programInfo, ulong processId, ExtraDataReader readExtraData)
	{
		AccessControl accessControl = programInfo.AccessControl;
		if (SaveDataProperties.IsSystemSaveData(attribute.Type) && !accessControl.CanCall(OperationType.DeleteSystemSaveData))
		{
			return ResultFs.PermissionDenied.Log();
		}
		if (accessControl.CanCall(OperationType.DeleteSaveData))
		{
			return Result.Success;
		}
		Accessibility accessibility;
		Result accessibilityForSaveData = GetAccessibilityForSaveData(out accessibility, programInfo, readExtraData);
		if (accessibilityForSaveData.IsFailure())
		{
			return accessibilityForSaveData.Miss();
		}
		if (accessControl.CanCall(OperationType.DeleteOwnSaveData) && accessibility.CanWrite)
		{
			return Result.Success;
		}
		return ResultFs.PermissionDenied.Log();
	}

	public static Result CheckExtend(SaveDataSpaceId spaceId, in SaveDataAttribute attribute, ProgramInfo programInfo, ulong processId, ExtraDataReader readExtraData)
	{
		AccessControl accessControl = programInfo.AccessControl;
		switch (spaceId)
		{
		case SaveDataSpaceId.System:
		case SaveDataSpaceId.SdSystem:
		case SaveDataSpaceId.ProperSystem:
		case SaveDataSpaceId.SafeMode:
		{
			Accessibility accessibility2;
			Result accessibilityForSaveData2 = GetAccessibilityForSaveData(out accessibility2, programInfo, readExtraData);
			if (accessibilityForSaveData2.IsFailure())
			{
				return accessibilityForSaveData2.Miss();
			}
			if (!accessControl.CanCall(OperationType.ExtendSystemSaveData) || ((!accessibility2.CanRead || !accessibility2.CanWrite) && !accessControl.CanCall(OperationType.ExtendOthersSystemSaveData)))
			{
				return ResultFs.PermissionDenied.Log();
			}
			break;
		}
		case SaveDataSpaceId.User:
		case SaveDataSpaceId.SdUser:
		{
			bool flag = accessControl.CanCall(OperationType.ExtendSaveData);
			Accessibility accessibility;
			Result accessibilityForSaveData = GetAccessibilityForSaveData(out accessibility, programInfo, readExtraData);
			if (accessibilityForSaveData.IsFailure())
			{
				return accessibilityForSaveData.Miss();
			}
			if (attribute.ProgramId == programInfo.ProgramId || accessibility.CanRead)
			{
				flag |= accessControl.CanCall(OperationType.ExtendOwnSaveData);
				bool flag2 = accessControl.CanCall(OperationType.DebugSaveData) && attribute.Type == SaveDataType.Account && attribute.UserId == UserId.InvalidId;
				if (!(flag || flag2))
				{
					return ResultFs.PermissionDenied.Log();
				}
			}
			break;
		}
		default:
			return ResultFs.InvalidSaveDataSpaceId.Log();
		}
		return Result.Success;
	}

	public static Result CheckReadExtraData(SaveDataSpaceId spaceId, in SaveDataAttribute attribute, in SaveDataExtraData mask, ProgramInfo programInfo, ulong processId, ExtraDataReader readExtraData)
	{
		AccessControl accessControl = programInfo.AccessControl;
		bool flag = accessControl.CanCall(OperationType.ReadSaveDataFileSystemExtraData);
		Accessibility accessibility;
		Result accessibilityForSaveData = GetAccessibilityForSaveData(out accessibility, programInfo, readExtraData);
		if (accessibilityForSaveData.IsFailure())
		{
			return accessibilityForSaveData.Miss();
		}
		SaveDataExtraData reference = default(SaveDataExtraData);
		SaveDataExtraData reference2 = mask;
		reference2.Flags &= ~SaveDataFlags.Restore;
		if (MemoryExtensions.SequenceEqual<byte>(SpanHelpers.AsReadOnlyByteSpan(ref reference), SpanHelpers.AsReadOnlyByteSpan(ref reference2)))
		{
			flag |= accessibility.CanRead;
		}
		if (SaveDataProperties.IsSystemSaveData(attribute.Type))
		{
			flag |= accessibility.CanRead;
		}
		else if (attribute.ProgramId == programInfo.ProgramId || accessibility.CanRead)
		{
			flag |= accessControl.CanCall(OperationType.ReadOwnSaveDataFileSystemExtraData);
			bool flag2 = accessControl.CanCall(OperationType.DebugSaveData) && attribute.Type == SaveDataType.Account && attribute.UserId == UserId.InvalidId;
			flag = flag || flag2;
		}
		if (!flag)
		{
			return ResultFs.PermissionDenied.Log();
		}
		return Result.Success;
	}

	public static Result CheckWriteExtraData(SaveDataSpaceId spaceId, in SaveDataAttribute attribute, in SaveDataExtraData mask, ProgramInfo programInfo, ulong processId, ExtraDataReader readExtraData)
	{
		AccessControl accessControl = programInfo.AccessControl;
		if (mask.Flags != 0)
		{
			bool flag = accessControl.CanCall(OperationType.WriteSaveDataFileSystemExtraDataAll) || accessControl.CanCall(OperationType.WriteSaveDataFileSystemExtraDataFlags);
			if (SaveDataProperties.IsSystemSaveData(attribute.Type))
			{
				Accessibility accessibility;
				Result accessibilityForSaveData = GetAccessibilityForSaveData(out accessibility, programInfo, readExtraData);
				if (accessibilityForSaveData.IsFailure())
				{
					return accessibilityForSaveData.Miss();
				}
				flag |= accessibility.CanWrite;
			}
			if ((mask.Flags & ~SaveDataFlags.Restore) == 0)
			{
				Accessibility accessibility2;
				Result accessibilityForSaveData2 = GetAccessibilityForSaveData(out accessibility2, programInfo, readExtraData);
				if (accessibilityForSaveData2.IsFailure())
				{
					return accessibilityForSaveData2.Miss();
				}
				flag |= accessibility2.CanWrite;
			}
			if (!flag)
			{
				return ResultFs.PermissionDenied.Log();
			}
		}
		if (mask.TimeStamp != 0L && !accessControl.CanCall(OperationType.WriteSaveDataFileSystemExtraDataAll) && !accessControl.CanCall(OperationType.WriteSaveDataFileSystemExtraDataTimeStamp))
		{
			return ResultFs.PermissionDenied.Log();
		}
		if (mask.CommitId != 0L && !accessControl.CanCall(OperationType.WriteSaveDataFileSystemExtraDataAll) && !accessControl.CanCall(OperationType.WriteSaveDataFileSystemExtraDataCommitId))
		{
			return ResultFs.PermissionDenied.Log();
		}
		SaveDataExtraData reference = default(SaveDataExtraData);
		SaveDataExtraData reference2 = mask;
		reference2.Flags = SaveDataFlags.None;
		reference2.TimeStamp = 0L;
		reference2.CommitId = 0L;
		if (MemoryExtensions.SequenceEqual<byte>(SpanHelpers.AsReadOnlyByteSpan(ref reference), SpanHelpers.AsReadOnlyByteSpan(ref reference2)) && !accessControl.CanCall(OperationType.WriteSaveDataFileSystemExtraDataAll))
		{
			return ResultFs.PermissionDenied.Log();
		}
		return Result.Success;
	}

	public static Result CheckFind(SaveDataSpaceId spaceId, in SaveDataFilter filter, ProgramInfo programInfo, ulong processId)
	{
		bool flag;
		if (programInfo.ProgramId == filter.Attribute.ProgramId)
		{
			AccessControl accessControl = programInfo.AccessControl;
			flag = accessControl.CanCall(OperationType.FindOwnSaveDataWithFilter);
			bool flag2 = accessControl.CanCall(OperationType.DebugSaveData) && filter.Attribute.Type == SaveDataType.Account && filter.Attribute.UserId == UserId.InvalidId;
			flag = flag || flag2;
		}
		else
		{
			flag = true;
		}
		if (!flag)
		{
			return ResultFs.PermissionDenied.Log();
		}
		return Result.Success;
	}

	public static Result CheckOpenProhibiter(SaveDataSpaceId spaceId, ProgramId programId, ProgramInfo programInfo, ulong processId)
	{
		Accessibility accessibility;
		Result accessibilityForSaveData = GetAccessibilityForSaveData(out accessibility, programInfo, programId.Value);
		if (accessibilityForSaveData.IsFailure())
		{
			return accessibilityForSaveData.Miss();
		}
		bool flag = programInfo.AccessControl.CanCall(OperationType.OpenSaveDataTransferProhibiter);
		if (programInfo.ProgramId == programId || accessibility.CanRead)
		{
			flag |= programInfo.AccessControl.CanCall(OperationType.OpenOwnSaveDataTransferProhibiter);
		}
		if (!flag)
		{
			return ResultFs.PermissionDenied.Log();
		}
		return Result.Success;
	}

	private static Result GetAccessibilityForSaveData(out Accessibility accessibility, ProgramInfo programInfo, ulong ownerId)
	{
		if (ownerId == programInfo.ProgramIdValue)
		{
			accessibility = new Accessibility(canRead: true, canWrite: true);
		}
		else
		{
			accessibility = programInfo.AccessControl.GetAccessibilitySaveDataOwnedBy(ownerId);
		}
		return Result.Success;
	}

	private static Result GetAccessibilityForSaveData(out Accessibility accessibility, ProgramInfo programInfo, ExtraDataReader readExtraData)
	{
		UnsafeHelpers.SkipParamInit<Accessibility>(out accessibility);
		SaveDataExtraData extraData;
		Result result = readExtraData(out extraData);
		if (result.IsFailure())
		{
			if (ResultFs.TargetNotFound.Includes(result))
			{
				accessibility = new Accessibility(canRead: false, canWrite: false);
				return Result.Success;
			}
			return result.Miss();
		}
		if (_003CSaveDataFileSystemService_003EF8D60E4D1C37386219B36363BEE2B337AF64DB69C780C636289B2928C31E2263F__Anonymous.IsDirectorySaveDataExtraData(in extraData) && programInfo.AccessControl.CanCall(OperationType.DebugSaveData))
		{
			accessibility = new Accessibility(canRead: true, canWrite: true);
			return Result.Success;
		}
		return GetAccessibilityForSaveData(out accessibility, programInfo, extraData.OwnerId).Ret();
	}
}
