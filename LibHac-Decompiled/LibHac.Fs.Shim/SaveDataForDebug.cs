using System;
using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Diag;
using LibHac.Fs.Impl;
using LibHac.FsSrv.Sf;
using LibHac.Os;

namespace LibHac.Fs.Shim;

/// <summary>
/// Contains save data functions used for debugging during development.
/// </summary>
/// <remarks>Based on nnSdk 14.3.0</remarks>
[SkipLocalsInit]
public static class SaveDataForDebug
{
	private const long SaveDataSizeForDebug = 33554432L;

	private const long SaveDataJournalSizeForDebug = 33554432L;

	public static void SetSaveDataRootPath(this FileSystemClient fs, U8Span path)
	{
		global::System.Span<byte> buffer = stackalloc byte[768];
		Result result;
		if (fs.Impl.IsEnabledAccessLog() && fs.Impl.IsEnabledHandleAccessLog(null))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = SetRootPath(fs, path);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogPath).Append(path).Append(AccessLogStrings.LogQuote);
			fs.Impl.OutputAccessLog(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "SetSaveDataRootPath");
		}
		else
		{
			result = SetRootPath(fs, path);
		}
		fs.Impl.LogResultErrorMessage(result, "SetSaveDataRootPath");
		Abort.DoAbortUnlessSuccess(result);
		[CompilerGenerated]
		static Result SetRootPath(FileSystemClient fs, U8Span path)
		{
			Result result2 = PathUtility.ConvertToFspPath(out var fspPath, path);
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
			result2 = sharedRef.Get.SetSaveDataRootPath(ref fspPath);
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			return Result.Success;
		}
	}

	public static void UnsetSaveDataRootPath(this FileSystemClient fs)
	{
		Result result;
		if (fs.Impl.IsEnabledAccessLog() && fs.Impl.IsEnabledHandleAccessLog(null))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
			result = sharedRef.Get.UnsetSaveDataRootPath();
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			fs.Impl.OutputAccessLog(result, systemTick, systemTick2, null, U8Span.Empty, "UnsetSaveDataRootPath");
		}
		else
		{
			using SharedRef<IFileSystemProxy> sharedRef2 = fs.Impl.GetFileSystemProxyServiceObject();
			result = sharedRef2.Get.UnsetSaveDataRootPath();
		}
		fs.Impl.LogResultErrorMessage(result, "UnsetSaveDataRootPath");
		Abort.DoAbortUnlessSuccess(result);
	}

	/// <summary>
	/// Ensures the current application's debug save data is at least as large as the specified values.
	/// </summary>
	/// <remarks>Each application can have a single debug save. This save data is not associated with any
	/// user account and is intended for debug use when developing an application.</remarks>
	/// <param name="fs">The <see cref="T:LibHac.Fs.FileSystemClient" /> to use.</param>
	/// <param name="saveDataSize">The size of the usable space in the save data.</param>
	/// <param name="saveDataJournalSize">The size of the save data's journal.</param>
	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.TargetNotFound" />: The save data was not found.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.TargetLocked" />: The save data is currently open or otherwise in use.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.UsableSpaceNotEnough" />: Insufficient free space to create or extend the save data.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.PermissionDenied" />: Insufficient permissions.</returns>
	public static Result EnsureSaveDataForDebug(this FileSystemClient fs, long saveDataSize, long saveDataJournalSize)
	{
		global::System.Span<byte> buffer = stackalloc byte[96];
		Result result;
		if (fs.Impl.IsEnabledAccessLog() && fs.Impl.IsEnabledHandleAccessLog(null))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = Ensure(fs, saveDataSize, saveDataJournalSize);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogSaveDataSize).AppendFormat(saveDataSize, 'd', 255).Append(AccessLogStrings.LogSaveDataJournalSize)
				.AppendFormat(saveDataJournalSize, 'd', 255);
			fs.Impl.OutputAccessLog(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "EnsureSaveDataForDebug");
		}
		else
		{
			result = Ensure(fs, saveDataSize, saveDataJournalSize);
		}
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
		[CompilerGenerated]
		static Result Ensure(FileSystemClient fs, long saveDataSize, long saveDataJournalSize)
		{
			UserId invalidUserId = LibHac.Fs.SaveData.InvalidUserId;
			Result result2 = fs.Impl.EnsureSaveDataImpl(invalidUserId, saveDataSize, saveDataJournalSize, extendIfNeeded: true);
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			return Result.Success;
		}
	}

	/// <summary>
	/// Mounts the debug save data for the current application. Each application can have its own debug save
	/// that is not associated with any user account.
	/// </summary>
	/// <remarks>Each application can have a single debug save. This save data is not associated with any
	/// user account and is intended for debug use when developing an application.</remarks>
	/// <param name="fs">The <see cref="T:LibHac.Fs.FileSystemClient" /> to use.</param>
	/// <param name="mountName">The mount name at which the file system will be mounted.</param>
	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.TargetNotFound" />: The save data was not found.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.TargetLocked" />: The save data is currently open or otherwise in use.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.PermissionDenied" />: Insufficient permissions.</returns>
	public static Result MountSaveDataForDebug(this FileSystemClient fs, U8Span mountName)
	{
		global::System.Span<byte> buffer = stackalloc byte[48];
		Result result;
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.Application))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = Mount(fs, mountName);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogName).Append(mountName).Append(AccessLogStrings.LogQuote);
			fs.Impl.OutputAccessLog(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "MountSaveDataForDebug");
		}
		else
		{
			result = Mount(fs, mountName);
		}
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.Application))
		{
			fs.Impl.EnableFileSystemAccessorAccessLog(mountName);
		}
		return Result.Success;
		[CompilerGenerated]
		static Result Mount(FileSystemClient fs, U8Span mountName)
		{
			UserId invalidUserId = LibHac.Fs.SaveData.InvalidUserId;
			Result result2 = fs.Impl.EnsureSaveDataImpl(invalidUserId, 33554432L, 33554432L, extendIfNeeded: false);
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			result2 = fs.Impl.MountSaveDataImpl(mountName, invalidUserId);
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			return Result.Success;
		}
	}
}
