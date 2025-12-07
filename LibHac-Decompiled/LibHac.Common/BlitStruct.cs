using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace LibHac.Common;

/// <summary>
/// Handles storing a blittable struct or a series of blittable structs in a byte array.
/// </summary>
/// <typeparam name="T">The element type.</typeparam>
public readonly struct BlitStruct<T> where T : unmanaged
{
	private readonly byte[] _buffer;

	public int Length => _buffer.Length / global::System.Runtime.CompilerServices.Unsafe.SizeOf<T>();

	/// <summary>
	/// A reference to the first element in this collection.
	/// </summary>
	public ref T Value => ref global::System.Runtime.CompilerServices.Unsafe.As<byte, T>(ref _buffer[0]);

	/// <summary>
	/// Returns a new <see cref="T:LibHac.Common.BlitStruct`1" /> with the element count set to 1.
	/// </summary>
	public static BlitStruct<T> Single => new BlitStruct<T>(1);

	/// <summary>
	/// Returns a <see cref="P:LibHac.Common.BlitStruct`1.Span" /> view of the elements in the current <see cref="T:LibHac.Common.BlitStruct`1" /> as type <typeparamref name="T" />.
	/// </summary>
	public global::System.Span<T> Span => MemoryMarshal.Cast<byte, T>(global::System.Span<byte>.op_Implicit(_buffer));

	/// <summary>
	/// Returns a <see cref="P:LibHac.Common.BlitStruct`1.Span" /> view of the elements in the current <see cref="T:LibHac.Common.BlitStruct`1" /> as <see cref="T:System.Byte" />s.
	/// </summary>
	public global::System.Span<byte> ByteSpan => global::System.Span<byte>.op_Implicit(_buffer);

	/// <summary>
	/// Creates a <see cref="T:LibHac.Common.BlitSpan`1" /> from the current <see cref="T:LibHac.Common.BlitStruct`1" />.
	/// </summary>
	public BlitSpan<T> BlitSpan => new BlitSpan<T>(global::System.Span<byte>.op_Implicit(_buffer));

	/// <summary>
	/// Initializes a new <see cref="T:LibHac.Common.BlitStruct`1" /> that can hold the specified number
	/// of elements of type <typeparamref name="T" />.
	/// </summary>
	/// <param name="elementCount">The number of elements the <see cref="T:LibHac.Common.BlitStruct`1" /> will be able to store.</param>
	public BlitStruct(int elementCount)
	{
		if (elementCount <= 0)
		{
			ThrowHelper.ThrowArgumentOutOfRangeException();
		}
		_buffer = new byte[QueryByteLength(elementCount)];
	}

	/// <summary>
	/// Calculates the length of memory in bytes that would be needed to store <paramref name="elementCount" />
	/// elements of type <typeparamref name="T" />.
	/// </summary>
	/// <param name="elementCount">The number of elements.</param>
	/// <returns>The number of bytes required.</returns>
	public static int QueryByteLength(int elementCount)
	{
		return global::System.Runtime.CompilerServices.Unsafe.SizeOf<T>() * elementCount;
	}
}
