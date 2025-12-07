using System;
using System.Buffers;
using System.Runtime.CompilerServices;

namespace LibHac.Util.Impl;

internal static class HexConverter
{
	public enum Casing : uint
	{
		Upper = 0u,
		Lower = 8224u
	}

	/// <summary>Map from an ASCII char to its hex value, e.g. arr['b'] == 11. 0xFF means it's not a hex digit.</summary>
	public static global::System.ReadOnlySpan<byte> CharToHexLookup => (global::System.ReadOnlySpan<byte>)new byte[256]
	{
		255, 255, 255, 255, 255, 255, 255, 255, 255, 255,
		255, 255, 255, 255, 255, 255, 255, 255, 255, 255,
		255, 255, 255, 255, 255, 255, 255, 255, 255, 255,
		255, 255, 255, 255, 255, 255, 255, 255, 255, 255,
		255, 255, 255, 255, 255, 255, 255, 255, 0, 1,
		2, 3, 4, 5, 6, 7, 8, 9, 255, 255,
		255, 255, 255, 255, 255, 10, 11, 12, 13, 14,
		15, 255, 255, 255, 255, 255, 255, 255, 255, 255,
		255, 255, 255, 255, 255, 255, 255, 255, 255, 255,
		255, 255, 255, 255, 255, 255, 255, 10, 11, 12,
		13, 14, 15, 255, 255, 255, 255, 255, 255, 255,
		255, 255, 255, 255, 255, 255, 255, 255, 255, 255,
		255, 255, 255, 255, 255, 255, 255, 255, 255, 255,
		255, 255, 255, 255, 255, 255, 255, 255, 255, 255,
		255, 255, 255, 255, 255, 255, 255, 255, 255, 255,
		255, 255, 255, 255, 255, 255, 255, 255, 255, 255,
		255, 255, 255, 255, 255, 255, 255, 255, 255, 255,
		255, 255, 255, 255, 255, 255, 255, 255, 255, 255,
		255, 255, 255, 255, 255, 255, 255, 255, 255, 255,
		255, 255, 255, 255, 255, 255, 255, 255, 255, 255,
		255, 255, 255, 255, 255, 255, 255, 255, 255, 255,
		255, 255, 255, 255, 255, 255, 255, 255, 255, 255,
		255, 255, 255, 255, 255, 255, 255, 255, 255, 255,
		255, 255, 255, 255, 255, 255, 255, 255, 255, 255,
		255, 255, 255, 255, 255, 255, 255, 255, 255, 255,
		255, 255, 255, 255, 255, 255
	};

	[MethodImpl(256)]
	public static void ToBytesBuffer(byte value, global::System.Span<byte> buffer, int startingIndex = 0, Casing casing = Casing.Upper)
	{
		uint num = (uint)(((value & 0xF0) << 4) + (value & 0xF) - 35209);
		uint num2 = ((((0 - num) & 0x7070) >> 4) + num + 47545) | (uint)casing;
		buffer[startingIndex + 1] = (byte)num2;
		buffer[startingIndex] = (byte)(num2 >> 8);
	}

	[MethodImpl(256)]
	public static void ToCharsBuffer(byte value, global::System.Span<char> buffer, int startingIndex = 0, Casing casing = Casing.Upper)
	{
		uint num = (uint)(((value & 0xF0) << 4) + (value & 0xF) - 35209);
		uint num2 = ((((0 - num) & 0x7070) >> 4) + num + 47545) | (uint)casing;
		buffer[startingIndex + 1] = (char)(num2 & 0xFFu);
		buffer[startingIndex] = (char)(num2 >> 8);
	}

	public unsafe static void EncodeToUtf16(global::System.ReadOnlySpan<byte> bytes, global::System.Span<char> chars, Casing casing = Casing.Upper)
	{
		for (int i = 0; i < bytes.Length; i++)
		{
			ToCharsBuffer(*(byte*)bytes[i], chars, i * 2, casing);
		}
	}

