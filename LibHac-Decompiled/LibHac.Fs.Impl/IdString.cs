using System;
using System.Buffers;
using System.Buffers.Text;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Gc.Impl;

namespace LibHac.Fs.Impl;

public struct IdString
{
	private Buffer32 _buffer;

	[MethodImpl(8)]
	[UnscopedRef]
	private global::System.ReadOnlySpan<byte> ToValueString(int value)
	{
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		int i = default(int);
		Utf8Formatter.TryFormat(value, _buffer.Bytes, ref i, default(StandardFormat));
		_buffer[i] = 0;
		return global::System.Span<byte>.op_Implicit(_buffer.Bytes);
	}

	[UnscopedRef]
	public global::System.ReadOnlySpan<byte> ToString(Priority value)
	{
		return value switch
		{
			Priority.Realtime => (global::System.ReadOnlySpan<byte>)new byte[8] { 82, 101, 97, 108, 116, 105, 109, 101 }, 
			Priority.Normal => (global::System.ReadOnlySpan<byte>)new byte[6] { 78, 111, 114, 109, 97, 108 }, 
			Priority.Low => (global::System.ReadOnlySpan<byte>)new byte[3] { 76, 111, 119 }, 
			_ => ToValueString((int)value), 
		};
	}

	[UnscopedRef]
	public global::System.ReadOnlySpan<byte> ToString(PriorityRaw value)
	{
		return value switch
		{
			PriorityRaw.Realtime => (global::System.ReadOnlySpan<byte>)new byte[8] { 82, 101, 97, 108, 116, 105, 109, 101 }, 
			PriorityRaw.Normal => (global::System.ReadOnlySpan<byte>)new byte[6] { 78, 111, 114, 109, 97, 108 }, 
			PriorityRaw.Low => (global::System.ReadOnlySpan<byte>)new byte[3] { 76, 111, 119 }, 
			PriorityRaw.Background => (global::System.ReadOnlySpan<byte>)new byte[10] { 66, 97, 99, 107, 103, 114, 111, 117, 110, 100 }, 
			_ => ToValueString((int)value), 
		};
	}

	[UnscopedRef]
	public global::System.ReadOnlySpan<byte> ToString(ImageDirectoryId value)
	{
		return value switch
		{
			ImageDirectoryId.Nand => (global::System.ReadOnlySpan<byte>)new byte[4] { 78, 97, 110, 100 }, 
			ImageDirectoryId.SdCard => (global::System.ReadOnlySpan<byte>)new byte[6] { 83, 100, 67, 97, 114, 100 }, 
			_ => ToValueString((int)value), 
		};
	}

	[UnscopedRef]
	public global::System.ReadOnlySpan<byte> ToString(ContentStorageId value)
	{
		return value switch
		{
			ContentStorageId.System => (global::System.ReadOnlySpan<byte>)new byte[6] { 83, 121, 115, 116, 101, 109 }, 
			ContentStorageId.User => (global::System.ReadOnlySpan<byte>)new byte[4] { 85, 115, 101, 114 }, 
			ContentStorageId.SdCard => (global::System.ReadOnlySpan<byte>)new byte[6] { 83, 100, 67, 97, 114, 100 }, 
			_ => ToValueString((int)value), 
		};
	}

	[UnscopedRef]
	public global::System.ReadOnlySpan<byte> ToString(GameCardPartition value)
	{
		return value switch
		{
			GameCardPartition.Update => (global::System.ReadOnlySpan<byte>)new byte[6] { 85, 112, 100, 97, 116, 101 }, 
			GameCardPartition.Normal => (global::System.ReadOnlySpan<byte>)new byte[6] { 78, 111, 114, 109, 97, 108 }, 
			GameCardPartition.Secure => (global::System.ReadOnlySpan<byte>)new byte[6] { 83, 101, 99, 117, 114, 101 }, 
			GameCardPartition.Logo => (global::System.ReadOnlySpan<byte>)new byte[4] { 76, 111, 103, 111 }, 
			_ => ToValueString((int)value), 
		};
	}

