using System;
using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Diag;
using LibHac.Fs.Fsa;
using LibHac.Fs.Impl;
using LibHac.FsSrv.Sf;

namespace LibHac.Fs.Shim;

/// <summary>
/// Contains functions for mounting custom storage file systems.
/// </summary>
/// <remarks>Based on nnSdk 14.3.0</remarks>
[SkipLocalsInit]
public static class CustomStorage
{
	/// <summary>"<c>CustomStorage0</c>"</summary>
	private static global::System.ReadOnlySpan<byte> CustomStorageDirectoryName => (global::System.ReadOnlySpan<byte>)new byte[14]
	{
		67, 117, 115, 116, 111, 109, 83, 116, 111, 114,
		97, 103, 101, 48
	};

	public static global::System.ReadOnlySpan<byte> GetCustomStorageDirectoryName(CustomStorageId storageId)
	{
		if ((uint)storageId <= 1u)
		{
			return CustomStorageDirectoryName;
		}
		Abort.UnexpectedDefault("GetCustomStorageDirectoryName");
		return default(global::System.ReadOnlySpan<byte>);
	}

	public static Result MountCustomStorage(this FileSystemClient fs, U8Span mountName, CustomStorageId storageId)
	{
		Result result = Mount(fs, mountName, storageId);
		fs.Impl.AbortIfNeeded(result, "MountCustomStorage");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
		[CompilerGenerated]
		static Result Mount(FileSystemClient fs, U8Span mountName, CustomStorageId storageId)
		{
			Result result2 = fs.Impl.CheckMountName(mountName);
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
			SharedRef<LibHac.FsSrv.Sf.IFileSystem> baseFileSystem = default(SharedRef<LibHac.FsSrv.Sf.IFileSystem>);
			try
			{
				result2 = sharedRef.Get.OpenCustomStorageFileSystem(ref baseFileSystem.Ref, storageId);
				if (!result2.IsFailure())
				{
					using UniqueRef<LibHac.Fs.Fsa.IFileSystem> uniqueRef = new UniqueRef<LibHac.Fs.Fsa.IFileSystem>(new FileSystemServiceObjectAdapter(ref baseFileSystem));
					result2 = fs.Register(mountName, ref uniqueRef.Ref);
					if (result2.IsFailure())
					{
						return result2.Miss();
					}
					return Result.Success;
				}
				return result2.Miss();
			}
			finally
			{
				((global::System.IDisposable)baseFileSystem).Dispose();
			}
		}
	}
}