	public unsafe static string ToString(global::System.ReadOnlySpan<byte> bytes, Casing casing = Casing.Upper)
	{
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		fixed (byte* ptr = bytes.GetPinnableReference())
		{
			return string.Create<ValueTuple<global::System.IntPtr, int, Casing>>(bytes.Length * 2, new ValueTuple<global::System.IntPtr, int, Casing>((global::System.IntPtr)(nint)ptr, bytes.Length, casing), (SpanAction<char, ValueTuple<global::System.IntPtr, int, Casing>>)delegate(global::System.Span<char> chars, ValueTuple<global::System.IntPtr, int, Casing> args)
			{
				//IL_0000: Unknown result type (might be due to invalid IL or missing references)
				//IL_0006: Unknown result type (might be due to invalid IL or missing references)
				//IL_0012: Unknown result type (might be due to invalid IL or missing references)
				EncodeToUtf16(new global::System.ReadOnlySpan<byte>((void*)args.Item1, args.Item2), chars, args.Item3);
			});
		}
	}

	[MethodImpl(256)]
	public static char ToCharUpper(int value)
	{
		value &= 0xF;
		value += 48;
		if (value > 57)
		{
			value += 7;
		}
		return (char)value;
	}

	[MethodImpl(256)]
	public static char ToCharLower(int value)
	{
		value &= 0xF;
		value += 48;
		if (value > 57)
		{
			value += 39;
		}
		return (char)value;
	}

	public static bool TryDecodeFromUtf16(global::System.ReadOnlySpan<char> chars, global::System.Span<byte> bytes)
	{
		int charsProcessed;
		return TryDecodeFromUtf16(chars, bytes, out charsProcessed);
	}

	public unsafe static bool TryDecodeFromUtf16(global::System.ReadOnlySpan<char> chars, global::System.Span<byte> bytes, out int charsProcessed)
	{
		int num = 0;
		int num2 = 0;
		int num3 = 0;
		int num4 = 0;
		while (num2 < bytes.Length)
		{
			num3 = FromChar(*(ushort*)chars[num + 1]);
			num4 = FromChar(*(ushort*)chars[num]);
			if ((num3 | num4) == 255)
			{
				break;
			}
			bytes[num2++] = (byte)((num4 << 4) | num3);
			num += 2;
		}
		if (num3 == 255)
		{
			num++;
		}
		charsProcessed = num;
		return (num3 | num4) != 255;
	}

	[MethodImpl(256)]
	public unsafe static int FromChar(int c)
	{
		if (c < CharToHexLookup.Length)
		{
			return *(byte*)CharToHexLookup[c];
		}
		return 255;
	}

	[MethodImpl(256)]
	public unsafe static int FromUpperChar(int c)
	{
		if (c <= 71)
		{
			return *(byte*)CharToHexLookup[c];
		}
		return 255;
	}

	[MethodImpl(256)]
	public static int FromLowerChar(int c)
	{
		switch (c)
		{
		case 48:
		case 49:
		case 50:
		case 51:
		case 52:
		case 53:
		case 54:
		case 55:
		case 56:
		case 57:
			return c - 48;
		case 97:
		case 98:
		case 99:
		case 100:
		case 101:
		case 102:
			return c - 97 + 10;
		default:
			return 255;
		}
	}

	[MethodImpl(256)]
	public static bool IsHexChar(int c)
	{
		return FromChar(c) != 255;
	}

	[MethodImpl(256)]
	public static bool IsHexUpperChar(int c)
	{
		if ((uint)(c - 48) > 9u)
		{
			return (uint)(c - 65) <= 5u;
		}
		return true;
	}

	[MethodImpl(256)]
	public static bool IsHexLowerChar(int c)
	{
		if ((uint)(c - 48) > 9u)
		{
			return (uint)(c - 97) <= 5u;
		}
		return true;
	}
}