	[UnscopedRef]
	public global::System.ReadOnlySpan<byte> ToString(SaveDataSpaceId value)
	{
		return value switch
		{
			SaveDataSpaceId.System => (global::System.ReadOnlySpan<byte>)new byte[6] { 83, 121, 115, 116, 101, 109 }, 
			SaveDataSpaceId.User => (global::System.ReadOnlySpan<byte>)new byte[4] { 85, 115, 101, 114 }, 
			SaveDataSpaceId.SdSystem => (global::System.ReadOnlySpan<byte>)new byte[8] { 83, 100, 83, 121, 115, 116, 101, 109 }, 
			SaveDataSpaceId.ProperSystem => (global::System.ReadOnlySpan<byte>)new byte[12]
			{
				80, 114, 111, 112, 101, 114, 83, 121, 115, 116,
				101, 109
			}, 
			_ => ToValueString((int)value), 
		};
	}

	[UnscopedRef]
	public global::System.ReadOnlySpan<byte> ToString(SaveDataFormatType value)
	{
		return value switch
		{
			SaveDataFormatType.Normal => (global::System.ReadOnlySpan<byte>)new byte[6] { 78, 111, 114, 109, 97, 108 }, 
			SaveDataFormatType.NoJournal => (global::System.ReadOnlySpan<byte>)new byte[9] { 78, 111, 74, 111, 117, 114, 110, 97, 108 }, 
			_ => ToValueString((int)value), 
		};
	}

	[UnscopedRef]
	public global::System.ReadOnlySpan<byte> ToString(ContentType value)
	{
		return value switch
		{
			ContentType.Meta => (global::System.ReadOnlySpan<byte>)new byte[4] { 77, 101, 116, 97 }, 
			ContentType.Control => (global::System.ReadOnlySpan<byte>)new byte[7] { 67, 111, 110, 116, 114, 111, 108 }, 
			ContentType.Manual => (global::System.ReadOnlySpan<byte>)new byte[6] { 77, 97, 110, 117, 97, 108 }, 
			ContentType.Logo => (global::System.ReadOnlySpan<byte>)new byte[4] { 76, 111, 103, 111 }, 
			ContentType.Data => (global::System.ReadOnlySpan<byte>)new byte[4] { 68, 97, 116, 97 }, 
			_ => ToValueString((int)value), 
		};
	}

