using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Diag;

namespace LibHac;

/// <summary>
/// Represents a code used to report the result of a function.
/// </summary>
[Serializable]
[DebuggerDisplay("{ToStringWithName(),nq}")]
public readonly struct Result : IEquatable<Result>
{
	/// <summary>
	/// Represents a range of <see cref="T:LibHac.Result" />s.
	/// This range is defined by a single module value and a range of description values.
	/// See the documentation remarks for additional information.
	/// </summary>
	/// <remarks>
	/// Due to C# not having templates, we can't define results like Horizon and Atmosphere do.
	/// Compared to those Result classes, this struct generates identical code and uses identical syntax.
	/// <br />A Result definition should look like this: <c>public static Result.Base PathNotFound =&gt; new Result.Base(ModuleFs, 1);</c>
	/// <br />Being a computed property like this will allow the compiler to do constant propagation to optimize comparisons.
	/// <br /><br />This is an example of how a Result should be returned from a function: <c>return PathNotFound.Log();</c>
	/// <br />The <see cref="M:LibHac.Result.Log" /> method will return the <see cref="T:LibHac.Result" /> for the specified <see cref="T:LibHac.Result.Base" />, and
	/// will optionally log the returned Result when running in debug mode for easier debugging. All Result logging functionality
	/// is removed from release builds.
	/// If the <see cref="T:LibHac.Result" /> is not being used as a return value, <see cref="P:LibHac.Result.Base.Value" /> will get the Result without logging anything.
	/// <br /><br /><see cref="M:LibHac.Result.Base.Includes(LibHac.Result)" /> is used to check if a provided <see cref="T:LibHac.Result" /> is contained within the range of the <see cref="T:LibHac.Result.Base" />.
	/// If the <see cref="T:LibHac.Result.Base" /> is a computed property as shown above, the compiler will be able to properly optimize the code.
	/// The following pairs of lines will produce the same code given <c>Result result;</c>
	/// <code>
	/// bool a1 = ResultFs.TargetNotFound.Includes(result); // Comparing a single value
	/// bool a2 = result.Value == 0x7D402;
	///
	/// bool b1 = ResultFs.InsufficientFreeSpace.Includes(result); // Comparing a range of values
	/// bool b2 = return result.Module == 2 &amp;&amp; (result.Description - 30 &lt;= 45 - 30);
	/// </code>
	/// Unfortunately RyuJIT will not automatically inline the property when the compiled CIL is 16 bytes or larger as in cases like
	/// <c>new Result.Base(ModuleFs, 2000, 2499)</c>. The property will need to have the aggressive inlining flag set like so:
	/// <c>public static Result.Base SdCardAccessFailed { [MethodImpl(MethodImplOptions.AggressiveInlining)] get =&gt; new Result.Base(ModuleFs, 2000, 2499); }</c>
	/// </remarks>
	[DebuggerDisplay("{ToStringWithName(),nq}")]
	public readonly struct Base
	{
		/// <summary>
		/// A <see cref="T:LibHac.Result.Base" /> that can't be used as a <see cref="T:LibHac.Result" /> itself, but can check if its
		/// range includes other <see cref="T:LibHac.Result" />s.
		/// </summary>
		public readonly struct Abstract
		{
			private readonly ulong _value;

			public uint Module => GetBitsValueLong(_value, 0, 9);

			public uint DescriptionRangeStart => GetBitsValueLong(_value, 9, 13);

			public uint DescriptionRangeEnd => GetBitsValueLong(_value, 22, 13);

			private Result Value => new Result((uint)_value);

			public Abstract(int module, int description)
				: this(module, description, description)
			{
			}

			public Abstract(int module, int descriptionStart, int descriptionEnd)
			{
				_value = SetBitsValueLong(module, 0, 9) | SetBitsValueLong(descriptionStart, 9, 13) | SetBitsValueLong(descriptionEnd, 22, 13);
			}

			/// <summary>
			/// Checks if the range of this <see cref="T:LibHac.Result.Base" /> includes the provided <see cref="T:LibHac.Result" />.
			/// </summary>
			/// <param name="result">The <see cref="T:LibHac.Result" /> to check.</param>
			/// <returns><see langword="true" /> if the range includes <paramref name="result" />. Otherwise, <see langword="false" />.</returns>
			[MethodImpl(256)]
			public bool Includes(Result result)
			{
				if (DescriptionRangeStart == DescriptionRangeEnd)
				{
					return result.Value == Value.Value;
				}
				if (result.Module == Module)
				{
					return result.Description - DescriptionRangeStart <= DescriptionRangeEnd - DescriptionRangeStart;
				}
				return false;
			}
		}

		private const int DescriptionEndBitsOffset = 22;

		private readonly ulong _value;

		public uint Module => GetBitsValueLong(_value, 0, 9);

		public uint DescriptionRangeStart => GetBitsValueLong(_value, 9, 13);

		public uint DescriptionRangeEnd => GetBitsValueLong(_value, 22, 13);

		/// <summary>
		/// The <see cref="T:LibHac.Result" /> representing the start of this result range.
		/// If returning a <see cref="T:LibHac.Result" /> from a function, use <see cref="M:LibHac.Result.Base.Log" /> instead.
		/// </summary>
		public Result Value => new Result((uint)_value);

		/// <summary>
		/// Creates a Result <see cref="T:LibHac.Result.Base" /> containing a single value.
		/// </summary>
		/// <param name="module">The module this result is from. Must be in the range 1 through 511.</param>
		/// <param name="description">The description value of the result. Must be in the range 0 through 8191.</param>
		public Base(int module, int description)
			: this(module, description, description)
		{
		}

		/// <summary>
		/// Creates a Result <see cref="T:LibHac.Result.Base" /> containing a range of values.
		/// </summary>
		/// <param name="module">The module this result is from. Must be in the range 1 through 511.</param>
		/// <param name="descriptionStart">The inclusive start description value of the range. Must be in the range 0 through 8191.</param>
		/// <param name="descriptionEnd">The inclusive end description value of the range. Must be in the range 0 through 8191.</param>
		public Base(int module, int descriptionStart, int descriptionEnd)
		{
			_value = SetBitsValueLong(module, 0, 9) | SetBitsValueLong(descriptionStart, 9, 13) | SetBitsValueLong(descriptionEnd, 22, 13);
		}

		public static implicit operator Result(Base @base)
		{
			return @base.Value;
		}

		/// <summary>
		/// Checks if the range of this <see cref="T:LibHac.Result.Base" /> includes the provided <see cref="T:LibHac.Result" />.
		/// </summary>
		/// <param name="result">The <see cref="T:LibHac.Result" /> to check.</param>
		/// <returns><see langword="true" /> if the range includes <paramref name="result" />. Otherwise, <see langword="false" />.</returns>
		[MethodImpl(256)]
		public bool Includes(Result result)
		{
			if (DescriptionRangeStart == DescriptionRangeEnd)
			{
				return result.Value == Value.Value;
			}
			if (result.Module == Module)
			{
				return result.Description - DescriptionRangeStart <= DescriptionRangeEnd - DescriptionRangeStart;
			}
			return false;
		}

		/// <summary>
		/// Performs no action in release mode.
		/// In debug mode, logs returned results using the <see cref="T:LibHac.Result.IResultLogger" /> set by <see cref="M:LibHac.Result.SetLogger(LibHac.Result.IResultLogger)" />.
		/// <br />Intended to always be used when returning a non-zero <see cref="T:LibHac.Result" />.
		/// <br /><br />Example:
		/// <code>return ResultFs.PathNotFound.Log();</code>
		/// </summary>
		/// <returns>The <see cref="T:LibHac.Result" /> representing the start of this result range.</returns>
		public Result Log()
		{
			return Value.Log();
		}

		/// <summary>
		/// In debug mode, logs converted results using the <see cref="T:LibHac.Result.IResultLogger" /> set by <see cref="M:LibHac.Result.SetLogger(LibHac.Result.IResultLogger)" />.
		/// </summary>
		/// <param name="originalResult">The original <see cref="T:LibHac.Result" /> value.</param>
		/// <returns>The <see cref="T:LibHac.Result" /> representing the start of this result range.</returns>
		public Result LogConverted(Result originalResult)
		{
			return Value.LogConverted(originalResult);
		}

		public Result Handle()
		{
			return Value.Handle();
		}

		public Result Rethrow()
		{
			return Value.Rethrow();
		}

		public Result Catch()
		{
			return Value.Catch();
		}

		public Result Miss()
		{
			return Value.Miss();
		}

		[MethodImpl(256)]
		private static uint GetBitsValueLong(ulong value, int bitsOffset, int bitsCount)
		{
			return (uint)((int)(value >> bitsOffset) & ~(-1 << bitsCount));
		}

		[MethodImpl(256)]
		private static ulong SetBitsValueLong(int value, int bitsOffset, int bitsCount)
		{
			return (ulong)(((uint)value & ~(-1L << bitsCount)) << bitsOffset);
		}
	}

	public interface IResultLogger
	{
		void LogResult(Result result);

		void LogConvertedResult(Result result, Result originalResult);
	}

	public interface IResultNameResolver
	{
		bool TryResolveName(Result result, out string name);
	}

	private const uint SuccessValue = 0u;

	private const int ModuleBitsOffset = 0;

	private const int ModuleBitsCount = 9;

	private const int ModuleBegin = 1;

	private const int ModuleEnd = 512;

	private const int DescriptionBitsOffset = 9;

	private const int DescriptionBitsCount = 13;

	private const int DescriptionBegin = 0;

	private const int DescriptionEnd = 8192;

	private const int ReservedBitsOffset = 22;

	private const int ReservedBitsCount = 10;

	private const int EndOffset = 32;

	private readonly uint _value;

	/// <summary>
	/// The <see cref="T:LibHac.Result" /> signifying success.
	/// </summary>
	public static Result Success => new Result(0u);

	[field: CompilerGenerated]
	private static IResultLogger Logger
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	private static IResultNameResolver NameResolver
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	} = new ResultNameResolver();


	public uint Module => GetBitsValue(_value, 0, 9);

	public uint Description => GetBitsValue(_value, 9, 13);

	public uint Value => GetBitsValue(_value, 0, 22);

	public string ErrorCode => $"{2000 + Module:d4}-{Description:d4}";

	/// <summary>
	/// Creates a new <see cref="T:LibHac.Result" /> from the internal result value.
	/// </summary>
	/// <param name="value">The value used internally by <see cref="T:LibHac.Result" />.</param>
	public Result(uint value)
	{
		_value = GetBitsValue(value, 0, 22);
	}

	/// <summary>
	/// Creates a new <see cref="T:LibHac.Result" /> from a module and description.
	/// </summary>
	/// <param name="module">The module this result is from. Must be in the range 1 through 511.</param>
	/// <param name="description">The description value of the result. Must be in the range 0 through 8191.</param>
	public Result(int module, int description)
	{
		_value = SetBitsValue(module, 0, 9) | SetBitsValue(description, 9, 13);
	}

	public bool IsSuccess()
	{
		return _value == 0;
	}

	public bool IsFailure()
	{
		return !IsSuccess();
	}

	/// <summary>
	/// Specifies that the <see cref="T:LibHac.Result" /> from a returned function is explicitly ignored.
	/// </summary>
	public void IgnoreResult()
	{
	}

	public void ThrowIfFailure()
	{
		if (IsFailure())
		{
			ThrowHelper.ThrowResult(this);
		}
	}

	/// <summary>
	/// Performs no action in release mode.
	/// In debug mode, logs returned results using the <see cref="T:LibHac.Result.IResultLogger" /> set by <see cref="M:LibHac.Result.SetLogger(LibHac.Result.IResultLogger)" />.
	/// <br />Intended to always be used when returning a non-zero <see cref="T:LibHac.Result" />.
	/// <br /><br />Example:
	/// <code>return result.Log();</code>
	/// </summary>
	/// <returns>The called <see cref="T:LibHac.Result" /> value.</returns>
	public Result Log()
	{
		return this;
	}

	/// <summary>
	/// In debug mode, logs converted results using the <see cref="T:LibHac.Result.IResultLogger" /> set by <see cref="M:LibHac.Result.SetLogger(LibHac.Result.IResultLogger)" />.
	/// </summary>
	/// <param name="originalResult">The original <see cref="T:LibHac.Result" /> value.</param>
	/// <returns>The called <see cref="T:LibHac.Result" /> value.</returns>
	public Result LogConverted(Result originalResult)
	{
		return this;
	}

	public Result Handle()
	{
		return this;
	}

	public Result Rethrow()
	{
		return this;
	}

	public Result Catch()
	{
		return this;
	}

	public Result Miss()
	{
		return this;
	}

	public Result Ret()
	{
		return this;
	}

	public bool TryGetResultName(out string name)
	{
		IResultNameResolver nameResolver = NameResolver;
		if (nameResolver == null)
		{
			UnsafeHelpers.SkipParamInit<string>(out name);
			return false;
		}
		return nameResolver.TryResolveName(this, out name);
	}

	/// <summary>
	/// If a <see cref="T:LibHac.Result.IResultNameResolver" /> has been set via <see cref="M:LibHac.Result.SetNameResolver(LibHac.Result.IResultNameResolver)" />, attempts to
	/// return the name and error code of this <see cref="T:LibHac.Result" />, otherwise it only returns <see cref="P:LibHac.Result.ErrorCode" />.
	/// </summary>
	/// <returns>If a name was found, the name and error code, otherwise just the error code.</returns>
	public string ToStringWithName()
	{
		if (TryGetResultName(out var name))
		{
			return name + " (" + ErrorCode + ")";
		}
		return ErrorCode;
	}

	public override string ToString()
	{
		if (!IsSuccess())
		{
			return ToStringWithName();
		}
		return "Success";
	}

	public override bool Equals(object obj)
	{
		if (obj is Result other)
		{
			return Equals(other);
		}
		return false;
	}

	public bool Equals(Result other)
	{
		return _value == other._value;
	}

	public override int GetHashCode()
	{
		return _value.GetHashCode();
	}

	public static bool operator ==(Result left, Result right)
	{
		return left.Equals(right);
	}

	public static bool operator !=(Result left, Result right)
	{
		return !left.Equals(right);
	}

	/// <summary>
	/// Sets a <see cref="T:LibHac.Result.IResultLogger" /> to be called when <see cref="M:LibHac.Result.Log" /> is called in debug mode.
	/// </summary>
	public static void SetLogger(IResultLogger logger)
	{
		Logger = logger;
	}

	/// <summary>
	/// Sets a <see cref="T:LibHac.Result.IResultNameResolver" /> that will be used by methods like <see cref="M:LibHac.Result.ToStringWithName" />
	/// or <see cref="M:LibHac.Result.TryGetResultName(System.String@)" /> to resolve the names of <see cref="T:LibHac.Result" />s.
	/// </summary>
	public static void SetNameResolver(IResultNameResolver nameResolver)
	{
		NameResolver = nameResolver;
	}

	[Conditional("DEBUG")]
	private void LogImpl()
	{
		Logger?.LogResult(this);
	}

	[Conditional("DEBUG")]
	private void LogConvertedImpl(Result originalResult)
	{
		Logger?.LogConvertedResult(this, originalResult);
	}

	[Conditional("DEBUG")]
	private void MissImpl()
	{
	}

	internal static T ConvertResultToReturnType<T>(Result result)
	{
		result.Miss();
		ConvertInvalidImpl(result);
		return default(T);
	}

	internal static void ConvertInvalidImpl(Result result)
	{
		OnUnhandledResult(result);
	}

	internal static void OnUnhandledResult(Result result)
	{
		Abort.DoAbortUnless(result.IsSuccess());
		throw new HorizonResultException(result, "Unhandled result.");
	}

	[MethodImpl(256)]
	private static uint GetBitsValue(uint value, int bitsOffset, int bitsCount)
	{
		return (value >> bitsOffset) & (uint)(~(-1 << bitsCount));
	}

	[MethodImpl(256)]
	private static uint SetBitsValue(int value, int bitsOffset, int bitsCount)
	{
		return (uint)((value & ~(-1 << bitsCount)) << bitsOffset);
	}
}
