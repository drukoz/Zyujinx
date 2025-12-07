using System;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Fsa;

namespace LibHac.FsSystem;

internal class _003CSaveDataFileSystem_003EFE419B0D3B028EE31388FD56A91E1BBA202FB77F205E8CDFA76941BA9848BAE20__SaveDataFile : IFile
{
	private UniqueRef<IFile> _file;

	public _003CSaveDataFileSystem_003EFE419B0D3B028EE31388FD56A91E1BBA202FB77F205E8CDFA76941BA9848BAE20__SaveDataFile(ref UniqueRef<IFile> file)
	{
		_file = new UniqueRef<IFile>(ref file);
	}

	public override void Dispose()
	{
		_file.Destroy();
		base.Dispose();
	}

	protected override Result DoRead(out long bytesRead, long offset, global::System.Span<byte> destination, in ReadOption option)
	{
		Result result = _file.Get.Read(out bytesRead, offset, destination);
		if (result.IsFailure())
		{
			if (ResultFs.InvalidSaveDataFileReadOffset.Includes(result))
			{
				return ResultFs.OutOfRange.LogConverted(result);
			}
			return result.Miss();
		}
		return Result.Success;
	}

	protected override Result DoWrite(long offset, global::System.ReadOnlySpan<byte> source, in WriteOption option)
	{
		return _file.Get.Write(offset, source, in option).Ret();
	}

	protected override Result DoFlush()
	{
		return _file.Get.Flush().Ret();
	}

	protected override Result DoSetSize(long size)
	{
		return _file.Get.SetSize(size).Ret();
	}

	protected override Result DoGetSize(out long size)
	{
		return _file.Get.GetSize(out size).Ret();
	}

	protected override Result DoOperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
	{
		if (operationId == OperationId.InvalidateCache)
		{
			return ResultFs.UnsupportedOperateRangeForSaveDataFile.Log();
		}
		return _file.Get.OperateRange(outBuffer, operationId, offset, size, inBuffer).Ret();
	}
}
