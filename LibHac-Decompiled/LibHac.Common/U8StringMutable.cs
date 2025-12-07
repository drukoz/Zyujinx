using System;
using System.Reflection;
using System.Text;
using LibHac.Util;

namespace LibHac.Common;

[DefaultMember("Item")]
public readonly struct U8StringMutable
{
	private readonly byte[] _buffer;

	public global::System.Span<byte> Value => global::System.Span<byte>.op_Implicit(_buffer);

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

	public U8StringMutable(byte[] value)
	{
		_buffer = value;
	}

	public U8StringMutable(string value)
	{
		_buffer = Encoding.UTF8.GetBytes(value);
	}

	public U8StringMutable Slice(int start)
	{
		return new U8StringMutable(MemoryExtensions.AsSpan<byte>(_buffer, start).ToArray());
	}

	public U8StringMutable Slice(int start, int length)
	{
		return new U8StringMutable(MemoryExtensions.AsSpan<byte>(_buffer, start, length).ToArray());
	}

	public static implicit operator U8String(U8StringMutable value)
	{
		return new U8String(value._buffer);
	}

	public static implicit operator U8SpanMutable(U8StringMutable value)
	{
		return new U8SpanMutable(global::System.Span<byte>.op_Implicit(value._buffer));
	}

	public static implicit operator U8Span(U8StringMutable value)
	{
		return new U8Span(global::System.ReadOnlySpan<byte>.op_Implicit(value._buffer));
	}

	public static implicit operator global::System.ReadOnlySpan<byte>(U8StringMutable value)
	{
		return global::System.Span<byte>.op_Implicit(value.Value);
	}

	public static implicit operator global::System.Span<byte>(U8StringMutable value)
	{
		return value.Value;
	}

	public static explicit operator string(U8StringMutable value)
	{
		return ((object)value).ToString();
	}

	public static explicit operator U8StringMutable(string value)
	{
		return new U8StringMutable(value);
	}

	public string ToString()
	{
		return StringUtils.Utf8ZToString(global::System.ReadOnlySpan<byte>.op_Implicit(_buffer));
	}

	/// <summary>
	/// Checks if the <see cref="T:LibHac.Common.U8String" /> has no buffer.
	/// </summary>
	/// <returns><see langword="true" /> if the string has no buffer.
	/// Otherwise, <see langword="false" />.</returns>
	public bool IsNull()
	{
		return _buffer == null;
	}

	/// <summary>
	/// Checks if the <see cref="T:LibHac.Common.U8String" /> has no buffer or begins with a null terminator.
	/// </summary>
	/// <returns><see langword="true" /> if the string has no buffer or begins with a null terminator.
	/// Otherwise, <see langword="false" />.</returns>
	public bool IsEmpty()
	{
		if (_buffer != null && _buffer.Length >= 1)
		{
			return _buffer[0] == 0;
		}
		return true;
	}
}
