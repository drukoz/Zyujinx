using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;

namespace LibHac.Util;

public static class CharacterEncoding
{
	private static global::System.ReadOnlySpan<sbyte> Utf8NBytesInnerTable => (global::System.ReadOnlySpan<sbyte>)new sbyte[257]
	{
		-1, 1, 1, 1, 1, 1, 1, 1, 1, 1,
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
		1, 1, 1, 1, 1, 1, 1, 1, 1, 0,
		0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
		0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
		0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
		0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
		0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
		0, 0, 0, 0, 0, 0, 0, 0, 0, 0,
		0, 0, 0, 2, 2, 2, 2, 2, 2, 2,
		2, 2, 2, 2, 2, 2, 2, 2, 2, 2,
		2, 2, 2, 2, 2, 2, 2, 2, 2, 2,
		2, 2, 2, 2, 2, 3, 3, 3, 3, 3,
		3, 3, 3, 3, 3, 3, 3, 3, 3, 3,
		3, 4, 4, 4, 4, 4, 4, 4, 4, 5,
		5, 5, 5, 6, 6, 7, 8
	};

	private static global::System.ReadOnlySpan<sbyte> Utf8NBytesTable => Utf8NBytesInnerTable.Slice(1);

	private unsafe static CharacterEncodingResult ConvertStringUtf8ToUtf16Impl(out int codeUnitsWritten, out int codeUnitsRead, global::System.Span<ushort> destination, global::System.ReadOnlySpan<byte> source)
	{
		if (source.Length == 0)
		{
			codeUnitsWritten = 0;
			codeUnitsRead = 0;
			return CharacterEncodingResult.Success;
		}
		global::System.ReadOnlySpan<byte> readOnlySpan = source;
		global::System.Span<ushort> span = destination;
		while (true)
		{
			if (readOnlySpan.Length > 0)
			{
				int num = *(sbyte*)Utf8NBytesTable[(int)(*(byte*)readOnlySpan[0])];
				if (readOnlySpan.Length >= num)
				{
					if (span.Length == 0)
					{
						break;
					}
					switch (num)
					{
					case 1:
						break;
					case 2:
						goto IL_0092;
					case 3:
						goto IL_00fa;
					case 4:
						goto IL_0197;
					default:
						goto IL_02c5;
					}
					span[0] = *(byte*)readOnlySpan[0];
					readOnlySpan = readOnlySpan.Slice(1);
					span = span.Slice(1);
					continue;
				}
				goto IL_02c5;
			}
			codeUnitsWritten = destination.Length - span.Length;
			codeUnitsRead = source.Length - readOnlySpan.Length;
			return CharacterEncodingResult.Success;
			IL_0197:
			if ((*(byte*)readOnlySpan[1] & 0xC0) == 128 && (*(byte*)readOnlySpan[2] & 0xC0) == 128 && (*(byte*)readOnlySpan[3] & 0xC0) == 128)
			{
				uint num2 = (uint)(((*(byte*)readOnlySpan[0] & 7) << 18) | ((*(byte*)readOnlySpan[1] & 0x3F) << 12) | ((*(byte*)readOnlySpan[2] & 0x3F) << 6)) | (*(byte*)readOnlySpan[3] & 0x3Fu);
				if (num2 >= 65536 && num2 < 1114112)
				{
					if (span.Length == 1)
					{
						break;
					}
					ushort num3 = (ushort)((num2 - 65536) / 1024u + 55296);
					ushort num4 = (ushort)((num2 - 65536) % 1024u + 56320);
					span[0] = num3;
					span[1] = num4;
					readOnlySpan = readOnlySpan.Slice(4);
					span = span.Slice(2);
					continue;
				}
			}
			goto IL_02c5;
			IL_0092:
			if ((((*(bool*)readOnlySpan[0]) ? 1u : 0u) & 0x1Eu) != 0 && (*(byte*)readOnlySpan[1] & 0xC0) == 128)
			{
				uint num2 = (uint)((*(byte*)readOnlySpan[0] & 0x1F) << 6) | (*(byte*)readOnlySpan[1] & 0x3Fu);
				span[0] = (ushort)num2;
				readOnlySpan = readOnlySpan.Slice(2);
				span = span.Slice(1);
				continue;
			}
			goto IL_02c5;
			IL_02c5:
			codeUnitsWritten = destination.Length - span.Length;
			codeUnitsRead = source.Length - readOnlySpan.Length;
			return CharacterEncodingResult.InvalidFormat;
			IL_00fa:
			if ((*(byte*)readOnlySpan[1] & 0xC0) == 128 && (*(byte*)readOnlySpan[2] & 0xC0) == 128)
			{
				uint num2 = (uint)(((*(byte*)readOnlySpan[0] & 0xF) << 12) | ((*(byte*)readOnlySpan[1] & 0x3F) << 6)) | (*(byte*)readOnlySpan[2] & 0x3Fu);
				if ((num2 & 0xF800u) != 0 && (num2 & 0xF800) != 55296)
				{
					span[0] = (ushort)num2;
					readOnlySpan = readOnlySpan.Slice(3);
					span = span.Slice(1);
					continue;
				}
			}
			goto IL_02c5;
		}
		codeUnitsWritten = destination.Length - span.Length;
		codeUnitsRead = source.Length - readOnlySpan.Length;
		return CharacterEncodingResult.InsufficientLength;
	}

