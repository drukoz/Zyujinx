using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs.Fsa;
using LibHac.FsSrv.Sf;
using LibHac.Sf;

namespace LibHac.Fs.Impl;

/// <summary>
/// An adapter for using an <see cref="T:LibHac.FsSrv.Sf.IFile" /> service object as an <see cref="T:LibHac.Fs.Fsa.IFile" />. Used
/// when receiving a Horizon IPC file object so it can be used as an <see cref="T:LibHac.Fs.Fsa.IFile" /> locally.
/// </summary>
/// <remarks>Based on nnSdk 14.3.0</remarks>
internal class FileServiceObjectAdapter : LibHac.Fs.Fsa.IFile
{
	private SharedRef<LibHac.FsSrv.Sf.IFile> _baseFile;

	public FileServiceObjectAdapter([In][RequiresLocation] ref SharedRef<LibHac.FsSrv.Sf.IFile> baseFile)
	{
		_baseFile = SharedRef<LibHac.FsSrv.Sf.IFile>.CreateCopy(ref baseFile);
	}

	public override void Dispose()
	{
		_baseFile.Destroy();
		base.Dispose();
	}

	protected override Result DoRead(out long bytesRead, long offset, global::System.Span<byte> destination, in ReadOption option)
	{
		return _baseFile.Get.Read(out bytesRead, offset, new OutBuffer(destination), destination.Length, option);
	}

	protected override Result DoWrite(long offset, global::System.ReadOnlySpan<byte> source, in WriteOption option)
	{
		return _baseFile.Get.Write(offset, new InBuffer(source), source.Length, option);
	}

	protected override Result DoFlush()
	{
		return _baseFile.Get.Flush();
	}

	protected override Result DoSetSize(long size)
	{
		return _baseFile.Get.SetSize(size);
	}

	protected override Result DoGetSize(out long size)
	{
		return _baseFile.Get.GetSize(out size);
	}

	protected override Result DoOperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
	{
		switch (operationId)
		{
		case OperationId.QueryRange:
		{
			if (outBuffer.Length != global::System.Runtime.CompilerServices.Unsafe.SizeOf<QueryRangeInfo>())
			{
				return ResultFs.InvalidSize.Log();
			}
			ref QueryRangeInfo rangeInfo2 = ref SpanHelpers.AsStruct<QueryRangeInfo>(outBuffer);
			return _baseFile.Get.OperateRange(out rangeInfo2, 3, offset, size);
		}
		case OperationId.InvalidateCache:
		{
			QueryRangeInfo rangeInfo;
			return _baseFile.Get.OperateRange(out rangeInfo, 2, offset, size);
		}
		default:
			return _baseFile.Get.OperateRangeWithBuffer(new OutBuffer(outBuffer), new InBuffer(inBuffer), (int)operationId, offset, size);
		}
	}
}
