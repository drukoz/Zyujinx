using System;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Diag.Impl;
using LibHac.Os;

namespace LibHac.Diag;

public static class Assert
{
	private const string AssertCondition = "ENABLE_ASSERTS";

	private static SdkMutexType _mutex = new SdkMutexType();

	private static AssertionFailureHandler _assertionFailureHandler = DefaultAssertionFailureHandler;

	private static AbortReason ToAbortReason(AssertionType assertionType)
	{
		return assertionType switch
		{
			AssertionType.SdkAssert => AbortReason.SdkAssert, 
			AssertionType.SdkRequires => AbortReason.SdkRequires, 
			AssertionType.UserAssert => AbortReason.UserAssert, 
			_ => AbortReason.Abort, 
		};
	}

	private static AssertionFailureOperation DefaultAssertionFailureHandler([In][RequiresLocation] ref AssertionInfo assertionInfo)
	{
		return AssertionFailureOperation.Abort;
	}

	private static void ExecuteAssertionFailureOperation(AssertionFailureOperation operation, [In][RequiresLocation] ref AssertionInfo assertionInfo)
	{
		switch (operation)
		{
		case AssertionFailureOperation.Abort:
		{
			AbortInfo abortInfo = default(AbortInfo);
			abortInfo.AbortReason = ToAbortReason(assertionInfo.AssertionType);
			abortInfo.Message = assertionInfo.Message;
			abortInfo.Condition = assertionInfo.Condition;
			abortInfo.FunctionName = assertionInfo.FunctionName;
			abortInfo.FileName = assertionInfo.FileName;
			abortInfo.LineNumber = assertionInfo.LineNumber;
			AbortInfo abortInfo2 = abortInfo;
			Abort.InvokeAbortObserver(ref abortInfo2);
			Abort.DoAbort(abortInfo2.Message);
			break;
		}
		case AssertionFailureOperation.Continue:
			break;
		default:
			Abort.DoAbort("Unknown AssertionFailureOperation");
			break;
		}
	}

	private static void InvokeAssertionFailureHandler([In][RequiresLocation] ref AssertionInfo assertionInfo)
	{
		ExecuteAssertionFailureOperation(_assertionFailureHandler(ref assertionInfo), ref assertionInfo);
	}

	internal static void OnAssertionFailure(AssertionType assertionType, string condition, string functionName, string fileName, int lineNumber)
	{
		OnAssertionFailure(assertionType, condition, functionName, fileName, lineNumber, string.Empty);
	}

