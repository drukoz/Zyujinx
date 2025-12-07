using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Common.FixedArrays;
using LibHac.Fs;
using LibHac.FsSrv.Sf;
using LibHac.FsSrv.Storage.Sf;
using LibHac.Gc;
using LibHac.Os;
using LibHac.Sf;

namespace LibHac.GcSrv;

/// <summary>
/// An <see cref="T:LibHac.FsSrv.Storage.Sf.IStorageDevice" /> that handles interacting with the currently inserted game card.
/// </summary>
/// <remarks>Based on nnSdk 16.2.0 (FS 16.0.0)</remarks>
internal class GameCardStorageDevice : GameCardStorageInterfaceAdapter, IStorageDevice, LibHac.FsSrv.Sf.IStorage, global::System.IDisposable
{
	private SharedRef<IGameCardManager> _manager;

	private uint _handle;

	private bool _isSecure;

	private Array16<byte> _cardDeviceId;

	private Array32<byte> _cardImageHash;

	private WeakRef<GameCardStorageDevice> _selfReference;

	private readonly IGcApi _gc;

	private GameCardStorageDevice(IGcApi gc, [In][RequiresLocation] ref SharedRef<IGameCardManager> manager, [In][RequiresLocation] ref SharedRef<LibHac.Fs.IStorage> baseStorage, uint handle)
		: base(ref baseStorage)
	{
		_manager = SharedRef<IGameCardManager>.CreateCopy(ref manager);
		_handle = handle;
		_isSecure = false;
		_gc = gc;
	}

	private GameCardStorageDevice(IGcApi gc, [In][RequiresLocation] ref SharedRef<IGameCardManager> manager, [In][RequiresLocation] ref SharedRef<LibHac.Fs.IStorage> baseStorage, uint handle, bool isSecure, global::System.ReadOnlySpan<byte> cardDeviceId, global::System.ReadOnlySpan<byte> cardImageHash)
		: base(ref baseStorage)
	{
		_manager = SharedRef<IGameCardManager>.CreateCopy(ref manager);
		_handle = handle;
		_isSecure = isSecure;
		cardDeviceId.CopyTo(_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array16<byte>, byte>(ref _cardDeviceId, 16));
		cardImageHash.CopyTo(_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array32<byte>, byte>(ref _cardImageHash, 32));
		_gc = gc;
	}

	public static SharedRef<GameCardStorageDevice> CreateShared(IGcApi gc, [In][RequiresLocation] ref SharedRef<IGameCardManager> manager, [In][RequiresLocation] ref SharedRef<LibHac.Fs.IStorage> baseStorage, uint handle)
	{
		GameCardStorageDevice gameCardStorageDevice = new GameCardStorageDevice(gc, ref manager, ref baseStorage, handle);
		SharedRef<GameCardStorageDevice> other = new SharedRef<GameCardStorageDevice>(gameCardStorageDevice);
		try
		{
			gameCardStorageDevice._selfReference.Set(ref other);
			return SharedRef<GameCardStorageDevice>.CreateMove(ref other.Ref);
		}
		finally
		{
			((global::System.IDisposable)other).Dispose();
		}
	}

	public static SharedRef<GameCardStorageDevice> CreateShared(IGcApi gc, [In][RequiresLocation] ref SharedRef<IGameCardManager> manager, [In][RequiresLocation] ref SharedRef<LibHac.Fs.IStorage> baseStorage, uint handle, bool isSecure, global::System.ReadOnlySpan<byte> cardDeviceId, global::System.ReadOnlySpan<byte> cardImageHash)
	{
		GameCardStorageDevice gameCardStorageDevice = new GameCardStorageDevice(gc, ref manager, ref baseStorage, handle, isSecure, cardDeviceId, cardImageHash);
		SharedRef<GameCardStorageDevice> other = new SharedRef<GameCardStorageDevice>(gameCardStorageDevice);
		try
		{
			gameCardStorageDevice._selfReference.Set(ref other);
			return SharedRef<GameCardStorageDevice>.CreateMove(ref other.Ref);
		}
		finally
		{
			((global::System.IDisposable)other).Dispose();
		}
	}

	public override void Dispose()
	{
		_manager.Destroy();
		_selfReference.Destroy();
		base.Dispose();
	}

