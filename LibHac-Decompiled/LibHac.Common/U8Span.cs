using System;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using LibHac.Util;

namespace LibHac.Common;

[Obsolete("Types with embedded references are not supported in this version of your compiler.", true)]
[CompilerFeatureRequired("RefStructs")]
[DefaultMember("Item")]
public readonly ref struct U8Span
{
	private readonly global::System.ReadOnlySpan<byte> _buffer;

	public global::System.ReadOnlySpan<byte> Value => _buffer;

	public int Length => _buffer.Length;

	public static U8Span Empty => default(U8Span);

	public unsafe byte this[int i] => *(byte*)_buffer[i];

	public U8Span(global::System.ReadOnlySpan<byte> value)
	{
		_buffer = value;
	}

	public U8Span(string value)
	{
		_buffer = global::System.ReadOnlySpan<byte>.op_Implicit(Encoding.UTF8.GetBytes(value));
	}

	[MethodImpl(256)]
	public byte GetOrNull(int i)
	{
		byte result = 0;
		if ((uint)i < (uint)_buffer.Length)
		{
			result = GetUnsafe(i);
		}
		return result;
	}

	[MethodImpl(256)]
	public byte GetUnsafe(int i)
	{
		return global::System.Runtime.CompilerServices.Unsafe.Add<byte>(ref MemoryMarshal.GetReference<byte>(_buffer), i);
	}

	public U8Span Slice(int start)
	{
		return new U8Span(_buffer.Slice(start));
	}

	public U8Span Slice(int start, int length)
	{
		return new U8Span(_buffer.Slice(start, length));
	}

	public static implicit operator global::System.ReadOnlySpan<byte>([ScopedRef] in U8Span value)
	{
		return value.Value;
	}

	public static implicit operator U8Span(global::System.ReadOnlySpan<byte> value)
	{
		return new U8Span(value);
	}

	public static explicit operator string(in U8Span value)
	{
		return ((object)value).ToString();
	}

	public static explicit operator U8Span(string value)
	{
		return new U8Span(value);
	}

	public string ToString()
	{
		return StringUtils.Utf8ZToString(_buffer);
	}

	public U8String ToU8String()
	{
		int length = StringUtils.GetLength(_buffer);
		byte[] array = new byte[length + 1];
		_buffer.Slice(0, length).CopyTo(global::System.Span<byte>.op_Implicit(array));
		return new U8String(array);
	}

	/// <summary>
	/// Checks if the <see cref="T:LibHac.Common.U8Span" /> has no buffer.
	/// </summary>
	/// <returns><see langword="true" /> if the span has no buffer.
	/// Otherwise, <see langword="false" />.</returns>
	public bool IsNull()
	{
		return global::System.Runtime.CompilerServices.Unsafe.IsNullRef<byte>(ref MemoryMarshal.GetReference<byte>(_buffer));
	}

	/// <summary>
	/// Checks if the <see cref="T:LibHac.Common.U8Span" /> has no buffer or begins with a null terminator.
	/// </summary>
	/// <returns><see langword="true" /> if the span has no buffer or begins with a null terminator.
	/// Otherwise, <see langword="false" />.</returns>
	public bool IsEmpty()
	{
		if (!_buffer.IsEmpty)
		{
			return MemoryMarshal.GetReference<byte>(_buffer) == 0;
		}
		return true;
	}
}