	private unsafe static CharacterEncodingResult ConvertStringUtf16ToUtf8Impl(out int codeUnitsWritten, out int codeUnitsRead, global::System.Span<byte> destination, global::System.ReadOnlySpan<ushort> source)
	{
		if (source.Length == 0)
		{
			codeUnitsWritten = 0;
			codeUnitsRead = 0;
			return CharacterEncodingResult.Success;
		}
		global::System.ReadOnlySpan<ushort> readOnlySpan = source;
		global::System.Span<byte> span = destination;
		while (true)
		{
			if (readOnlySpan.Length > 0)
			{
				ushort num = *(ushort*)readOnlySpan[0];
				if (num < 128)
				{
					if (span.Length < 1)
					{
						break;
					}
					span[0] = (byte)num;
					readOnlySpan = readOnlySpan.Slice(1);
					span = span.Slice(1);
					continue;
				}
				if ((num & 0xF800) == 0)
				{
					if (span.Length < 2)
					{
						break;
					}
					span[0] = (byte)(0xC0u | ((uint)(num >> 6) & 0x1Fu));
					span[1] = (byte)(0x80u | (num & 0x3Fu));
					readOnlySpan = readOnlySpan.Slice(1);
					span = span.Slice(2);
					continue;
				}
				if (num < 55296 || num >= 57344)
				{
					if (span.Length < 3)
					{
						break;
					}
					span[0] = (byte)(0xE0u | ((uint)(num >> 12) & 0xFu));
					span[1] = (byte)(0x80u | ((uint)(num >> 6) & 0x3Fu));
					span[2] = (byte)(0x80u | (num & 0x3Fu));
					readOnlySpan = readOnlySpan.Slice(1);
					span = span.Slice(3);
					continue;
				}
				if (source.Length == 1)
				{
					if ((num & 0xF800) == 55296 && (num & 0x400) == 0)
					{
						if (span.Length < 1)
						{
							break;
						}
						uint num2 = (uint)((num - 55296 << 10) + 56320 + 9216);
						span[0] = (byte)(0xF0u | (num2 >> 18));
						span = span.Slice(1);
					}
				}
				else
				{
					uint num2;
					int num3 = ConvertCharacterUtf16ToUtf32(out num2, num, *(ushort*)readOnlySpan[1]);
					if (num3 >= 0)
					{
						if (span.Length < 4)
						{
							break;
						}
						span[0] = (byte)(0xF0u | (num2 >> 18));
						span[1] = (byte)(0x80u | ((num2 >> 12) & 0x3Fu));
						span[2] = (byte)(0x80u | ((num2 >> 6) & 0x3Fu));
						span[3] = (byte)(0x80u | (num2 & 0x3Fu));
						readOnlySpan = readOnlySpan.Slice(2);
						span = span.Slice(4);
						continue;
					}
					if (num3 == -2 && span.Length > 0)
					{
						span[0] = (byte)(0xF0u | (num2 >> 18));
						span = span.Slice(1);
					}
				}
				codeUnitsWritten = destination.Length - span.Length;
				codeUnitsRead = source.Length - readOnlySpan.Length;
				return CharacterEncodingResult.InvalidFormat;
			}
			codeUnitsWritten = destination.Length - span.Length;
			codeUnitsRead = source.Length - readOnlySpan.Length;
			return CharacterEncodingResult.Success;
		}
		codeUnitsWritten = destination.Length - span.Length;
		codeUnitsRead = source.Length - readOnlySpan.Length;
		return CharacterEncodingResult.InsufficientLength;
	}

