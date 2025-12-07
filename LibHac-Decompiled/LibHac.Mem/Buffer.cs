using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace LibHac.Mem;

/// <summary>
/// Represents a region of memory allocated by a <see cref="T:LibHac.MemoryResource" />.
/// </summary>
public struct Buffer : IEquatable<Buffer>
{
	private global::System.Memory<byte> _memory;

	public static Buffer Empty => default(Buffer);

	/// <summary>
	/// A field where <see cref="T:LibHac.MemoryResource" /> implementers can store info about the <see cref="T:LibHac.Mem.Buffer" />.
	/// </summary>
	[field: CompilerGenerated]
	internal object Extra
	{
		[CompilerGenerated]
		get;
	}

	/// <summary>
	/// The length of the buffer in bytes.
	/// </summary>
	public readonly int Length => _memory.Length;

	/// <summary>
	/// Gets a <see cref="T:System.Span`1" /> from the <see cref="T:LibHac.Mem.Buffer" />.
	/// </summary>
	public readonly global::System.Span<byte> Span => _memory.Span;

	/// <summary>
	/// Returns <see langword="true" /> if the <see cref="T:LibHac.Mem.Buffer" /> is not valid.
	/// </summary>
	public readonly bool IsNull => _memory.IsEmpty;

	internal Buffer(global::System.Memory<byte> memory, object extra = null)
	{
		_memory = memory;
		Extra = extra;
	}

	/// <summary>
	/// Forms a <see cref="T:LibHac.Mem.BufferSegment" /> out of the current <see cref="T:LibHac.Mem.Buffer" /> that begins at a specified index.
	/// </summary>
	/// <param name="start">The index at which to begin the segment.</param>
	/// <returns><para>A <see cref="T:LibHac.Mem.BufferSegment" /> that contains all elements of the current <see cref="T:LibHac.Mem.Buffer" /> instance
	/// from <paramref name="start" /> to the end of the instance.</para>
	/// <para> The <see cref="T:LibHac.Mem.BufferSegment" /> must not be accessed after this parent <see cref="T:LibHac.Mem.Buffer" /> is deallocated.</para></returns>
	internal BufferSegment GetSegment(int start)
	{
		return new BufferSegment(_memory.Slice(start));
	}

	/// <summary>
	/// Forms a <see cref="T:LibHac.Mem.BufferSegment" /> out of the current <see cref="T:LibHac.Mem.Buffer" /> starting at a specified index for a specified length.
	/// </summary>
	/// <param name="start">The index at which to begin the segment.</param>
	/// <param name="length">The number of elements to include in the segment.</param>
	/// <returns><para>A <see cref="T:LibHac.Mem.BufferSegment" /> that contains <paramref name="length" /> elements from the current
	/// <see cref="T:LibHac.Mem.Buffer" /> instance starting at <paramref name="start" />.</para>
	/// <para> The <see cref="T:LibHac.Mem.BufferSegment" /> must not be accessed after this parent <see cref="T:LibHac.Mem.Buffer" /> is deallocated.</para></returns>
	internal BufferSegment GetSegment(int start, int length)
	{
		return new BufferSegment(_memory.Slice(start, length));
	}

	public static bool operator ==(Buffer left, Buffer right)
	{
		return left._memory.Equals(right._memory);
	}

	public static bool operator !=(Buffer left, Buffer right)
	{
		return !(left == right);
	}

	[EditorBrowsable(/*Could not decode attribute arguments.*/)]
	public override bool Equals(object obj)
	{
		if (obj is Buffer other)
		{
			return Equals(other);
		}
		return false;
	}

	public bool Equals(Buffer other)
	{
		return _memory.Equals(other._memory);
	}

	public override int GetHashCode()
	{
		return ((object)_memory).GetHashCode();
	}
}
