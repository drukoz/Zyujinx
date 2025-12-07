using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;

namespace LibHac.FsSystem;

internal class _003CNcaFileSystemDriver_003EF748D776FE5739D69E3325C99713D5E3CCE331E2770DF6337657F69B0EDED0EF2__SharedNcaBodyStorage : IStorage
{
	private SharedRef<IStorage> _storage;

	private SharedRef<NcaReader> _ncaReader;

	public _003CNcaFileSystemDriver_003EF748D776FE5739D69E3325C99713D5E3CCE331E2770DF6337657F69B0EDED0EF2__SharedNcaBodyStorage([In][RequiresLocation] ref SharedRef<IStorage> baseStorage, [In][RequiresLocation] ref SharedRef<NcaReader> ncaReader)
	{
		_storage = SharedRef<IStorage>.CreateCopy(ref baseStorage);
		_ncaReader = SharedRef<NcaReader>.CreateCopy(ref ncaReader);
	}

	public override void Dispose()
	{
		_storage.Destroy();
		_ncaReader.Destroy();
		base.Dispose();
	}

	public override Result Read(long offset, global::System.Span<byte> destination)
	{
		return _storage.Get.Read(offset, destination).Ret();
	}

	public override Result Write(long offset, global::System.ReadOnlySpan<byte> source)
	{
		return _storage.Get.Write(offset, source).Ret();
	}

	public override Result Flush()
	{
		return _storage.Get.Flush().Ret();
	}

	public override Result SetSize(long size)
	{
		return _storage.Get.SetSize(size).Ret();
	}

	public override Result GetSize(out long size)
	{
		return _storage.Get.GetSize(out size).Ret();
	}

	public override Result OperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
	{
		return _storage.Get.OperateRange(outBuffer, operationId, offset, size, inBuffer).Ret();
	}
}
