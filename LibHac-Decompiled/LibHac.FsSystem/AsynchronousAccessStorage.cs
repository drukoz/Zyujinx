using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;

namespace LibHac.FsSystem;

public class AsynchronousAccessStorage : IStorage
{
	private SharedRef<IStorage> _baseStorage;

	private IAsynchronousAccessSplitter _baseStorageAccessSplitter;

	public AsynchronousAccessStorage([In][RequiresLocation] ref SharedRef<IStorage> baseStorage)
		: this(ref baseStorage, IAsynchronousAccessSplitter.GetDefaultAsynchronousAccessSplitter())
	{
	}

	public AsynchronousAccessStorage([In][RequiresLocation] ref SharedRef<IStorage> baseStorage, IAsynchronousAccessSplitter baseStorageAccessSplitter)
	{
		_baseStorage = SharedRef<IStorage>.CreateCopy(ref baseStorage);
		_baseStorageAccessSplitter = baseStorageAccessSplitter;
	}

	public override void Dispose()
	{
		_baseStorage.Destroy();
		base.Dispose();
	}

	public void SetBaseStorage([In][RequiresLocation] ref SharedRef<IStorage> baseStorage, IAsynchronousAccessSplitter baseStorageAccessSplitter)
	{
		_baseStorage.SetByCopy(ref baseStorage);
		_baseStorageAccessSplitter = baseStorageAccessSplitter;
	}

	public override Result Read(long offset, global::System.Span<byte> destination)
	{
		return _baseStorage.Get.Read(offset, destination).Ret();
	}

	private Result ReadImpl(long offset, global::System.Span<byte> destination)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public override Result Write(long offset, global::System.ReadOnlySpan<byte> source)
	{
		return _baseStorage.Get.Write(offset, source).Ret();
	}

	public override Result GetSize(out long size)
	{
		return _baseStorage.Get.GetSize(out size).Ret();
	}

	public override Result SetSize(long size)
	{
		return _baseStorage.Get.SetSize(size).Ret();
	}

	public override Result Flush()
	{
		return _baseStorage.Get.Flush().Ret();
	}

	public override Result OperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
	{
		return _baseStorage.Get.OperateRange(outBuffer, operationId, offset, size, inBuffer).Ret();
	}
}
