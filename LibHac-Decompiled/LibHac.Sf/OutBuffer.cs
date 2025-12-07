using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;

namespace LibHac.Sf;

[Obsolete("Types with embedded references are not supported in this version of your compiler.", true)]
[CompilerFeatureRequired("RefStructs")]
public readonly ref struct OutBuffer
{
	private readonly global::System.Span<byte> _buffer;

	public int Size => _buffer.Length;

	public global::System.Span<byte> Buffer => _buffer;

	public bool IsNull => global::System.Runtime.CompilerServices.Unsafe.IsNullRef<byte>(ref MemoryMarshal.GetReference<byte>(_buffer));

	public OutBuffer(global::System.Span<byte> buffer)
	{
		_buffer = buffer;
	}

	public ref T As<T>() where T : unmanaged
	{
		return ref SpanHelpers.AsStruct<T>(_buffer);
	}

	public global::System.Span<T> AsSpan<T>() where T : unmanaged
	{
		return MemoryMarshal.Cast<byte, T>(_buffer);
	}

	[MethodImpl(256)]
	public static OutBuffer FromSpan<T>(global::System.Span<T> buffer) where T : unmanaged
	{
		return new OutBuffer(MemoryMarshal.Cast<T, byte>(buffer));
	}

	[MethodImpl(256)]
	public static OutBuffer FromStruct<T>(ref T value) where T : unmanaged
	{
		return new OutBuffer(SpanHelpers.AsByteSpan(ref value));
	}
}