	private unsafe static CharacterEncodingResult ConvertStringUtf8ToUtf32Impl(out int codeUnitsWritten, out int codeUnitsRead, global::System.Span<uint> destination, global::System.ReadOnlySpan<byte> source)
	{
		if (source.Length == 0)
		{
			codeUnitsWritten = 0;
			codeUnitsRead = 0;
			return CharacterEncodingResult.Success;
		}
		global::System.ReadOnlySpan<byte> readOnlySpan = source;
		global::System.Span<uint> span = destination;
		while (true)
		{
			if (readOnlySpan.Length > 0)
			{
				int num = *(sbyte*)Utf8NBytesTable[(int)(*(byte*)readOnlySpan[0])];
				if (readOnlySpan.Length >= num)
				{
					if (span.Length == 0)
					{
						break;
					}
					switch (num)
					{
					case 1:
						span[0] = *(byte*)readOnlySpan[0];
						readOnlySpan = readOnlySpan.Slice(1);
						span = span.Slice(1);
						continue;
					case 2:
						if ((((*(bool*)readOnlySpan[0]) ? 1u : 0u) & 0x1Eu) != 0 && *(sbyte*)Utf8NBytesTable[(int)(*(byte*)readOnlySpan[1])] == 0)
						{
							uint num2 = (uint)((*(byte*)readOnlySpan[0] & 0x1F) << 6) | (*(byte*)readOnlySpan[1] & 0x3Fu);
							span[0] = num2;
							readOnlySpan = readOnlySpan.Slice(2);
							span = span.Slice(1);
							continue;
						}
						break;
					case 3:
						if (*(sbyte*)Utf8NBytesTable[(int)(*(byte*)readOnlySpan[1])] == 0 && *(sbyte*)Utf8NBytesTable[(int)(*(byte*)readOnlySpan[2])] == 0)
						{
							uint num2 = (uint)(((*(byte*)readOnlySpan[0] & 0xF) << 12) | ((*(byte*)readOnlySpan[1] & 0x3F) << 6)) | (*(byte*)readOnlySpan[2] & 0x3Fu);
							if ((num2 & 0xF800u) != 0 && (num2 & 0xF800) != 55296)
							{
								span[0] = num2;
								readOnlySpan = readOnlySpan.Slice(3);
								span = span.Slice(1);
								continue;
							}
						}
						break;
					case 4:
						if (*(sbyte*)Utf8NBytesTable[(int)(*(byte*)readOnlySpan[1])] == 0 && *(sbyte*)Utf8NBytesTable[(int)(*(byte*)readOnlySpan[2])] == 0 && *(sbyte*)Utf8NBytesTable[(int)(*(byte*)readOnlySpan[3])] == 0)
						{
							uint num2 = (uint)(((*(byte*)readOnlySpan[0] & 7) << 18) | ((*(byte*)readOnlySpan[1] & 0x3F) << 12) | ((*(byte*)readOnlySpan[2] & 0x3F) << 6)) | (*(byte*)readOnlySpan[3] & 0x3Fu);
							if (num2 >= 65536 && num2 < 1114112)
							{
								span[0] = num2;
								readOnlySpan = readOnlySpan.Slice(4);
								span = span.Slice(1);
								continue;
							}
						}
						break;
					}
				}
				codeUnitsWritten = destination.Length - span.Length;
				codeUnitsRead = source.Length - readOnlySpan.Length;
				return CharacterEncodingResult.InvalidFormat;
			}
			codeUnitsWritten = destination.Length - span.Length;
			codeUnitsRead = source.Length - readOnlySpan.Length;
			return CharacterEncodingResult.Success;
		}
		codeUnitsWritten = destination.Length - span.Length;
		codeUnitsRead = source.Length - readOnlySpan.Length;
		return CharacterEncodingResult.InsufficientLength;
	}

	private unsafe static CharacterEncodingResult ConvertStringUtf32ToUtf8Impl(out int codeUnitsWritten, out int codeUnitsRead, global::System.Span<byte> destination, global::System.ReadOnlySpan<uint> source)
	{
		if (source.Length == 0)
		{
			codeUnitsWritten = 0;
			codeUnitsRead = 0;
			return CharacterEncodingResult.Success;
		}
		global::System.ReadOnlySpan<uint> readOnlySpan = source;
		global::System.Span<byte> span = destination;
		while (true)
		{
			if (readOnlySpan.Length != 0)
			{
				uint num = *(uint*)readOnlySpan[0];
				if (num < 128)
				{
					if (span.Length < 1)
					{
						break;
					}
					span[0] = (byte)num;
					span = span.Slice(1);
				}
				else
				{
					if (num >= 2048)
					{
						if (num < 65536)
						{
							if (num < 55296 || num > 57343)
							{
								if (span.Length < 3)
								{
									break;
								}
								span[0] = (byte)(0xE0u | ((num >> 12) & 0xFu));
								span[1] = (byte)(0x80u | ((num >> 6) & 0x3Fu));
								span[2] = (byte)(0x80u | (num & 0x3Fu));
								span = span.Slice(3);
								goto IL_0186;
							}
						}
						else if (num < 1114112)
						{
							if (span.Length < 4)
							{
								break;
							}
							span[0] = (byte)(0xF0u | (num >> 18));
							span[1] = (byte)(0x80u | ((num >> 12) & 0x3Fu));
							span[2] = (byte)(0x80u | ((num >> 6) & 0x3Fu));
							span[3] = (byte)(0x80u | (num & 0x3Fu));
							span = span.Slice(4);
							goto IL_0186;
						}
						codeUnitsWritten = destination.Length - span.Length;
						codeUnitsRead = source.Length - readOnlySpan.Length;
						return CharacterEncodingResult.InvalidFormat;
					}
					if (span.Length < 2)
					{
						break;
					}
					span[0] = (byte)(0xC0u | (num >> 6));
					span[1] = (byte)(0x80u | (num & 0x3Fu));
					span = span.Slice(2);
				}
				goto IL_0186;
			}
			codeUnitsWritten = destination.Length - span.Length;
			codeUnitsRead = source.Length - readOnlySpan.Length;
			return CharacterEncodingResult.Success;
			IL_0186:
			readOnlySpan = readOnlySpan.Slice(1);
		}
		codeUnitsWritten = destination.Length - span.Length;
		codeUnitsRead = source.Length - readOnlySpan.Length;
		return CharacterEncodingResult.InsufficientLength;
	}

