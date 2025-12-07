using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Diag;
using LibHac.Fs.Fsa;
using LibHac.Fs.Impl;
using LibHac.FsSrv.Sf;
using LibHac.Os;
using LibHac.Sf;

namespace LibHac.Fs.Shim;

/// <summary>
/// Contains functions used for mounting and interacting with the SD card.
/// </summary>
/// <remarks>Based on nnSdk 14.3.0</remarks>
[SkipLocalsInit]
public static class SdCard
{
	private static Result OpenSdCardFileSystem(FileSystemClient fs, ref SharedRef<LibHac.FsSrv.Sf.IFileSystem> outFileSystem)
	{
		SharedRef<IFileSystemProxy> fileSystemProxy2 = fs.Impl.GetFileSystemProxyServiceObject();
		try
		{
			return OpenFileSystem(fs, ref fileSystemProxy2, ref outFileSystem);
		}
		finally
		{
			((global::System.IDisposable)fileSystemProxy2).Dispose();
		}
		[CompilerGenerated]
		static Result OpenFileSystem(FileSystemClient fs, [In][RequiresLocation] ref SharedRef<IFileSystemProxy> fileSystemProxy, ref SharedRef<LibHac.FsSrv.Sf.IFileSystem> outFileSystem)
		{
			for (int i = 0; i < 10; i++)
			{
				Result result = fileSystemProxy.Get.OpenSdCardFileSystem(ref outFileSystem);
				if (result.IsSuccess())
				{
					break;
				}
				if (!ResultFs.StorageDeviceNotReady.Includes(result))
				{
					return result;
				}
				if (i == 9)
				{
					return result;
				}
				fs.Hos.Os.SleepThread(TimeSpan.FromMilliSeconds(1000L));
			}
			return Result.Success;
		}
	}

	private static Result RegisterFileSystem(FileSystemClient fs, U8Span mountName, [In][RequiresLocation] ref SharedRef<LibHac.FsSrv.Sf.IFileSystem> fileSystem)
	{
		using UniqueRef<LibHac.Fs.Fsa.IFileSystem> uniqueRef = new UniqueRef<LibHac.Fs.Fsa.IFileSystem>(new FileSystemServiceObjectAdapter(ref fileSystem));
		if (!uniqueRef.HasValue)
		{
			return ResultFs.AllocationMemoryFailedInSdCardA.Log();
		}
		return fs.Register(mountName, ref uniqueRef.Ref);
	}