	internal static void OnAssertionFailure(AssertionType assertionType, string condition, string functionName, string fileName, int lineNumber, string message)
	{
		if (_mutex.IsLockedByCurrentThread())
		{
			Abort.DoAbort();
		}
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			AssertionInfo assertionInfo = default(AssertionInfo);
			assertionInfo.AssertionType = assertionType;
			assertionInfo.Message = message;
			assertionInfo.Condition = condition;
			assertionInfo.FunctionName = functionName;
			assertionInfo.FileName = fileName;
			assertionInfo.LineNumber = lineNumber;
			AssertionInfo assertionInfo2 = assertionInfo;
			InvokeAssertionFailureHandler(ref assertionInfo2);
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public static void SetAssertionFailureHandler(AssertionFailureHandler assertionHandler)
	{
		_assertionFailureHandler = assertionHandler;
	}

	private static void TrueImpl(AssertionType assertionType, bool condition, string conditionText, string message, string functionName, string fileName, int lineNumber)
	{
		if (!condition)
		{
			OnAssertionFailure(assertionType, conditionText, functionName, fileName, lineNumber, message);
		}
	}

	[Conditional("ENABLE_ASSERTS")]
	public static void True([DoesNotReturnIf(false)] bool condition, string message = "", [CallerArgumentExpression("condition")] string conditionText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0)
	{
		TrueImpl(AssertionType.UserAssert, condition, conditionText, message, functionName, fileName, lineNumber);
	}

	[Conditional("ENABLE_ASSERTS")]
	public static void SdkAssert([DoesNotReturnIf(false)] bool condition, string message = "", [CallerArgumentExpression("condition")] string conditionText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0)
	{
		TrueImpl(AssertionType.SdkAssert, condition, conditionText, message, functionName, fileName, lineNumber);
	}

	[Conditional("ENABLE_ASSERTS")]
	public static void SdkRequires([DoesNotReturnIf(false)] bool condition, string message = "", [CallerArgumentExpression("condition")] string conditionText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0)
	{
		TrueImpl(AssertionType.SdkRequires, condition, conditionText, message, functionName, fileName, lineNumber);
	}

	private static void NotNullImpl<T>(AssertionType assertionType, [NotNull] T value, string valueText, string functionName, string fileName, int lineNumber) where T : class
	{
		if (!AssertImpl.NotNull(value))
		{
			AssertImpl.InvokeAssertionNotNull(assertionType, valueText, functionName, fileName, lineNumber);
		}
	}

	[Conditional("ENABLE_ASSERTS")]
	public static void NotNull<T>([NotNull] T value, [CallerArgumentExpression("value")] string valueText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0) where T : class
	{
		NotNullImpl(AssertionType.UserAssert, value, valueText, functionName, fileName, lineNumber);
	}

	[Conditional("ENABLE_ASSERTS")]
	internal static void SdkNotNull<T>([NotNull] T value, [CallerArgumentExpression("value")] string valueText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0) where T : class
	{
		NotNullImpl(AssertionType.SdkAssert, value, valueText, functionName, fileName, lineNumber);
	}

	[Conditional("ENABLE_ASSERTS")]
	internal static void SdkRequiresNotNull<T>([NotNull] T value, [CallerArgumentExpression("value")] string valueText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0) where T : class
	{
		NotNullImpl(AssertionType.SdkRequires, value, valueText, functionName, fileName, lineNumber);
	}

	private static void NotNullImpl<T>(AssertionType assertionType, [NotNull] ref T value, string valueText, string functionName, string fileName, int lineNumber)
	{
		if (!AssertImpl.NotNull(ref value))
		{
			AssertImpl.InvokeAssertionNotNull(assertionType, valueText, functionName, fileName, lineNumber);
		}
	}

	[Conditional("ENABLE_ASSERTS")]
	public static void NotNull<T>([NotNull] ref T value, [CallerArgumentExpression("value")] string valueText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0)
	{
		NotNullImpl(AssertionType.UserAssert, ref value, valueText, functionName, fileName, lineNumber);
	}

	[Conditional("ENABLE_ASSERTS")]
	internal static void SdkNotNull<T>([NotNull] ref T value, [CallerArgumentExpression("value")] string valueText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0)
	{
		NotNullImpl(AssertionType.SdkAssert, ref value, valueText, functionName, fileName, lineNumber);
	}

	[Conditional("ENABLE_ASSERTS")]
	internal static void SdkRequiresNotNull<T>([NotNull] ref T value, [CallerArgumentExpression("value")] string valueText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0)
	{
		NotNullImpl(AssertionType.SdkRequires, ref value, valueText, functionName, fileName, lineNumber);
	}

	private static void NotNullOutImpl<T>(AssertionType assertionType, [NotNull] out T value, string valueText, string functionName, string fileName, int lineNumber)
	{
		global::System.Runtime.CompilerServices.Unsafe.SkipInit<T>(ref value);
	}

	public static void NotNullOut<T>([NotNull] out T value, [CallerArgumentExpression("value")] string valueText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0)
	{
		NotNullOutImpl<T>(AssertionType.UserAssert, out value, valueText, functionName, fileName, lineNumber);
	}

	internal static void SdkNotNullOut<T>([NotNull] out T value, [CallerArgumentExpression("value")] string valueText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0)
	{
		NotNullOutImpl<T>(AssertionType.SdkAssert, out value, valueText, functionName, fileName, lineNumber);
	}

	internal static void SdkRequiresNotNullOut<T>([NotNull] out T value, [CallerArgumentExpression("value")] string valueText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0)
	{
		NotNullOutImpl<T>(AssertionType.SdkRequires, out value, valueText, functionName, fileName, lineNumber);
	}

	private static void NotNullImpl<T>(AssertionType assertionType, global::System.Span<T> value, string valueText, string functionName, string fileName, int lineNumber)
	{
		if (!AssertImpl.NotNull(value))
		{
			AssertImpl.InvokeAssertionNotNull(assertionType, valueText, functionName, fileName, lineNumber);
		}
	}

	[Conditional("ENABLE_ASSERTS")]
	public static void NotNull<T>(global::System.Span<T> value, [CallerArgumentExpression("value")] string valueText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0)
	{
		NotNullImpl(AssertionType.UserAssert, value, valueText, functionName, fileName, lineNumber);
	}

	[Conditional("ENABLE_ASSERTS")]
	internal static void SdkNotNull<T>(global::System.Span<T> value, [CallerArgumentExpression("value")] string valueText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0)
	{
		NotNullImpl(AssertionType.SdkAssert, value, valueText, functionName, fileName, lineNumber);
	}

	[Conditional("ENABLE_ASSERTS")]
	internal static void SdkRequiresNotNull<T>(global::System.Span<T> value, [CallerArgumentExpression("value")] string valueText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0)
	{
		NotNullImpl(AssertionType.SdkRequires, value, valueText, functionName, fileName, lineNumber);
	}

	private static void NotNullImpl<T>(AssertionType assertionType, global::System.ReadOnlySpan<T> value, string valueText, string functionName, string fileName, int lineNumber)
	{
		if (!AssertImpl.NotNull(value))
		{
			AssertImpl.InvokeAssertionNotNull(assertionType, valueText, functionName, fileName, lineNumber);
		}
	}

	[Conditional("ENABLE_ASSERTS")]
	public static void NotNull<T>(global::System.ReadOnlySpan<T> value, [CallerArgumentExpression("value")] string valueText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0)
	{
		NotNullImpl(AssertionType.UserAssert, value, valueText, functionName, fileName, lineNumber);
	}

	[Conditional("ENABLE_ASSERTS")]
	internal static void SdkNotNull<T>(global::System.ReadOnlySpan<T> value, [CallerArgumentExpression("value")] string valueText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0)
	{
		NotNullImpl(AssertionType.SdkAssert, value, valueText, functionName, fileName, lineNumber);
	}

	[Conditional("ENABLE_ASSERTS")]
	internal static void SdkRequiresNotNull<T>(global::System.ReadOnlySpan<T> value, [CallerArgumentExpression("value")] string valueText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0)
	{
		NotNullImpl(AssertionType.SdkRequires, value, valueText, functionName, fileName, lineNumber);
	}

	private static void NotNullImpl<T>(AssertionType assertionType, in UniqueRef<T> value, string valueText, string functionName, string fileName, int lineNumber) where T : class, global::System.IDisposable
	{
		if (!AssertImpl.NotNull(in value))
		{
			AssertImpl.InvokeAssertionNotNull(assertionType, valueText, functionName, fileName, lineNumber);
		}
	}

	[Conditional("ENABLE_ASSERTS")]
	public static void NotNull<T>(in UniqueRef<T> value, [CallerArgumentExpression("value")] string valueText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0) where T : class, global::System.IDisposable
	{
		NotNullImpl(AssertionType.UserAssert, in value, valueText, functionName, fileName, lineNumber);
	}

	[Conditional("ENABLE_ASSERTS")]
	internal static void SdkNotNull<T>(in UniqueRef<T> value, [CallerArgumentExpression("value")] string valueText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0) where T : class, global::System.IDisposable
	{
		NotNullImpl(AssertionType.SdkAssert, in value, valueText, functionName, fileName, lineNumber);
	}

	[Conditional("ENABLE_ASSERTS")]
	internal static void SdkRequiresNotNull<T>(in UniqueRef<T> value, [CallerArgumentExpression("value")] string valueText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0) where T : class, global::System.IDisposable
	{
		NotNullImpl(AssertionType.SdkRequires, in value, valueText, functionName, fileName, lineNumber);
	}

	private static void NotNullImpl<T>(AssertionType assertionType, [In][RequiresLocation] ref SharedRef<T> value, string valueText, string functionName, string fileName, int lineNumber) where T : class, global::System.IDisposable
	{
		if (!AssertImpl.NotNull(in value))
		{
			AssertImpl.InvokeAssertionNotNull(assertionType, valueText, functionName, fileName, lineNumber);
		}
	}

	[Conditional("ENABLE_ASSERTS")]
	public static void NotNull<T>(in SharedRef<T> value, [CallerArgumentExpression("value")] string valueText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0) where T : class, global::System.IDisposable
	{
		NotNullImpl(AssertionType.UserAssert, ref value, valueText, functionName, fileName, lineNumber);
	}

	[Conditional("ENABLE_ASSERTS")]
	internal static void SdkNotNull<T>(in SharedRef<T> value, [CallerArgumentExpression("value")] string valueText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0) where T : class, global::System.IDisposable
	{
		NotNullImpl(AssertionType.SdkAssert, ref value, valueText, functionName, fileName, lineNumber);
	}

	[Conditional("ENABLE_ASSERTS")]
	internal static void SdkRequiresNotNull<T>(in SharedRef<T> value, [CallerArgumentExpression("value")] string valueText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0) where T : class, global::System.IDisposable
	{
		NotNullImpl(AssertionType.SdkRequires, ref value, valueText, functionName, fileName, lineNumber);
	}

	private static void NullImpl<T>(AssertionType assertionType, T value, string valueText, string functionName, string fileName, int lineNumber) where T : class
	{
		if (!AssertImpl.Null(value))
		{
			AssertImpl.InvokeAssertionNull(assertionType, valueText, functionName, fileName, lineNumber);
		}
	}

	[Conditional("ENABLE_ASSERTS")]
	public static void Null<T>(T value, [CallerArgumentExpression("value")] string valueText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0) where T : class
	{
		NullImpl(AssertionType.UserAssert, value, valueText, functionName, fileName, lineNumber);
	}

	[Conditional("ENABLE_ASSERTS")]
	internal static void SdkNull<T>(T value, [CallerArgumentExpression("value")] string valueText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0) where T : class
	{
		NullImpl(AssertionType.SdkAssert, value, valueText, functionName, fileName, lineNumber);
	}

	[Conditional("ENABLE_ASSERTS")]
	internal static void SdkRequiresNull<T>(T value, [CallerArgumentExpression("value")] string valueText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0) where T : class
	{
		NullImpl(AssertionType.SdkRequires, value, valueText, functionName, fileName, lineNumber);
	}

	private static void NullImpl<T>(AssertionType assertionType, ref T value, string valueText, string functionName, string fileName, int lineNumber)
	{
		if (!AssertImpl.Null(ref value))
		{
			AssertImpl.InvokeAssertionNull(assertionType, valueText, functionName, fileName, lineNumber);
		}
	}

	[Conditional("ENABLE_ASSERTS")]
	public static void Null<T>(ref T value, [CallerArgumentExpression("value")] string valueText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0)
	{
		NullImpl(AssertionType.UserAssert, ref value, valueText, functionName, fileName, lineNumber);
	}

	[Conditional("ENABLE_ASSERTS")]
	internal static void SdkNull<T>(ref T value, [CallerArgumentExpression("value")] string valueText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0)
	{
		NullImpl(AssertionType.SdkAssert, ref value, valueText, functionName, fileName, lineNumber);
	}

	[Conditional("ENABLE_ASSERTS")]
	internal static void SdkRequiresNull<T>(ref T value, [CallerArgumentExpression("value")] string valueText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0)
	{
		NullImpl(AssertionType.SdkRequires, ref value, valueText, functionName, fileName, lineNumber);
	}

	private static void NullImpl<T>(AssertionType assertionType, [In][RequiresLocation] ref UniqueRef<T> value, string valueText, string functionName, string fileName, int lineNumber) where T : class, global::System.IDisposable
	{
		if (!AssertImpl.Null(in value))
		{
			AssertImpl.InvokeAssertionNotNull(assertionType, valueText, functionName, fileName, lineNumber);
		}
	}

	[Conditional("ENABLE_ASSERTS")]
	public static void Null<T>(in UniqueRef<T> value, [CallerArgumentExpression("value")] string valueText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0) where T : class, global::System.IDisposable
	{
		NullImpl(AssertionType.UserAssert, ref value, valueText, functionName, fileName, lineNumber);
	}

	[Conditional("ENABLE_ASSERTS")]
	internal static void SdkNull<T>(in UniqueRef<T> value, [CallerArgumentExpression("value")] string valueText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0) where T : class, global::System.IDisposable
	{
		NullImpl(AssertionType.SdkAssert, ref value, valueText, functionName, fileName, lineNumber);
	}

	[Conditional("ENABLE_ASSERTS")]
	internal static void SdkRequiresNull<T>(in UniqueRef<T> value, [CallerArgumentExpression("value")] string valueText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0) where T : class, global::System.IDisposable
	{
		NullImpl(AssertionType.SdkRequires, ref value, valueText, functionName, fileName, lineNumber);
	}

	private static void NullImpl<T>(AssertionType assertionType, [In][RequiresLocation] ref SharedRef<T> value, string valueText, string functionName, string fileName, int lineNumber) where T : class, global::System.IDisposable
	{
		if (!AssertImpl.Null(in value))
		{
			AssertImpl.InvokeAssertionNotNull(assertionType, valueText, functionName, fileName, lineNumber);
		}
	}

	[Conditional("ENABLE_ASSERTS")]
	public static void Null<T>(in SharedRef<T> value, [CallerArgumentExpression("value")] string valueText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0) where T : class, global::System.IDisposable
	{
		NullImpl(AssertionType.UserAssert, ref value, valueText, functionName, fileName, lineNumber);
	}

	[Conditional("ENABLE_ASSERTS")]
	internal static void SdkNull<T>(in SharedRef<T> value, [CallerArgumentExpression("value")] string valueText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0) where T : class, global::System.IDisposable
	{
		NullImpl(AssertionType.SdkAssert, ref value, valueText, functionName, fileName, lineNumber);
	}

	[Conditional("ENABLE_ASSERTS")]
	internal static void SdkRequiresNull<T>(in SharedRef<T> value, [CallerArgumentExpression("value")] string valueText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0) where T : class, global::System.IDisposable
	{
		NullImpl(AssertionType.SdkRequires, ref value, valueText, functionName, fileName, lineNumber);
	}

	private static void InRangeImpl<T>(AssertionType assertionType, T value, T lower, T upper, string valueText, string lowerText, string upperText, string functionName, string fileName, int lineNumber) where T : IComparisonOperators<T, T, bool>
	{
		if (!AssertImpl.WithinRange(value, lower, upper))
		{
			AssertImpl.InvokeAssertionInRange(assertionType, value, lower, upper, valueText, lowerText, upperText, functionName, fileName, lineNumber);
		}
	}

	[Conditional("ENABLE_ASSERTS")]
	public static void InRange<T>(T value, T lowerInclusive, T upperExclusive, [CallerArgumentExpression("value")] string valueText = "", [CallerArgumentExpression("lowerInclusive")] string lowerInclusiveText = "", [CallerArgumentExpression("upperExclusive")] string upperExclusiveText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0) where T : IComparisonOperators<T, T, bool>
	{
		InRangeImpl(AssertionType.UserAssert, value, lowerInclusive, upperExclusive, valueText, lowerInclusiveText, upperExclusiveText, functionName, fileName, lineNumber);
	}

	[Conditional("ENABLE_ASSERTS")]
	internal static void SdkInRange<T>(T value, T lowerInclusive, T upperExclusive, [CallerArgumentExpression("value")] string valueText = "", [CallerArgumentExpression("lowerInclusive")] string lowerInclusiveText = "", [CallerArgumentExpression("upperExclusive")] string upperExclusiveText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0) where T : IComparisonOperators<T, T, bool>
	{
		InRangeImpl(AssertionType.SdkAssert, value, lowerInclusive, upperExclusive, valueText, lowerInclusiveText, upperExclusiveText, functionName, fileName, lineNumber);
	}

	[Conditional("ENABLE_ASSERTS")]
	internal static void SdkRequiresInRange<T>(T value, T lowerInclusive, T upperExclusive, [CallerArgumentExpression("value")] string valueText = "", [CallerArgumentExpression("lowerInclusive")] string lowerInclusiveText = "", [CallerArgumentExpression("upperExclusive")] string upperExclusiveText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0) where T : IComparisonOperators<T, T, bool>
	{
		InRangeImpl(AssertionType.SdkRequires, value, lowerInclusive, upperExclusive, valueText, lowerInclusiveText, upperExclusiveText, functionName, fileName, lineNumber);
	}

	private static void WithinMinMaxImpl<T>(AssertionType assertionType, T value, T min, T max, string valueText, string minText, string maxText, string functionName, string fileName, int lineNumber) where T : IComparisonOperators<T, T, bool>
	{
		if (!AssertImpl.WithinMinMax(value, min, max))
		{
			AssertImpl.InvokeAssertionWithinMinMax(assertionType, value, min, max, valueText, minText, maxText, functionName, fileName, lineNumber);
		}
	}

	[Conditional("ENABLE_ASSERTS")]
	public static void WithinMinMax<T>(T value, T min, T max, [CallerArgumentExpression("value")] string valueText = "", [CallerArgumentExpression("min")] string minText = "", [CallerArgumentExpression("max")] string maxText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0) where T : IComparisonOperators<T, T, bool>
	{
		WithinMinMaxImpl(AssertionType.UserAssert, value, min, max, valueText, minText, maxText, functionName, fileName, lineNumber);
	}

	[Conditional("ENABLE_ASSERTS")]
	internal static void SdkWithinMinMax<T>(T value, T min, T max, [CallerArgumentExpression("value")] string valueText = "", [CallerArgumentExpression("min")] string minText = "", [CallerArgumentExpression("max")] string maxText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0) where T : IComparisonOperators<T, T, bool>
	{
		WithinMinMaxImpl(AssertionType.SdkAssert, value, min, max, valueText, minText, maxText, functionName, fileName, lineNumber);
	}

	[Conditional("ENABLE_ASSERTS")]
	internal static void SdkRequiresWithinMinMax<T>(T value, T min, T max, [CallerArgumentExpression("value")] string valueText = "", [CallerArgumentExpression("min")] string minText = "", [CallerArgumentExpression("max")] string maxText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0) where T : IComparisonOperators<T, T, bool>
	{
		WithinMinMaxImpl(AssertionType.SdkRequires, value, min, max, valueText, minText, maxText, functionName, fileName, lineNumber);
	}

	private static void EqualImpl<T>(AssertionType assertionType, T lhs, T rhs, string lhsText, string rhsText, string functionName, string fileName, int lineNumber) where T : IEquatable<T>
	{
		if (!AssertImpl.Equal(lhs, rhs))
		{
			AssertImpl.InvokeAssertionEqual(assertionType, lhs, rhs, lhsText, rhsText, functionName, fileName, lineNumber);
		}
	}

	[Conditional("ENABLE_ASSERTS")]
	public static void Equal<T>(T lhs, T rhs, [CallerArgumentExpression("lhs")] string lhsText = "", [CallerArgumentExpression("rhs")] string rhsText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0) where T : IEquatable<T>
	{
		EqualImpl(AssertionType.UserAssert, lhs, rhs, lhsText, rhsText, functionName, fileName, lineNumber);
	}

	[Conditional("ENABLE_ASSERTS")]
	internal static void SdkEqual<T>(T lhs, T rhs, [CallerArgumentExpression("lhs")] string lhsText = "", [CallerArgumentExpression("rhs")] string rhsText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0) where T : IEquatable<T>
	{
		EqualImpl(AssertionType.SdkAssert, lhs, rhs, lhsText, rhsText, functionName, fileName, lineNumber);
	}

	[Conditional("ENABLE_ASSERTS")]
	internal static void SdkRequiresEqual<T>(T lhs, T rhs, [CallerArgumentExpression("lhs")] string lhsText = "", [CallerArgumentExpression("rhs")] string rhsText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0) where T : IEquatable<T>
	{
		EqualImpl(AssertionType.SdkRequires, lhs, rhs, lhsText, rhsText, functionName, fileName, lineNumber);
	}

	private static void EqualImpl<T>(AssertionType assertionType, ref T lhs, ref T rhs, string lhsText, string rhsText, string functionName, string fileName, int lineNumber) where T : IEquatable<T>
	{
		if (!AssertImpl.Equal(ref lhs, ref rhs))
		{
			AssertImpl.InvokeAssertionEqual(assertionType, lhs, rhs, lhsText, rhsText, functionName, fileName, lineNumber);
		}
	}

	[Conditional("ENABLE_ASSERTS")]
	public static void Equal<T>(ref T lhs, ref T rhs, [CallerArgumentExpression("lhs")] string lhsText = "", [CallerArgumentExpression("rhs")] string rhsText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0) where T : IEquatable<T>
	{
		EqualImpl(AssertionType.UserAssert, ref lhs, ref rhs, lhsText, rhsText, functionName, fileName, lineNumber);
	}

	[Conditional("ENABLE_ASSERTS")]
	internal static void SdkEqual<T>(ref T lhs, ref T rhs, [CallerArgumentExpression("lhs")] string lhsText = "", [CallerArgumentExpression("rhs")] string rhsText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0) where T : IEquatable<T>
	{
		EqualImpl(AssertionType.SdkAssert, ref lhs, ref rhs, lhsText, rhsText, functionName, fileName, lineNumber);
	}

	[Conditional("ENABLE_ASSERTS")]
	internal static void SdkRequiresEqual<T>(ref T lhs, ref T rhs, [CallerArgumentExpression("lhs")] string lhsText = "", [CallerArgumentExpression("rhs")] string rhsText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0) where T : IEquatable<T>
	{
		EqualImpl(AssertionType.SdkRequires, ref lhs, ref rhs, lhsText, rhsText, functionName, fileName, lineNumber);
	}

	private static void NotEqualImpl<T>(AssertionType assertionType, T lhs, T rhs, string lhsText, string rhsText, string functionName, string fileName, int lineNumber) where T : IEquatable<T>
	{
		if (!AssertImpl.NotEqual(lhs, rhs))
		{
			AssertImpl.InvokeAssertionNotEqual(assertionType, lhs, rhs, lhsText, rhsText, functionName, fileName, lineNumber);
		}
	}

	[Conditional("ENABLE_ASSERTS")]
	public static void NotEqual<T>(T lhs, T rhs, [CallerArgumentExpression("lhs")] string lhsText = "", [CallerArgumentExpression("rhs")] string rhsText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0) where T : IEquatable<T>
	{
		NotEqualImpl(AssertionType.UserAssert, lhs, rhs, lhsText, rhsText, functionName, fileName, lineNumber);
	}

	[Conditional("ENABLE_ASSERTS")]
	internal static void SdkNotEqual<T>(T lhs, T rhs, [CallerArgumentExpression("lhs")] string lhsText = "", [CallerArgumentExpression("rhs")] string rhsText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0) where T : IEquatable<T>
	{
		NotEqualImpl(AssertionType.SdkAssert, lhs, rhs, lhsText, rhsText, functionName, fileName, lineNumber);
	}

	[Conditional("ENABLE_ASSERTS")]
	internal static void SdkRequiresNotEqual<T>(T lhs, T rhs, [CallerArgumentExpression("lhs")] string lhsText = "", [CallerArgumentExpression("rhs")] string rhsText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0) where T : IEquatable<T>
	{
		NotEqualImpl(AssertionType.SdkRequires, lhs, rhs, lhsText, rhsText, functionName, fileName, lineNumber);
	}

	private static void NotEqualImpl<T>(AssertionType assertionType, ref T lhs, ref T rhs, string lhsText, string rhsText, string functionName, string fileName, int lineNumber) where T : IEquatable<T>
	{
		if (!AssertImpl.NotEqual(ref lhs, ref rhs))
		{
			AssertImpl.InvokeAssertionNotEqual(assertionType, lhs, rhs, lhsText, rhsText, functionName, fileName, lineNumber);
		}
	}

	[Conditional("ENABLE_ASSERTS")]
	public static void NotEqual<T>(ref T lhs, ref T rhs, [CallerArgumentExpression("lhs")] string lhsText = "", [CallerArgumentExpression("rhs")] string rhsText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0) where T : IEquatable<T>
	{
		NotEqualImpl(AssertionType.UserAssert, ref lhs, ref rhs, lhsText, rhsText, functionName, fileName, lineNumber);
	}

	[Conditional("ENABLE_ASSERTS")]
	internal static void SdkNotEqual<T>(ref T lhs, ref T rhs, [CallerArgumentExpression("lhs")] string lhsText = "", [CallerArgumentExpression("rhs")] string rhsText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0) where T : IEquatable<T>
	{
		NotEqualImpl(AssertionType.SdkAssert, ref lhs, ref rhs, lhsText, rhsText, functionName, fileName, lineNumber);
	}

	[Conditional("ENABLE_ASSERTS")]
	internal static void SdkRequiresNotEqual<T>(ref T lhs, ref T rhs, [CallerArgumentExpression("lhs")] string lhsText = "", [CallerArgumentExpression("rhs")] string rhsText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0) where T : IEquatable<T>
	{
		NotEqualImpl(AssertionType.SdkRequires, ref lhs, ref rhs, lhsText, rhsText, functionName, fileName, lineNumber);
	}

	private static void LessImpl<T>(AssertionType assertionType, T lhs, T rhs, string lhsText, string rhsText, string functionName, string fileName, int lineNumber) where T : IComparable<T>
	{
		if (!AssertImpl.Less(lhs, rhs))
		{
			AssertImpl.InvokeAssertionLess(assertionType, lhs, rhs, lhsText, rhsText, functionName, fileName, lineNumber);
		}
	}

	[Conditional("ENABLE_ASSERTS")]
	public static void Less<T>(T lhs, T rhs, [CallerArgumentExpression("lhs")] string lhsText = "", [CallerArgumentExpression("rhs")] string rhsText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0) where T : IComparable<T>
	{
		LessImpl(AssertionType.UserAssert, lhs, rhs, lhsText, rhsText, functionName, fileName, lineNumber);
	}

	[Conditional("ENABLE_ASSERTS")]
	internal static void SdkLess<T>(T lhs, T rhs, [CallerArgumentExpression("lhs")] string lhsText = "", [CallerArgumentExpression("rhs")] string rhsText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0) where T : IComparable<T>
	{
		LessImpl(AssertionType.SdkAssert, lhs, rhs, lhsText, rhsText, functionName, fileName, lineNumber);
	}

	[Conditional("ENABLE_ASSERTS")]
	internal static void SdkRequiresLess<T>(T lhs, T rhs, [CallerArgumentExpression("lhs")] string lhsText = "", [CallerArgumentExpression("rhs")] string rhsText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0) where T : IComparable<T>
	{
		LessImpl(AssertionType.SdkRequires, lhs, rhs, lhsText, rhsText, functionName, fileName, lineNumber);
	}

	private static void LessEqualImpl<T>(AssertionType assertionType, T lhs, T rhs, string lhsText, string rhsText, string functionName, string fileName, int lineNumber) where T : IComparable<T>
	{
		if (!AssertImpl.LessEqual(lhs, rhs))
		{
			AssertImpl.InvokeAssertionLessEqual(assertionType, lhs, rhs, lhsText, rhsText, functionName, fileName, lineNumber);
		}
	}

	[Conditional("ENABLE_ASSERTS")]
	public static void LessEqual<T>(T lhs, T rhs, [CallerArgumentExpression("lhs")] string lhsText = "", [CallerArgumentExpression("rhs")] string rhsText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0) where T : IComparable<T>
	{
		LessEqualImpl(AssertionType.UserAssert, lhs, rhs, lhsText, rhsText, functionName, fileName, lineNumber);
	}

	[Conditional("ENABLE_ASSERTS")]
	internal static void SdkLessEqual<T>(T lhs, T rhs, [CallerArgumentExpression("lhs")] string lhsText = "", [CallerArgumentExpression("rhs")] string rhsText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0) where T : IComparable<T>
	{
		LessEqualImpl(AssertionType.SdkAssert, lhs, rhs, lhsText, rhsText, functionName, fileName, lineNumber);
	}

	[Conditional("ENABLE_ASSERTS")]
	internal static void SdkRequiresLessEqual<T>(T lhs, T rhs, [CallerArgumentExpression("lhs")] string lhsText = "", [CallerArgumentExpression("rhs")] string rhsText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0) where T : IComparable<T>
	{
		LessEqualImpl(AssertionType.SdkRequires, lhs, rhs, lhsText, rhsText, functionName, fileName, lineNumber);
	}

	private static void GreaterImpl<T>(AssertionType assertionType, T lhs, T rhs, string lhsText, string rhsText, string functionName, string fileName, int lineNumber) where T : IComparable<T>
	{
		if (!AssertImpl.Greater(lhs, rhs))
		{
			AssertImpl.InvokeAssertionGreater(assertionType, lhs, rhs, lhsText, rhsText, functionName, fileName, lineNumber);
		}
	}

	[Conditional("ENABLE_ASSERTS")]
	public static void Greater<T>(T lhs, T rhs, [CallerArgumentExpression("lhs")] string lhsText = "", [CallerArgumentExpression("rhs")] string rhsText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0) where T : IComparable<T>
	{
		GreaterImpl(AssertionType.UserAssert, lhs, rhs, lhsText, rhsText, functionName, fileName, lineNumber);
	}

	[Conditional("ENABLE_ASSERTS")]
	internal static void SdkGreater<T>(T lhs, T rhs, [CallerArgumentExpression("lhs")] string lhsText = "", [CallerArgumentExpression("rhs")] string rhsText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0) where T : IComparable<T>
	{
		GreaterImpl(AssertionType.SdkAssert, lhs, rhs, lhsText, rhsText, functionName, fileName, lineNumber);
	}

	[Conditional("ENABLE_ASSERTS")]
	internal static void SdkRequiresGreater<T>(T lhs, T rhs, [CallerArgumentExpression("lhs")] string lhsText = "", [CallerArgumentExpression("rhs")] string rhsText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0) where T : IComparable<T>
	{
		GreaterImpl(AssertionType.SdkRequires, lhs, rhs, lhsText, rhsText, functionName, fileName, lineNumber);
	}

	private static void GreaterEqualImpl<T>(AssertionType assertionType, T lhs, T rhs, string lhsText, string rhsText, string functionName, string fileName, int lineNumber) where T : IComparable<T>
	{
		if (!AssertImpl.GreaterEqual(lhs, rhs))
		{
			AssertImpl.InvokeAssertionGreaterEqual(assertionType, lhs, rhs, lhsText, rhsText, functionName, fileName, lineNumber);
		}
	}

	[Conditional("ENABLE_ASSERTS")]
	public static void GreaterEqual<T>(T lhs, T rhs, [CallerArgumentExpression("lhs")] string lhsText = "", [CallerArgumentExpression("rhs")] string rhsText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0) where T : IComparable<T>
	{
		GreaterEqualImpl(AssertionType.UserAssert, lhs, rhs, lhsText, rhsText, functionName, fileName, lineNumber);
	}

	[Conditional("ENABLE_ASSERTS")]
	internal static void SdkGreaterEqual<T>(T lhs, T rhs, [CallerArgumentExpression("lhs")] string lhsText = "", [CallerArgumentExpression("rhs")] string rhsText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0) where T : IComparable<T>
	{
		GreaterEqualImpl(AssertionType.SdkAssert, lhs, rhs, lhsText, rhsText, functionName, fileName, lineNumber);
	}

	[Conditional("ENABLE_ASSERTS")]
	internal static void SdkRequiresGreaterEqual<T>(T lhs, T rhs, [CallerArgumentExpression("lhs")] string lhsText = "", [CallerArgumentExpression("rhs")] string rhsText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0) where T : IComparable<T>
	{
		GreaterEqualImpl(AssertionType.SdkRequires, lhs, rhs, lhsText, rhsText, functionName, fileName, lineNumber);
	}

	private static void AlignedImpl<T>(AssertionType assertionType, T value, int alignment, string valueText, string alignmentText, string functionName, string fileName, int lineNumber) where T : IBinaryNumber<T>
	{
		if (!AssertImpl.IsAligned(value, alignment))
		{
			AssertImpl.InvokeAssertionAligned(assertionType, value, alignment, valueText, alignmentText, functionName, fileName, lineNumber);
		}
	}

	[Conditional("ENABLE_ASSERTS")]
	public static void Aligned<T>(T value, int alignment, [CallerArgumentExpression("value")] string valueText = "", [CallerArgumentExpression("alignment")] string alignmentText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0) where T : IBinaryNumber<T>
	{
		AlignedImpl(AssertionType.UserAssert, value, alignment, valueText, alignmentText, functionName, fileName, lineNumber);
	}

	[Conditional("ENABLE_ASSERTS")]
	internal static void SdkAligned<T>(T value, int alignment, [CallerArgumentExpression("value")] string valueText = "", [CallerArgumentExpression("alignment")] string alignmentText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0) where T : IBinaryNumber<T>
	{
		AlignedImpl(AssertionType.SdkAssert, value, alignment, valueText, alignmentText, functionName, fileName, lineNumber);
	}

	[Conditional("ENABLE_ASSERTS")]
	internal static void SdkRequiresAligned<T>(T value, int alignment, [CallerArgumentExpression("value")] string valueText = "", [CallerArgumentExpression("alignment")] string alignmentText = "", [CallerMemberName] string functionName = "", [CallerFilePath] string fileName = "", [CallerLineNumber] int lineNumber = 0) where T : IBinaryNumber<T>
	{
		AlignedImpl(AssertionType.SdkRequires, value, alignment, valueText, alignmentText, functionName, fileName, lineNumber);
	}
}
