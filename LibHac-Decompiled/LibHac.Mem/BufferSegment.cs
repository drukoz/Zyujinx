using System;
using System.Runtime.InteropServices;

namespace LibHac.Mem;

/// <summary>
/// Represents a region of memory borrowed from a <see cref="T:LibHac.Mem.Buffer" />.
/// This <see cref="T:LibHac.Mem.BufferSegment" /> must not be accessed after the parent <see cref="T:LibHac.Mem.Buffer" /> that created it is deallocated.
/// </summary>
public readonly struct BufferSegment
{
	private readonly global::System.Memory<byte> _memory;

	/// <summary>
	/// The length of the buffer in bytes.
	/// </summary>
	public int Length => _memory.Length;

	/// <summary>
	/// Gets a <see cref="T:System.Span`1" /> from the <see cref="T:LibHac.Mem.BufferSegment" />.
	/// </summary>
	public global::System.Span<byte> Span => _memory.Span;

	/// <summary>
	/// Returns <see langword="true" /> if the <see cref="T:LibHac.Mem.BufferSegment" /> is not valid.
	/// </summary>
	public bool IsNull => _memory.IsEmpty;

	public BufferSegment(global::System.Memory<byte> memory)
	{
		_memory = memory;
	}

	/// <summary>
	/// Gets a <see cref="T:System.Span`1" /> from the <see cref="T:LibHac.Mem.BufferSegment" /> of the specified type.
	/// </summary>
	public global::System.Span<T> GetSpan<T>() where T : unmanaged
	{
		return MemoryMarshal.Cast<byte, T>(Span);
	}
}
