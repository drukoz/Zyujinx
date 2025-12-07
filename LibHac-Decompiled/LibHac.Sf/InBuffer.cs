using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;

namespace LibHac.Sf;

[Obsolete("Types with embedded references are not supported in this version of your compiler.", true)]
[CompilerFeatureRequired("RefStructs")]
public readonly ref struct InBuffer
{
	private readonly global::System.ReadOnlySpan<byte> _buffer;

	public int Size => _buffer.Length;

	public global::System.ReadOnlySpan<byte> Buffer => _buffer;

	public bool IsNull => global::System.Runtime.CompilerServices.Unsafe.IsNullRef<byte>(ref MemoryMarshal.GetReference<byte>(_buffer));

	public InBuffer(global::System.ReadOnlySpan<byte> buffer)
	{
		_buffer = buffer;
	}

	public ref readonly T As<T>() where T : unmanaged
	{
		return ref SpanHelpers.AsReadOnlyStruct<T>(_buffer);
	}

	public global::System.ReadOnlySpan<T> AsSpan<T>() where T : unmanaged
	{
		return MemoryMarshal.Cast<byte, T>(_buffer);
	}

	[MethodImpl(256)]
	public static InBuffer FromSpan<T>(global::System.ReadOnlySpan<T> buffer) where T : unmanaged
	{
		return new InBuffer(MemoryMarshal.Cast<T, byte>(buffer));
	}

	[MethodImpl(256)]
	public static InBuffer FromStruct<T>([In][RequiresLocation] ref T value) where T : unmanaged
	{
		return new InBuffer(SpanHelpers.AsReadOnlyByteSpan(ref value));
	}
}