	private static int ConvertCharacterUtf16ToUtf32(out uint outUtf32, ushort codeUnit1, ushort codeUnit2)
	{
		UnsafeHelpers.SkipParamInit<uint>(out outUtf32);
		if ((codeUnit1 & 0xF800) != 55296)
		{
			outUtf32 = codeUnit1;
			return 1;
		}
		if ((codeUnit1 & 0x400u) != 0)
		{
			return -1;
		}
		outUtf32 = (uint)((codeUnit1 - 55296 << 10) + codeUnit2 + 9216);
		if ((codeUnit2 & 0xFC00) != 56320)
		{
			return -2;
		}
		return 2;
	}

	private unsafe static int GetLengthOfUtf16(global::System.ReadOnlySpan<ushort> source)
	{
		for (int i = 0; i < source.Length; i++)
		{
			if (*(ushort*)source[i] == 0)
			{
				return i;
			}
		}
		return source.Length;
	}

	private unsafe static int GetLengthOfUtf32(global::System.ReadOnlySpan<uint> source)
	{
		for (int i = 0; i < source.Length; i++)
		{
			if (*(uint*)source[i] == 0)
			{
				return i;
			}
		}
		return source.Length;
	}

	public static CharacterEncodingResult ConvertStringUtf8ToUtf16Native(global::System.Span<ushort> destination, global::System.ReadOnlySpan<byte> source, int sourceLength)
	{
		int codeUnitsWritten;
		int codeUnitsRead;
		return ConvertStringUtf8ToUtf16Impl(out codeUnitsWritten, out codeUnitsRead, destination, source.Slice(0, sourceLength));
	}

	public static CharacterEncodingResult ConvertStringUtf8ToUtf16Native(global::System.Span<char> destination, global::System.ReadOnlySpan<byte> source, int sourceLength)
	{
		return ConvertStringUtf8ToUtf16Native(MemoryMarshal.Cast<char, ushort>(destination), source, sourceLength);
	}

	public static CharacterEncodingResult ConvertStringUtf8ToUtf16Native(global::System.Span<ushort> destination, global::System.ReadOnlySpan<byte> source)
	{
		int length = StringUtils.GetLength(source);
		int codeUnitsWritten;
		int codeUnitsRead;
		CharacterEncodingResult num = ConvertStringUtf8ToUtf16Impl(out codeUnitsWritten, out codeUnitsRead, destination.Slice(0, destination.Length - 1), source.Slice(0, length));
		if (num == CharacterEncodingResult.Success)
		{
			destination[codeUnitsWritten] = 0;
		}
		return num;
	}

	public static CharacterEncodingResult ConvertStringUtf8ToUtf16Native(global::System.Span<char> destination, global::System.ReadOnlySpan<byte> source)
	{
		return ConvertStringUtf8ToUtf16Native(MemoryMarshal.Cast<char, ushort>(destination), source);
	}

	public static CharacterEncodingResult ConvertStringUtf16NativeToUtf8(global::System.Span<byte> destination, global::System.ReadOnlySpan<ushort> source, int sourceLength)
	{
		int codeUnitsWritten;
		int codeUnitsRead;
		return ConvertStringUtf16ToUtf8Impl(out codeUnitsWritten, out codeUnitsRead, destination, source.Slice(0, sourceLength));
	}

	public static CharacterEncodingResult ConvertStringUtf16NativeToUtf8(global::System.Span<byte> destination, global::System.ReadOnlySpan<char> source, int sourceLength)
	{
		return ConvertStringUtf16NativeToUtf8(destination, MemoryMarshal.Cast<char, ushort>(source), sourceLength);
	}

	public static CharacterEncodingResult ConvertStringUtf16NativeToUtf8(global::System.Span<byte> destination, global::System.ReadOnlySpan<ushort> source)
	{
		int lengthOfUtf = GetLengthOfUtf16(source);
		int codeUnitsWritten;
		int codeUnitsRead;
		CharacterEncodingResult num = ConvertStringUtf16ToUtf8Impl(out codeUnitsWritten, out codeUnitsRead, destination.Slice(0, destination.Length - 1), source.Slice(0, lengthOfUtf));
		if (num == CharacterEncodingResult.Success)
		{
			destination[codeUnitsWritten] = 0;
		}
		return num;
	}

