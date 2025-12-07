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
public readonly ref struct U8SpanMutable
{
	private readonly global::System.Span<byte> _buffer;

	public global::System.Span<byte> Value => _buffer;

	public int Length => _buffer.Length;

	public byte this[int i]
	{
		get
		{
			return _buffer[i];
		}
		set
		{
			_buffer[i] = value;
		}
	}

	public U8SpanMutable(global::System.Span<byte> value)
	{
		_buffer = value;
	}

	public U8SpanMutable(string value)
	{
		_buffer = global::System.Span<byte>.op_Implicit(Encoding.UTF8.GetBytes(value));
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

	public U8SpanMutable Slice(int start)
	{
		return new U8SpanMutable(_buffer.Slice(start));
	}

	public U8SpanMutable Slice(int start, int length)
	{
		return new U8SpanMutable(_buffer.Slice(start, length));
	}

	public static implicit operator U8Span(U8SpanMutable value)
	{
		return new U8Span(global::System.Span<byte>.op_Implicit(value._buffer));
	}

	public static implicit operator global::System.ReadOnlySpan<byte>(U8SpanMutable value)
	{
		return global::System.Span<byte>.op_Implicit(value.Value);
	}

	public static implicit operator global::System.Span<byte>(U8SpanMutable value)
	{
		return value.Value;
	}

	public static explicit operator string(U8SpanMutable value)
	{
		return ((object)value).ToString();
	}

	public static explicit operator U8SpanMutable(string value)
	{
		return new U8SpanMutable(value);
	}

	public string ToString()
	{
		return StringUtils.Utf8ZToString(global::System.Span<byte>.op_Implicit(_buffer));
	}

	public U8StringMutable ToU8String()
	{
		return new U8StringMutable(_buffer.ToArray());
	}

	/// <summary>
	/// Checks if the <see cref="T:LibHac.Common.U8StringMutable" /> has no buffer.
	/// </summary>
	/// <returns><see langword="true" /> if the span has no buffer.
	/// Otherwise, <see langword="false" />.</returns>
	public bool IsNull()
	{
		return global::System.Runtime.CompilerServices.Unsafe.IsNullRef<byte>(ref MemoryMarshal.GetReference<byte>(_buffer));
	}

	/// <summary>
	/// Checks if the <see cref="T:LibHac.Common.U8StringMutable" /> has no buffer or begins with a null terminator.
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
