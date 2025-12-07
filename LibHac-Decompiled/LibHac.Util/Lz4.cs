using System;
using System.Runtime.CompilerServices;

namespace LibHac.Util;

public static class Lz4
{
	public static byte[] Decompress(byte[] cmp, int decLength)
	{
		byte[] array = new byte[decLength];
		int cmpPos = 0;
		int num = 0;
		do
		{
			byte num2 = cmp[cmpPos++];
			int length2 = num2 & 0xF;
			int length3 = (num2 >> 4) & 0xF;
			length3 = GetLength(length3);
			Buffer.BlockCopy((global::System.Array)cmp, cmpPos, (global::System.Array)array, num, length3);
			cmpPos += length3;
			num += length3;
			if (cmpPos >= cmp.Length)
			{
				break;
			}
			int num3 = cmp[cmpPos++] | (cmp[cmpPos++] << 8);
			length2 = GetLength(length2) + 4;
			int num4 = num - num3;
			if (length2 <= num3)
			{
				Buffer.BlockCopy((global::System.Array)array, num4, (global::System.Array)array, num, length2);
				num += length2;
			}
			else
			{
				while (length2-- > 0)
				{
					array[num++] = array[num4++];
				}
			}
		}
		while (cmpPos < cmp.Length && num < array.Length);
		return array;
		[CompilerGenerated]
		int GetLength(int length)
		{
			if (length == 15)
			{
				byte b;
				do
				{
					length += (b = cmp[cmpPos++]);
				}
				while (b == 255);
			}
			return length;
		}
	}

	public unsafe static void Decompress(global::System.ReadOnlySpan<byte> cmp, global::System.Span<byte> dec)
	{
		int cmpPos = 0;
		int num = 0;
		do
		{
			byte num2 = *(byte*)cmp[cmpPos++];
			int length2 = num2 & 0xF;
			int length3 = (num2 >> 4) & 0xF;
			length3 = GetLength(length3, cmp);
			cmp.Slice(cmpPos, length3).CopyTo(dec.Slice(num));
			cmpPos += length3;
			num += length3;
			if (cmpPos >= cmp.Length)
			{
				break;
			}
			int num3 = *(byte*)cmp[cmpPos++] | (*(byte*)cmp[cmpPos++] << 8);
			length2 = GetLength(length2, cmp) + 4;
			int num4 = num - num3;
			if (length2 <= num3)
			{
				dec.Slice(num4, length2).CopyTo(dec.Slice(num));
				num += length2;
			}
			else
			{
				while (length2-- > 0)
				{
					dec[num++] = dec[num4++];
				}
			}
		}
		while (cmpPos < cmp.Length && num < dec.Length);
		[CompilerGenerated]
		unsafe int GetLength(int length, global::System.ReadOnlySpan<byte> cmp)
		{
			if (length == 15)
			{
				byte b;
				do
				{
					length += (b = *(byte*)cmp[cmpPos++]);
				}
				while (b == 255);
			}
			return length;
		}
	}
}
