using System;
using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Common.FixedArrays;
using LibHac.Crypto;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.Util;

namespace LibHac.Loader;

public class NsoReader
{
	public enum SegmentType
	{
		Text,
		Ro,
		Data
	}

	public NsoHeader Header;

	[field: CompilerGenerated]
	private IFile NsoFile
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	public Result Initialize(IFile nsoFile)
	{
		long offset = 0L;
		global::System.Span<byte> destination = SpanHelpers.AsByteSpan(ref Header);
		ReadOption option = ReadOption.None;
		long bytesRead;
		Result result = nsoFile.Read(out bytesRead, offset, destination, in option);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (bytesRead != global::System.Runtime.CompilerServices.Unsafe.SizeOf<NsoHeader>())
		{
			return ResultLoader.InvalidNso.Log();
		}
		NsoFile = nsoFile;
		return Result.Success;
	}

	public Result GetSegmentSize(SegmentType segment, out uint size)
	{
		UnsafeHelpers.SkipParamInit<uint>(out size);
		if ((uint)segment <= 2u)
		{
			size = Header.Segments[(int)segment].Size;
			return Result.Success;
		}
		return ResultLibHac.ArgumentOutOfRange.Log();
	}

	public Result ReadSegment(SegmentType segment, global::System.Span<byte> buffer)
	{
		uint size;
		Result segmentSize = GetSegmentSize(segment, out size);
		if (segmentSize.IsFailure())
		{
			return segmentSize.Miss();
		}
		if (buffer.Length < size)
		{
			return ResultLibHac.BufferTooSmall.Log();
		}
		bool isCompressed = (((int)Header.Flags >> (int)segment) & 1) != 0;
		bool checkHash = (((int)Header.Flags >> (int)segment) & 8) != 0;
		return ReadSegmentImpl(ref Header.Segments[(int)segment], Header.CompressedSizes[(int)segment], Header.SegmentHashes[(int)segment], isCompressed, checkHash, buffer);
	}

	private Result ReadSegmentImpl(ref NsoHeader.SegmentHeader segment, uint fileSize, Array32<byte> fileHash, bool isCompressed, bool checkHash, global::System.Span<byte> buffer)
	{
		if (!isCompressed)
		{
			fileSize = segment.Size;
		}
		if (fileSize > segment.Size)
		{
			return ResultLoader.InvalidNso.Log();
		}
		uint num = (isCompressed ? ((uint)buffer.Length - fileSize) : 0u);
		IFile nsoFile = NsoFile;
		long offset = segment.FileOffset;
		global::System.Span<byte> destination = buffer.Slice((int)num);
		ReadOption option = ReadOption.None;
		long bytesRead;
		Result result = nsoFile.Read(out bytesRead, offset, destination, in option);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (bytesRead != fileSize)
		{
			return ResultLoader.InvalidNso.Log();
		}
		if (isCompressed)
		{
			MemoryExtensions.CopyTo<byte>(Lz4.Decompress(buffer.Slice((int)num).ToArray(), buffer.Length), buffer);
		}
		if (checkHash)
		{
			Array32<byte> buffer2 = default(Array32<byte>);
			Sha256.GenerateSha256Hash(global::System.Span<byte>.op_Implicit(buffer.Slice(0, (int)segment.Size)), _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array32<byte>, byte>(ref buffer2, 32));
			if (MemoryExtensions.SequenceCompareTo<byte>(_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array32<byte>, byte>(ref buffer2, 32), _003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array32<byte>, byte>(in fileHash, 32)) != 0)
			{
				return ResultLoader.InvalidNso.Log();
			}
		}
		return Result.Success;
	}
}