	public static CharacterEncodingResult ConvertStringUtf16NativeToUtf8(global::System.Span<byte> destination, global::System.ReadOnlySpan<char> source)
	{
		return ConvertStringUtf16NativeToUtf8(destination, MemoryMarshal.Cast<char, ushort>(source));
	}

	public static CharacterEncodingResult GetLengthOfConvertedStringUtf8ToUtf16Native(out int length, global::System.ReadOnlySpan<byte> source, int sourceLength)
	{
		UnsafeHelpers.SkipParamInit<int>(out length);
		global::System.Span<ushort> destination = stackalloc ushort[32];
		int num = 0;
		source = source.Slice(0, sourceLength);
		while (source.Length > 0)
		{
			if (ConvertStringUtf8ToUtf16Impl(out var codeUnitsWritten, out var codeUnitsRead, destination, source) == CharacterEncodingResult.InvalidFormat)
			{
				return CharacterEncodingResult.InvalidFormat;
			}
			num += codeUnitsWritten;
			source = source.Slice(codeUnitsRead);
		}
		length = num;
		return CharacterEncodingResult.Success;
	}

	public static CharacterEncodingResult GetLengthOfConvertedStringUtf8ToUtf16Native(out int length, global::System.ReadOnlySpan<byte> source)
	{
		int length2 = StringUtils.GetLength(source);
		return GetLengthOfConvertedStringUtf8ToUtf16Native(out length, source, length2);
	}

	public static CharacterEncodingResult GetLengthOfConvertedStringUtf16NativeToUtf8(out int length, global::System.ReadOnlySpan<ushort> source, int sourceLength)
	{
		UnsafeHelpers.SkipParamInit<int>(out length);
		global::System.Span<byte> destination = stackalloc byte[32];
		int num = 0;
		source = source.Slice(0, sourceLength);
		while (source.Length > 0)
		{
			if (ConvertStringUtf16ToUtf8Impl(out var codeUnitsWritten, out var codeUnitsRead, destination, source) == CharacterEncodingResult.InvalidFormat)
			{
				return CharacterEncodingResult.InvalidFormat;
			}
			num += codeUnitsWritten;
			source = source.Slice(codeUnitsRead);
		}
		length = num;
		return CharacterEncodingResult.Success;
	}

	public static CharacterEncodingResult GetLengthOfConvertedStringUtf16NativeToUtf8(out int length, global::System.ReadOnlySpan<char> source, int sourceLength)
	{
		return GetLengthOfConvertedStringUtf16NativeToUtf8(out length, MemoryMarshal.Cast<char, ushort>(source), sourceLength);
	}

	public static CharacterEncodingResult GetLengthOfConvertedStringUtf16NativeToUtf8(out int length, global::System.ReadOnlySpan<ushort> source)
	{
		int lengthOfUtf = GetLengthOfUtf16(source);
		return GetLengthOfConvertedStringUtf16NativeToUtf8(out length, source, lengthOfUtf);
	}

	public static CharacterEncodingResult GetLengthOfConvertedStringUtf16NativeToUtf8(out int length, global::System.ReadOnlySpan<char> source)
	{
		return GetLengthOfConvertedStringUtf16NativeToUtf8(out length, MemoryMarshal.Cast<char, ushort>(source));
	}

	public static CharacterEncodingResult ConvertStringUtf8ToUtf32(global::System.Span<uint> destination, global::System.ReadOnlySpan<byte> source, int sourceLength)
	{
		int codeUnitsWritten;
		int codeUnitsRead;
		return ConvertStringUtf8ToUtf32Impl(out codeUnitsWritten, out codeUnitsRead, destination, source.Slice(0, sourceLength));
	}

	public static CharacterEncodingResult ConvertStringUtf8ToUtf32(global::System.Span<uint> destination, global::System.ReadOnlySpan<byte> source)
	{
		int length = StringUtils.GetLength(source);
		int codeUnitsWritten;
		int codeUnitsRead;
		CharacterEncodingResult num = ConvertStringUtf8ToUtf32Impl(out codeUnitsWritten, out codeUnitsRead, destination.Slice(0, destination.Length - 1), source.Slice(0, length));
		if (num == CharacterEncodingResult.Success)
		{
			destination[codeUnitsWritten] = 0u;
		}
		return num;
	}

	public static CharacterEncodingResult ConvertStringUtf32ToUtf8(global::System.Span<byte> destination, global::System.ReadOnlySpan<uint> source, int sourceLength)
	{
		int codeUnitsWritten;
		int codeUnitsRead;
		return ConvertStringUtf32ToUtf8Impl(out codeUnitsWritten, out codeUnitsRead, destination, source.Slice(0, sourceLength));
	}

