using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;

namespace LibHac.FsSrv;

public class SpeedEmulationStorage : IStorage
{
	private SharedRef<IStorage> _baseStorage;

	public SpeedEmulationStorage([In][RequiresLocation] ref SharedRef<IStorage> baseStorage, FileSystemServer fsServer)
	{
		_baseStorage = SharedRef<IStorage>.CreateCopy(ref baseStorage);
	}

	public override void Dispose()
	{
		_baseStorage.Destroy();
		base.Dispose();
	}

	public override Result Read(long offset, global::System.Span<byte> destination)
	{
		return _baseStorage.Get.Read(offset, destination);
	}

	public override Result Write(long offset, global::System.ReadOnlySpan<byte> source)
	{
		return _baseStorage.Get.Write(offset, source);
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
		return _baseStorage.Get.OperateRange(outBuffer, operationId, offset, size, inBuffer);
	}
}
