using System;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Fsa;

namespace LibHac.FsSystem;

/// <summary>
/// Wraps an <see cref="T:LibHac.Fs.Fsa.IFile" />, converting its returned <see cref="T:LibHac.Result" />s to different
/// <see cref="T:LibHac.Result" />s based on the <see cref="M:LibHac.FsSystem.IResultConvertFile.ConvertResult(LibHac.Result)" /> function.
/// </summary>
/// <remarks>Based on nnSdk 17.5.0 (FS 17.0.0)</remarks>
public abstract class IResultConvertFile : IFile
{
	private UniqueRef<IFile> _baseFile;

	protected IResultConvertFile(ref UniqueRef<IFile> baseFile)
	{
		_baseFile = new UniqueRef<IFile>(ref baseFile);
	}

	public override void Dispose()
	{
		_baseFile.Destroy();
		base.Dispose();
	}

	protected abstract Result ConvertResult(Result result);

	protected override Result DoRead(out long bytesRead, long offset, global::System.Span<byte> destination, in ReadOption option)
	{
		return ConvertResult(_baseFile.Get.Read(out bytesRead, offset, destination, in option)).Ret();
	}

	protected override Result DoWrite(long offset, global::System.ReadOnlySpan<byte> source, in WriteOption option)
	{
		return ConvertResult(_baseFile.Get.Write(offset, source, in option)).Ret();
	}

	protected override Result DoFlush()
	{
		return ConvertResult(_baseFile.Get.Flush()).Ret();
	}

	protected override Result DoSetSize(long size)
	{
		return ConvertResult(_baseFile.Get.SetSize(size)).Ret();
	}

	protected override Result DoGetSize(out long size)
	{
		return ConvertResult(_baseFile.Get.GetSize(out size)).Ret();
	}

	protected override Result DoOperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
	{
		return ConvertResult(_baseFile.Get.OperateRange(outBuffer, operationId, offset, size, inBuffer)).Ret();
	}
}
