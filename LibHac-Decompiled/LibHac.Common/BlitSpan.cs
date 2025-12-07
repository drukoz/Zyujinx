using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace LibHac.Common;

/// <summary>
/// Provides a representation of a region of memory as if it were a series of blittable structs
/// of type <typeparamref name="T" />. Also allows viewing the memory as a <see cref="T:System.Span`1" /> of bytes.
/// </summary>
/// <typeparam name="T">The element type.</typeparam>
[Obsolete("Types with embedded references are not supported in this version of your compiler.", true)]
[CompilerFeatureRequired("RefStructs")]
[DefaultMember("Item")]
public ref struct BlitSpan<T> where T : unmanaged
{
	private readonly global::System.Span<T> _buffer;

	/// <summary>
	/// The number of elements of type <typeparamref name="T" /> in the <see cref="T:LibHac.Common.BlitSpan`1" />.
	/// </summary>
	public int Length => _buffer.Length;

	/// <summary>
	/// A reference to the first element in this collection.
	/// </summary>
	public ref T Value => ref MemoryMarshal.GetReference<T>(_buffer);

	/// <summary>
	/// A reference to the element at index <paramref name="index" />.
	/// </summary>
	public ref T this[int index] => ref _buffer[index];

	/// <summary>
	/// A <see cref="T:System.Span`1" /> of the elements in the <see cref="T:LibHac.Common.BlitSpan`1" />.
	/// </summary>
	public global::System.Span<T> Span => _buffer;

	/// <summary>
	/// Creates a new <see cref="T:LibHac.Common.BlitSpan`1" /> using the provided <see cref="T:System.Span`1" />.
	/// </summary>
	/// <param name="data">The span from which to create the <see cref="T:LibHac.Common.BlitSpan`1" />.
	/// Must have a length of at least 1.</param>
	public BlitSpan(global::System.Span<T> data)
	{
		if (data.Length == 0)
		{
			ThrowHelper.ThrowArgumentOutOfRangeException();
		}
		_buffer = data;
	}

	/// <summary>
	/// Creates a new <see cref="T:LibHac.Common.BlitSpan`1" /> using the provided <see cref="T:System.Span`1" /> of bytes.
	/// </summary>
	/// <param name="data">The byte span from which to create the <see cref="T:LibHac.Common.BlitSpan`1" />.
	/// Must be long enough to hold at least one struct of type <typeparamref name="T" /></param>
	public BlitSpan(global::System.Span<byte> data)
	{
		if (data.Length < global::System.Runtime.CompilerServices.Unsafe.SizeOf<T>())
		{
			ThrowHelper.ThrowArgumentOutOfRangeException();
		}
		_buffer = MemoryMarshal.Cast<byte, T>(data);
	}

	/// <summary>
	/// Creates a new <see cref="T:LibHac.Common.BlitSpan`1" /> over a struct of type <typeparamref name="T" />.
	/// </summary>
	/// <param name="data">The struct from which to create the <see cref="T:LibHac.Common.BlitSpan`1" />.</param>
	public BlitSpan(ref T data)
	{
		_buffer = SpanHelpers.AsSpan(ref data);
	}

	/// <summary>
	/// Returns a view of the <see cref="T:LibHac.Common.BlitSpan`1" /> as a <see cref="T:System.Span`1" /> of bytes.
	/// </summary>
	/// <returns>A byte span representation of the <see cref="T:LibHac.Common.BlitSpan`1" />.</returns>
	public global::System.Span<byte> GetByteSpan()
	{
		return MemoryMarshal.Cast<T, byte>(_buffer);
	}

	/// <summary>
	/// Returns a view of the element at index <paramref name="elementIndex" /> as a <see cref="T:System.Span`1" /> of bytes.
	/// </summary>
	/// <param name="elementIndex">The zero-based index of the element.</param>
	/// <returns>A byte span representation of the element.</returns>
	public global::System.Span<byte> GetByteSpan(int elementIndex)
	{
		return SpanHelpers.AsByteSpan(ref _buffer[elementIndex]);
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

	public static implicit operator BlitSpan<T>(global::System.Span<T> data)
	{
		return new BlitSpan<T>(data);
	}

	public static implicit operator BlitSpan<T>(global::System.Span<byte> data)
	{
		return new BlitSpan<T>(data);
	}
}
