using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace LibHac.Common.FixedArrays;

[InlineArray(16384)]
public struct Array16384<T>
{
	private T _0;

	public readonly int Length => 16384;

	[MethodImpl(256)]
	[UnscopedRef]
	public global::System.Span<T> AsSpan()
	{
		return SpanHelpers.CreateSpan(ref _0, Length);
	}

	[MethodImpl(256)]
	[UnscopedRef]
	public readonly global::System.ReadOnlySpan<T> AsReadOnlySpan()
	{
		return SpanHelpers.CreateReadOnlySpan(ref _0, Length);
	}

	public void CopyTo(global::System.Span<T> destination)
	{
		AsReadOnlySpan().CopyTo(destination);
	}

	[MethodImpl(256)]
	public bool Overlaps(global::System.ReadOnlySpan<T> otherSpan)
	{
		return MemoryExtensions.Overlaps<T>(AsReadOnlySpan(), otherSpan);
	}

	[MethodImpl(256)]
	public bool Overlaps(global::System.ReadOnlySpan<T> otherSpan, out int elementOffset)
	{
		return MemoryExtensions.Overlaps<T>(AsReadOnlySpan(), otherSpan, ref elementOffset);
	}

	[MethodImpl(256)]
	[UnscopedRef]
	public global::System.ReadOnlySpan<T> Slice(int start)
	{
		return AsReadOnlySpan().Slice(start);
	}

	[MethodImpl(256)]
	[UnscopedRef]
	public global::System.ReadOnlySpan<T> Slice(int start, int length)
	{
		return AsReadOnlySpan().Slice(start, length);
	}
}
