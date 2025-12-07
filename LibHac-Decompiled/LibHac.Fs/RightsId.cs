using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
using LibHac.Common.FixedArrays;
using LibHac.Util;

namespace LibHac.Fs;

[DebuggerDisplay("{DebugDisplay(),nq}")]
public struct RightsId : IEquatable<RightsId>
{
	public Array16<byte> Value;

	public unsafe RightsId(global::System.ReadOnlySpan<byte> value)
	{
		global::System.Runtime.CompilerServices.Unsafe.SkipInit<Array16<byte>>(ref Value);
		global::System.Span<ulong> span = MemoryMarshal.Cast<byte, ulong>(_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array16<byte>, byte>(ref Value, 16));
		global::System.ReadOnlySpan<ulong> readOnlySpan = MemoryMarshal.Cast<byte, ulong>(value);
		span[1] = *(ulong*)readOnlySpan[1];
		span[0] = *(ulong*)readOnlySpan[0];
	}

	public override readonly string ToString()
	{
		return _003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array16<byte>, byte>(in Value, 16).ToHexString();
	}

	public readonly string DebugDisplay()
	{
		global::System.ReadOnlySpan<byte> bytes = _003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array16<byte>, byte>(in Value, 16).Slice(0, 8);
		global::System.ReadOnlySpan<byte> bytes2 = _003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array16<byte>, byte>(in Value, 16).Slice(8, 8);
		return bytes.ToHexString() + " " + bytes2.ToHexString();
	}

	public readonly bool Equals(RightsId other)
	{
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		return global::System.Runtime.CompilerServices.Unsafe.As<Array16<byte>, Vector128<byte>>(ref global::System.Runtime.CompilerServices.Unsafe.AsRef<Array16<byte>>(ref Value)).Equals(global::System.Runtime.CompilerServices.Unsafe.As<Array16<byte>, Vector128<byte>>(ref other.Value));
	}

	public override readonly bool Equals(object obj)
	{
		if (obj is RightsId other)
		{
			return Equals(other);
		}
		return false;
	}

	public unsafe override readonly int GetHashCode()
	{
		global::System.ReadOnlySpan<ulong> readOnlySpan = MemoryMarshal.Cast<byte, ulong>(_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array16<byte>, byte>(in Value, 16));
		return HashCode.Combine<ulong, ulong>(*(ulong*)readOnlySpan[0], *(ulong*)readOnlySpan[1]);
	}

	public static bool operator ==(RightsId left, RightsId right)
	{
		return left.Equals(right);
	}

	public static bool operator !=(RightsId left, RightsId right)
	{
		return !left.Equals(right);
	}
}
