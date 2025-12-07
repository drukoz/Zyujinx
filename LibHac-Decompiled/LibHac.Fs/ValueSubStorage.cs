using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;

namespace LibHac.Fs;

[NonCopyableDisposable]
public struct ValueSubStorage : global::System.IDisposable
{
	private IStorage _baseStorage;

	private long _offset;

	private long _size;

	private bool _isResizable;

	private SharedRef<IStorage> _sharedBaseStorage;

	public ValueSubStorage()
	{
		_baseStorage = null;
		_offset = 0L;
		_size = 0L;
		_isResizable = false;
		_sharedBaseStorage = default(SharedRef<IStorage>);
	}

	public ValueSubStorage([In][RequiresLocation] ref ValueSubStorage other)
	{
		_baseStorage = other._baseStorage;
		_offset = other._offset;
		_size = other._size;
		_isResizable = other._isResizable;
		_sharedBaseStorage = SharedRef<IStorage>.CreateCopy(ref other._sharedBaseStorage);
	}

	public ValueSubStorage(IStorage baseStorage, long offset, long size)
	{
		_baseStorage = baseStorage;
		_offset = offset;
		_size = size;
		_isResizable = false;
		_sharedBaseStorage = default(SharedRef<IStorage>);
	}

	public ValueSubStorage([In][RequiresLocation] ref ValueSubStorage subStorage, long offset, long size)
	{
		_baseStorage = subStorage._baseStorage;
		_offset = subStorage._offset + offset;
		_size = size;
		_isResizable = false;
		_sharedBaseStorage = SharedRef<IStorage>.CreateCopy(ref subStorage._sharedBaseStorage);
	}

	public ValueSubStorage([In][RequiresLocation] ref SharedRef<IStorage> baseStorage, long offset, long size)
	{
		_baseStorage = baseStorage.Get;
		_offset = offset;
		_size = size;
		_isResizable = false;
		_sharedBaseStorage = SharedRef<IStorage>.CreateCopy(ref baseStorage);
	}

	public void Dispose()
	{
		_baseStorage = null;
		_sharedBaseStorage.Destroy();
	}

	public readonly SubStorage GetSubStorage()
	{
		if (_sharedBaseStorage.HasValue)
		{
			return new SubStorage(ref _sharedBaseStorage, _offset, _size);
		}
		return new SubStorage(_baseStorage, _offset, _size);
	}

	public void Set([In][RequiresLocation] ref ValueSubStorage other)
	{
		if (!global::System.Runtime.CompilerServices.Unsafe.AreSame<ValueSubStorage>(ref global::System.Runtime.CompilerServices.Unsafe.AsRef<ValueSubStorage>(ref this), ref global::System.Runtime.CompilerServices.Unsafe.AsRef<ValueSubStorage>(ref other)))
		{
			_baseStorage = other._baseStorage;
			_offset = other._offset;
			_size = other._size;
			_isResizable = other._isResizable;
			_sharedBaseStorage.SetByCopy(ref other._sharedBaseStorage);
		}
	}

	public void Set(in ValueSubStorage other, long offset, long size)
	{
		if (!global::System.Runtime.CompilerServices.Unsafe.AreSame<ValueSubStorage>(ref global::System.Runtime.CompilerServices.Unsafe.AsRef<ValueSubStorage>(ref this), ref global::System.Runtime.CompilerServices.Unsafe.AsRef<ValueSubStorage>(ref other)))
		{
			_baseStorage = other._baseStorage;
			_offset = other._offset + offset;
			_size = size;
			_isResizable = false;
			_sharedBaseStorage.SetByCopy(ref other._sharedBaseStorage);
		}
	}

	private readonly bool IsValid()
	{
		return _baseStorage != null;
	}

	public void SetResizable(bool isResizable)
	{
		_isResizable = isResizable;
	}

	public readonly Result Read(long offset, global::System.Span<byte> destination)
	{
		if (!IsValid())
		{
			return ResultFs.NotInitialized.Log();
		}
		if (destination.Length == 0)
		{
			return Result.Success;
		}
		Result result = IStorage.CheckAccessRange(offset, destination.Length, _size);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = _baseStorage.Read(_offset + offset, destination);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public readonly Result Write(long offset, global::System.ReadOnlySpan<byte> source)
	{
		if (!IsValid())
		{
			return ResultFs.NotInitialized.Log();
		}
		if (source.Length == 0)
		{
			return Result.Success;
		}
		Result result = IStorage.CheckAccessRange(offset, source.Length, _size);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = _baseStorage.Write(_offset + offset, source);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public readonly Result Flush()
	{
		if (!IsValid())
		{
			return ResultFs.NotInitialized.Log();
		}
		Result result = _baseStorage.Flush();
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public Result SetSize(long size)
	{
		if (!IsValid())
		{
			return ResultFs.NotInitialized.Log();
		}
		if (!_isResizable)
		{
			return ResultFs.UnsupportedSetSizeForNotResizableSubStorage.Log();
		}
		Result result = IStorage.CheckOffsetAndSize(_offset, size);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = _baseStorage.GetSize(out var size2);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (size2 != _offset + _size)
		{
			return ResultFs.UnsupportedSetSizeForResizableSubStorage.Log();
		}
		result = _baseStorage.SetSize(_offset + size);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		_size = size;
		return Result.Success;
	}

	public readonly Result GetSize(out long size)
	{
		UnsafeHelpers.SkipParamInit<long>(out size);
		if (!IsValid())
		{
			return ResultFs.NotInitialized.Log();
		}
		size = _size;
		return Result.Success;
	}

	public readonly Result OperateRange(OperationId operationId, long offset, long size)
	{
		return OperateRange(global::System.Span<byte>.Empty, operationId, offset, size, global::System.ReadOnlySpan<byte>.Empty);
	}

	public readonly Result OperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
	{
		if (!IsValid())
		{
			return ResultFs.NotInitialized.Log();
		}
		if (operationId != OperationId.InvalidateCache)
		{
			if (size == 0L)
			{
				return Result.Success;
			}
			Result result = IStorage.CheckOffsetAndSize(_offset, size);
			if (result.IsFailure())
			{
				return result.Miss();
			}
		}
		return _baseStorage.OperateRange(outBuffer, operationId, _offset + offset, size, inBuffer);
	}
}