	public static CharacterEncodingResult ConvertStringUtf32ToUtf8(global::System.Span<byte> destination, global::System.ReadOnlySpan<uint> source)
	{
		int lengthOfUtf = GetLengthOfUtf32(source);
		int codeUnitsWritten;
		int codeUnitsRead;
		CharacterEncodingResult num = ConvertStringUtf32ToUtf8Impl(out codeUnitsWritten, out codeUnitsRead, destination.Slice(0, destination.Length - 1), source.Slice(0, lengthOfUtf));
		if (num == CharacterEncodingResult.Success)
		{
			destination[codeUnitsWritten] = 0;
		}
		return num;
	}

	public static CharacterEncodingResult GetLengthOfConvertedStringUtf8ToUtf32(out int length, global::System.ReadOnlySpan<byte> source, int sourceLength)
	{
		UnsafeHelpers.SkipParamInit<int>(out length);
		global::System.Span<uint> destination = stackalloc uint[32];
		int num = 0;
		source = source.Slice(0, sourceLength);
		while (source.Length > 0)
		{
			if (ConvertStringUtf8ToUtf32Impl(out var codeUnitsWritten, out var codeUnitsRead, destination, source) == CharacterEncodingResult.InvalidFormat)
			{
				return CharacterEncodingResult.InvalidFormat;
			}
			num += codeUnitsWritten;
			source = source.Slice(codeUnitsRead);
		}
		length = num;
		return CharacterEncodingResult.Success;
	}

	public static CharacterEncodingResult GetLengthOfConvertedStringUtf8ToUtf32(out int length, global::System.ReadOnlySpan<byte> source)
	{
		int length2 = StringUtils.GetLength(source);
		return GetLengthOfConvertedStringUtf8ToUtf32(out length, source, length2);
	}

	public static CharacterEncodingResult GetLengthOfConvertedStringUtf32ToUtf8(out int length, global::System.ReadOnlySpan<uint> source, int sourceLength)
	{
		UnsafeHelpers.SkipParamInit<int>(out length);
		global::System.Span<byte> destination = stackalloc byte[32];
		int num = 0;
		source = source.Slice(0, sourceLength);
		while (source.Length > 0)
		{
			if (ConvertStringUtf32ToUtf8Impl(out var codeUnitsWritten, out var codeUnitsRead, destination, source) == CharacterEncodingResult.InvalidFormat)
			{
				return CharacterEncodingResult.InvalidFormat;
			}
			num += codeUnitsWritten;
			source = source.Slice(codeUnitsRead);
		}
		length = num;
		return CharacterEncodingResult.Success;
	}

	public static CharacterEncodingResult GetLengthOfConvertedStringUtf32ToUtf8(out int length, global::System.ReadOnlySpan<uint> source)
	{
		int lengthOfUtf = GetLengthOfUtf32(source);
		return GetLengthOfConvertedStringUtf32ToUtf8(out length, source, lengthOfUtf);
	}

	public unsafe static CharacterEncodingResult ConvertCharacterUtf8ToUtf16Native(global::System.Span<ushort> destination, global::System.ReadOnlySpan<byte> source)
	{
		if (destination.Length < 2)
		{
			return CharacterEncodingResult.InsufficientLength;
		}
		if (source.Length < 1)
		{
			return CharacterEncodingResult.InvalidFormat;
		}
		global::System.Span<byte> span = stackalloc byte[5];
		global::System.Span<ushort> destination2 = stackalloc ushort[3];
		span[0] = *(byte*)source[0];
		span[1] = 0;
		span[2] = 0;
		span[3] = 0;
		span[4] = 0;
		if (*(byte*)source[0] >= 194 && *(byte*)source[0] < 224)
		{
			if (source.Length < 2)
			{
				return CharacterEncodingResult.InvalidFormat;
			}
			span[1] = *(byte*)source[1];
		}
		else if (*(byte*)source[0] >= 224 && *(byte*)source[0] < 240)
		{
			if (source.Length < 3)
			{
				return CharacterEncodingResult.InvalidFormat;
			}
			span[1] = *(byte*)source[1];
			span[2] = *(byte*)source[2];
		}
		else if (*(byte*)source[0] >= 240 && *(byte*)source[0] < 248)
		{
			if (source.Length < 4)
			{
				return CharacterEncodingResult.InvalidFormat;
			}
			span[1] = *(byte*)source[1];
			span[2] = *(byte*)source[2];
			span[3] = *(byte*)source[3];
		}
		destination2.Clear();
		CharacterEncodingResult result = ConvertStringUtf8ToUtf16Native(destination2, global::System.Span<byte>.op_Implicit(span));
		destination[0] = destination2[0];
		destination[1] = destination2[1];
		return result;
	}

