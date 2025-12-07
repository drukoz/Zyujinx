using System;
using System.Text;
using LibHac.Util.Impl;

namespace LibHac.Util;

public static class StringUtils
{
	public unsafe static int Copy(global::System.Span<byte> dest, global::System.ReadOnlySpan<byte> source)
	{
		int num = Math.Min(dest.Length, source.Length);
		int i;
		for (i = 0; i < num && *(bool*)source[i]; i++)
		{
			dest[i] = *(byte*)source[i];
		}
		if (i < dest.Length)
		{
			dest[i] = 0;
		}
		return i;
	}

	public unsafe static int Copy(global::System.Span<byte> dest, global::System.ReadOnlySpan<byte> source, int maxLen)
	{
		int num = Math.Min(Math.Min(dest.Length, source.Length), maxLen);
		int i;
		for (i = 0; i < num && *(bool*)source[i]; i++)
		{
			dest[i] = *(byte*)source[i];
		}
		if (i < dest.Length)
		{
			dest[i] = 0;
		}
		return i;
	}

	public unsafe static int Strlcpy(global::System.Span<byte> dest, global::System.ReadOnlySpan<byte> source, int size)
	{
		int num = Math.Min(dest.Length, size);
		int i = 0;
		if (num > 0)
		{
			for (int num2 = Math.Min(num - 1, source.Length); i < num2 && *(bool*)source[i]; i++)
			{
				dest[i] = *(byte*)source[i];
			}
			dest[i] = 0;
		}
		for (; i < source.Length && *(bool*)source[i]; i++)
		{
		}
		return i;
	}

	public unsafe static int GetLength(global::System.ReadOnlySpan<byte> s)
	{
		int i;
		for (i = 0; i < s.Length && *(bool*)s[i]; i++)
		{
		}
		return i;
	}

	public unsafe static int GetLength(global::System.ReadOnlySpan<byte> s, int maxLen)
	{
		int i;
		for (i = 0; i < maxLen && i < s.Length && *(bool*)s[i]; i++)
		{
		}
		return i;
	}

	public unsafe static int Compare(global::System.ReadOnlySpan<byte> s1, global::System.ReadOnlySpan<byte> s2)
	{
		int num = 0;
		while (true)
		{
			int num2 = (((uint)num < (uint)s1.Length) ? (*(byte*)s1[num]) : 0);
			int num3 = (((uint)num < (uint)s2.Length) ? (*(byte*)s2[num]) : 0);
			if (num2 != num3)
			{
				return num2 - num3;
			}
			if (num2 == 0)
			{
				break;
			}
			num++;
		}
		return 0;
	}

	public unsafe static int Compare(global::System.ReadOnlySpan<byte> s1, global::System.ReadOnlySpan<byte> s2, int maxLen)
	{
		for (int i = 0; i < maxLen; i++)
		{
			int num = (((uint)i < (uint)s1.Length) ? (*(byte*)s1[i]) : 0);
			int num2 = (((uint)i < (uint)s2.Length) ? (*(byte*)s2[i]) : 0);
			if (num != num2)
			{
				return num - num2;
			}
			if (num == 0)
			{
				return 0;
			}
		}
		return 0;
	}

	public unsafe static int CompareCaseInsensitive(global::System.ReadOnlySpan<byte> s1, global::System.ReadOnlySpan<byte> s2)
	{
		int num = 0;
		while (true)
		{
			int num2 = (((uint)num < (uint)s1.Length) ? ToLowerAsciiInvariant(*(byte*)s1[num]) : 0);
			int num3 = (((uint)num < (uint)s2.Length) ? ToLowerAsciiInvariant(*(byte*)s2[num]) : 0);
			if (num2 != num3)
			{
				return num2 - num3;
			}
			if (num2 == 0)
			{
				break;
			}
			num++;
		}
		return 0;
	}

	public unsafe static int CompareCaseInsensitive(global::System.ReadOnlySpan<byte> s1, global::System.ReadOnlySpan<byte> s2, int maxLen)
	{
		for (int i = 0; i < maxLen; i++)
		{
			int num = (((uint)i < (uint)s1.Length) ? ToLowerAsciiInvariant(*(byte*)s1[i]) : 0);
			int num2 = (((uint)i < (uint)s2.Length) ? ToLowerAsciiInvariant(*(byte*)s2[i]) : 0);
			if (num != num2)
			{
				return num - num2;
			}
			if (num == 0)
			{
				return 0;
			}
		}
		return 0;
	}

	private static byte ToLowerAsciiInvariant(byte c)
	{
		if ((uint)(c - 65) <= 25u)
		{
			c = (byte)(c | 0x20u);
		}
		return c;
	}

