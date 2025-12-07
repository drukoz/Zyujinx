using System;
using LibHac.Common;
using LibHac.Fs.Fsa;

namespace LibHac.Fs;

internal class _003CReadOnlyFileSystem_003EF7F3513BD83502ACF4BF5800B7609D7A842376AF3954D1E1E67E64FD03A6E9C6A__ReadOnlyFile : IFile
{
	private UniqueRef<IFile> _baseFile;

	public _003CReadOnlyFileSystem_003EF7F3513BD83502ACF4BF5800B7609D7A842376AF3954D1E1E67E64FD03A6E9C6A__ReadOnlyFile(ref UniqueRef<IFile> baseFile)
	{
		_baseFile = new UniqueRef<IFile>(ref baseFile);
	}

	public override void Dispose()
	{
		_baseFile.Destroy();
		base.Dispose();
	}

	protected override Result DoRead(out long bytesRead, long offset, global::System.Span<byte> destination, in ReadOption option)
	{
		return _baseFile.Get.Read(out bytesRead, offset, destination, in option);
	}

	protected override Result DoGetSize(out long size)
	{
		return _baseFile.Get.GetSize(out size);
	}

	protected override Result DoFlush()
	{
		return Result.Success;
	}

	protected override Result DoWrite(long offset, global::System.ReadOnlySpan<byte> source, in WriteOption option)
	{
		return ResultFs.UnsupportedWriteForReadOnlyFile.Log();
	}

	protected override Result DoSetSize(long size)
	{
		return ResultFs.UnsupportedWriteForReadOnlyFile.Log();
	}

	protected override Result DoOperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
	{
		if ((uint)(operationId - 2) <= 1u)
		{
			return _baseFile.Get.OperateRange(outBuffer, operationId, offset, size, inBuffer);
		}
		return ResultFs.UnsupportedOperateRangeForReadOnlyFile.Log();
	}
}
