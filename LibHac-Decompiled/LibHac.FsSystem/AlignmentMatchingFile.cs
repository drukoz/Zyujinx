using System;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.Util;

namespace LibHac.FsSystem;

public class AlignmentMatchingFile : ForwardingFile
{
	private readonly OpenMode _openMode;

	public AlignmentMatchingFile(ref UniqueRef<IFile> baseFile, OpenMode openMode)
		: base(ref baseFile)
	{
		_openMode = openMode;
	}

	protected override Result DoWrite(long offset, global::System.ReadOnlySpan<byte> source, in WriteOption option)
	{
		Result result = DryWrite(out var needsAppend, offset, source.Length, in option, _openMode);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (needsAppend)
		{
			result = SetSize(offset + source.Length);
			if (result.IsFailure())
			{
				return result.Miss();
			}
		}
		result = GetSize(out var size);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		long num = Alignment.AlignDown<long>(offset, 16384L);
		long num2 = offset + source.Length;
		long num3 = Math.Min(Alignment.AlignUp<long>(num2, 512uL), size);
		if (num == offset && num3 == num2)
		{
			return BaseFile.Get.Write(offset, source, in option).Ret();
		}
		if (!((global::System.Enum)_openMode).HasFlag((global::System.Enum)OpenMode.Read))
		{
			return ResultFs.UnexpectedInAlignmentMatchableFileSystemA.Log();
		}
		long num4 = Math.Min(Alignment.AlignUp<long>(num2, 16384uL), size);
		int num5 = (int)(num4 - num);
		using PooledBuffer pooledBuffer = default(PooledBuffer);
		pooledBuffer.Allocate(num5, num5);
		if (offset != num)
		{
			int num6 = (int)(Math.Min(Alignment.AlignUp<long>(offset, 16384uL), size) - num);
			global::System.Span<byte> destination = pooledBuffer.GetBuffer().Slice(0, num6);
			IFile get = BaseFile.Get;
			ReadOption option2 = ReadOption.None;
			result = get.Read(out var bytesRead, num, destination, in option2);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			if (num6 != bytesRead)
			{
				return ResultFs.UnexpectedInAlignmentMatchableFileSystemA.Log();
			}
		}
		if ((offset == num || num4 != Math.Min(Alignment.AlignUp<long>(offset, 16384uL), size)) && num2 != num3)
		{
			long num7 = Alignment.AlignDown<long>(num2, 16384L);
			int num8 = (int)(num4 - num7);
			global::System.Span<byte> destination2 = pooledBuffer.GetBuffer().Slice((int)(num7 - num), num8);
			IFile get2 = BaseFile.Get;
			ReadOption option2 = ReadOption.None;
			result = get2.Read(out var bytesRead2, num7, destination2, in option2);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			if (num8 != bytesRead2)
			{
				return ResultFs.UnexpectedInAlignmentMatchableFileSystemA.Log();
			}
		}
		source.CopyTo(pooledBuffer.GetBuffer().Slice((int)(offset - num)));
		global::System.Span<byte> span = pooledBuffer.GetBuffer().Slice(0, (int)(num3 - num));
		result = BaseFile.Get.Write(num, global::System.Span<byte>.op_Implicit(span), in option);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}
}