	/// <summary>
	/// Concatenates 2 byte strings.
	/// </summary>
	/// <param name="dest"></param>
	/// <param name="source"></param>
	/// <returns>The length of the resulting string.</returns>
	/// <remarks>This function appends the source string to the end of the null-terminated destination string.
	/// If the destination buffer is not large enough to contain the resulting string,
	/// bytes from the source string will be appended to the destination string util the buffer is full.
	/// If the length of the final string is the same length of the destination buffer,
	/// no null terminating byte will be written to the end of the string.</remarks>
	public static int Concat(global::System.Span<byte> dest, global::System.ReadOnlySpan<byte> source)
	{
		return Concat(dest, source, GetLength(global::System.Span<byte>.op_Implicit(dest)));
	}

	public unsafe static int Concat(global::System.Span<byte> dest, global::System.ReadOnlySpan<byte> source, int destLength)
	{
		int i = destLength;
		int num = 0;
		for (; i < dest.Length; i++)
		{
			if (num >= source.Length)
			{
				break;
			}
			if (*(byte*)source[num] == 0)
			{
				break;
			}
			dest[i] = *(byte*)source[num];
			num++;
		}
		if (i < dest.Length)
		{
			dest[i] = 0;
		}
		return i;
	}

	public unsafe static int Find(global::System.ReadOnlySpan<byte> haystack, global::System.ReadOnlySpan<byte> needle)
	{
		if (needle.Length == 0)
		{
			return 0;
		}
		for (int i = 0; i <= haystack.Length - needle.Length; i++)
		{
			int j;
			for (j = 0; j < needle.Length && *(byte*)haystack[i + j] == *(byte*)needle[j]; j++)
			{
			}
			if (j == needle.Length)
			{
				return i;
			}
		}
		return -1;
	}

	public static global::System.ReadOnlySpan<byte> StringToUtf8(string value)
	{
		return global::System.Span<byte>.op_Implicit(MemoryExtensions.AsSpan<byte>(Encoding.UTF8.GetBytes(value)));
	}

	public static string Utf8ToString(global::System.ReadOnlySpan<byte> value)
	{
		return Encoding.UTF8.GetString(value);
	}

	public static string NullTerminatedUtf8ToString(global::System.ReadOnlySpan<byte> value)
	{
		int length = GetLength(value);
		return Encoding.UTF8.GetString(value.Slice(0, length));
	}

	public static string Utf8ZToString(global::System.ReadOnlySpan<byte> value)
	{
		return Utf8ToString(value.Slice(0, GetLength(value)));
	}

	public static bool IsAlpha(byte c)
	{
		return (uint)((c | 0x20) - 97) <= 25u;
	}

	public static bool IsDigit(byte c)
	{
		return (uint)(c - 48) <= 9u;
	}

	public unsafe static bool IsHexDigit(byte c)
	{
		return *(byte*)HexConverter.CharToHexLookup[(int)c] != 255;
	}

	public static bool TryFromHexString(global::System.ReadOnlySpan<char> chars, global::System.Span<byte> outputBytes)
	{
		if ((uint)chars.Length % 2u != 0)
		{
			return false;
		}
		uint num = (uint)chars.Length / 2u;
		if ((uint)outputBytes.Length >= num)
		{
			global::System.Span<byte> bytes = outputBytes.Slice(0, (int)num);
			return HexConverter.TryDecodeFromUtf16(chars, bytes);
		}
		return false;
	}

	public static byte[] ToBytes(this string input)
	{
		return FromHexString(input);
	}

	public static byte[] FromHexString(string input)
	{
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		if ((uint)input.Length % 2u != 0)
		{
			throw new FormatException("Hex input must be a multiple of 2.");
		}
		byte[] array = new byte[input.Length >> 1];
		if (!HexConverter.TryDecodeFromUtf16(string.op_Implicit(input), global::System.Span<byte>.op_Implicit(array)))
		{
			throw new FormatException("Hex input contains invalid characters.");
		}
		return array;
	}

	public static void FromHexString(global::System.ReadOnlySpan<char> chars, global::System.Span<byte> outputBytes)
	{
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		if ((uint)chars.Length % 2u != 0)
		{
			throw new FormatException("Hex input must be a multiple of 2.");
		}
		uint num = (uint)chars.Length / 2u;
		if ((uint)outputBytes.Length >= num)
		{
			global::System.Span<byte> bytes = outputBytes.Slice(0, (int)num);
			if (!HexConverter.TryDecodeFromUtf16(chars, bytes))
			{
				throw new FormatException("Hex input contains invalid characters.");
			}
		}
		throw new ArgumentException("Buffer is not large enough to fit the input hex string.", "outputBytes");
	}

	public static string ToHexString(this byte[] bytes)
	{
		return global::System.ReadOnlySpan<byte>.op_Implicit(bytes).ToHexString();
	}

	public static string ToHexString(this global::System.Span<byte> bytes)
	{
		return global::System.Span<byte>.op_Implicit(bytes).ToHexString();
	}

	public static string ToHexString(this global::System.ReadOnlySpan<byte> bytes)
	{
		return HexConverter.ToString(bytes);
	}
}
