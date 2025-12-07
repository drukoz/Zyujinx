using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Unicode;
using LibHac.Common;
using LibHac.Diag;
using LibHac.Fs.Fsa;
using LibHac.Fs.Shim;
using LibHac.FsSrv.Sf;
using LibHac.Os;
using LibHac.Sf;

namespace LibHac.Fs.Impl;

public static class AccessLogImpl
{
	internal struct AccessLogPrinterCallbackManager
	{
		private AccessLogPrinterCallback _callback;

		public bool IsRegisteredCallback()
		{
			return _callback != null;
		}

		public void RegisterCallback(AccessLogPrinterCallback callback)
		{
			_callback = callback;
		}

		public int InvokeCallback(global::System.Span<byte> textBuffer)
		{
			return _callback(textBuffer);
		}
	}

	internal static T DereferenceOutValue<T>([In][RequiresLocation] ref T value, Result result) where T : unmanaged
	{
		if (!result.IsSuccess())
		{
			return default(T);
		}
		return value;
	}

	private static U8Span GetPriorityRawName(FileSystemClientImpl fs, ref IdString idString)
	{
		return new U8Span(idString.ToString(fs.Fs.GetPriorityRawOnCurrentThreadForInternalUse()));
	}

	private static ref AccessLogPrinterCallbackManager GetStartAccessLogPrinterCallbackManager(FileSystemClientImpl fs)
	{
		return ref fs.Globals.AccessLog.CallbackManager;
	}