	[UnscopedRef]
	public global::System.ReadOnlySpan<byte> ToString(BisPartitionId value)
	{
		return value switch
		{
			BisPartitionId.BootPartition1Root => (global::System.ReadOnlySpan<byte>)new byte[18]
			{
				66, 111, 111, 116, 80, 97, 114, 116, 105, 116,
				105, 111, 110, 49, 82, 111, 111, 116
			}, 
			BisPartitionId.BootPartition2Root => (global::System.ReadOnlySpan<byte>)new byte[18]
			{
				66, 111, 111, 116, 80, 97, 114, 116, 105, 116,
				105, 111, 110, 50, 82, 111, 111, 116
			}, 
			BisPartitionId.UserDataRoot => (global::System.ReadOnlySpan<byte>)new byte[12]
			{
				85, 115, 101, 114, 68, 97, 116, 97, 82, 111,
				111, 116
			}, 
			BisPartitionId.BootConfigAndPackage2Part1 => (global::System.ReadOnlySpan<byte>)new byte[26]
			{
				66, 111, 111, 116, 67, 111, 110, 102, 105, 103,
				65, 110, 100, 80, 97, 99, 107, 97, 103, 101,
				50, 80, 97, 114, 116, 49
			}, 
			BisPartitionId.BootConfigAndPackage2Part2 => (global::System.ReadOnlySpan<byte>)new byte[26]
			{
				66, 111, 111, 116, 67, 111, 110, 102, 105, 103,
				65, 110, 100, 80, 97, 99, 107, 97, 103, 101,
				50, 80, 97, 114, 116, 50
			}, 
			BisPartitionId.BootConfigAndPackage2Part3 => (global::System.ReadOnlySpan<byte>)new byte[26]
			{
				66, 111, 111, 116, 67, 111, 110, 102, 105, 103,
				65, 110, 100, 80, 97, 99, 107, 97, 103, 101,
				50, 80, 97, 114, 116, 51
			}, 
			BisPartitionId.BootConfigAndPackage2Part4 => (global::System.ReadOnlySpan<byte>)new byte[26]
			{
				66, 111, 111, 116, 67, 111, 110, 102, 105, 103,
				65, 110, 100, 80, 97, 99, 107, 97, 103, 101,
				50, 80, 97, 114, 116, 52
			}, 
			BisPartitionId.BootConfigAndPackage2Part5 => (global::System.ReadOnlySpan<byte>)new byte[26]
			{
				66, 111, 111, 116, 67, 111, 110, 102, 105, 103,
				65, 110, 100, 80, 97, 99, 107, 97, 103, 101,
				50, 80, 97, 114, 116, 53
			}, 
			BisPartitionId.BootConfigAndPackage2Part6 => (global::System.ReadOnlySpan<byte>)new byte[26]
			{
				66, 111, 111, 116, 67, 111, 110, 102, 105, 103,
				65, 110, 100, 80, 97, 99, 107, 97, 103, 101,
				50, 80, 97, 114, 116, 54
			}, 
			BisPartitionId.CalibrationBinary => (global::System.ReadOnlySpan<byte>)new byte[17]
			{
				67, 97, 108, 105, 98, 114, 97, 116, 105, 111,
				110, 66, 105, 110, 97, 114, 121
			}, 
			BisPartitionId.CalibrationFile => (global::System.ReadOnlySpan<byte>)new byte[15]
			{
				67, 97, 108, 105, 98, 114, 97, 116, 105, 111,
				110, 70, 105, 108, 101
			}, 
			BisPartitionId.SafeMode => (global::System.ReadOnlySpan<byte>)new byte[8] { 83, 97, 102, 101, 77, 111, 100, 101 }, 
			BisPartitionId.User => (global::System.ReadOnlySpan<byte>)new byte[4] { 85, 115, 101, 114 }, 
			BisPartitionId.System => (global::System.ReadOnlySpan<byte>)new byte[6] { 83, 121, 115, 116, 101, 109 }, 
			BisPartitionId.SystemProperEncryption => (global::System.ReadOnlySpan<byte>)new byte[22]
			{
				83, 121, 115, 116, 101, 109, 80, 114, 111, 112,
				101, 114, 69, 110, 99, 114, 121, 112, 116, 105,
				111, 110
			}, 
			BisPartitionId.SystemProperPartition => (global::System.ReadOnlySpan<byte>)new byte[21]
			{
				83, 121, 115, 116, 101, 109, 80, 114, 111, 112,
				101, 114, 80, 97, 114, 116, 105, 116, 105, 111,
				110
			}, 
			BisPartitionId.DeviceTreeBlob => (global::System.ReadOnlySpan<byte>)new byte[7] { 73, 110, 118, 97, 108, 105, 100 }, 
			_ => ToValueString((int)value), 
		};
	}

	[UnscopedRef]
	public global::System.ReadOnlySpan<byte> ToString(DirectoryEntryType value)
	{
		return value switch
		{
			DirectoryEntryType.Directory => (global::System.ReadOnlySpan<byte>)new byte[9] { 68, 105, 114, 101, 99, 116, 111, 114, 121 }, 
			DirectoryEntryType.File => (global::System.ReadOnlySpan<byte>)new byte[4] { 70, 105, 108, 101 }, 
			_ => ToValueString((int)value), 
		};
	}

	[UnscopedRef]
	public global::System.ReadOnlySpan<byte> ToString(MountHostOption value)
	{
		if (value.Flags == MountHostOptionFlag.PseudoCaseSensitive)
		{
			return (global::System.ReadOnlySpan<byte>)new byte[39]
			{
				77, 111, 117, 110, 116, 72, 111, 115, 116, 79,
				112, 116, 105, 111, 110, 70, 108, 97, 103, 95,
				80, 115, 101, 117, 100, 111, 67, 97, 115, 101,
				83, 101, 110, 115, 105, 116, 105, 118, 101
			};
		}
		return ToValueString((int)value.Flags);
	}

