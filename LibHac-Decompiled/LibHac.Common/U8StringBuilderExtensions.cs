using System;
using System.Runtime.CompilerServices;

namespace LibHac.Common;

public static class U8StringBuilderExtensions
{
	[MethodImpl(256)]
	public static ref U8StringBuilder Append(this ref U8StringBuilder sb, [ScopedRef] global::System.ReadOnlySpan<byte> value)
	{
		sb.AppendInternal(value);
		return ref sb;
	}

	[MethodImpl(256)]
	public static ref U8StringBuilder Append(this ref U8StringBuilder sb, byte value)
	{
		sb.AppendInternal(value);
		return ref sb;
	}

	[MethodImpl(256)]
	public static ref U8StringBuilder AppendFormat(this ref U8StringBuilder sb, byte value, char format = 'G', byte precision = 255)
	{
		sb.AppendFormatInternal(value, format, precision);
		return ref sb;
	}

	[MethodImpl(256)]
	public static ref U8StringBuilder AppendFormat(this ref U8StringBuilder sb, sbyte value, char format = 'G', byte precision = 255)
	{
		sb.AppendFormatInternal(value, format, precision);
		return ref sb;
	}

	[MethodImpl(256)]
	public static ref U8StringBuilder AppendFormat(this ref U8StringBuilder sb, ushort value, char format = 'G', byte precision = 255)
	{
		sb.AppendFormatInternal(value, format, precision);
		return ref sb;
	}

	[MethodImpl(256)]
	public static ref U8StringBuilder AppendFormat(this ref U8StringBuilder sb, short value, char format = 'G', byte precision = 255)
	{
		sb.AppendFormatInternal(value, format, precision);
		return ref sb;
	}

	[MethodImpl(256)]
	public static ref U8StringBuilder AppendFormat(this ref U8StringBuilder sb, uint value, char format = 'G', byte precision = 255)
	{
		sb.AppendFormatInternal(value, format, precision);
		return ref sb;
	}

	[MethodImpl(256)]
	public static ref U8StringBuilder AppendFormat(this ref U8StringBuilder sb, int value, char format = 'G', byte precision = 255)
	{
		sb.AppendFormatInternal(value, format, precision);
		return ref sb;
	}

	[MethodImpl(256)]
	public static ref U8StringBuilder AppendFormat(this ref U8StringBuilder sb, ulong value, char format = 'G', byte precision = 255)
	{
		sb.AppendFormatInternal(value, format, precision);
		return ref sb;
	}

	[MethodImpl(256)]
	public static ref U8StringBuilder AppendFormat(this ref U8StringBuilder sb, long value, char format = 'G', byte precision = 255)
	{
		sb.AppendFormatInternal(value, format, precision);
		return ref sb;
	}

	[MethodImpl(256)]
	public static ref U8StringBuilder AppendFormat(this ref U8StringBuilder sb, float value, char format = 'G', byte precision = 255)
	{
		sb.AppendFormatInternal(value, format, precision);
		return ref sb;
	}

	[MethodImpl(256)]
	public static ref U8StringBuilder AppendFormat(this ref U8StringBuilder sb, double value, char format = 'G', byte precision = 255)
	{
		sb.AppendFormatInternal(value, format, precision);
		return ref sb;
	}

	/// <summary>
	/// Set the parameters used to left-pad the next appended value.
	/// </summary>
	/// <param name="sb">The used string builder.</param>
	/// <param name="paddingCharacter">The character used to pad the output.</param>
	/// <param name="paddedLength">The minimum length of the output after padding.</param>
	/// <returns>The used string builder.</returns>
	[MethodImpl(256)]
	public static ref U8StringBuilder PadLeft(this ref U8StringBuilder sb, byte paddingCharacter, byte paddedLength)
	{
		sb.PadLeftInternal(paddingCharacter, paddedLength);
		return ref sb;
	}

	/// <summary>
	/// Set the parameters used to right-pad the next appended value.
	/// </summary>
	/// <param name="sb">The used string builder.</param>
	/// <param name="paddingCharacter">The character used to pad the output.</param>
	/// <param name="paddedLength">The minimum length of the output after padding.</param>
	/// <returns>The used string builder.</returns>
	[MethodImpl(256)]
	public static ref U8StringBuilder PadRight(this ref U8StringBuilder sb, byte paddingCharacter, byte paddedLength)
	{
		sb.PadRightInternal(paddingCharacter, paddedLength);
		return ref sb;
	}
}
