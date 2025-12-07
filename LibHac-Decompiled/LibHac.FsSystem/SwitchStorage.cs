using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;

namespace LibHac.FsSystem;

/// <summary>
/// An <see cref="T:LibHac.Fs.IStorage" /> that will switch between forwarding requests to one of two different base
/// <see cref="T:LibHac.Fs.IStorage" />s. On each request the provided storage selection function will be called and the request
/// will be forwarded to the appropriate <see cref="T:LibHac.Fs.IStorage" /> based on the return value.
/// </summary>
/// <remarks>Based on nnSdk 14.3.0 (FS 14.1.0)</remarks>
public class SwitchStorage : IStorage
{
	private SharedRef<IStorage> _trueStorage;

	private SharedRef<IStorage> _falseStorage;

	private Func<bool> _storageSelectionFunction;

	public SwitchStorage([In][RequiresLocation] ref SharedRef<IStorage> trueStorage, [In][RequiresLocation] ref SharedRef<IStorage> falseStorage, Func<bool> storageSelectionFunction)
	{
		_trueStorage = SharedRef<IStorage>.CreateCopy(ref trueStorage);
		_falseStorage = SharedRef<IStorage>.CreateCopy(ref falseStorage);
		_storageSelectionFunction = storageSelectionFunction;
	}

	public override void Dispose()
	{
		_trueStorage.Destroy();
		_falseStorage.Destroy();
		base.Dispose();
	}

	[MethodImpl(256)]
	private IStorage SelectStorage()
	{
		return (_storageSelectionFunction.Invoke() ? _trueStorage : _falseStorage).Get;
	}

	public override Result Read(long offset, global::System.Span<byte> destination)
	{
		Result result = SelectStorage().Read(offset, destination);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public override Result Write(long offset, global::System.ReadOnlySpan<byte> source)
	{
		Result result = SelectStorage().Write(offset, source);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public override Result Flush()
	{
		Result result = SelectStorage().Flush();
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public override Result GetSize(out long size)
	{
		Result size2 = SelectStorage().GetSize(out size);
		if (size2.IsFailure())
		{
			return size2.Miss();
		}
		return Result.Success;
	}

	public override Result SetSize(long size)
	{
		Result result = SelectStorage().SetSize(size);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public override Result OperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
	{
		switch (operationId)
		{
		case OperationId.InvalidateCache:
		{
			Result result2 = _trueStorage.Get.OperateRange(outBuffer, operationId, offset, size, inBuffer);
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			result2 = _falseStorage.Get.OperateRange(outBuffer, operationId, offset, size, inBuffer);
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			return Result.Success;
		}
		case OperationId.QueryRange:
		{
			Result result = SelectStorage().OperateRange(outBuffer, operationId, offset, size, inBuffer);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			return Result.Success;
		}
		default:
			return ResultFs.UnsupportedOperateRangeForSwitchStorage.Log();
		}
	}
}
