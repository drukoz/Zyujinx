using System;
using LibHac.Common;
using LibHac.FsSrv.Sf;
using LibHac.Sf;

namespace LibHac.Fs.Shim;

/// <summary>
/// Contains debug-related functions for the FS service.
/// </summary>
/// <remarks>Based on nnSdk 14.3.0</remarks>
public static class DebugShim
{
	public static Result CreatePaddingFile(this FileSystemClient fs, long size)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		Result result = sharedRef.Get.CreatePaddingFile(size);
		fs.Impl.AbortIfNeeded(result, "CreatePaddingFile");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public static Result DeleteAllPaddingFiles(this FileSystemClient fs)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		Result result = sharedRef.Get.DeleteAllPaddingFiles();
		fs.Impl.AbortIfNeeded(result, "DeleteAllPaddingFiles");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public static Result OverrideSaveDataTransferTokenSignVerificationKey(this FileSystemClient fs, global::System.ReadOnlySpan<byte> keyBuffer)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		Result result = sharedRef.Get.OverrideSaveDataTransferTokenSignVerificationKey(new InBuffer(keyBuffer));
		fs.Impl.AbortIfNeeded(result, "OverrideSaveDataTransferTokenSignVerificationKey");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public static Result SetDebugOption(this FileSystemClient fs, DebugOptionKey key, long value)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		Result result = sharedRef.Get.RegisterDebugConfiguration((uint)key, value);
		fs.Impl.AbortIfNeeded(result, "SetDebugOption");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public static Result UnsetDebugOption(this FileSystemClient fs, DebugOptionKey key)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		Result result = sharedRef.Get.UnregisterDebugConfiguration((uint)key);
		fs.Impl.AbortIfNeeded(result, "UnsetDebugOption");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}
}