	public Result AcquireReadLock(ref SharedLock<ReaderWriterLock> outLock)
	{
		Result result = (_isSecure ? _manager.Get.AcquireSecureLock(ref outLock, ref _handle, _003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array16<byte>, byte>(in _cardDeviceId, 16), _003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array32<byte>, byte>(in _cardImageHash, 32)) : _manager.Get.AcquireReadLock(ref outLock, _handle));
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public Result AcquireWriteLock(ref UniqueLock<ReaderWriterLock> outLock)
	{
		return _manager.Get.AcquireWriteLock(ref outLock).Ret();
	}

	private Result HandleGameCardAccessResultImpl(Result result)
	{
		return _manager.Get.HandleGameCardAccessResult(result);
	}

	public Result HandleGameCardAccessResult(Result result)
	{
		if (result.IsSuccess())
		{
			return Result.Success;
		}
		UniqueLock<ReaderWriterLock> value = default(UniqueLock<ReaderWriterLock>);
		try
		{
			Result result2 = AcquireWriteLock(ref UniqueLock.Ref(in value));
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			return HandleGameCardAccessResultImpl(result).Ret();
		}
		finally
		{
			((global::System.IDisposable)value).Dispose();
		}
	}

	public Result GetHandle(out uint handle)
	{
		handle = _handle;
		return Result.Success;
	}

	public Result IsHandleValid(out bool isValid)
	{
		SharedLock<ReaderWriterLock> value = default(SharedLock<ReaderWriterLock>);
		try
		{
			isValid = _manager.Get.AcquireReadLock(ref SharedLock.Ref(in value), _handle).IsSuccess();
			return Result.Success;
		}
		finally
		{
			((global::System.IDisposable)value).Dispose();
		}
	}

	public Result OpenOperator(ref SharedRef<IStorageDeviceOperator> outDeviceOperator)
	{
		SharedLock<ReaderWriterLock> value = default(SharedLock<ReaderWriterLock>);
		try
		{
			Result result = AcquireReadLock(ref SharedLock.Ref(in value));
			if (result.IsFailure())
			{
				return result.Miss();
			}
			SharedRef<GameCardStorageDevice> storageDevice = SharedRef<GameCardStorageDevice>.Create(ref _selfReference);
			try
			{
				using SharedRef<GameCardDeviceOperator> sharedRef = new SharedRef<GameCardDeviceOperator>(new GameCardDeviceOperator(ref storageDevice, _gc));
				if (!sharedRef.HasValue)
				{
					return ResultFs.AllocationMemoryFailedInGameCardManagerG.Log();
				}
				outDeviceOperator.SetByMove(ref sharedRef.Ref);
				return Result.Success;
			}
			finally
			{
				((global::System.IDisposable)storageDevice).Dispose();
			}
		}
		finally
		{
			((global::System.IDisposable)value).Dispose();
		}
	}

	public override Result Read(long offset, OutBuffer destination, long size)
	{
		SharedLock<ReaderWriterLock> value = default(SharedLock<ReaderWriterLock>);
		try
		{
			Result result = AcquireReadLock(ref SharedLock.Ref(in value));
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = base.Read(offset, destination, size);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			return Result.Success;
		}
		finally
		{
			((global::System.IDisposable)value).Dispose();
		}
	}

	public override Result Write(long offset, InBuffer source, long size)
	{
		SharedLock<ReaderWriterLock> value = default(SharedLock<ReaderWriterLock>);
		try
		{
			Result result = AcquireReadLock(ref SharedLock.Ref(in value));
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = base.Write(offset, source, size);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			return Result.Success;
		}
		finally
		{
			((global::System.IDisposable)value).Dispose();
		}
	}

	public override Result GetSize(out long size)
	{
		UnsafeHelpers.SkipParamInit<long>(out size);
		SharedLock<ReaderWriterLock> value = default(SharedLock<ReaderWriterLock>);
		Result size2;
		try
		{
			Result result = AcquireReadLock(ref SharedLock.Ref(in value));
			if (result.IsFailure())
			{
				return result.Miss();
			}
			size2 = base.GetSize(out size);
		}
		finally
		{
			((global::System.IDisposable)value).Dispose();
		}
		return HandleGameCardAccessResult(size2).Ret();
	}
}
