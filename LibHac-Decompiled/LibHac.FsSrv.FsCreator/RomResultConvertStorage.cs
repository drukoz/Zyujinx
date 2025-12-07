using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;

namespace LibHac.FsSrv.FsCreator;

/// <summary>
/// Converts internal RomFS <see cref="T:LibHac.Result" />s returned by an <see cref="T:LibHac.Fs.IStorage" /> to external <see cref="T:LibHac.Result" />s. 
/// </summary>
/// <remarks>Based on nnSdk 17.5.0 (FS 17.0.0)</remarks>
public class RomResultConvertStorage : IStorage
{
	private SharedRef<IStorage> _baseStorage;

	public RomResultConvertStorage([In][RequiresLocation] ref SharedRef<IStorage> baseStorage)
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
		return RomResultConverter.ConvertRomResult(_baseStorage.Get.Read(offset, destination)).Ret();
	}

	public override Result Write(long offset, global::System.ReadOnlySpan<byte> source)
	{
		return RomResultConverter.ConvertRomResult(_baseStorage.Get.Write(offset, source)).Ret();
	}

	public override Result Flush()
	{
		return RomResultConverter.ConvertRomResult(_baseStorage.Get.Flush()).Ret();
	}

	public override Result SetSize(long size)
	{
		return RomResultConverter.ConvertRomResult(_baseStorage.Get.SetSize(size)).Ret();
	}

	public override Result GetSize(out long size)
	{
		return RomResultConverter.ConvertRomResult(_baseStorage.Get.GetSize(out size)).Ret();
	}

	public override Result OperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
	{
		return RomResultConverter.ConvertRomResult(_baseStorage.Get.OperateRange(outBuffer, operationId, offset, size, inBuffer)).Ret();
	}
}
