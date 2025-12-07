using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Common.FixedArrays;
using LibHac.Fs;
using LibHac.Util;

namespace LibHac.FsSrv.Sf;

public readonly struct FspPath
{
	internal const int MaxLength = 768;

	private readonly Array769<byte> _value;

	[UnscopedRef]
	public global::System.ReadOnlySpan<byte> Str => SpanHelpers.AsReadOnlyByteSpan(ref _value);

	public static Result FromSpan(out FspPath fspPath, global::System.ReadOnlySpan<byte> path)
	{
		UnsafeHelpers.SkipParamInit<FspPath>(out fspPath);
		global::System.Span<byte> buffer = SpanHelpers.AsByteSpan(ref fspPath);
		buffer[768] = 0;
		U8StringBuilder sb = new U8StringBuilder(buffer);
		if (!sb.Append(path).Overflowed)
		{
			return Result.Success;
		}
		return ResultFs.TooLongPath.Log();
	}

	public static void CreateEmpty(out FspPath fspPath)
	{
		UnsafeHelpers.SkipParamInit<FspPath>(out fspPath);
		SpanHelpers.AsByteSpan(ref fspPath)[0] = 0;
	}

	[MethodImpl(256)]
	public static implicit operator U8Span(in FspPath value)
	{
		return new U8Span(SpanHelpers.AsReadOnlyByteSpan(ref value));
	}

	public string ToString()
	{
		return StringUtils.Utf8ZToString(Str);
	}
}
