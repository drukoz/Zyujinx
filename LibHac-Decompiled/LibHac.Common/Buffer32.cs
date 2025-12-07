using System;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Util;

namespace LibHac.Common;

[StructLayout(0, Size = 32)]
[DefaultMember("Item")]
public struct Buffer32
{
	[DebuggerBrowsable(/*Could not decode attribute arguments.*/)]
	private ulong _dummy0;

	[DebuggerBrowsable(/*Could not decode attribute arguments.*/)]
	private ulong _dummy1;

	[DebuggerBrowsable(/*Could not decode attribute arguments.*/)]
	private ulong _dummy2;

	[DebuggerBrowsable(/*Could not decode attribute arguments.*/)]
	private ulong _dummy3;

	public byte this[int i]
	{
		get
		{
			return Bytes[i];
		}
		set
		{
			Bytes[i] = value;
		}
	}

	[UnscopedRef]
	public global::System.Span<byte> Bytes => SpanHelpers.AsByteSpan(ref this);

	[MethodImpl(256)]
	public static implicit operator global::System.Span<byte>(in Buffer32 value)
	{
		return SpanHelpers.AsByteSpan(ref global::System.Runtime.CompilerServices.Unsafe.AsRef<Buffer32>(ref value));
	}

	[MethodImpl(256)]
	public static implicit operator global::System.ReadOnlySpan<byte>(in Buffer32 value)
	{
		return SpanHelpers.AsReadOnlyByteSpan(ref value);
	}

	[MethodImpl(256)]
	[UnscopedRef]
	public ref T As<T>() where T : unmanaged
	{
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		if (global::System.Runtime.CompilerServices.Unsafe.SizeOf<T>() > (uint)global::System.Runtime.CompilerServices.Unsafe.SizeOf<Buffer32>())
		{
			throw new ArgumentException();
		}
		return ref MemoryMarshal.GetReference<T>(AsSpan<T>());
	}

	[MethodImpl(256)]
	[UnscopedRef]
	public global::System.Span<T> AsSpan<T>() where T : unmanaged
	{
		return SpanHelpers.AsSpan<Buffer32, T>(ref this);
	}

	[MethodImpl(256)]
	[UnscopedRef]
	public readonly global::System.ReadOnlySpan<T> AsReadOnlySpan<T>() where T : unmanaged
	{
		return SpanHelpers.AsReadOnlySpan<Buffer32, T>(ref this);
	}

	public string ToString()
	{
		return Bytes.ToHexString();
	}
}
