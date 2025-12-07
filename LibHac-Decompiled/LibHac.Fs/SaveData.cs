using System;
using LibHac.Account;
using LibHac.Common;
using LibHac.Ncm;

namespace LibHac.Fs;

public static class SaveData
{
	public static readonly ulong SaveIndexerId = 9223372036854775808uL;

	public static ProgramId InvalidProgramId => default(ProgramId);

	public static ProgramId AutoResolveCallerProgramId => new ProgramId(18446744073709551614uL);

	public static UserId InvalidUserId => default(UserId);

	public static ulong InvalidSystemSaveDataId => 0uL;

	public static Result MountSaveData(this FileSystemClient fs, U8Span mountName, in Uid user)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static Result MountSaveData(this FileSystemClient fs, U8Span mountName, ApplicationId applicationId, in Uid user)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static Result MountSaveDataReadOnly(this FileSystemClient fs, U8Span mountName, ApplicationId applicationId, in Uid user)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static bool IsSaveDataExisting(this FileSystemClient fs, in Uid user)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static bool IsSaveDataExisting(this FileSystemClient fs, ApplicationId applicationId, in Uid user)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static Result IsSaveDataExisting(this FileSystemClient fs, out bool outIsExisting, in Uid user)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static Result IsSaveDataExisting(this FileSystemClient fs, ApplicationId applicationId, out bool outIsExisting, in Uid user)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static Result EnsureSaveData(this FileSystemClient fs, in Uid user)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static Result EnsureDeviceSaveDataUnsafe(this FileSystemClient fs, ApplicationId applicationId, long saveDataSize, long saveDataJournalSize)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static void GetSaveDataSizeMax(this FileSystemClient fs, out long outSaveDataSizeMax, out long outSaveDataJournalSizeMax)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static void GetDeviceSaveDataSizeMax(this FileSystemClient fs, out long outSaveDataSizeMax, out long outSaveDataJournalSizeMax)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static Result ExtendSaveData(this FileSystemClient fs, in Uid user, long saveDataSize, long saveDataJournalSize)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static Result ExtendDeviceSaveData(this FileSystemClient fs, long saveDataSize, long saveDataJournalSize)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static Result GetSaveDataSize(this FileSystemClient fs, out long outSaveDataSize, out long outSaveDataJournalSize, in Uid user)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static Result GetDeviceSaveDataSize(this FileSystemClient fs, out long outSaveDataSize, out long outSaveDataJournalSize)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static void GetCacheStorageMax(this FileSystemClient fs, out int outCacheStorageIndexMax, out long outCacheStorageDataAndJournalSizeMax)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static Result CreateCacheStorage(this FileSystemClient fs, int index, long cacheStorageSize, long cacheStorageJournalSize)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}
}
