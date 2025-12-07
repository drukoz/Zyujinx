using System;
using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Diag;
using LibHac.Fs.Fsa;
using LibHac.Fs.Impl;
using LibHac.FsSrv.Sf;
using LibHac.Os;
using LibHac.Util;

namespace LibHac.Fs.Shim;

/// <summary>
/// Contains functions for mounting the directories where content is stored.
/// </summary>
/// <remarks>Based on nnSdk 14.3.0</remarks>
[SkipLocalsInit]
public static class ContentStorage
{
	private class ContentStorageCommonMountNameGenerator : ICommonMountNameGenerator, global::System.IDisposable
	{
		private ContentStorageId _storageId;

		public ContentStorageCommonMountNameGenerator(ContentStorageId storageId)
		{
			_storageId = storageId;
		}

		public void Dispose()
		{
		}

		public Result GenerateCommonMountName(global::System.Span<byte> nameBuffer)
		{
			global::System.ReadOnlySpan<byte> contentStorageMountName = GetContentStorageMountName(_storageId);
			StringUtils.GetLength(contentStorageMountName, 15);
			U8StringBuilder sb = new U8StringBuilder(nameBuffer);
			_ = ref sb.Append(contentStorageMountName).Append(58);
			return Result.Success;
		}
	}

	public static Result MountContentStorage(this FileSystemClient fs, ContentStorageId storageId)
	{
		return fs.MountContentStorage(new U8Span(GetContentStorageMountName(storageId)), storageId);
	}

	public static Result MountContentStorage(this FileSystemClient fs, U8Span mountName, ContentStorageId storageId)
	{
		global::System.Span<byte> buffer = stackalloc byte[64];
		Result result;
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.System))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = Mount(fs, mountName, storageId);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			IdString idString = default(IdString);
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogName).Append(mountName).Append(AccessLogStrings.LogQuote)
				.Append(AccessLogStrings.LogContentStorageId)
				.Append(idString.ToString(storageId));
			fs.Impl.OutputAccessLog(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "MountContentStorage");
		}
		else
		{
			result = Mount(fs, mountName, storageId);
		}
		fs.Impl.AbortIfNeeded(result, "MountContentStorage");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.System))
		{
			fs.Impl.EnableFileSystemAccessorAccessLog(mountName);
		}
		return Result.Success;
		[CompilerGenerated]
		static Result Mount(FileSystemClient fs, U8Span mountName, ContentStorageId storageId)
		{
			Result result2 = fs.Impl.CheckMountNameAcceptingReservedMountName(mountName);
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
			SharedRef<LibHac.FsSrv.Sf.IFileSystem> baseFileSystem = default(SharedRef<LibHac.FsSrv.Sf.IFileSystem>);
			try
			{
				for (int i = 0; i < 10; i++)
				{
					result2 = sharedRef.Get.OpenContentStorageFileSystem(ref baseFileSystem.Ref, storageId);
					if (result2.IsSuccess())
					{
						break;
					}
					if (!ResultFs.SystemPartitionNotReady.Includes(result2))
					{
						return result2;
					}
					if (i == 9)
					{
						return result2;
					}
					fs.Hos.Os.SleepThread(TimeSpan.FromMilliSeconds(1000L));
				}
				using UniqueRef<LibHac.Fs.Fsa.IFileSystem> uniqueRef = new UniqueRef<LibHac.Fs.Fsa.IFileSystem>(new FileSystemServiceObjectAdapter(ref baseFileSystem));
				if (uniqueRef.HasValue)
				{
					using UniqueRef<ICommonMountNameGenerator> uniqueRef2 = new UniqueRef<ICommonMountNameGenerator>(new ContentStorageCommonMountNameGenerator(storageId));
					if (!uniqueRef2.HasValue)
					{
						return ResultFs.AllocationMemoryFailedInContentStorageB.Log();
					}
					result2 = fs.Register(mountName, ref uniqueRef.Ref, ref uniqueRef2.Ref);
					if (result2.IsFailure())
					{
						return result2.Miss();
					}
					return Result.Success;
				}
				return ResultFs.AllocationMemoryFailedInContentStorageA.Log();
			}
			finally
			{
				((global::System.IDisposable)baseFileSystem).Dispose();
			}
		}
	}

	public static global::System.ReadOnlySpan<byte> GetContentStorageMountName(ContentStorageId storageId)
	{
		switch (storageId)
		{
		case ContentStorageId.System:
			return CommonMountNames.ContentStorageSystemMountName;
		case ContentStorageId.User:
			return CommonMountNames.ContentStorageUserMountName;
		case ContentStorageId.SdCard:
			return CommonMountNames.ContentStorageSdCardMountName;
		default:
			Abort.UnexpectedDefault("GetContentStorageMountName");
			return default(global::System.ReadOnlySpan<byte>);
		}
	}
}
