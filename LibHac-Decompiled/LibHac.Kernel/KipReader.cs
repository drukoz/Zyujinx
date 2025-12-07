using System;
using System.Buffers.Binary;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Common.FixedArrays;
using LibHac.Fs;

namespace LibHac.Kernel;

public class KipReader : global::System.IDisposable
{
	public enum SegmentType
	{
		Text,
		Ro,
		Data,
		Bss,
		Reserved1,
		Reserved2
	}

	private SharedRef<IStorage> _kipStorage;

	private KipHeader _header;

	public global::System.ReadOnlySpan<uint> Capabilities => _003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array32<uint>, uint>(in _header.Capabilities, 32);

	public U8Span Name => new U8Span(_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array12<byte>, byte>(in _header.Name, 12));

	public ulong ProgramId => _header.ProgramId;

	public int Version => _header.Version;

	public byte Priority => _header.Priority;

	public byte IdealCoreId => _header.IdealCoreId;

	public bool IsTextCompressed => ((global::System.Enum)_header.Flags).HasFlag((global::System.Enum)KipHeader.Flag.TextCompress);

	public bool IsRoCompressed => ((global::System.Enum)_header.Flags).HasFlag((global::System.Enum)KipHeader.Flag.RoCompress);

	public bool IsDataCompressed => ((global::System.Enum)_header.Flags).HasFlag((global::System.Enum)KipHeader.Flag.DataCompress);

	public bool Is64Bit => ((global::System.Enum)_header.Flags).HasFlag((global::System.Enum)KipHeader.Flag.Is64BitInstruction);

	public bool Is64BitAddressSpace => ((global::System.Enum)_header.Flags).HasFlag((global::System.Enum)KipHeader.Flag.ProcessAddressSpace64Bit);

	public bool UsesSecureMemory => ((global::System.Enum)_header.Flags).HasFlag((global::System.Enum)KipHeader.Flag.UseSecureMemory);

	public global::System.ReadOnlySpan<KipHeader.SegmentHeader> Segments => global::System.Span<KipHeader.SegmentHeader>.op_Implicit(_header.Segments);

	public int AffinityMask => _header.AffinityMask;

	public int StackSize => _header.StackSize;

	public void Dispose()
	{
		_kipStorage.Destroy();
	}

	public Result Initialize([In][RequiresLocation] ref SharedRef<IStorage> kipData)
	{
		if (!kipData.HasValue)
		{
			return ResultLibHac.NullArgument.Log();
		}
		Result size2 = kipData.Get.GetSize(out var size);
		if (size2.IsFailure())
		{
			return size2.Miss();
		}
		if (size < global::System.Runtime.CompilerServices.Unsafe.SizeOf<KipHeader>())
		{
			return ResultLibHac.InvalidKipFileSize.Log();
		}
		size2 = kipData.Get.Read(0L, SpanHelpers.AsByteSpan(ref _header));
		if (size2.IsFailure())
		{
			return size2.Miss();
		}
		if (!_header.IsValid)
		{
			return ResultLibHac.InvalidKipMagic.Log();
		}
		_kipStorage.SetByCopy(ref kipData);
		return Result.Success;
	}

	/// <summary>
	/// Gets the raw input KIP file.
	/// </summary>
	/// <param name="outKipData">If the operation returns successfully, an <see cref="T:LibHac.Fs.IStorage" />
	/// containing the KIP data.</param>
	/// <returns>The <see cref="T:LibHac.Result" /> of the operation.</returns>
	public Result GetRawData(ref UniqueRef<IStorage> outKipData)
	{
		int fileSize = GetFileSize();
		long size;
		Result size2 = _kipStorage.Get.GetSize(out size);
		if (size2.IsFailure())
		{
			return size2.Miss();
		}
		if (size < fileSize)
		{
			return ResultLibHac.InvalidKipFileSize.Log();
		}
		outKipData.Reset(new SubStorage(ref _kipStorage, 0L, fileSize));
		return Result.Success;
	}

	public Result GetSegmentSize(SegmentType segment, out int size)
	{
		UnsafeHelpers.SkipParamInit<int>(out size);
		if ((uint)segment <= 5u)
		{
			size = _header.Segments[(int)segment].Size;
			return Result.Success;
		}
		return ResultLibHac.ArgumentOutOfRange.Log();
	}

	public int GetFileSize()
	{
		int num = global::System.Runtime.CompilerServices.Unsafe.SizeOf<KipHeader>();
		for (int i = 0; i < Segments.Length; i++)
		{
			num += ((KipHeader.SegmentHeader)Segments[i]).FileSize;
		}
		return num;
	}

	public int GetUncompressedSize()
	{
		int num = global::System.Runtime.CompilerServices.Unsafe.SizeOf<KipHeader>();
		for (int i = 0; i < Segments.Length; i++)
		{
			if (((KipHeader.SegmentHeader)Segments[i]).FileSize != 0)
			{
				num += ((KipHeader.SegmentHeader)Segments[i]).Size;
			}
		}
		return num;
	}

