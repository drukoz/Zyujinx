using System;
using System.IO;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Text;

namespace LibHac.Common;

public static class Utilities
{
	private const int MediaSize = 512;

	public static bool ArraysEqual<T>(T[] a1, T[] a2)
	{
		if (a1 == null || a2 == null)
		{
			return false;
		}
		if (a1 == a2)
		{
			return true;
		}
		if (a1.Length != a2.Length)
		{
			return false;
		}
		for (int i = 0; i < a1.Length; i++)
		{
			ref T reference = ref a1[i];
			T val = default(T);
			if (val == null)
			{
				val = reference;
				reference = ref val;
			}
			if (!((object)reference).Equals((object)a2[i]))
			{
				return false;
			}
		}
		return true;
	}

	public static bool SpansEqual<T>(global::System.Span<T> a1, global::System.Span<T> a2) where T : IEquatable<T>
	{
		return MemoryExtensions.SequenceEqual<T>(a1, global::System.Span<T>.op_Implicit(a2));
	}

	public static bool SpansEqual<T>(global::System.ReadOnlySpan<T> a1, global::System.ReadOnlySpan<T> a2) where T : IEquatable<T>
	{
		return MemoryExtensions.SequenceEqual<T>(a1, a2);
	}

	public static bool IsZeros(this byte[] array)
	{
		return global::System.ReadOnlySpan<byte>.op_Implicit(array).IsZeros();
	}

	public static bool IsZeros(this global::System.Span<byte> span)
	{
		return global::System.Span<byte>.op_Implicit(span).IsZeros();
	}

	public unsafe static bool IsZeros(this global::System.ReadOnlySpan<byte> span)
	{
		for (int i = 0; i < span.Length; i++)
		{
			if (*(bool*)span[i])
			{
				return false;
			}
		}
		return true;
	}

	public unsafe static void XorArrays(global::System.Span<byte> transformData, global::System.ReadOnlySpan<byte> xorData)
	{
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		int num = 0;
		if (Vector.IsHardwareAccelerated)
		{
			global::System.Span<Vector<byte>> span = MemoryMarshal.Cast<byte, Vector<byte>>(transformData);
			global::System.ReadOnlySpan<Vector<byte>> readOnlySpan = MemoryMarshal.Cast<byte, Vector<byte>>(xorData);
			num = span.Length * Vector<byte>.Count;
			for (int i = 0; i < span.Length; i++)
			{
				ref Vector<byte> reference = ref span[i];
				reference ^= *(Vector<byte>*)readOnlySpan[i];
			}
		}
		for (int j = num; j < transformData.Length; j++)
		{
			transformData[j] ^= *(byte*)xorData[j];
		}
	}

	public unsafe static void XorArrays(global::System.Span<byte> output, global::System.ReadOnlySpan<byte> input1, global::System.ReadOnlySpan<byte> input2)
	{
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0069: Unknown result type (might be due to invalid IL or missing references)
		//IL_006e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0073: Unknown result type (might be due to invalid IL or missing references)
		int num = Math.Min(input1.Length, input2.Length);
		int num2 = 0;
		if (Vector.IsHardwareAccelerated)
		{
			int num3 = num / Vector<byte>.Count;
			global::System.Span<Vector<byte>> span = MemoryMarshal.Cast<byte, Vector<byte>>(output);
			global::System.ReadOnlySpan<Vector<byte>> readOnlySpan = MemoryMarshal.Cast<byte, Vector<byte>>(input1);
			global::System.ReadOnlySpan<Vector<byte>> readOnlySpan2 = MemoryMarshal.Cast<byte, Vector<byte>>(input2);
			num2 = num3 * Vector<byte>.Count;
			for (int i = 0; i < num3; i++)
			{
				span[i] = *(Vector<byte>*)readOnlySpan[i] ^ *(Vector<byte>*)readOnlySpan2[i];
			}
		}
		for (int j = num2; j < num; j++)
		{
			output[j] = (byte)(*(byte*)input1[j] ^ *(byte*)input2[j]);
		}
	}

	public static void CopyStream(this Stream input, Stream output, long length, IProgressReport progress = null)
	{
		long num = length;
		byte[] array = new byte[32768];
		progress?.SetTotal(length);
		int num2;
		while ((num2 = input.Read(array, 0, (int)Math.Min((long)array.Length, num))) > 0)
		{
			output.Write(array, 0, num2);
			num -= num2;
			progress?.ReportAdd(num2);
		}
	}

