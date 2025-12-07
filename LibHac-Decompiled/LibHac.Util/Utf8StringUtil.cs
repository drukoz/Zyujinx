using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;

namespace LibHac.Util;

/// <summary>
/// Contains functions for verifying and copying UTF-8 strings.
/// </summary>
/// <remarks>Based on nnSdk 13.4.0</remarks>
public static class Utf8StringUtil
{
	private static global::System.ReadOnlySpan<byte> CodePointByteLengthTable => (global::System.ReadOnlySpan<byte>)new byte[256]
	{
		1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
		1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
		1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
		1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
		1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
		1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
		1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
		1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
		1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
		1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
		1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
		1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
		1, 1, 1, 1, 1, 1, 1, 1, 0, 0,
		0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
		0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
		0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
		0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
		0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
		0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
		0, 0, 0, 0, 2, 2, 2, 2, 2, 2,
		2, 2, 2, 2, 2, 2, 2, 2, 2, 2,
		2, 2, 2, 2, 2, 2, 2, 2, 2, 2,
		2, 2, 2, 2, 3, 3, 3, 3, 3, 3,
		3, 3, 3, 3, 3, 3, 3, 3, 3, 3,
		4, 4, 4, 4, 4, 0, 0, 0, 0, 0,
		0, 0, 0, 0, 0, 0
	};

	public static bool VerifyUtf8String(U8Span str)
	{
		return GetCodePointCountOfUtf8String(str) != -1;
	}

	public unsafe static int GetCodePointCountOfUtf8String(U8Span str)
	{
		global::System.ReadOnlySpan<byte> readOnlySpan = str.Value;
		int num = 0;
		while (readOnlySpan.Length != 0)
		{
			int codePointByteLength = GetCodePointByteLength(*(byte*)readOnlySpan[0]);
			if (codePointByteLength > readOnlySpan.Length)
			{
				return -1;
			}
			if (!VerifyCode(readOnlySpan.Slice(0, codePointByteLength)))
			{
				return -1;
			}
			readOnlySpan = readOnlySpan.Slice(codePointByteLength);
			num++;
		}
		return num;
	}

	public unsafe static int CopyUtf8String(global::System.Span<byte> output, global::System.ReadOnlySpan<byte> input, int maxCount)
	{
		global::System.ReadOnlySpan<byte> readOnlySpan = input;
		int num = maxCount;
		while (num > 0 && readOnlySpan.Length != 0)
		{
			int codePointByteLength = GetCodePointByteLength(*(byte*)readOnlySpan[0]);
			if (codePointByteLength > readOnlySpan.Length || !VerifyCode(readOnlySpan.Slice(0, codePointByteLength)) || global::System.Runtime.CompilerServices.Unsafe.ByteOffset<byte>(ref MemoryMarshal.GetReference<byte>(input), ref MemoryMarshal.GetReference<byte>(readOnlySpan)).ToInt32() + codePointByteLength + 1 > output.Length)
			{
				break;
			}
			readOnlySpan = readOnlySpan.Slice(codePointByteLength);
			num--;
		}
		int num2 = global::System.Runtime.CompilerServices.Unsafe.ByteOffset<byte>(ref MemoryMarshal.GetReference<byte>(input), ref MemoryMarshal.GetReference<byte>(readOnlySpan)).ToInt32();
		if (num2 != 0)
		{
			input.Slice(0, num2).CopyTo(output);
		}
		output[num2] = 0;
		return num2;
	}

	private unsafe static int GetCodePointByteLength(byte head)
	{
		return *(byte*)CodePointByteLengthTable[(int)head];
	}

	private static bool IsValidTail(byte tail)
	{
		return (tail & 0xC0) == 128;
	}

	private unsafe static bool VerifyCode(global::System.ReadOnlySpan<byte> str)
	{
		if (str.Length == 1)
		{
			return true;
		}
		switch (str.Length)
		{
		case 2:
			if (!IsValidTail(*(byte*)str[1]))
			{
				return false;
			}
			break;
		case 3:
			if (*(byte*)str[0] == 224 && (*(byte*)str[1] & 0x20) == 0)
			{
				return false;
			}
			if (*(byte*)str[0] == 237 && (((*(bool*)str[1]) ? 1u : 0u) & 0x20u) != 0)
			{
				return false;
			}
			if (!IsValidTail(*(byte*)str[1]) || !IsValidTail(*(byte*)str[2]))
			{
				return false;
			}
			break;
		case 4:
			if (*(byte*)str[0] == 240 && (*(byte*)str[1] & 0x30) == 0)
			{
				return false;
			}
			if (*(byte*)str[0] == 253 && (((*(bool*)str[1]) ? 1u : 0u) & 0x30u) != 0)
			{
				return false;
			}
			if (!IsValidTail(*(byte*)str[1]) || !IsValidTail(*(byte*)str[2]) || !IsValidTail(*(byte*)str[3]))
			{
				return false;
			}
			break;
		default:
			return false;
		}
		return true;
	}
}