	public static CharacterEncodingResult ConvertCharacterUtf8ToUtf16Native(global::System.Span<char> destination, global::System.ReadOnlySpan<byte> source)
	{
		return ConvertCharacterUtf8ToUtf16Native(MemoryMarshal.Cast<char, ushort>(destination), source);
	}

	public unsafe static CharacterEncodingResult ConvertCharacterUtf16NativeToUtf8(global::System.Span<byte> destination, global::System.ReadOnlySpan<ushort> source)
	{
		if (destination.Length < 4)
		{
			return CharacterEncodingResult.InsufficientLength;
		}
		if (source.Length < 1)
		{
			return CharacterEncodingResult.InvalidFormat;
		}
		global::System.Span<ushort> span = stackalloc ushort[3];
		global::System.Span<byte> destination2 = stackalloc byte[5];
		span[0] = *(ushort*)source[0];
		span[1] = 0;
		span[2] = 0;
		if (*(ushort*)source[0] >= 55296 && *(ushort*)source[0] < 57344)
		{
			if (source.Length < 2)
			{
				return CharacterEncodingResult.InvalidFormat;
			}
			span[1] = *(ushort*)source[1];
		}
		destination2.Clear();
		CharacterEncodingResult result = ConvertStringUtf16NativeToUtf8(destination2, global::System.Span<ushort>.op_Implicit(span));
		destination[0] = destination2[0];
		destination[1] = destination2[1];
		destination[2] = destination2[2];
		destination[3] = destination2[3];
		return result;
	}

	public static CharacterEncodingResult ConvertCharacterUtf16NativeToUtf8(global::System.Span<byte> destination, global::System.ReadOnlySpan<char> source)
	{
		return ConvertCharacterUtf16NativeToUtf8(destination, MemoryMarshal.Cast<char, ushort>(source));
	}

	public unsafe static CharacterEncodingResult ConvertCharacterUtf8ToUtf32(out uint destination, global::System.ReadOnlySpan<byte> source)
	{
		UnsafeHelpers.SkipParamInit<uint>(out destination);
		if (source.Length < 1)
		{
			return CharacterEncodingResult.InvalidFormat;
		}
		switch (*(sbyte*)Utf8NBytesTable[(int)(*(byte*)source[0])])
		{
		case 1:
			destination = *(byte*)source[0];
			return CharacterEncodingResult.Success;
		case 2:
			if (source.Length >= 2 && (((*(bool*)source[0]) ? 1u : 0u) & 0x1Eu) != 0 && *(sbyte*)Utf8NBytesTable[(int)(*(byte*)source[1])] == 0)
			{
				destination = (uint)((*(byte*)source[0] & 0x1F) << 6) | (*(byte*)source[1] & 0x3Fu);
				return CharacterEncodingResult.Success;
			}
			break;
		case 3:
			if (source.Length >= 3 && *(sbyte*)Utf8NBytesTable[(int)(*(byte*)source[1])] == 0 && *(sbyte*)Utf8NBytesTable[(int)(*(byte*)source[2])] == 0)
			{
				uint num2 = (uint)(((*(byte*)source[0] & 0xF) << 12) | ((*(byte*)source[1] & 0x3F) << 6)) | (*(byte*)source[2] & 0x3Fu);
				if ((num2 & 0xF800u) != 0 && (num2 & 0xF800) != 55296)
				{
					destination = num2;
					return CharacterEncodingResult.Success;
				}
			}
			break;
		case 4:
			if (source.Length >= 4 && *(sbyte*)Utf8NBytesTable[(int)(*(byte*)source[1])] == 0 && *(sbyte*)Utf8NBytesTable[(int)(*(byte*)source[2])] == 0 && *(sbyte*)Utf8NBytesTable[(int)(*(byte*)source[3])] == 0)
			{
				uint num = (uint)(((*(byte*)source[0] & 7) << 18) | ((*(byte*)source[1] & 0x3F) << 12) | ((*(byte*)source[2] & 0x3F) << 6)) | (*(byte*)source[3] & 0x3Fu);
				if (num >= 65536 && num < 1114112)
				{
					destination = num;
					return CharacterEncodingResult.Success;
				}
			}
			break;
		}
		return CharacterEncodingResult.InvalidFormat;
	}