	public static Result MountSdCard(this FileSystemClient fs, U8Span mountName)
	{
		global::System.Span<byte> span = stackalloc byte[48];
		Result result;
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.System))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = fs.Impl.CheckMountName(mountName);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			U8StringBuilder sb = new U8StringBuilder(span, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogName).Append(mountName);
			span = sb.Buffer;
			fs.Impl.OutputAccessLogUnlessResultSuccess(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(span)), "MountSdCard");
		}
		else
		{
			result = fs.Impl.CheckMountName(mountName);
		}
		fs.Impl.AbortIfNeeded(result, "MountSdCard");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		SharedRef<LibHac.FsSrv.Sf.IFileSystem> fileSystem = default(SharedRef<LibHac.FsSrv.Sf.IFileSystem>);
		try
		{
			if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.System))
			{
				Tick systemTick3 = fs.Hos.Os.GetSystemTick();
				result = OpenSdCardFileSystem(fs, ref fileSystem.Ref);
				Tick systemTick4 = fs.Hos.Os.GetSystemTick();
				fs.Impl.OutputAccessLogUnlessResultSuccess(result, systemTick3, systemTick4, null, new U8Span(global::System.Span<byte>.op_Implicit(span)), "MountSdCard");
			}
			else
			{
				result = OpenSdCardFileSystem(fs, ref fileSystem.Ref);
			}
			if (result.IsFailure())
			{
				return result.Miss();
			}
			if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.System))
			{
				Tick systemTick5 = fs.Hos.Os.GetSystemTick();
				result = RegisterFileSystem(fs, mountName, ref fileSystem);
				Tick systemTick6 = fs.Hos.Os.GetSystemTick();
				fs.Impl.OutputAccessLog(result, systemTick5, systemTick6, null, new U8Span(global::System.Span<byte>.op_Implicit(span)), "MountSdCard");
			}
			else
			{
				result = RegisterFileSystem(fs, mountName, ref fileSystem);
			}
			fs.Impl.AbortIfNeeded(result, "MountSdCard");
			if (result.IsFailure())
			{
				return result.Miss();
			}
			if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.System))
			{
				fs.Impl.EnableFileSystemAccessorAccessLog(mountName);
			}
			return Result.Success;
		}
		finally
		{
			((global::System.IDisposable)fileSystem).Dispose();
		}
	}

	public static Result MountSdCardForDebug(this FileSystemClient fs, U8Span mountName)
	{
		global::System.Span<byte> span = stackalloc byte[48];
		Result result;
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.Application))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = fs.Impl.CheckMountName(mountName);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			U8StringBuilder sb = new U8StringBuilder(span, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogName).Append(mountName);
			span = sb.Buffer;
			fs.Impl.OutputAccessLogUnlessResultSuccess(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(span)), "MountSdCardForDebug");
		}
		else
		{
			result = fs.Impl.CheckMountName(mountName);
		}
		fs.Impl.AbortIfNeeded(result, "MountSdCardForDebug");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		SharedRef<LibHac.FsSrv.Sf.IFileSystem> fileSystem = default(SharedRef<LibHac.FsSrv.Sf.IFileSystem>);
		try
		{
			if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.Application))
			{
				Tick systemTick3 = fs.Hos.Os.GetSystemTick();
				result = OpenSdCardFileSystem(fs, ref fileSystem.Ref);
				Tick systemTick4 = fs.Hos.Os.GetSystemTick();
				fs.Impl.OutputAccessLogUnlessResultSuccess(result, systemTick3, systemTick4, null, new U8Span(global::System.Span<byte>.op_Implicit(span)), "MountSdCardForDebug");
			}
			else
			{
				result = OpenSdCardFileSystem(fs, ref fileSystem.Ref);
			}
			if (result.IsFailure())
			{
				return result.Miss();
			}
			if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.Application))
			{
				Tick systemTick5 = fs.Hos.Os.GetSystemTick();
				result = RegisterFileSystem(fs, mountName, ref fileSystem);
				Tick systemTick6 = fs.Hos.Os.GetSystemTick();
				fs.Impl.OutputAccessLog(result, systemTick5, systemTick6, null, new U8Span(global::System.Span<byte>.op_Implicit(span)), "MountSdCardForDebug");
			}
			else
			{
				result = RegisterFileSystem(fs, mountName, ref fileSystem);
			}
			fs.Impl.AbortIfNeeded(result, "MountSdCardForDebug");
			if (result.IsFailure())
			{
				return result.Miss();
			}
			if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.Application))
			{
				fs.Impl.EnableFileSystemAccessorAccessLog(mountName);
			}
			return Result.Success;
		}
		finally
		{
			((global::System.IDisposable)fileSystem).Dispose();
		}
	}

	public static bool IsSdCardInserted(this FileSystemClient fs)
	{
		using (SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject())
		{
			SharedRef<IDeviceOperator> deviceOperator2 = default(SharedRef<IDeviceOperator>);
			try
			{
				Result result = sharedRef.Get.OpenDeviceOperator(ref deviceOperator2.Ref);
				fs.Impl.LogResultErrorMessage(result, "IsSdCardInserted");
				Abort.DoAbortUnless(result.IsSuccess());
				result = CheckIfInserted(fs, ref deviceOperator2, out var isInserted2);
				fs.Impl.LogResultErrorMessage(result, "IsSdCardInserted");
				Abort.DoAbortUnless(result.IsSuccess());
				return isInserted2;
			}
			finally
			{
				((global::System.IDisposable)deviceOperator2).Dispose();
			}
		}
		[CompilerGenerated]
		static Result CheckIfInserted(FileSystemClient fs, [In][RequiresLocation] ref SharedRef<IDeviceOperator> deviceOperator, out bool isInserted)
		{
			UnsafeHelpers.SkipParamInit<bool>(out isInserted);
			for (int i = 0; i < 10; i++)
			{
				Result result2 = deviceOperator.Get.IsSdCardInserted(out isInserted);
				if (result2.IsSuccess())
				{
					break;
				}
				if (!ResultFs.StorageDeviceNotReady.Includes(result2))
				{
					return result2;
				}
				if (i == 9)
				{
					return result2;
				}
				fs.Hos.Os.SleepThread(TimeSpan.FromMilliSeconds(1000L));
			}
			return Result.Success;
		}
	}

	public static Result GetSdCardSpeedMode(this FileSystemClient fs, out SdCardSpeedMode outMode)
	{
		UnsafeHelpers.SkipParamInit<SdCardSpeedMode>(out outMode);
		using (SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject())
		{
			SharedRef<IDeviceOperator> deviceOperator2 = default(SharedRef<IDeviceOperator>);
			try
			{
				Result result = sharedRef.Get.OpenDeviceOperator(ref deviceOperator2.Ref);
				fs.Impl.AbortIfNeeded(result, "GetSdCardSpeedMode");
				if (result.IsFailure())
				{
					return result.Miss();
				}
				result = GetSpeedMode(fs, ref deviceOperator2, out var outSpeedMode2);
				fs.Impl.AbortIfNeeded(result, "GetSdCardSpeedMode");
				if (result.IsFailure())
				{
					return result.Miss();
				}
				outMode = (SdCardSpeedMode)outSpeedMode2;
				return Result.Success;
			}
			finally
			{
				((global::System.IDisposable)deviceOperator2).Dispose();
			}
		}
		[CompilerGenerated]
		static Result GetSpeedMode(FileSystemClient fs, [In][RequiresLocation] ref SharedRef<IDeviceOperator> deviceOperator, out long outSpeedMode)
		{
			outSpeedMode = 0L;
			for (int i = 0; i < 10; i++)
			{
				Result sdCardSpeedMode = deviceOperator.Get.GetSdCardSpeedMode(out outSpeedMode);
				if (sdCardSpeedMode.IsSuccess())
				{
					break;
				}
				if (!ResultFs.StorageDeviceNotReady.Includes(sdCardSpeedMode))
				{
					return sdCardSpeedMode;
				}
				if (i == 9)
				{
					return sdCardSpeedMode;
				}
				fs.Hos.Os.SleepThread(TimeSpan.FromMilliSeconds(1000L));
			}
			return Result.Success;
		}
	}

	public static Result GetSdCardCid(this FileSystemClient fs, global::System.Span<byte> outCidBuffer)
	{
		using (SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject())
		{
			SharedRef<IDeviceOperator> deviceOperator2 = default(SharedRef<IDeviceOperator>);
			try
			{
				Result result = sharedRef.Get.OpenDeviceOperator(ref deviceOperator2.Ref);
				fs.Impl.AbortIfNeeded(result, "GetSdCardCid");
				if (result.IsFailure())
				{
					return result.Miss();
				}
				result = GetCid(fs, ref deviceOperator2, outCidBuffer);
				fs.Impl.AbortIfNeeded(result, "GetSdCardCid");
				if (result.IsFailure())
				{
					return result.Miss();
				}
				return Result.Success;
			}
			finally
			{
				((global::System.IDisposable)deviceOperator2).Dispose();
			}
		}
		[CompilerGenerated]
		static Result GetCid(FileSystemClient fs, [In][RequiresLocation] ref SharedRef<IDeviceOperator> deviceOperator, global::System.Span<byte> outCidBuffer)
		{
			for (int i = 0; i < 10; i++)
			{
				Result sdCardCid = deviceOperator.Get.GetSdCardCid(new OutBuffer(outCidBuffer), outCidBuffer.Length);
				if (sdCardCid.IsSuccess())
				{
					break;
				}
				if (!ResultFs.StorageDeviceNotReady.Includes(sdCardCid))
				{
					return sdCardCid;
				}
				if (i == 9)
				{
					return sdCardCid;
				}
				fs.Hos.Os.SleepThread(TimeSpan.FromMilliSeconds(1000L));
			}
			return Result.Success;
		}
	}

	public static Result GetSdCardUserAreaSize(this FileSystemClient fs, out long outSize)
	{
		UnsafeHelpers.SkipParamInit<long>(out outSize);
		using (SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject())
		{
			SharedRef<IDeviceOperator> deviceOperator2 = default(SharedRef<IDeviceOperator>);
			try
			{
				Result result = sharedRef.Get.OpenDeviceOperator(ref deviceOperator2.Ref);
				fs.Impl.AbortIfNeeded(result, "GetSdCardUserAreaSize");
				if (result.IsFailure())
				{
					return result.Miss();
				}
				result = GetUserAreaSize(fs, ref deviceOperator2, out outSize);
				fs.Impl.AbortIfNeeded(result, "GetSdCardUserAreaSize");
				if (result.IsFailure())
				{
					return result.Miss();
				}
				return Result.Success;
			}
			finally
			{
				((global::System.IDisposable)deviceOperator2).Dispose();
			}
		}
		[CompilerGenerated]
		static Result GetUserAreaSize(FileSystemClient fs, [In][RequiresLocation] ref SharedRef<IDeviceOperator> deviceOperator, out long outSize)
		{
			outSize = 0L;
			for (int i = 0; i < 10; i++)
			{
				Result sdCardUserAreaSize = deviceOperator.Get.GetSdCardUserAreaSize(out outSize);
				if (sdCardUserAreaSize.IsSuccess())
				{
					break;
				}
				if (!ResultFs.StorageDeviceNotReady.Includes(sdCardUserAreaSize))
				{
					return sdCardUserAreaSize;
				}
				if (i == 9)
				{
					return sdCardUserAreaSize;
				}
				fs.Hos.Os.SleepThread(TimeSpan.FromMilliSeconds(1000L));
			}
			return Result.Success;
		}
	}

	public static Result GetSdCardProtectedAreaSize(this FileSystemClient fs, out long outSize)
	{
		UnsafeHelpers.SkipParamInit<long>(out outSize);
		using (SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject())
		{
			SharedRef<IDeviceOperator> deviceOperator2 = default(SharedRef<IDeviceOperator>);
			try
			{
				Result result = sharedRef.Get.OpenDeviceOperator(ref deviceOperator2.Ref);
				fs.Impl.AbortIfNeeded(result, "GetSdCardProtectedAreaSize");
				if (result.IsFailure())
				{
					return result.Miss();
				}
				result = GetProtectedAreaSize(fs, ref deviceOperator2, out outSize);
				fs.Impl.AbortIfNeeded(result, "GetSdCardProtectedAreaSize");
				if (result.IsFailure())
				{
					return result.Miss();
				}
				return Result.Success;
			}
			finally
			{
				((global::System.IDisposable)deviceOperator2).Dispose();
			}
		}
		[CompilerGenerated]
		static Result GetProtectedAreaSize(FileSystemClient fs, [In][RequiresLocation] ref SharedRef<IDeviceOperator> deviceOperator, out long outSize)
		{
			outSize = 0L;
			for (int i = 0; i < 10; i++)
			{
				Result sdCardProtectedAreaSize = deviceOperator.Get.GetSdCardProtectedAreaSize(out outSize);
				if (sdCardProtectedAreaSize.IsSuccess())
				{
					break;
				}
				if (!ResultFs.StorageDeviceNotReady.Includes(sdCardProtectedAreaSize))
				{
					return sdCardProtectedAreaSize;
				}
				if (i == 9)
				{
					return sdCardProtectedAreaSize;
				}
				fs.Hos.Os.SleepThread(TimeSpan.FromMilliSeconds(1000L));
			}
			return Result.Success;
		}
	}

	public static Result GetAndClearMmcErrorInfo(this FileSystemClient fs, out StorageErrorInfo outErrorInfo, out long outLogSize, global::System.Span<byte> logBuffer)
	{
		UnsafeHelpers.SkipParamInit<StorageErrorInfo, long>(out outErrorInfo, out outLogSize);
		using (SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject())
		{
			SharedRef<IDeviceOperator> deviceOperator2 = default(SharedRef<IDeviceOperator>);
			try
			{
				Result result = sharedRef.Get.OpenDeviceOperator(ref deviceOperator2.Ref);
				fs.Impl.AbortIfNeeded(result, "GetAndClearMmcErrorInfo");
				if (result.IsFailure())
				{
					return result.Miss();
				}
				result = GetErrorInfo(fs, ref deviceOperator2, out outErrorInfo, out var outLogSize2, logBuffer);
				fs.Impl.AbortIfNeeded(result, "GetAndClearMmcErrorInfo");
				if (result.IsFailure())
				{
					return result.Miss();
				}
				outLogSize = outLogSize2;
				return Result.Success;
			}
			finally
			{
				((global::System.IDisposable)deviceOperator2).Dispose();
			}
		}
		[CompilerGenerated]
		static Result GetErrorInfo(FileSystemClient fs, [In][RequiresLocation] ref SharedRef<IDeviceOperator> deviceOperator, out StorageErrorInfo outErrorInfo, out long outLogSize, global::System.Span<byte> logBuffer)
		{
			UnsafeHelpers.SkipParamInit<StorageErrorInfo, long>(out outErrorInfo, out outLogSize);
			for (int i = 0; i < 10; i++)
			{
				Result andClearSdCardErrorInfo = deviceOperator.Get.GetAndClearSdCardErrorInfo(out outErrorInfo, out outLogSize, new OutBuffer(logBuffer), logBuffer.Length);
				if (andClearSdCardErrorInfo.IsSuccess())
				{
					break;
				}
				if (!ResultFs.StorageDeviceNotReady.Includes(andClearSdCardErrorInfo))
				{
					return andClearSdCardErrorInfo;
				}
				if (i == 9)
				{
					return andClearSdCardErrorInfo;
				}
				fs.Hos.Os.SleepThread(TimeSpan.FromMilliSeconds(1000L));
			}
			return Result.Success;
		}
	}

	public static Result FormatSdCard(this FileSystemClient fs)
	{
		SharedRef<IFileSystemProxy> fileSystemProxy2 = fs.Impl.GetFileSystemProxyServiceObject();
		try
		{
			Result result = Format(fs, ref fileSystemProxy2);
			fs.Impl.AbortIfNeeded(result, "FormatSdCard");
			if (result.IsFailure())
			{
				return result.Miss();
			}
			return Result.Success;
		}
		finally
		{
			((global::System.IDisposable)fileSystemProxy2).Dispose();
		}
		[CompilerGenerated]
		static Result Format(FileSystemClient fs, [In][RequiresLocation] ref SharedRef<IFileSystemProxy> fileSystemProxy)
		{
			for (int i = 0; i < 10; i++)
			{
				Result result2 = fileSystemProxy.Get.FormatSdCardFileSystem();
				if (result2.IsSuccess())
				{
					break;
				}
				if (!ResultFs.StorageDeviceNotReady.Includes(result2))
				{
					return result2;
				}
				if (i == 9)
				{
					return result2;
				}
				fs.Hos.Os.SleepThread(TimeSpan.FromMilliSeconds(1000L));
			}
			return Result.Success;
		}
	}

	public static Result FormatSdCardDryRun(this FileSystemClient fs)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		Result result = sharedRef.Get.FormatSdCardDryRun();
		fs.Impl.AbortIfNeeded(result, "FormatSdCardDryRun");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public static bool IsExFatSupported(this FileSystemClient fs)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		bool isSupported;
		Result result = sharedRef.Get.IsExFatSupported(out isSupported);
		fs.Impl.LogResultErrorMessage(result, "IsExFatSupported");
		Abort.DoAbortUnless(result.IsSuccess());
		return isSupported;
	}

	public static Result SetSdCardEncryptionSeed(this FileSystemClient fs, in EncryptionSeed seed)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		Result result = sharedRef.Get.SetSdCardEncryptionSeed(in seed);
		fs.Impl.AbortIfNeeded(result, "SetSdCardEncryptionSeed");
		return result;
	}

	public static void SetSdCardAccessibility(this FileSystemClient fs, bool isAccessible)
	{
		Result result = fs.Impl.SetSdCardAccessibility(isAccessible);
		fs.Impl.LogResultErrorMessage(result, "SetSdCardAccessibility");
		Abort.DoAbortUnless(result.IsSuccess());
	}

	public static bool IsSdCardAccessible(this FileSystemClient fs)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		bool isAccessible;
		Result result = sharedRef.Get.IsSdCardAccessible(out isAccessible);
		fs.Impl.LogResultErrorMessage(result, "IsSdCardAccessible");
		Abort.DoAbortUnless(result.IsSuccess());
		return isAccessible;
	}

	private static Result SetSdCardSimulationEvent(FileSystemClient fs, SimulatingDeviceTargetOperation simulatedOperationType, SimulatingDeviceAccessFailureEventType simulatedFailureType, Result failureResult, bool autoClearEvent)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static Result SimulateSdCardDetectionEvent(this FileSystemClient fs, SimulatingDeviceDetectionMode mode, bool signalEvent)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		Result result = sharedRef.Get.SimulateDeviceDetectionEvent(SdmmcPort.SdCard, mode, signalEvent);
		fs.Impl.AbortIfNeeded(result, "SimulateSdCardDetectionEvent");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public static Result SetSdCardSimulationEvent(this FileSystemClient fs, SimulatingDeviceTargetOperation simulatedOperationType, SimulatingDeviceAccessFailureEventType simulatedFailureType)
	{
		Result result = SetSdCardSimulationEvent(fs, simulatedOperationType, simulatedFailureType, Result.Success, autoClearEvent: false);
		fs.Impl.AbortIfNeeded(result, "SetSdCardSimulationEvent");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public static Result SetSdCardSimulationEvent(this FileSystemClient fs, SimulatingDeviceTargetOperation simulatedOperationType, SimulatingDeviceAccessFailureEventType simulatedFailureType, bool autoClearEvent)
	{
		Result result = SetSdCardSimulationEvent(fs, simulatedOperationType, simulatedFailureType, Result.Success, autoClearEvent);
		fs.Impl.AbortIfNeeded(result, "SetSdCardSimulationEvent");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public static Result SetSdCardSimulationEvent(this FileSystemClient fs, SimulatingDeviceTargetOperation simulatedOperationType, Result failureResult, bool autoClearEvent)
	{
		Result result = SetSdCardSimulationEvent(fs, simulatedOperationType, SimulatingDeviceAccessFailureEventType.AccessFailure, failureResult, autoClearEvent);
		fs.Impl.AbortIfNeeded(result, "SetSdCardSimulationEvent");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public static Result ClearSdCardSimulationEvent(this FileSystemClient fs)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		using SharedRef<IDeviceOperator> sharedRef2 = default(SharedRef<IDeviceOperator>);
		Result result = sharedRef.Get.OpenDeviceOperator(ref sharedRef2.Ref);
		fs.Impl.AbortIfNeeded(result, "ClearSdCardSimulationEvent");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = sharedRef2.Get.ClearDeviceSimulationEvent(1u);
		fs.Impl.AbortIfNeeded(result, "ClearSdCardSimulationEvent");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public static Result SetSdCardAccessibility(this FileSystemClientImpl fs, bool isAccessible)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.GetFileSystemProxyServiceObject();
		Result result = sharedRef.Get.SetSdCardAccessibility(isAccessible);
		fs.AbortIfNeeded(result, "SetSdCardAccessibility");
		return result;
	}
}