	private static void FlushAccessLogOnSdCardImpl(FileSystemClientImpl fs)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.GetFileSystemProxyServiceObject();
		sharedRef.Get.FlushAccessLogOnSdCard().IgnoreResult();
	}

	private static void OutputAccessLogToSdCardImpl(FileSystemClientImpl fs, U8Span message)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.GetFileSystemProxyServiceObject();
		sharedRef.Get.OutputAccessLogToSdCard(new InBuffer(message.Value)).IgnoreResult();
	}

	private static void OutputAccessLogToSdCard(this FileSystemClientImpl fs, U8Span message)
	{
		if (((global::System.Enum)fs.Globals.AccessLog.GlobalAccessLogMode).HasFlag((global::System.Enum)GlobalAccessLogMode.SdCard))
		{
			OutputAccessLogToSdCardImpl(fs, message);
		}
	}

	private static void OutputAccessLog(this FileSystemClientImpl fs, Result result, U8Span priority, Tick start, Tick end, string functionName, object handle, U8Span message)
	{
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Invalid comparison between Unknown and I4
		global::System.Span<byte> span = default(global::System.Span<byte>);
		global::System.Span<byte> span2 = default(global::System.Span<byte>);
		int num = Math.Max(16, functionName.Length + (functionName.Length >> 1));
		if (num <= 1024)
		{
			int num2 = num;
			span2 = stackalloc byte[num2];
			int num3 = default(int);
			span2 = (((int)Utf8.FromUtf16(string.op_Implicit(functionName), span2, ref num2, ref num3, true, true) != 1) ? span2.Slice(0, num3) : global::System.Span<byte>.Empty);
		}
		if (span2.Length == 0 && functionName.Length != 0)
		{
			span2 = global::System.Span<byte>.op_Implicit(Encoding.UTF8.GetBytes(functionName));
		}
		int length = span2.Length;
		int num4 = 256 + length + message.Length;
		RentedArray<byte> rentedArray = default(RentedArray<byte>);
		try
		{
			if (num4 <= 1024)
			{
				span = stackalloc byte[num4];
			}
			else
			{
				rentedArray = new RentedArray<byte>(num4);
				span = global::System.Span<byte>.op_Implicit(rentedArray.Array);
			}
			OsState os = fs.Hos.Os;
			long milliSeconds = start.ToTimeSpan(os).GetMilliSeconds();
			long milliSeconds2 = end.ToTimeSpan(os).GetMilliSeconds();
			U8StringBuilder sb = new U8StringBuilder(span, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogLineStart).Append(AccessLogStrings.LogStart).PadLeft(32, 9)
				.AppendFormat(milliSeconds, 'G', 255)
				.Append(AccessLogStrings.LogEnd)
				.PadLeft(32, 9)
				.AppendFormat(milliSeconds2, 'G', 255)
				.Append(AccessLogStrings.LogResult)
				.AppendFormat(result.Value, 'x', 8)
				.Append(AccessLogStrings.LogHandle)
				.AppendFormat((uint)(handle?.GetHashCode() ?? 0), 'x', (byte)(global::System.Runtime.CompilerServices.Unsafe.SizeOf<global::System.IntPtr>() * 2))
				.Append(AccessLogStrings.LogPriority)
				.Append(priority)
				.Append(AccessLogStrings.LogFunction)
				.Append(global::System.Span<byte>.op_Implicit(span2))
				.Append(AccessLogStrings.LogQuote)
				.Append(message)
				.Append(AccessLogStrings.LogLineEnd);
			OutputAccessLogImpl(fs, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)));
		}
		finally
		{
			rentedArray.Dispose();
		}
	}

	private static void GetProgramIndexForAccessLog(FileSystemClientImpl fs, out int index, out int count)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.GetFileSystemProxyServiceObject();
		Abort.DoAbortUnless(sharedRef.Get.GetProgramIndexForAccessLog(out index, out count).IsSuccess());
	}

	private static void OutputAccessLogStart(FileSystemClientImpl fs)
	{
		global::System.Span<byte> buffer = stackalloc byte[128];
		GetProgramIndexForAccessLog(fs, out var index, out var count);
		U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
		if (count > 1)
		{
			_ = ref sb.Append(AccessLogStrings.LogLineStart).Append(AccessLogStrings.LogSdkVersion).Append(AccessLogStrings.LogLibHacVersion)
				.Append(AccessLogStrings.LogSpec)
				.Append(AccessLogStrings.LogNx)
				.Append(AccessLogStrings.LogProgramIndex)
				.AppendFormat(index, 'G', 255)
				.Append(AccessLogStrings.LogLineEnd);
		}
		else
		{
			_ = ref sb.Append(AccessLogStrings.LogLineStart).Append(AccessLogStrings.LogSdkVersion).Append(AccessLogStrings.LogLibHacVersion)
				.Append(AccessLogStrings.LogSpec)
				.Append(AccessLogStrings.LogNx)
				.Append(AccessLogStrings.LogLineEnd);
		}
		OutputAccessLogImpl(fs, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer.Slice(0, sb.Length))));
	}

	private static void OutputAccessLogStartForSystem(FileSystemClientImpl fs)
	{
		global::System.Span<byte> buffer = stackalloc byte[96];
		U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
		_ = ref sb.Append(AccessLogStrings.LogLineStart).Append(AccessLogStrings.LogSdkVersion).Append(AccessLogStrings.LogLibHacVersion)
			.Append(AccessLogStrings.LogSpec)
			.Append(AccessLogStrings.LogNx)
			.Append(AccessLogStrings.LogForSystem)
			.Append(AccessLogStrings.LogLineEnd);
		OutputAccessLogImpl(fs, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer.Slice(0, sb.Length))));
	}

	private static void OutputAccessLogStartGeneratedByCallback(FileSystemClientImpl fs)
	{
		ref AccessLogPrinterCallbackManager startAccessLogPrinterCallbackManager = ref GetStartAccessLogPrinterCallbackManager(fs);
		if (startAccessLogPrinterCallbackManager.IsRegisteredCallback())
		{
			global::System.Span<byte> textBuffer = stackalloc byte[128];
			int num = startAccessLogPrinterCallbackManager.InvokeCallback(textBuffer);
			if (num <= textBuffer.Length)
			{
				OutputAccessLogImpl(fs, new U8Span(global::System.Span<byte>.op_Implicit(textBuffer.Slice(0, num))));
			}
		}
	}

	/// <summary>
	/// Outputs the provided message to the access log. <paramref name="message" /> should be trimmed to the length
	/// of the message text, and should not be null-terminated.
	/// </summary>
	/// <param name="fs">The <see cref="T:LibHac.Fs.FileSystemClient" /> to use.</param>
	/// <param name="message">The message to output to the access log.</param>
	private static void OutputAccessLogImpl(FileSystemClientImpl fs, U8Span message)
	{
		if (((global::System.Enum)fs.Globals.AccessLog.GlobalAccessLogMode).HasFlag((global::System.Enum)GlobalAccessLogMode.Log))
		{
			fs.Hos.Diag.Impl.LogImpl(AccessLogStrings.FsModuleName, LogSeverity.Info, message, 588, "/_/src/LibHac/Fs/AccessLog.cs", "OutputAccessLogImpl");
		}
		if (((global::System.Enum)fs.Globals.AccessLog.GlobalAccessLogMode).HasFlag((global::System.Enum)GlobalAccessLogMode.SdCard))
		{
			OutputAccessLogToSdCardImpl(fs, message.Slice(0, message.Length - 1));
		}
	}

	internal static void RegisterStartAccessLogPrinterCallback(FileSystemClientImpl fs, AccessLogPrinterCallback callback)
	{
		GetStartAccessLogPrinterCallbackManager(fs).RegisterCallback(callback);
	}

	internal static void OutputAccessLog(this FileSystemClientImpl fs, Result result, Priority priority, Tick start, Tick end, object handle, U8Span message, [CallerMemberName] string functionName = "")
	{
		fs.OutputAccessLog(result, new U8Span(default(IdString).ToString(priority)), start, end, functionName, handle, message);
	}

	internal static void OutputAccessLog(this FileSystemClientImpl fs, Result result, PriorityRaw priorityRaw, Tick start, Tick end, object handle, U8Span message, [CallerMemberName] string functionName = "")
	{
		fs.OutputAccessLog(result, new U8Span(default(IdString).ToString(priorityRaw)), start, end, functionName, handle, message);
	}

	internal static void OutputAccessLog(this FileSystemClientImpl fs, Result result, Tick start, Tick end, FileHandle handle, U8Span message, [CallerMemberName] string functionName = "")
	{
		IdString idString = default(IdString);
		fs.OutputAccessLog(result, GetPriorityRawName(fs, ref idString), start, end, functionName, handle.File, message);
	}

	internal static void OutputAccessLog(this FileSystemClientImpl fs, Result result, Tick start, Tick end, DirectoryHandle handle, U8Span message, [CallerMemberName] string functionName = "")
	{
		IdString idString = default(IdString);
		fs.OutputAccessLog(result, GetPriorityRawName(fs, ref idString), start, end, functionName, handle.Directory, message);
	}

	internal static void OutputAccessLog(this FileSystemClientImpl fs, Result result, Tick start, Tick end, IdentifyAccessLogHandle handle, U8Span message, [CallerMemberName] string functionName = "")
	{
		IdString idString = default(IdString);
		fs.OutputAccessLog(result, GetPriorityRawName(fs, ref idString), start, end, functionName, handle.Handle, message);
	}

	internal static void OutputAccessLog(this FileSystemClientImpl fs, Result result, Tick start, Tick end, object handle, U8Span message, [CallerMemberName] string functionName = "")
	{
		IdString idString = default(IdString);
		fs.OutputAccessLog(result, GetPriorityRawName(fs, ref idString), start, end, functionName, handle, message);
	}

	internal static void OutputAccessLogToOnlySdCard(this FileSystemClientImpl fs, U8Span message)
	{
		fs.OutputAccessLogToSdCard(message);
	}

	internal static void OutputAccessLogUnlessResultSuccess(this FileSystemClientImpl fs, Result result, Tick start, Tick end, FileHandle handle, U8Span message, [CallerMemberName] string functionName = "")
	{
		if (result.IsFailure())
		{
			IdString idString = default(IdString);
			fs.OutputAccessLog(result, GetPriorityRawName(fs, ref idString), start, end, functionName, handle, message);
		}
	}

	internal static void OutputAccessLogUnlessResultSuccess(this FileSystemClientImpl fs, Result result, Tick start, Tick end, DirectoryHandle handle, U8Span message, [CallerMemberName] string functionName = "")
	{
		if (result.IsFailure())
		{
			IdString idString = default(IdString);
			fs.OutputAccessLog(result, GetPriorityRawName(fs, ref idString), start, end, functionName, handle, message);
		}
	}

	internal static void OutputAccessLogUnlessResultSuccess(this FileSystemClientImpl fs, Result result, Tick start, Tick end, object handle, U8Span message, [CallerMemberName] string functionName = "")
	{
		if (result.IsFailure())
		{
			IdString idString = default(IdString);
			fs.OutputAccessLog(result, GetPriorityRawName(fs, ref idString), start, end, functionName, handle, message);
		}
	}

	internal static bool IsEnabledAccessLog(this FileSystemClientImpl fs, AccessLogTarget target)
	{
		ref AccessLogGlobals accessLog = ref fs.Globals.AccessLog;
		if ((accessLog.LocalAccessLogTarget & target) == 0)
		{
			return false;
		}
		if (accessLog.IsAccessLogInitialized)
		{
			return accessLog.GlobalAccessLogMode != GlobalAccessLogMode.None;
		}
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref accessLog.MutexForAccessLogInitialization);
		try
		{
			if (!accessLog.IsAccessLogInitialized)
			{
				if (((global::System.Enum)accessLog.LocalAccessLogTarget).HasFlag((global::System.Enum)AccessLogTarget.System))
				{
					accessLog.GlobalAccessLogMode = GlobalAccessLogMode.Log;
					OutputAccessLogStartForSystem(fs);
					OutputAccessLogStartGeneratedByCallback(fs);
				}
				else
				{
					Result globalAccessLogMode = fs.Fs.GetGlobalAccessLogMode(out accessLog.GlobalAccessLogMode);
					fs.LogResultErrorMessage(globalAccessLogMode, "IsEnabledAccessLog");
					if (globalAccessLogMode.IsFailure())
					{
						Abort.DoAbort(globalAccessLogMode);
					}
					if (accessLog.GlobalAccessLogMode != 0)
					{
						OutputAccessLogStart(fs);
						OutputAccessLogStartGeneratedByCallback(fs);
					}
				}
				accessLog.IsAccessLogInitialized = true;
			}
			return accessLog.GlobalAccessLogMode != GlobalAccessLogMode.None;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	internal static bool IsEnabledAccessLog(this FileSystemClientImpl fs)
	{
		return fs.IsEnabledAccessLog(AccessLogTarget.All);
	}

	internal static bool IsEnabledHandleAccessLog(this FileSystemClientImpl _, FileHandle handle)
	{
		if (handle.File == null)
		{
			return true;
		}
		return handle.File.GetParent()?.IsEnabledAccessLog() ?? false;
	}

	internal static bool IsEnabledHandleAccessLog(this FileSystemClientImpl _, DirectoryHandle handle)
	{
		if (handle.Directory == null)
		{
			return true;
		}
		return handle.Directory.GetParent().IsEnabledAccessLog();
	}

	internal static bool IsEnabledHandleAccessLog(this FileSystemClientImpl _, IdentifyAccessLogHandle handle)
	{
		return true;
	}

	internal static bool IsEnabledHandleAccessLog(this FileSystemClientImpl _, object handle)
	{
		if (handle == null)
		{
			return true;
		}
		return false;
	}

	internal static bool IsEnabledFileSystemAccessorAccessLog(this FileSystemClientImpl fs, U8Span mountName)
	{
		if (fs.Find(out var fileSystem, mountName).IsFailure())
		{
			return true;
		}
		return fileSystem.IsEnabledAccessLog();
	}

	public static void EnableFileSystemAccessorAccessLog(this FileSystemClientImpl fs, U8Span mountName)
	{
		FileSystemAccessor fileSystem;
		Result result = fs.Find(out fileSystem, mountName);
		fs.LogResultErrorMessage(result, "EnableFileSystemAccessorAccessLog");
		Abort.DoAbortUnless(result.IsSuccess());
		fileSystem.SetAccessLog(isEnabled: true);
	}

	internal static void FlushAccessLog(this FileSystemClientImpl fs)
	{
	}

	internal static void FlushAccessLogOnSdCard(this FileSystemClientImpl fs)
	{
		if (((global::System.Enum)fs.Globals.AccessLog.GlobalAccessLogMode).HasFlag((global::System.Enum)GlobalAccessLogMode.SdCard))
		{
			FlushAccessLogOnSdCardImpl(fs);
		}
	}

	internal static global::System.ReadOnlySpan<byte> ConvertFromBoolToAccessLogBooleanValue(bool value)
	{
		if (!value)
		{
			return AccessLogStrings.LogFalse;
		}
		return AccessLogStrings.LogTrue;
	}
}
