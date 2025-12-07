using System;
using System.Runtime.CompilerServices;

namespace LibHac.Common;

public static class SpanExtensions
{
	/// <summary>
	/// Gets the element at the specified zero-based index or gets 0 if the index is out-of-bounds.
	/// </summary>
	/// <param name="span">The <see cref="T:System.ReadOnlySpan`1" /> containing the element to get.</param>
	/// <param name="i">The zero-based index of the element.</param>
	/// <returns>The element at the specified index or 0 if out-of-bounds.</returns>
	[MethodImpl(256)]
	public unsafe static byte At(this in global::System.ReadOnlySpan<byte> span, int i)
	{
		if ((uint)i < (uint)span.Length)
		{
			return *(byte*)span[i];
		}
		return 0;
	}

	/// <summary>
	/// Gets the element at the specified zero-based index or gets 0 if the index is out-of-bounds.
	/// </summary>
	/// <param name="span">The <see cref="T:System.Span`1" /> containing the element to get.</param>
	/// <param name="i">The zero-based index of the element.</param>
	/// <returns>The element at the specified index or 0 if out-of-bounds.</returns>
	[MethodImpl(256)]
	public static byte At(this in global::System.Span<byte> span, int i)
	{
		if ((uint)i < (uint)span.Length)
		{
			return span[i];
		}
		return 0;
	}
}
