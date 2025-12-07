using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Gc;

namespace LibHac.GcSrv;

/// <summary>
/// Provides an <see cref="T:LibHac.Fs.IStorage" /> interface for writing to the game card.
/// </summary>
/// <remarks>Based on nnSdk 16.2.0 (FS 16.0.0)</remarks>
internal class WriteOnlyGameCardStorage : IStorage
{
	private SharedRef<IGameCardManager> _deviceManager;

	private readonly IGcApi _gc;

	public WriteOnlyGameCardStorage([In][RequiresLocation] ref SharedRef<IGameCardManager> deviceManger, IGcApi gc)
	{
		_deviceManager = SharedRef<IGameCardManager>.CreateCopy(ref deviceManger);
		_gc = gc;
	}

	public override void Dispose()
	{
		_deviceManager.Destroy();
		base.Dispose();
	}

	public override Result Read(long offset, global::System.Span<byte> destination)
	{
		return ResultFs.UnsupportedReadForWriteOnlyGameCardStorage.Log();
	}

	public override Result Write(long offset, global::System.ReadOnlySpan<byte> source)
	{
		if (source.Length == 0)
		{
			return Result.Success;
		}
		return _gc.Writer.Write(source, GameCardDeviceOperator.BytesToPages(offset), GameCardDeviceOperator.BytesToPages(source.Length)).Ret();
	}

	public override Result Flush()
	{
		return Result.Success;
	}

	public override Result GetSize(out long size)
	{
		UnsafeHelpers.SkipParamInit<long>(out size);
		long outSize;
		Result cardAvailableRawSize = _gc.Writer.GetCardAvailableRawSize(out outSize);
		if (cardAvailableRawSize.IsFailure())
		{
			return cardAvailableRawSize.Miss();
		}
		size = outSize + 4096;
		return Result.Success;
	}

	public override Result SetSize(long size)
	{
		return ResultFs.UnsupportedSetSizeForWriteOnlyGameCardStorage.Log();
	}

	public override Result OperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
	{
		return ResultFs.NotImplemented.Log();
	}
}