	[UnscopedRef]
	public global::System.ReadOnlySpan<byte> ToString(MemoryCapacity value)
	{
		return value switch
		{
			MemoryCapacity.Capacity1GB => (global::System.ReadOnlySpan<byte>)new byte[3] { 49, 71, 66 }, 
			MemoryCapacity.Capacity2GB => (global::System.ReadOnlySpan<byte>)new byte[3] { 50, 71, 66 }, 
			MemoryCapacity.Capacity4GB => (global::System.ReadOnlySpan<byte>)new byte[3] { 52, 71, 66 }, 
			MemoryCapacity.Capacity8GB => (global::System.ReadOnlySpan<byte>)new byte[3] { 56, 71, 66 }, 
			MemoryCapacity.Capacity16GB => (global::System.ReadOnlySpan<byte>)new byte[4] { 49, 54, 71, 66 }, 
			MemoryCapacity.Capacity32GB => (global::System.ReadOnlySpan<byte>)new byte[4] { 51, 50, 71, 66 }, 
			_ => ToValueString((int)value), 
		};
	}

	[UnscopedRef]
	public global::System.ReadOnlySpan<byte> ToString(SelSec value)
	{
		return value switch
		{
			SelSec.T1 => (global::System.ReadOnlySpan<byte>)new byte[2] { 84, 49 }, 
			SelSec.T2 => (global::System.ReadOnlySpan<byte>)new byte[2] { 84, 50 }, 
			_ => ToValueString((int)value), 
		};
	}

	[UnscopedRef]
	public global::System.ReadOnlySpan<byte> ToString(KekIndex value)
	{
		return value switch
		{
			KekIndex.Version0 => (global::System.ReadOnlySpan<byte>)new byte[8] { 86, 101, 114, 115, 105, 111, 110, 48 }, 
			KekIndex.ForDev => (global::System.ReadOnlySpan<byte>)new byte[13]
			{
				86, 101, 114, 115, 105, 111, 110, 70, 111, 114,
				68, 101, 118
			}, 
			_ => ToValueString((int)value), 
		};
	}

	[UnscopedRef]
	public global::System.ReadOnlySpan<byte> ToString(AccessControl1ClockRate value)
	{
		return value switch
		{
			AccessControl1ClockRate.ClockRate25MHz => (global::System.ReadOnlySpan<byte>)new byte[6] { 50, 53, 32, 77, 72, 122 }, 
			AccessControl1ClockRate.ClockRate50MHz => (global::System.ReadOnlySpan<byte>)new byte[6] { 53, 48, 32, 77, 72, 122 }, 
			_ => ToValueString((int)value), 
		};
	}

	[UnscopedRef]
	public global::System.ReadOnlySpan<byte> ToString(FwVersion value)
	{
		return value switch
		{
			FwVersion.ForDev => (global::System.ReadOnlySpan<byte>)new byte[6] { 70, 111, 114, 68, 101, 118 }, 
			FwVersion.Since1_0_0 => (global::System.ReadOnlySpan<byte>)new byte[5] { 49, 46, 48, 46, 48 }, 
			FwVersion.Since4_0_0 => (global::System.ReadOnlySpan<byte>)new byte[5] { 52, 46, 48, 46, 48 }, 
			FwVersion.Since9_0_0 => (global::System.ReadOnlySpan<byte>)new byte[5] { 57, 46, 48, 46, 48 }, 
			FwVersion.Since11_0_0 => (global::System.ReadOnlySpan<byte>)new byte[6] { 49, 49, 46, 48, 46, 48 }, 
			FwVersion.Since12_0_0 => (global::System.ReadOnlySpan<byte>)new byte[6] { 49, 50, 46, 48, 46, 48 }, 
			_ => ToValueString((int)value), 
		};
	}

	[UnscopedRef]
	public global::System.ReadOnlySpan<byte> ToString(GameCardCompatibilityType value)
	{
		return value switch
		{
			GameCardCompatibilityType.Normal => (global::System.ReadOnlySpan<byte>)new byte[6] { 78, 111, 114, 109, 97, 108 }, 
			GameCardCompatibilityType.Terra => (global::System.ReadOnlySpan<byte>)new byte[5] { 84, 101, 114, 114, 97 }, 
			_ => ToValueString((int)value), 
		};
	}
}
