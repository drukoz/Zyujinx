using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;

namespace LibHac.Diag;

public static class Log
{
	/// <summary>"<c>$</c>"</summary>
	public static global::System.ReadOnlySpan<byte> EmptyModuleName => (global::System.ReadOnlySpan<byte>)new byte[1] { 36 };

	public static void LogImpl(this DiagClientImpl diag, [In][RequiresLocation] ref LogMetaData metaData, global::System.ReadOnlySpan<byte> message)
	{
		diag.PutImpl(ref metaData, message);
	}

	public static void PutImpl(this DiagClientImpl diag, [In][RequiresLocation] ref LogMetaData metaData, global::System.ReadOnlySpan<byte> message)
	{
		LogBody logBody = default(LogBody);
		logBody.Message = new U8Span(message);
		logBody.IsHead = true;
		logBody.IsTail = true;
		LogBody body = logBody;
		diag.CallAllLogObserver(ref metaData, ref body);
	}

	public static void LogImpl(this DiagClientImpl diag, global::System.ReadOnlySpan<byte> moduleName, LogSeverity severity, global::System.ReadOnlySpan<byte> message, [CallerLineNumber] int lineNumber = 0, [CallerFilePath] string fileName = "", [CallerMemberName] string functionName = "")
	{
		LogMetaData logMetaData = default(LogMetaData);
		logMetaData.SourceInfo = new SourceInfo
		{
			LineNumber = lineNumber,
			FileName = fileName,
			FunctionName = functionName
		};
		logMetaData.ModuleName = new U8Span(moduleName);
		logMetaData.Severity = severity;
		logMetaData.Verbosity = 0;
		LogMetaData metaData = logMetaData;
		diag.LogImpl(ref metaData, message);
	}
}
