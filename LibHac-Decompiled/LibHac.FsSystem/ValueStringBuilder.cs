using System;
using System.Buffers;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace LibHac.FsSystem;

[Obsolete("Types with embedded references are not supported in this version of your compiler.", true)]
[CompilerFeatureRequired("RefStructs")]
[DefaultMember("Item")]
internal ref struct ValueStringBuilder
{
	private char[] _arrayToReturnToPool;

	private global::System.Span<char> _chars;

	private int _pos;

	public int Length
	{
		get
		{
			return _pos;
		}
		set
		{
			_pos = value;
		}
	}

	public int Capacity => _chars.Length;

	public ref char this[int index] => ref _chars[index];

	/// <summary>Returns the underlying storage of the builder.</summary>
	public global::System.Span<char> RawChars => _chars;

	public ValueStringBuilder(global::System.Span<char> initialBuffer)
	{
		_arrayToReturnToPool = null;
		_chars = initialBuffer;
		_pos = 0;
	}

	public ValueStringBuilder(int initialCapacity)
	{
		_arrayToReturnToPool = ArrayPool<char>.Shared.Rent(initialCapacity);
		_chars = global::System.Span<char>.op_Implicit(_arrayToReturnToPool);
		_pos = 0;
	}

	public void EnsureCapacity(int capacity)
	{
		if (capacity > _chars.Length)
		{
			Grow(capacity - _chars.Length);
		}
	}

	/// <summary>
	/// Get a pinnable reference to the builder.
	/// Does not ensure there is a null char after <see cref="P:LibHac.FsSystem.ValueStringBuilder.Length" />
	/// This overload is pattern matched in the C# 7.3+ compiler so you can omit
	/// the explicit method call, and write eg "fixed (char* c = builder)"
	/// </summary>
	public ref char GetPinnableReference()
	{
		return ref MemoryMarshal.GetReference<char>(_chars);
	}

	/// <summary>
	/// Get a pinnable reference to the builder.
	/// </summary>
	/// <param name="terminate">Ensures that the builder has a null char after <see cref="P:LibHac.FsSystem.ValueStringBuilder.Length" /></param>
	public ref char GetPinnableReference(bool terminate)
	{
		if (terminate)
		{
			EnsureCapacity(Length + 1);
			_chars[Length] = '\0';
		}
		return ref MemoryMarshal.GetReference<char>(_chars);
	}

	public string ToString()
	{
		string result = ((object)_chars.Slice(0, _pos)).ToString();
		Dispose();
		return result;
	}

	/// <summary>
	/// Returns a span around the contents of the builder.
	/// </summary>
	/// <param name="terminate">Ensures that the builder has a null char after <see cref="P:LibHac.FsSystem.ValueStringBuilder.Length" /></param>
	public global::System.ReadOnlySpan<char> AsSpan(bool terminate)
	{
		if (terminate)
		{
			EnsureCapacity(Length + 1);
			_chars[Length] = '\0';
		}
		return global::System.Span<char>.op_Implicit(_chars.Slice(0, _pos));
	}

	public global::System.ReadOnlySpan<char> AsSpan()
	{
		return global::System.Span<char>.op_Implicit(_chars.Slice(0, _pos));
	}

	public global::System.ReadOnlySpan<char> AsSpan(int start)
	{
		return global::System.Span<char>.op_Implicit(_chars.Slice(start, _pos - start));
	}

	public global::System.ReadOnlySpan<char> AsSpan(int start, int length)
	{
		return global::System.Span<char>.op_Implicit(_chars.Slice(start, length));
	}

	public bool TryCopyTo(global::System.Span<char> destination, out int charsWritten)
	{
		if (_chars.Slice(0, _pos).TryCopyTo(destination))
		{
			charsWritten = _pos;
			Dispose();
			return true;
		}
		charsWritten = 0;
		Dispose();
		return false;
	}

	public void Insert(int index, char value, int count)
	{
		if (_pos > _chars.Length - count)
		{
			Grow(count);
		}
		int num = _pos - index;
		_chars.Slice(index, num).CopyTo(_chars.Slice(index + count));
		_chars.Slice(index, count).Fill(value);
		_pos += count;
	}

	public void Insert(int index, string s)
	{
		int length = s.Length;
		if (_pos > _chars.Length - length)
		{
			Grow(length);
		}
		int num = _pos - index;
		_chars.Slice(index, num).CopyTo(_chars.Slice(index + length));
		MemoryExtensions.AsSpan(s).CopyTo(_chars.Slice(index));
		_pos += length;
	}

	[MethodImpl(256)]
	public void Append(char c)
	{
		int pos = _pos;
		if ((uint)pos < (uint)_chars.Length)
		{
			_chars[pos] = c;
			_pos = pos + 1;
		}
		else
		{
			GrowAndAppend(c);
		}
	}

	[MethodImpl(256)]
	public void Append(string s)
	{
		int pos = _pos;
		if (s.Length == 1 && (uint)pos < (uint)_chars.Length)
		{
			_chars[pos] = s[0];
			_pos = pos + 1;
		}
		else
		{
			AppendSlow(s);
		}
	}

	private void AppendSlow(string s)
	{
		int pos = _pos;
		if (pos > _chars.Length - s.Length)
		{
			Grow(s.Length);
		}
		MemoryExtensions.AsSpan(s).CopyTo(_chars.Slice(pos));
		_pos += s.Length;
	}

	public void Append(char c, int count)
	{
		if (_pos > _chars.Length - count)
		{
			Grow(count);
		}
		global::System.Span<char> span = _chars.Slice(_pos, count);
		for (int i = 0; i < span.Length; i++)
		{
			span[i] = c;
		}
		_pos += count;
	}

	public void Append(global::System.ReadOnlySpan<char> value)
	{
		if (_pos > _chars.Length - value.Length)
		{
			Grow(value.Length);
		}
		value.CopyTo(_chars.Slice(_pos));
		_pos += value.Length;
	}

	[MethodImpl(256)]
	public global::System.Span<char> AppendSpan(int length)
	{
		int pos = _pos;
		if (pos > _chars.Length - length)
		{
			Grow(length);
		}
		_pos = pos + length;
		return _chars.Slice(pos, length);
	}

	[MethodImpl(8)]
	private void GrowAndAppend(char c)
	{
		Grow(1);
		Append(c);
	}

	[MethodImpl(8)]
	private void Grow(int requiredAdditionalCapacity)
	{
		char[] array = ArrayPool<char>.Shared.Rent(Math.Max(_pos + requiredAdditionalCapacity, _chars.Length * 2));
		_chars.CopyTo(global::System.Span<char>.op_Implicit(array));
		char[] arrayToReturnToPool = _arrayToReturnToPool;
		_chars = global::System.Span<char>.op_Implicit(_arrayToReturnToPool = array);
		if (arrayToReturnToPool != null)
		{
			ArrayPool<char>.Shared.Return(arrayToReturnToPool, false);
		}
	}

	[MethodImpl(256)]
	public void Dispose()
	{
		char[] arrayToReturnToPool = _arrayToReturnToPool;
		this = default(ValueStringBuilder);
		if (arrayToReturnToPool != null)
		{
			ArrayPool<char>.Shared.Return(arrayToReturnToPool, false);
		}
	}
}
