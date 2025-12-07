using System;
using System.Buffers.Binary;
using LibHac.Util;

namespace LibHac.FsSystem;

public static class BitmapUtils
{
	public static int ILog2(uint value)
	{
		return 31 - BitUtil.CountLeadingZeros<uint>(value);
	}

	internal static uint ReadU32(global::System.ReadOnlySpan<byte> buffer, int offset)
	{
		return BinaryPrimitives.ReadUInt32LittleEndian(buffer.Slice(offset));
	}

	internal static void WriteU32(global::System.Span<byte> buffer, int offset, uint value)
	{
		BinaryPrimitives.WriteUInt32LittleEndian(buffer.Slice(offset), value);
	}

	internal static int CountLeadingZeros(uint value)
	{
		return BitUtil.CountLeadingZeros<uint>(value);
	}

	internal static int CountLeadingOnes(uint value)
	{
		return CountLeadingZeros(~value);
	}
}