	public unsafe Result ReadSegment(SegmentType segment, global::System.Span<byte> buffer)
	{
		Result segmentSize = GetSegmentSize(segment, out var size);
		if (segmentSize.IsFailure())
		{
			return segmentSize.Miss();
		}
		if (buffer.Length < size)
		{
			return ResultLibHac.BufferTooSmall.Log();
		}
		KipHeader.SegmentHeader segmentHeader = *(KipHeader.SegmentHeader*)Segments[(int)segment];
		if (segmentHeader.Size == 0)
		{
			return Result.Success;
		}
		if (segmentHeader.FileSize == 0)
		{
			buffer.Slice(0, segmentHeader.Size).Clear();
			return Result.Success;
		}
		int num = CalculateSegmentOffset((int)segment);
		segmentSize = _kipStorage.Get.GetSize(out var size2);
		if (segmentSize.IsFailure())
		{
			return segmentSize.Miss();
		}
		if (size2 < num + segmentHeader.FileSize)
		{
			return ResultLibHac.InvalidKipFileSize.Log();
		}
		segmentSize = _kipStorage.Get.Read(num, buffer.Slice(0, segmentHeader.FileSize));
		if (segmentSize.IsFailure())
		{
			return segmentSize.Miss();
		}
		if (segment switch
		{
			SegmentType.Text => IsTextCompressed, 
			SegmentType.Ro => IsRoCompressed, 
			SegmentType.Data => IsDataCompressed, 
			_ => false, 
		})
		{
			segmentSize = DecompressBlz(buffer, segmentHeader.FileSize);
			if (segmentSize.IsFailure())
			{
				return segmentSize.Miss();
			}
		}
		return Result.Success;
	}

	public Result ReadUncompressedKip(global::System.Span<byte> buffer)
	{
		if (buffer.Length < GetUncompressedSize())
		{
			return ResultLibHac.BufferTooSmall.Log();
		}
		global::System.Span<byte> buffer2 = buffer.Slice(global::System.Runtime.CompilerServices.Unsafe.SizeOf<KipHeader>());
		for (int i = 0; i < Segments.Length; i++)
		{
			if (((KipHeader.SegmentHeader)Segments[i]).FileSize != 0)
			{
				Result result = ReadSegment((SegmentType)i, buffer2);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				buffer2 = buffer2.Slice(((KipHeader.SegmentHeader)Segments[i]).Size);
			}
		}
		ref KipHeader reference = ref global::System.Runtime.CompilerServices.Unsafe.As<byte, KipHeader>(ref MemoryMarshal.GetReference<byte>(buffer));
		reference = _header;
		reference.Flags &= ~(KipHeader.Flag.TextCompress | KipHeader.Flag.RoCompress | KipHeader.Flag.DataCompress);
		global::System.Span<KipHeader.SegmentHeader> segments = reference.Segments;
		for (int j = 0; j < segments.Length; j++)
		{
			ref KipHeader.SegmentHeader reference2 = ref segments[j];
			if (reference2.FileSize != 0)
			{
				reference2.FileSize = reference2.Size;
			}
		}
		return Result.Success;
	}

	private int CalculateSegmentOffset(int index)
	{
		int num = global::System.Runtime.CompilerServices.Unsafe.SizeOf<KipHeader>();
		global::System.ReadOnlySpan<KipHeader.SegmentHeader> segments = Segments;
		for (int i = 0; i < index; i++)
		{
			num += ((KipHeader.SegmentHeader)segments[i]).FileSize;
		}
		return num;
	}

	private static Result DecompressBlz(global::System.Span<byte> buffer, int compressedDataSize)
	{
		if (buffer.Length < 12)
		{
			return ResultLibHac.InvalidKipSegmentSize.Log();
		}
		global::System.Span<byte> span = buffer.Slice(compressedDataSize - 12);
		int num = BinaryPrimitives.ReadInt32LittleEndian(global::System.Span<byte>.op_Implicit(span));
		int num2 = BinaryPrimitives.ReadInt32LittleEndian(global::System.Span<byte>.op_Implicit(span.Slice(4)));
		int num3 = BinaryPrimitives.ReadInt32LittleEndian(global::System.Span<byte>.op_Implicit(span.Slice(8)));
		if (buffer.Length < num + num3)
		{
			return ResultLibHac.BufferTooSmall.Log();
		}
		global::System.Span<byte> span2 = buffer.Slice(compressedDataSize - num);
		int num4 = num - num2;
		int num5 = num + num3;
		while (num5 != 0)
		{
			byte b = span2[--num4];
			for (int i = 0; i < 8; i++)
			{
				if ((b & 0x80u) != 0)
				{
					if (num4 < 2)
					{
						return ResultLibHac.KipSegmentDecompressionFailed.Log();
					}
					num4 -= 2;
					ushort num6 = BinaryPrimitives.ReadUInt16LittleEndian(global::System.Span<byte>.op_Implicit(span2.Slice(num4)));
					int num7 = (num6 & 0xFFF) + 3;
					int num8 = Math.Min(((num6 >> 12) & 0xF) + 3, num5);
					num5 -= num8;
					for (int j = 0; j < num8; j++)
					{
						span2[num5 + j] = span2[num5 + num7 + j];
					}
				}
				else
				{
					if (num4 < 1)
					{
						return ResultLibHac.KipSegmentDecompressionFailed.Log();
					}
					span2[--num5] = span2[--num4];
				}
				b = (byte)(b << 1);
				if (num5 == 0)
				{
					return Result.Success;
				}
			}
		}
		return Result.Success;
	}
}
