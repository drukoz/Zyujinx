using System;
using LibHac.Common;
using LibHac.FsSrv.Sf;
using LibHac.Sf;

namespace LibHac.Fs.Shim;

/// <summary>
/// Contains functions used for interacting with the MMC.
/// </summary>
/// <remarks>Based on nnSdk 14.3.0</remarks>
public static class Mmc
{
	public static Result GetMmcSpeedMode(this FileSystemClient fs, out MmcSpeedMode outSpeedMode)
	{
		UnsafeHelpers.SkipParamInit<MmcSpeedMode>(out outSpeedMode);
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		using SharedRef<IDeviceOperator> sharedRef2 = default(SharedRef<IDeviceOperator>);
		Result result = sharedRef.Get.OpenDeviceOperator(ref sharedRef2.Ref);
		fs.Impl.AbortIfNeeded(result, "GetMmcSpeedMode");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = sharedRef2.Get.GetMmcSpeedMode(out var outSpeedMode2);
		fs.Impl.AbortIfNeeded(result, "GetMmcSpeedMode");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		outSpeedMode = (MmcSpeedMode)outSpeedMode2;
		return Result.Success;
	}

	public static Result GetMmcCid(this FileSystemClient fs, global::System.Span<byte> outCidBuffer)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		using SharedRef<IDeviceOperator> sharedRef2 = default(SharedRef<IDeviceOperator>);
		Result result = sharedRef.Get.OpenDeviceOperator(ref sharedRef2.Ref);
		fs.Impl.AbortIfNeeded(result, "GetMmcCid");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = sharedRef2.Get.GetMmcCid(new OutBuffer(outCidBuffer), outCidBuffer.Length);
		fs.Impl.AbortIfNeeded(result, "GetMmcCid");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public static Result EraseMmc(this FileSystemClient fs, MmcPartition partition)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		using SharedRef<IDeviceOperator> sharedRef2 = default(SharedRef<IDeviceOperator>);
		Result result = sharedRef.Get.OpenDeviceOperator(ref sharedRef2.Ref);
		fs.Impl.AbortIfNeeded(result, "EraseMmc");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = sharedRef2.Get.EraseMmc((uint)partition);
		fs.Impl.AbortIfNeeded(result, "EraseMmc");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public static Result GetMmcPartitionSize(this FileSystemClient fs, out long outPartitionSize, MmcPartition partition)
	{
		UnsafeHelpers.SkipParamInit<long>(out outPartitionSize);
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		using SharedRef<IDeviceOperator> sharedRef2 = default(SharedRef<IDeviceOperator>);
		Result result = sharedRef.Get.OpenDeviceOperator(ref sharedRef2.Ref);
		fs.Impl.AbortIfNeeded(result, "GetMmcPartitionSize");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = sharedRef2.Get.GetMmcPartitionSize(out outPartitionSize, (uint)partition);
		fs.Impl.AbortIfNeeded(result, "GetMmcPartitionSize");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public static Result GetMmcPatrolCount(this FileSystemClient fs, out uint outPatrolCount)
	{
		UnsafeHelpers.SkipParamInit<uint>(out outPatrolCount);
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		using SharedRef<IDeviceOperator> sharedRef2 = default(SharedRef<IDeviceOperator>);
		Result result = sharedRef.Get.OpenDeviceOperator(ref sharedRef2.Ref);
		fs.Impl.AbortIfNeeded(result, "GetMmcPatrolCount");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = sharedRef2.Get.GetMmcPatrolCount(out outPatrolCount);
		fs.Impl.AbortIfNeeded(result, "GetMmcPatrolCount");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public static Result GetAndClearMmcErrorInfo(this FileSystemClient fs, out StorageErrorInfo outErrorInfo, out long outLogSize, global::System.Span<byte> logBuffer)
	{
		UnsafeHelpers.SkipParamInit<StorageErrorInfo, long>(out outErrorInfo, out outLogSize);
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		using SharedRef<IDeviceOperator> sharedRef2 = default(SharedRef<IDeviceOperator>);
		Result result = sharedRef.Get.OpenDeviceOperator(ref sharedRef2.Ref);
		fs.Impl.AbortIfNeeded(result, "GetAndClearMmcErrorInfo");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = sharedRef2.Get.GetAndClearMmcErrorInfo(out outErrorInfo, out var outLogSize2, new OutBuffer(logBuffer), logBuffer.Length);
		fs.Impl.AbortIfNeeded(result, "GetAndClearMmcErrorInfo");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		outLogSize = outLogSize2;
		return Result.Success;
	}

	public static Result GetMmcExtendedCsd(this FileSystemClient fs, global::System.Span<byte> outBuffer)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		using SharedRef<IDeviceOperator> sharedRef2 = default(SharedRef<IDeviceOperator>);
		Result result = sharedRef.Get.OpenDeviceOperator(ref sharedRef2.Ref);
		fs.Impl.AbortIfNeeded(result, "GetMmcExtendedCsd");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = sharedRef2.Get.GetMmcExtendedCsd(new OutBuffer(outBuffer), outBuffer.Length);
		fs.Impl.AbortIfNeeded(result, "GetMmcExtendedCsd");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public static Result SuspendMmcPatrol(this FileSystemClient fs)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		using SharedRef<IDeviceOperator> sharedRef2 = default(SharedRef<IDeviceOperator>);
		Result result = sharedRef.Get.OpenDeviceOperator(ref sharedRef2.Ref);
		fs.Impl.AbortIfNeeded(result, "SuspendMmcPatrol");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = sharedRef2.Get.SuspendMmcPatrol();
		fs.Impl.AbortIfNeeded(result, "SuspendMmcPatrol");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public static Result ResumeMmcPatrol(this FileSystemClient fs)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		using SharedRef<IDeviceOperator> sharedRef2 = default(SharedRef<IDeviceOperator>);
		Result result = sharedRef.Get.OpenDeviceOperator(ref sharedRef2.Ref);
		fs.Impl.AbortIfNeeded(result, "ResumeMmcPatrol");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = sharedRef2.Get.ResumeMmcPatrol();
		fs.Impl.AbortIfNeeded(result, "ResumeMmcPatrol");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}
}
