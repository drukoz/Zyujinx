using System;
using System.Buffers;
using System.Buffers.Text;
using System.Runtime.CompilerServices;
using LibHac.Util;

namespace LibHac.Common;

[Obsolete("Types with embedded references are not supported in this version of your compiler.", true)]
[CompilerFeatureRequired("RefStructs")]
public ref struct U8StringBuilder
{
	private enum PadType : byte
	{
		None,
		Left,
		Right
	}

	private const int NullTerminatorLength = 1;

	private byte[] _rentedArray;

	[field: CompilerGenerated]
	public global::System.Span<byte> Buffer
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		private set;
	}

	/// <summary>
	/// The current length of the string not including the null terminator.
	/// </summary>
	[field: CompilerGenerated]
	public int Length
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		private set;
	}

	[field: CompilerGenerated]
	public bool Overflowed
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		private set;
	}

	[field: CompilerGenerated]
	public bool AutoExpand
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	private PadType PaddingType
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	private byte PaddingCharacter
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	private byte PaddedLength
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	public readonly int Capacity
	{
		[MethodImpl(256)]
		get
		{
			return Buffer.Length - 1;
		}
	}

	public U8StringBuilder(global::System.Span<byte> buffer, bool autoExpand = false)
	{
		Buffer = buffer;
		Length = 0;
		Overflowed = false;
		AutoExpand = autoExpand;
		PaddingType = PadType.None;
		PaddingCharacter = 0;
		PaddedLength = 0;
		_rentedArray = null;
		if (autoExpand)
		{
			TryEnsureAdditionalCapacity(1);
		}
		else
		{
			ThrowIfBufferLengthIsZero();
		}
		AddNullTerminator();
	}

	public void Dispose()
	{
		byte[] rentedArray = _rentedArray;
		this = default(U8StringBuilder);
		if (rentedArray != null)
		{
			ArrayPool<byte>.Shared.Return(_rentedArray, false);
		}
	}

	internal void AppendInternal([ScopedRef] global::System.ReadOnlySpan<byte> value)
	{
		if (Overflowed)
		{
			return;
		}
		int length = StringUtils.GetLength(value);
		if (!TryEnsureAdditionalCapacity(length))
		{
			Overflowed = true;
			return;
		}
		if (PaddingType == PadType.Left && length < PaddedLength)
		{
			int num = PaddedLength - length;
			Buffer.Slice(Length, num).Fill(PaddingCharacter);
			PaddingType = PadType.None;
			Length += num;
		}
		value.Slice(0, length).CopyTo(Buffer.Slice(Length));
		PadOutput(length);
		Length += length;
		AddNullTerminator();
	}

	internal void AppendInternal(byte value)
	{
		if (Overflowed)
		{
			return;
		}
		if (!TryEnsureAdditionalCapacity(1))
		{
			Overflowed = true;
			return;
		}
		if (PaddingType == PadType.Left && 1 < PaddedLength)
		{
			int num = PaddedLength - 1;
			Buffer.Slice(Length, num).Fill(PaddingCharacter);
			PaddingType = PadType.None;
			Length += num;
		}
		Buffer[Length] = value;
		PadOutput(1);
		Length++;
		AddNullTerminator();
	}

	private void AppendFormatInt64(long value, ulong mask, char format, byte precision)
	{
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		if (Overflowed)
		{
			return;
		}
		if (!TryEnsureAdditionalCapacity(0))
		{
			Overflowed = true;
			return;
		}
		if (mask == 120 || mask == 88)
		{
			value &= (long)mask;
		}
		int num = default(int);
		while (true)
		{
			global::System.Span<byte> span = Buffer.Slice(Length, Capacity - Length);
			if (Utf8Formatter.TryFormat(value, span, ref num, new StandardFormat(format, precision)))
			{
				break;
			}
			if (!AutoExpand)
			{
				Overflowed = true;
				return;
			}
			Grow(span.Length + 16);
		}
		PadOutput(num);
		Length += num;
		AddNullTerminator();
	}

	private void AppendFormatUInt64(ulong value, char format, byte precision)
	{
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		if (Overflowed)
		{
			return;
		}
		if (!TryEnsureAdditionalCapacity(0))
		{
			Overflowed = true;
			return;
		}
		int num = default(int);
		while (true)
		{
			global::System.Span<byte> span = Buffer.Slice(Length, Capacity - Length);
			if (Utf8Formatter.TryFormat(value, span, ref num, new StandardFormat(format, precision)))
			{
				break;
			}
			if (!AutoExpand)
			{
				Overflowed = true;
				return;
			}
			Grow(span.Length + 16);
		}
		PadOutput(num);
		Length += num;
		AddNullTerminator();
	}

	private void AppendFormatFloat(float value, char format, byte precision)
	{
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		if (Overflowed)
		{
			return;
		}
		if (!TryEnsureAdditionalCapacity(0))
		{
			Overflowed = true;
			return;
		}
		int num = default(int);
		while (true)
		{
			global::System.Span<byte> span = Buffer.Slice(Length, Capacity - Length);
			if (Utf8Formatter.TryFormat(value, span, ref num, new StandardFormat(format, precision)))
			{
				break;
			}
			if (!AutoExpand)
			{
				Overflowed = true;
				return;
			}
			Grow(span.Length + 16);
		}
		PadOutput(num);
		Length += num;
		AddNullTerminator();
	}

	private void AppendFormatDouble(double value, char format, byte precision)
	{
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		if (Overflowed)
		{
			return;
		}
		if (!TryEnsureAdditionalCapacity(0))
		{
			Overflowed = true;
			return;
		}
		int num = default(int);
		while (true)
		{
			global::System.Span<byte> span = Buffer.Slice(Length, Capacity - Length);
			if (Utf8Formatter.TryFormat(value, span, ref num, new StandardFormat(format, precision)))
			{
				break;
			}
			if (!AutoExpand)
			{
				Overflowed = true;
				return;
			}
			Grow(span.Length + 16);
		}
		PadOutput(num);
		Length += num;
		AddNullTerminator();
	}

	[MethodImpl(256)]
	internal void AppendFormatInternal(byte value, char format = 'G', byte precision = 255)
	{
		AppendFormatUInt64(value, format, precision);
	}

	[MethodImpl(256)]
	internal void AppendFormatInternal(sbyte value, char format = 'G', byte precision = 255)
	{
		AppendFormatInt64(value, 255uL, format, precision);
	}

	[MethodImpl(256)]
	internal void AppendFormatInternal(ushort value, char format = 'G', byte precision = 255)
	{
		AppendFormatUInt64(value, format, precision);
	}

	[MethodImpl(256)]
	internal void AppendFormatInternal(short value, char format = 'G', byte precision = 255)
	{
		AppendFormatInt64(value, 65535uL, format, precision);
	}

	[MethodImpl(256)]
	internal void AppendFormatInternal(uint value, char format = 'G', byte precision = 255)
	{
		AppendFormatUInt64(value, format, precision);
	}

	[MethodImpl(256)]
	internal void AppendFormatInternal(int value, char format = 'G', byte precision = 255)
	{
		AppendFormatInt64(value, 16777215uL, format, precision);
	}

	[MethodImpl(256)]
	internal void AppendFormatInternal(ulong value, char format = 'G', byte precision = 255)
	{
		AppendFormatUInt64(value, format, precision);
	}

	[MethodImpl(256)]
	internal void AppendFormatInternal(long value, char format = 'G', byte precision = 255)
	{
		AppendFormatInt64(value, 4294967295uL, format, precision);
	}

	[MethodImpl(256)]
	internal void AppendFormatInternal(float value, char format = 'G', byte precision = 255)
	{
		AppendFormatFloat(value, format, precision);
	}

	[MethodImpl(256)]
	internal void AppendFormatInternal(double value, char format = 'G', byte precision = 255)
	{
		AppendFormatDouble(value, format, precision);
	}

	internal void PadLeftInternal(byte paddingCharacter, byte paddedLength)
	{
		PaddingType = PadType.Left;
		PaddingCharacter = paddingCharacter;
		PaddedLength = paddedLength;
	}

	internal void PadRightInternal(byte paddingCharacter, byte paddedLength)
	{
		PaddingType = PadType.Right;
		PaddingCharacter = paddingCharacter;
		PaddedLength = paddedLength;
	}

	[MethodImpl(256)]
	private readonly bool HasCapacity(int requiredCapacity)
	{
		return requiredCapacity <= Capacity;
	}

	private bool TryEnsureAdditionalCapacity(int requiredAdditionalCapacity)
	{
		int num = Math.Max((PaddingType != 0) ? PaddedLength : 0, requiredAdditionalCapacity);
		bool flag = HasCapacity(Length + num);
		if (!flag && AutoExpand)
		{
			Grow(num);
			flag = true;
		}
		return flag;
	}

	[MethodImpl(256)]
	private void AddNullTerminator()
	{
		Buffer[Length] = 0;
	}

	private void Grow(int requiredAdditionalCapacity)
	{
		byte[] array = ArrayPool<byte>.Shared.Rent(Math.Max(Length + requiredAdditionalCapacity, Capacity * 2));
		Buffer.Slice(0, Length).CopyTo(global::System.Span<byte>.op_Implicit(array));
		Buffer = global::System.Span<byte>.op_Implicit(array);
		byte[] rentedArray = _rentedArray;
		_rentedArray = array;
		if (rentedArray != null)
		{
			ArrayPool<byte>.Shared.Return(rentedArray, false);
		}
	}

	private readonly void ThrowIfBufferLengthIsZero()
	{
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		if (Buffer.Length == 0)
		{
			throw new ArgumentException("Buffer length must be greater than 0.");
		}
	}

	/// <summary>
	/// Pads the output after being written to the buffer if necessary,
	/// resetting the padding type to <see cref="F:LibHac.Common.U8StringBuilder.PadType.None" /> afterward.
	/// </summary>
	/// <param name="bytesWritten">The length of the unpadded output string.</param>
	/// <remarks>Because it involves moving the output string when left padding, this function is only used
	/// when the length of the output string isn't known before writing it to the buffer.</remarks>
	private void PadOutput(int bytesWritten)
	{
		if (PaddingType == PadType.Right && bytesWritten < PaddedLength)
		{
			int num = PaddedLength - bytesWritten;
			Buffer.Slice(Length + bytesWritten, num).Fill(PaddingCharacter);
			PaddingType = PadType.None;
			Length += num;
		}
		else if (PaddingType == PadType.Left && bytesWritten < PaddedLength)
		{
			int num2 = PaddedLength - bytesWritten;
			global::System.Span<byte> span = Buffer.Slice(Length, bytesWritten);
			global::System.Span<byte> span2 = Buffer.Slice(Length + num2, bytesWritten);
			span.CopyTo(span2);
			Buffer.Slice(Length, num2).Fill(PaddingCharacter);
			PaddingType = PadType.None;
			Length += num2;
		}
	}

	public readonly string ToString()
	{
		return StringUtils.Utf8ZToString(global::System.Span<byte>.op_Implicit(Buffer));
	}
}