	public static void WriteAllBytes(this Stream input, string filename, IProgressReport progress = null)
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Expected O, but got Unknown
		input.Position = 0L;
		FileStream val = new FileStream(filename, (FileMode)2, (FileAccess)2);
		try
		{
			input.CopyStream((Stream)(object)val, input.Length, progress);
		}
		finally
		{
			((global::System.IDisposable)val)?.Dispose();
		}
	}

	public static string ReadAsciiZ(this BinaryReader reader, int maxLength = 2147483647)
	{
		long position = reader.BaseStream.Position;
		int num = 0;
		while (reader.BaseStream.ReadByte() > 1 && num < maxLength)
		{
			num++;
		}
		reader.BaseStream.Position = position;
		string result = reader.ReadAscii(num);
		Stream baseStream = reader.BaseStream;
		long position2 = baseStream.Position;
		baseStream.Position = position2 + 1;
		return result;
	}

	public static string ReadUtf8Z(this BinaryReader reader, int maxLength = 2147483647)
	{
		long position = reader.BaseStream.Position;
		int num = 0;
		while (reader.BaseStream.ReadByte() > 1 && num < maxLength)
		{
			num++;
		}
		reader.BaseStream.Position = position;
		string result = reader.ReadUtf8(num);
		Stream baseStream = reader.BaseStream;
		long position2 = baseStream.Position;
		baseStream.Position = position2 + 1;
		return result;
	}

	public static void WriteUtf8(this BinaryWriter writer, string value)
	{
		byte[] bytes = Encoding.UTF8.GetBytes(value);
		writer.Write(bytes);
	}

	public static void WriteUtf8Z(this BinaryWriter writer, string value)
	{
		writer.WriteUtf8(value);
		writer.Write((byte)0);
	}

	public static string ReadAscii(this BinaryReader reader, int size)
	{
		return Encoding.ASCII.GetString(reader.ReadBytes(size), 0, size);
	}

	public static string ReadUtf8(this BinaryReader reader, int size)
	{
		return Encoding.UTF8.GetString(reader.ReadBytes(size), 0, size);
	}

	public static long MediaToReal(long media)
	{
		return 512 * media;
	}

	public static string GetBytesReadable(long bytes)
	{
		long num = ((bytes < 0) ? (-bytes) : bytes);
		string text;
		double num2;
		if (num >= 1152921504606846976L)
		{
			text = "EB";
			num2 = bytes >> 50;
		}
		else if (num >= 1125899906842624L)
		{
			text = "PB";
			num2 = bytes >> 40;
		}
		else if (num >= 1099511627776L)
		{
			text = "TB";
			num2 = bytes >> 30;
		}
		else if (num >= 1073741824)
		{
			text = "GB";
			num2 = bytes >> 20;
		}
		else if (num >= 1048576)
		{
			text = "MB";
			num2 = bytes >> 10;
		}
		else
		{
			if (num < 1024)
			{
				return bytes.ToString("0 B");
			}
			text = "KB";
			num2 = bytes;
		}
		return (num2 / 1024.0).ToString("0.### ") + text;
	}

	public static void IncrementByteArray(byte[] array)
	{
		int num = array.Length - 1;
		while (num >= 0 && ++array[num] == 0)
		{
			num--;
		}
	}

	public static void MemDump(this StringBuilder sb, string prefix, byte[] data)
	{
		int num = 32;
		int num2 = data.Length;
		bool flag = true;
		int num3 = 0;
		AppendInterpolatedStringHandler val = default(AppendInterpolatedStringHandler);
		while (num2 > 0)
		{
			num = Math.Min(num, num2);
			if (flag)
			{
				sb.Append(prefix);
				flag = false;
			}
			else
			{
				sb.Append(' ', prefix.Length);
			}
			for (int i = 0; i < num; i++)
			{
				((AppendInterpolatedStringHandler)(ref val))._002Ector(0, 1, sb);
				((AppendInterpolatedStringHandler)(ref val)).AppendFormatted<byte>(data[num3++], "X2");
				sb.Append(ref val);
			}
			sb.AppendLine();
			num2 -= num;
		}
	}

	public static string GetKeyRevisionSummary(int revision)
	{
		return revision switch
		{
			0 => "1.0.0-2.3.0", 
			1 => "3.0.0", 
			2 => "3.0.1-3.0.2", 
			3 => "4.0.0-4.1.0", 
			4 => "5.0.0-5.1.0", 
			5 => "6.0.0-6.0.1", 
			6 => "6.2.0", 
			7 => "7.0.0-8.0.1", 
			8 => "8.1.0-8.1.1", 
			9 => "9.0.0-9.0.1", 
			10 => "9.1.0-12.0.3", 
			11 => "12.1.0", 
			12 => "13.0.0-13.2.1", 
			13 => "14.0.0-14.1.2", 
			14 => "15.0.0-15.0.1", 
			15 => "16.0.0-16.1.0", 
			16 => "17.0.0-17.0.1", 
			17 => "18.0.0-", 
			_ => "Unknown", 
		};
	}

	public static int GetMasterKeyRevision(int keyGeneration)
	{
		if (keyGeneration == 0)
		{
			return 0;
		}
		return keyGeneration - 1;
	}
}
