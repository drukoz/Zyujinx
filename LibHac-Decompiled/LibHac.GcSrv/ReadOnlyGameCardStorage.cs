using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Gc;

namespace LibHac.GcSrv;

/// <summary>
/// Provides an <see cref="T:LibHac.Fs.IStorage" /> interface for reading from the game card.
/// </summary>
/// <remarks>Based on nnSdk 16.2.0 (FS 16.0.0)</remarks>
internal class ReadOnlyGameCardStorage : IStorage
{
	private SharedRef<IGameCardManager> _deviceManager;

	private readonly IGcApi _gc;

	public ReadOnlyGameCardStorage([In][RequiresLocation] ref SharedRef<IGameCardManager> deviceManger, IGcApi gc)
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
		if (destination.Length == 0)
		{
			return Result.Success;
		}
		return _gc.Read(destination, GameCardDeviceOperator.BytesToPages(offset), GameCardDeviceOperator.BytesToPages(destination.Length)).Ret();
	}

	public override Result Write(long offset, global::System.ReadOnlySpan<byte> source)
	{
		return ResultFs.UnsupportedWriteForReadOnlyGameCardStorage.Log();
	}

	public override Result Flush()
	{
		return Result.Success;
	}

	public override Result GetSize(out long size)
	{
		UnsafeHelpers.SkipParamInit<long>(out size);
		GameCardStatus outStatus;
		Result cardStatus = _gc.GetCardStatus(out outStatus);
		if (cardStatus.IsFailure())
		{
			return cardStatus.Miss();
		}
		size = outStatus.CardSize;
		return Result.Success;
	}

	public override Result SetSize(long size)
	{
		return ResultFs.UnsupportedSetSizeForReadOnlyGameCardStorage.Log();
	}

	public override Result OperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
	{
		switch (operationId)
		{
		case OperationId.InvalidateCache:
			return Result.Success;
		case OperationId.QueryRange:
			if (outBuffer.Length != global::System.Runtime.CompilerServices.Unsafe.SizeOf<QueryRangeInfo>())
			{
				return ResultFs.InvalidSize.Log();
			}
			SpanHelpers.AsStruct<QueryRangeInfo>(outBuffer).Clear();
			return Result.Success;
		default:
			return ResultFs.UnsupportedOperateRangeForReadOnlyGameCardStorage.Log();
		}
	}
}
