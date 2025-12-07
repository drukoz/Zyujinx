using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs.Fsa;
using LibHac.Fs.Impl;
using LibHac.FsSrv.Sf;

namespace LibHac.Fs.Shim;

/// <summary>
/// Contains functions for mounting base file systems.
/// </summary>
/// <remarks>Based on nnSdk 14.3.0</remarks>
public static class BaseFileSystem
{
	private static Result OpenBaseFileSystem(FileSystemClient fs, ref SharedRef<LibHac.FsSrv.Sf.IFileSystem> outFileSystem, BaseFileSystemId fileSystemId)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		Result result = sharedRef.Get.OpenBaseFileSystem(ref outFileSystem, fileSystemId);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	private static Result RegisterFileSystem(FileSystemClient fs, U8Span mountName, [In][RequiresLocation] ref SharedRef<LibHac.FsSrv.Sf.IFileSystem> fileSystem)
	{
		using UniqueRef<LibHac.Fs.Fsa.IFileSystem> uniqueRef = new UniqueRef<LibHac.Fs.Fsa.IFileSystem>(new FileSystemServiceObjectAdapter(ref fileSystem));
		Result result = fs.Register(mountName, ref uniqueRef.Ref);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public static Result MountBaseFileSystem(this FileSystemClient fs, U8Span mountName, BaseFileSystemId fileSystemId)
	{
		Result result = fs.Impl.CheckMountName(mountName);
		fs.Impl.AbortIfNeeded(result, "MountBaseFileSystem");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		SharedRef<LibHac.FsSrv.Sf.IFileSystem> fileSystem = default(SharedRef<LibHac.FsSrv.Sf.IFileSystem>);
		try
		{
			result = OpenBaseFileSystem(fs, ref fileSystem.Ref, fileSystemId);
			fs.Impl.AbortIfNeeded(result, "MountBaseFileSystem");
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = RegisterFileSystem(fs, mountName, ref fileSystem);
			fs.Impl.AbortIfNeeded(result, "MountBaseFileSystem");
			if (result.IsFailure())
			{
				return result.Miss();
			}
			return Result.Success;
		}
		finally
		{
			((global::System.IDisposable)fileSystem).Dispose();
		}
	}

	public static Result FormatBaseFileSystem(this FileSystemClient fs, BaseFileSystemId fileSystemId)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		Result result = sharedRef.Get.FormatBaseFileSystem(fileSystemId);
		fs.Impl.AbortIfNeeded(result, "FormatBaseFileSystem");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}
}
