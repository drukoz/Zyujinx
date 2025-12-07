using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.FsSrv.Sf;
using LibHac.FsSrv.Storage.Sf;
using LibHac.Sf;

namespace LibHac.Fs.Impl;

/// <summary>
/// An adapter for using an <see cref="T:LibHac.FsSrv.Sf.IStorage" /> service object as an <see cref="T:LibHac.Fs.IStorage" />. Used
/// when receiving a Horizon IPC storage object so it can be used as an <see cref="T:LibHac.Fs.IStorage" /> locally.
/// </summary>
/// <remarks>Based on nnSdk 13.4.0 (FS 13.1.0)</remarks>
internal class StorageServiceObjectAdapter : IStorage
{
	private SharedRef<LibHac.FsSrv.Sf.IStorage> _baseStorage;

	public StorageServiceObjectAdapter([In][RequiresLocation] ref SharedRef<LibHac.FsSrv.Sf.IStorage> baseStorage)
	{
		_baseStorage = SharedRef<LibHac.FsSrv.Sf.IStorage>.CreateCopy(ref baseStorage);
	}

	public StorageServiceObjectAdapter([In][RequiresLocation] ref SharedRef<IStorageDevice> baseStorage)
	{
		_baseStorage = SharedRef<LibHac.FsSrv.Sf.IStorage>.CreateCopy(ref baseStorage);
	}

	public override void Dispose()
	{
		_baseStorage.Destroy();
		base.Dispose();
	}

	public override Result Read(long offset, global::System.Span<byte> destination)
	{
		return _baseStorage.Get.Read(offset, new OutBuffer(destination), destination.Length);
	}

	public override Result Write(long offset, global::System.ReadOnlySpan<byte> source)
	{
		return _baseStorage.Get.Write(offset, new InBuffer(source), source.Length);
	}

	public override Result Flush()
	{
		return _baseStorage.Get.Flush();
	}

	public override Result SetSize(long size)
	{
		return _baseStorage.Get.SetSize(size);
	}

	public override Result GetSize(out long size)
	{
		return _baseStorage.Get.GetSize(out size);
	}

	public override Result OperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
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
			return _baseStorage.Get.OperateRange(out rangeInfo2, 3, offset, size);
		}
		case OperationId.InvalidateCache:
		{
			QueryRangeInfo rangeInfo;
			return _baseStorage.Get.OperateRange(out rangeInfo, 2, offset, size);
		}
		default:
			return ResultFs.UnsupportedOperateRangeForStorageServiceObjectAdapter.Log();
		}
	}
}