	public static CharacterEncodingResult ConvertCharacterUtf32ToUtf8(global::System.Span<byte> destination, uint source)
	{
		if (destination.Length < 4)
		{
			return CharacterEncodingResult.InsufficientLength;
		}
		destination[0] = 0;
		destination[1] = 0;
		destination[2] = 0;
		destination[3] = 0;
		if (source < 128)
		{
			destination[0] = (byte)source;
		}
		else if (source < 2048)
		{
			destination[0] = (byte)(0xC0u | (source >> 6));
			destination[1] = (byte)(0x80u | (source & 0x3Fu));
		}
		else if (source < 65536)
		{
			if (source >= 55296 && source <= 57343)
			{
				return CharacterEncodingResult.InvalidFormat;
			}
			destination[0] = (byte)(0xE0u | ((source >> 12) & 0xFu));
			destination[1] = (byte)(0x80u | ((source >> 6) & 0x3Fu));
			destination[2] = (byte)(0x80u | (source & 0x3Fu));
		}
		else
		{
			if (source >= 1114112)
			{
				return CharacterEncodingResult.InvalidFormat;
			}
			destination[0] = (byte)(0xF0u | (source >> 18));
			destination[1] = (byte)(0x80u | ((source >> 12) & 0x3Fu));
			destination[2] = (byte)(0x80u | ((source >> 6) & 0x3Fu));
			destination[3] = (byte)(0x80u | (source & 0x3Fu));
		}
		return CharacterEncodingResult.Success;
	}

	public unsafe static CharacterEncodingResult PickOutCharacterFromUtf8String([ScopedRef] global::System.Span<byte> destinationChar, [ScopedRef] ref global::System.ReadOnlySpan<byte> source)
	{
		global::System.ReadOnlySpan<byte> readOnlySpan = source;
		if (destinationChar.Length < 4)
		{
			return CharacterEncodingResult.InsufficientLength;
		}
		if (readOnlySpan.Length < 1)
		{
			return CharacterEncodingResult.InvalidFormat;
		}
		destinationChar[0] = 0;
		destinationChar[1] = 0;
		destinationChar[2] = 0;
		destinationChar[3] = 0;
		uint num = *(byte*)readOnlySpan[0];
		switch (*(sbyte*)Utf8NBytesTable[(int)num])
		{
		case 1:
			destinationChar[0] = *(byte*)readOnlySpan[0];
			source = readOnlySpan.Slice(1);
			break;
		case 2:
			if (readOnlySpan.Length < 2)
			{
				return CharacterEncodingResult.InvalidFormat;
			}
			if ((*(byte*)readOnlySpan[0] & 0x1E) == 0 || *(bool*)Utf8NBytesTable[(int)(*(byte*)readOnlySpan[1])])
			{
				return CharacterEncodingResult.InvalidFormat;
			}
			destinationChar[0] = *(byte*)readOnlySpan[0];
			destinationChar[1] = *(byte*)readOnlySpan[1];
			source = readOnlySpan.Slice(2);
			break;
		case 3:
			if (readOnlySpan.Length < 3)
			{
				return CharacterEncodingResult.InvalidFormat;
			}
			if (*(bool*)Utf8NBytesTable[(int)(*(byte*)readOnlySpan[1])] || *(bool*)Utf8NBytesTable[(int)(*(byte*)readOnlySpan[2])])
			{
				return CharacterEncodingResult.InvalidFormat;
			}
			num = (uint)(((*(byte*)readOnlySpan[0] & 0xF) << 12) | ((*(byte*)readOnlySpan[1] & 0x3F) << 6)) | (*(byte*)readOnlySpan[2] & 0x3Fu);
			if ((num & 0xF800) == 0 || (num & 0xF800) == 55296)
			{
				return CharacterEncodingResult.InvalidFormat;
			}
			destinationChar[0] = *(byte*)readOnlySpan[0];
			destinationChar[1] = *(byte*)readOnlySpan[1];
			destinationChar[2] = *(byte*)readOnlySpan[2];
			source = readOnlySpan.Slice(3);
			break;
		case 4:
			if (readOnlySpan.Length < 4)
			{
				return CharacterEncodingResult.InvalidFormat;
			}
			if (*(bool*)Utf8NBytesTable[(int)(*(byte*)readOnlySpan[1])] || *(bool*)Utf8NBytesTable[(int)(*(byte*)readOnlySpan[2])] || *(bool*)Utf8NBytesTable[(int)(*(byte*)readOnlySpan[3])])
			{
				return CharacterEncodingResult.InvalidFormat;
			}
			num = (uint)(((*(byte*)readOnlySpan[0] & 7) << 18) | ((*(byte*)readOnlySpan[1] & 0x3F) << 12) | ((*(byte*)readOnlySpan[2] & 0x3F) << 6)) | (*(byte*)readOnlySpan[3] & 0x3Fu);
			if (num < 65536 || num >= 1114112)
			{
				return CharacterEncodingResult.InvalidFormat;
			}
			destinationChar[0] = *(byte*)readOnlySpan[0];
			destinationChar[1] = *(byte*)readOnlySpan[1];
			destinationChar[2] = *(byte*)readOnlySpan[2];
			destinationChar[3] = *(byte*)readOnlySpan[3];
			source = readOnlySpan.Slice(4);
			break;
		default:
			return CharacterEncodingResult.InvalidFormat;
		}
		return CharacterEncodingResult.Success;
	}
}
