using System;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Fsa;

namespace LibHac.FsSystem;

/// <summary>
/// An <see cref="T:LibHac.Fs.Fsa.IFile" /> wrapper that forwards all calls to the base <see cref="T:LibHac.Fs.Fsa.IFile" />.
/// Meant for use as a base class when the derived class only needs to override some of the methods.
/// </summary>
/// <remarks>Based on nnSdk 13.4.0 (FS 13.1.0)</remarks>
public class ForwardingFile : IFile
{
	protected UniqueRef<IFile> BaseFile;

	protected ForwardingFile(ref UniqueRef<IFile> baseFile)
	{
		BaseFile = new UniqueRef<IFile>(ref baseFile);
	}

	public override void Dispose()
	{
		BaseFile.Destroy();
		base.Dispose();
	}

	protected override Result DoRead(out long bytesRead, long offset, global::System.Span<byte> destination, in ReadOption option)
	{
		return BaseFile.Get.Read(out bytesRead, offset, destination, in option);
	}

	protected override Result DoWrite(long offset, global::System.ReadOnlySpan<byte> source, in WriteOption option)
	{
		return BaseFile.Get.Write(offset, source, in option);
	}

	protected override Result DoFlush()
	{
		return BaseFile.Get.Flush();
	}

	protected override Result DoSetSize(long size)
	{
		return BaseFile.Get.SetSize(size);
	}

	protected override Result DoGetSize(out long size)
	{
		return BaseFile.Get.GetSize(out size);
	}

	protected override Result DoOperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
	{
		return BaseFile.Get.OperateRange(outBuffer, operationId, offset, size, inBuffer);
	}
}
