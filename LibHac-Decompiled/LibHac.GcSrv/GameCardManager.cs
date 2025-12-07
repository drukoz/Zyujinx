using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Crypto;
using LibHac.Diag;
using LibHac.Fs;
using LibHac.FsSrv;
using LibHac.FsSrv.Sf;
using LibHac.FsSrv.Storage.Sf;
using LibHac.FsSystem;
using LibHac.Gc;
using LibHac.Gc.Impl;
using LibHac.Gc.Writer;
using LibHac.Os;
using LibHac.Sf;

namespace LibHac.GcSrv;

/// <summary>
/// Provides access to the game card and game card ASIC.
/// </summary>
/// <remarks><para>The manager keeps track of the state of the ASIC and uses a handle system to control access to the
/// storage device. When a consumer wants to access the device, they are given a handle that will be used to make sure
/// they're accessing the same device that they originally opened. The manager's internal handle is incremented every
/// time the game card is deactivated. This ensures the consumer doesn't do things like accidentally continue reading
/// from the game card after the card has been swapped.</para>
/// <para>This class implements the <see cref="T:LibHac.FsSrv.Storage.Sf.IStorageDeviceOperator" /> interface, and all available operations are
/// listed in <see cref="T:LibHac.GcSrv.GameCardManagerOperationIdValue" />.</para>
/// <para>Based on nnSdk 16.2.0 (FS 16.0.0)</para></remarks>
public class GameCardManager : IStorageDeviceManager, global::System.IDisposable, IStorageDeviceOperator, IGameCardManager, IGameCardKeyManager
{
	private enum CardState
	{
		Initial,
		Normal,
		Secure,
		Write
	}

	private enum DeactivateReason : byte
	{
		None,
		Invalidated,
		AcquireReadLockInvalidHandle,
		CardActivationInvalidInAcquireSecureLock,
		GameCardAccessResultFailure,
		CardActivationInvalidInGetHandle,
		CardActivationInvalidInNormalMode,
		SecureToNormalModeTransition,
		CardActivationInvalidInSecureMode,
		WriteModeTransition
	}

	private class DelegatedSubStorage : SubStorage
	{
		private SharedRef<LibHac.Fs.IStorage> _baseStorageShared;

		public DelegatedSubStorage(ref UniqueRef<LibHac.Fs.IStorage> baseStorage, long offset, long size)
			: base(baseStorage.Get, offset, size)
		{
			_baseStorageShared = SharedRef<LibHac.Fs.IStorage>.Create(ref baseStorage);
		}

		public override void Dispose()
		{
			_baseStorageShared.Destroy();
			base.Dispose();
		}
	}

	private ReaderWriterLock _rwLock;

	private bool _isInitialized;

	private bool _isFinalized;

	private CardState _state;

	private DeactivateReason _lastDeactivateReason;

	private uint _currentHandle;

	private GameCardDetectionEventManager _detectionEventManager;

	private Result _lastDeactivateReasonResult;

	private WeakRef<GameCardManager> _selfReference;

	private readonly FileSystemServer _fsServer;

	private readonly IGcApi _gc;

	private GameCardManager(IGcApi gc, FileSystemServer fsServer)
	{
		_rwLock = new ReaderWriterLock(fsServer.Hos.Os);
		_lastDeactivateReasonResult = Result.Success;
		_isInitialized = false;
		_isFinalized = false;
		_state = CardState.Initial;
		_lastDeactivateReason = DeactivateReason.None;
		_currentHandle = 0u;
		_fsServer = fsServer;
		_gc = gc;
	}

	public static SharedRef<GameCardManager> CreateShared(IGcApi gc, FileSystemServer fsServer)
	{
		GameCardManager gameCardManager = new GameCardManager(gc, fsServer);
		SharedRef<GameCardManager> other = new SharedRef<GameCardManager>(gameCardManager);
		try
		{
			gameCardManager._selfReference.Set(ref other);
			return SharedRef<GameCardManager>.CreateMove(ref other.Ref);
		}
		finally
		{
			((global::System.IDisposable)other).Dispose();
		}
	}

	public void Dispose()
	{
		_detectionEventManager?.Dispose();
		_detectionEventManager = null;
		_rwLock?.Dispose();
		_rwLock = null;
		_selfReference.Destroy();
	}

	private void DeactivateAndChangeState(DeactivateReason reason)
	{
		_gc.Deactivate();
		_currentHandle++;
		_state = CardState.Initial;
		_lastDeactivateReason = reason;
	}

	private void CheckGameCardAndDeactivate(DeactivateReason reason)
	{
		if (_state != 0 && !_gc.IsCardActivationValid())
		{
			DeactivateAndChangeState(reason);
		}
	}

	private Result ActivateGameCard()
	{
		Result result = HandleGameCardAccessResult(_gc.Activate());
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	private Result ActivateGameCardForWriter()
	{
		return HandleGameCardAccessResult(_gc.Writer.ActivateForWriter());
	}

	private Result SetGameCardToSecureMode()
	{
		return HandleGameCardAccessResult(_gc.SetCardToSecureMode());
	}

	private Result LockAndHandleGameCardAccessResult(Result result)
	{
		if (result.IsSuccess())
		{
			return Result.Success;
		}
		using (new UniqueLock<ReaderWriterLock>(_rwLock))
		{
			return HandleGameCardAccessResult(result).Ret();
		}
	}

	public Result IsInserted(out bool isInserted)
	{
		UnsafeHelpers.SkipParamInit<bool>(out isInserted);
		Result result = InitializeGcLibrary();
		if (result.IsFailure())
		{
			return result.Miss();
		}
		isInserted = _gc.IsCardInserted();
		return Result.Success;
	}

	private Result InitializeGcLibrary()
	{
		using (new UniqueLock<ReaderWriterLock>(_rwLock))
		{
			if (_isFinalized)
			{
				return ResultFs.PreconditionViolation.Log();
			}
			if (_isInitialized)
			{
				return Result.Success;
			}
			_gc.Initialize(default(global::System.Memory<byte>), 0uL);
			_detectionEventManager = new GameCardDetectionEventManager(_gc);
			_isInitialized = true;
			return Result.Success;
		}
	}

	private Result EnsureGameCardNormalMode(out uint outNewHandle)
	{
		UnsafeHelpers.SkipParamInit<uint>(out outNewHandle);
		if (_state == CardState.Normal)
		{
			CheckGameCardAndDeactivate(DeactivateReason.CardActivationInvalidInNormalMode);
		}
		switch (_state)
		{
		case CardState.Initial:
		{
			Result result2 = ActivateGameCard();
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			_state = CardState.Normal;
			break;
		}
		case CardState.Normal:
			outNewHandle = _currentHandle;
			return Result.Success;
		case CardState.Secure:
		{
			DeactivateAndChangeState(DeactivateReason.SecureToNormalModeTransition);
			Result result3 = ActivateGameCard();
			if (result3.IsFailure())
			{
				return result3.Miss();
			}
			_state = CardState.Normal;
			break;
		}
		case CardState.Write:
		{
			DeactivateAndChangeState(DeactivateReason.WriteModeTransition);
			_gc.Writer.ChangeMode(AsicMode.Read);
			Result result = ActivateGameCard();
			if (result.IsFailure())
			{
				return result.Miss();
			}
			_state = CardState.Normal;
			break;
		}
		default:
			Abort.UnexpectedDefault("EnsureGameCardNormalMode");
			break;
		}
		outNewHandle = _currentHandle;
		return Result.Success;
	}

	private Result EnsureGameCardSecureMode(out uint outNewHandle)
	{
		UnsafeHelpers.SkipParamInit<uint>(out outNewHandle);
		if (_state == CardState.Secure)
		{
			CheckGameCardAndDeactivate(DeactivateReason.CardActivationInvalidInSecureMode);
		}
		switch (_state)
		{
		case CardState.Initial:
		{
			Result result2 = ActivateGameCard();
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			_state = CardState.Normal;
			result2 = SetGameCardToSecureMode();
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			_state = CardState.Secure;
			break;
		}
		case CardState.Normal:
		{
			Result result3 = SetGameCardToSecureMode();
			if (result3.IsFailure())
			{
				return result3.Miss();
			}
			_state = CardState.Secure;
			break;
		}
		case CardState.Secure:
			outNewHandle = _currentHandle;
			return Result.Success;
		case CardState.Write:
		{
			DeactivateAndChangeState(DeactivateReason.WriteModeTransition);
			_gc.Writer.ChangeMode(AsicMode.Read);
			Result result = ActivateGameCard();
			if (result.IsFailure())
			{
				return result.Miss();
			}
			_state = CardState.Normal;
			result = SetGameCardToSecureMode();
			if (result.IsFailure())
			{
				return result.Miss();
			}
			_state = CardState.Secure;
			break;
		}
		default:
			Abort.UnexpectedDefault("EnsureGameCardSecureMode");
			break;
		}
		outNewHandle = _currentHandle;
		return Result.Success;
	}

	private Result EnsureGameCardWriteMode(out uint outNewHandle)
	{
		UnsafeHelpers.SkipParamInit<uint>(out outNewHandle);
		switch (_state)
		{
		case CardState.Initial:
		{
			_gc.Writer.ChangeMode(AsicMode.Write);
			Result result2 = ActivateGameCardForWriter();
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			_state = CardState.Write;
			break;
		}
		case CardState.Normal:
		case CardState.Secure:
		{
			DeactivateAndChangeState(DeactivateReason.WriteModeTransition);
			_gc.Writer.ChangeMode(AsicMode.Write);
			Result result = ActivateGameCardForWriter();
			if (result.IsFailure())
			{
				return result.Miss();
			}
			_state = CardState.Write;
			break;
		}
		case CardState.Write:
			outNewHandle = _currentHandle;
			return Result.Success;
		default:
			Abort.UnexpectedDefault("EnsureGameCardWriteMode");
			break;
		}
		outNewHandle = _currentHandle;
		return Result.Success;
	}

	public Result IsHandleValid(out bool isValid, uint handle)
	{
		UnsafeHelpers.SkipParamInit<bool>(out isValid);
		Result result = InitializeGcLibrary();
		if (result.IsFailure())
		{
			return result.Miss();
		}
		SharedLock<ReaderWriterLock> value = default(SharedLock<ReaderWriterLock>);
		try
		{
			isValid = AcquireReadLock(ref SharedLock.Ref(in value), handle).IsSuccess();
			return Result.Success;
		}
		finally
		{
			((global::System.IDisposable)value).Dispose();
		}
	}

	public Result OpenDetectionEvent(ref SharedRef<IEventNotifier> outDetectionEvent)
	{
		Result result = InitializeGcLibrary();
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = _detectionEventManager.CreateDetectionEvent(ref outDetectionEvent);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public Result OpenOperator(ref SharedRef<IStorageDeviceOperator> outDeviceOperator)
	{
		Result result = InitializeGcLibrary();
		if (result.IsFailure())
		{
			return result.Miss();
		}
		using SharedRef<GameCardManager> sharedRef = SharedRef<GameCardManager>.Create(ref _selfReference);
		if (!sharedRef.HasValue)
		{
			return ResultFs.AllocationMemoryFailedInGameCardManagerG.Log();
		}
		outDeviceOperator.SetByMove(ref sharedRef.Ref);
		return Result.Success;
	}

	public Result OpenDevice(ref SharedRef<IStorageDevice> outStorageDevice, ulong attribute)
	{
		Result result = InitializeGcLibrary();
		if (result.IsFailure())
		{
			return result.Miss();
		}
		using SharedRef<IStorageDevice> sharedRef = default(SharedRef<IStorageDevice>);
		result = OpenDeviceImpl(ref sharedRef.Ref, (OpenGameCardAttribute)attribute);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		outStorageDevice.SetByMove(ref sharedRef.Ref);
		return Result.Success;
	}

	public Result OpenStorage(ref SharedRef<LibHac.FsSrv.Sf.IStorage> outStorage, ulong attribute)
	{
		Result result = InitializeGcLibrary();
		if (result.IsFailure())
		{
			return result.Miss();
		}
		using SharedRef<IStorageDevice> sharedRef = default(SharedRef<IStorageDevice>);
		result = OpenDeviceImpl(ref sharedRef.Ref, (OpenGameCardAttribute)attribute);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		outStorage.SetByMove(ref sharedRef.Ref);
		return Result.Success;
	}

	private Result OpenDeviceImpl(ref SharedRef<IStorageDevice> outStorageDevice, OpenGameCardAttribute attribute)
	{
		using (new UniqueLock<ReaderWriterLock>(_rwLock))
		{
			using SharedRef<IStorageDevice> sharedRef2 = default(SharedRef<IStorageDevice>);
			using SharedRef<LibHac.Fs.IStorage> sharedRef = default(SharedRef<LibHac.Fs.IStorage>);
			if ((ulong)attribute <= 2uL)
			{
				switch (attribute)
				{
				case OpenGameCardAttribute.ReadOnly:
				{
					Result result = OpenDeviceReadOnly(ref sharedRef.Ref, ref sharedRef2.Ref);
					if (result.IsFailure())
					{
						return result.Miss();
					}
					goto IL_00cd;
				}
				case OpenGameCardAttribute.SecureReadOnly:
				{
					Result result = OpenDeviceSecureReadOnly(ref sharedRef.Ref, ref sharedRef2.Ref);
					if (result.IsFailure())
					{
						return result.Miss();
					}
					goto IL_00cd;
				}
				case OpenGameCardAttribute.WriteOnly:
					{
						Result result = OpenDeviceWriteOnly(ref sharedRef.Ref, ref sharedRef2.Ref);
						if (result.IsFailure())
						{
							return result.Miss();
						}
						goto IL_00cd;
					}
					IL_00cd:
					outStorageDevice.SetByMove(ref sharedRef2.Ref);
					return Result.Success;
				}
			}
			return ResultFs.InvalidArgument.Log();
		}
	}

	private Result OpenDeviceReadOnly(ref SharedRef<LibHac.Fs.IStorage> outStorage, ref SharedRef<IStorageDevice> outStorageDevice)
	{
		Result result = EnsureGameCardNormalMode(out var outNewHandle);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = CreateReadOnlyStorage(ref outStorage);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (!outStorage.HasValue)
		{
			return ResultFs.AllocationMemoryFailedInGameCardManagerB.Log();
		}
		using SharedRef<IStorageDevice> sharedRef = CreateStorageDeviceNonSecure(ref outStorage, outNewHandle);
		if (!sharedRef.HasValue)
		{
			return ResultFs.AllocationMemoryFailedInGameCardManagerB.Log();
		}
		outStorageDevice.SetByMove(ref sharedRef.Ref);
		return Result.Success;
	}

	private Result OpenDeviceSecureReadOnly(ref SharedRef<LibHac.Fs.IStorage> outStorage, ref SharedRef<IStorageDevice> outStorageDevice)
	{
		Result result = EnsureGameCardSecureMode(out var outNewHandle);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		global::System.Span<byte> span = stackalloc byte[16];
		global::System.Span<byte> span2 = stackalloc byte[32];
		result = HandleGameCardAccessResult(_gc.GetCardDeviceId(span));
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = HandleGameCardAccessResult(_gc.GetCardImageHash(span2));
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = CreateSecureReadOnlyStorage(ref outStorage);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (!outStorage.HasValue)
		{
			return ResultFs.AllocationMemoryFailedInGameCardManagerC.Log();
		}
		using SharedRef<IStorageDevice> sharedRef = CreateStorageDeviceSecure(ref outStorage, outNewHandle, global::System.Span<byte>.op_Implicit(span), global::System.Span<byte>.op_Implicit(span2));
		if (!sharedRef.HasValue)
		{
			return ResultFs.AllocationMemoryFailedInGameCardManagerD.Log();
		}
		outStorageDevice.SetByMove(ref sharedRef.Ref);
		return Result.Success;
	}

	private Result OpenDeviceWriteOnly(ref SharedRef<LibHac.Fs.IStorage> outStorage, ref SharedRef<IStorageDevice> outStorageDevice)
	{
		Result result = EnsureGameCardWriteMode(out var outNewHandle);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = CreateWriteOnlyStorage(ref outStorage);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (!outStorage.HasValue)
		{
			return ResultFs.AllocationMemoryFailedInGameCardManagerE.Log();
		}
		using SharedRef<IStorageDevice> sharedRef = CreateStorageDeviceNonSecure(ref outStorage, outNewHandle);
		if (!sharedRef.HasValue)
		{
			return ResultFs.AllocationMemoryFailedInGameCardManagerF.Log();
		}
		outStorageDevice.SetByMove(ref sharedRef.Ref);
		return Result.Success;
	}

	private Result CreateReadOnlyStorage(ref SharedRef<LibHac.Fs.IStorage> outStorage)
	{
		using UniqueRef<LibHac.Fs.IStorage> uniqueRef = new UniqueRef<LibHac.Fs.IStorage>(MakeReadOnlyGameCardStorage());
		if (!uniqueRef.HasValue)
		{
			return ResultFs.AllocationMemoryFailedInGameCardManagerA.Log();
		}
		GameCardStatus outStatus;
		Result result = HandleGameCardAccessResult(_gc.GetCardStatus(out outStatus));
		if (result.IsFailure())
		{
			return result.Miss();
		}
		long normalAreaSize = outStatus.NormalAreaSize;
		outStorage.Reset(new DelegatedSubStorage(ref uniqueRef.Ref, 0L, normalAreaSize));
		return Result.Success;
	}

	private Result CreateSecureReadOnlyStorage(ref SharedRef<LibHac.Fs.IStorage> outStorage)
	{
		using UniqueRef<LibHac.Fs.IStorage> uniqueRef = new UniqueRef<LibHac.Fs.IStorage>(MakeReadOnlyGameCardStorage());
		if (!uniqueRef.HasValue)
		{
			return ResultFs.AllocationMemoryFailedInGameCardManagerC.Log();
		}
		GameCardStatus outStatus;
		Result result = HandleGameCardAccessResult(_gc.GetCardStatus(out outStatus));
		if (result.IsFailure())
		{
			return result.Miss();
		}
		long normalAreaSize = outStatus.NormalAreaSize;
		long secureAreaSize = outStatus.SecureAreaSize;
		outStorage.Reset(new DelegatedSubStorage(ref uniqueRef.Ref, normalAreaSize, secureAreaSize));
		return Result.Success;
	}

	private Result CreateWriteOnlyStorage(ref SharedRef<LibHac.Fs.IStorage> outStorage)
	{
		using UniqueRef<LibHac.Fs.IStorage> uniqueRef = new UniqueRef<LibHac.Fs.IStorage>(MakeWriteOnlyGameCardStorage());
		if (!uniqueRef.HasValue)
		{
			return ResultFs.AllocationMemoryFailedInGameCardManagerE.Log();
		}
		long size;
		Result size2 = uniqueRef.Get.GetSize(out size);
		if (size2.IsFailure())
		{
			return size2.Miss();
		}
		outStorage.Reset(new DelegatedSubStorage(ref uniqueRef.Ref, 0L, size));
		return Result.Success;
	}

	private ReadOnlyGameCardStorage MakeReadOnlyGameCardStorage()
	{
		SharedRef<IGameCardManager> deviceManger = SharedRef<IGameCardManager>.Create(ref _selfReference);
		try
		{
			return new ReadOnlyGameCardStorage(ref deviceManger, _gc);
		}
		finally
		{
			((global::System.IDisposable)deviceManger).Dispose();
		}
	}

	private WriteOnlyGameCardStorage MakeWriteOnlyGameCardStorage()
	{
		SharedRef<IGameCardManager> deviceManger = SharedRef<IGameCardManager>.Create(ref _selfReference);
		try
		{
			return new WriteOnlyGameCardStorage(ref deviceManger, _gc);
		}
		finally
		{
			((global::System.IDisposable)deviceManger).Dispose();
		}
	}

	private SharedRef<IStorageDevice> CreateStorageDeviceNonSecure([In][RequiresLocation] ref SharedRef<LibHac.Fs.IStorage> baseStorage, uint handle)
	{
		SharedRef<IGameCardManager> manager = SharedRef<IGameCardManager>.Create(ref _selfReference);
		try
		{
			using SharedRef<GameCardStorageDevice> sharedRef = GameCardStorageDevice.CreateShared(_gc, ref manager, ref baseStorage, handle);
			return SharedRef<IStorageDevice>.CreateMove(ref sharedRef.Ref);
		}
		finally
		{
			((global::System.IDisposable)manager).Dispose();
		}
	}

	private SharedRef<IStorageDevice> CreateStorageDeviceSecure([In][RequiresLocation] ref SharedRef<LibHac.Fs.IStorage> baseStorage, uint handle, global::System.ReadOnlySpan<byte> cardDeviceId, global::System.ReadOnlySpan<byte> cardImageHash)
	{
		SharedRef<IGameCardManager> manager = SharedRef<IGameCardManager>.Create(ref _selfReference);
		try
		{
			using SharedRef<GameCardStorageDevice> sharedRef = GameCardStorageDevice.CreateShared(_gc, ref manager, ref baseStorage, handle, isSecure: true, cardDeviceId, cardImageHash);
			return SharedRef<IStorageDevice>.CreateMove(ref sharedRef.Ref);
		}
		finally
		{
			((global::System.IDisposable)manager).Dispose();
		}
	}

	public Result PutToSleep()
	{
		using (new UniqueLock<ReaderWriterLock>(_rwLock))
		{
			if (_isInitialized)
			{
				_gc.PutToSleep();
			}
			return Result.Success;
		}
	}

	public Result Awaken()
	{
		using (new UniqueLock<ReaderWriterLock>(_rwLock))
		{
			if (_isInitialized)
			{
				_gc.Awaken();
			}
			return Result.Success;
		}
	}

	public Result Shutdown()
	{
		using (new UniqueLock<ReaderWriterLock>(_rwLock))
		{
			if (_isInitialized)
			{
				_gc.PutToSleep();
			}
			return Result.Success;
		}
	}

	public Result Invalidate()
	{
		InvalidateImpl(DeactivateReason.Invalidated);
		return Result.Success;
	}

	private void InvalidateImpl(DeactivateReason reason)
	{
		using (new UniqueLock<ReaderWriterLock>(_rwLock))
		{
			DeactivateAndChangeState(reason);
		}
	}

	public Result Operate(int operationId)
	{
		Result result = InitializeGcLibrary();
		if (result.IsFailure())
		{
			return result.Miss();
		}
		switch (operationId)
		{
		case 1:
			FinalizeGcLibrary();
			return Result.Success;
		case 4:
			return GetInitializationResult().Ret();
		case 13:
			return ForceEraseGameCard().Ret();
		case 14:
			_detectionEventManager.SignalAll();
			return Result.Success;
		default:
			return ResultFs.InvalidArgument.Log();
		}
	}

	public Result OperateIn(InBuffer buffer, long offset, long size, int operationId)
	{
		Result result = InitializeGcLibrary();
		if (result.IsFailure())
		{
			return result.Miss();
		}
		switch (operationId)
		{
		case 7:
			if (buffer.Size < 1)
			{
				return ResultFs.InvalidArgument.Log();
			}
			SetVerifyEnableFlag(buffer.As<bool>());
			return Result.Success;
		case 10:
			if (buffer.Size < global::System.Runtime.CompilerServices.Unsafe.SizeOf<DevCardParameter>())
			{
				return ResultFs.InvalidArgument.Log();
			}
			result = EraseAndWriteParamDirectly(buffer.Buffer);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			return Result.Success;
		default:
			return ResultFs.InvalidArgument.Log();
		}
	}

	public Result OperateOut(out long bytesWritten, OutBuffer buffer, int operationId)
	{
		bytesWritten = 0L;
		Result result = InitializeGcLibrary();
		if (result.IsFailure())
		{
			return result.Miss();
		}
		switch (operationId)
		{
		case 2:
			using (new UniqueLock<ReaderWriterLock>(_rwLock))
			{
				if (buffer.Size < 4)
				{
					return ResultFs.InvalidArgument.Log();
				}
				result = GetHandle(out buffer.As<uint>());
				if (result.IsFailure())
				{
					return result.Miss();
				}
				bytesWritten = 4L;
				return Result.Success;
			}
		case 5:
			if (buffer.Size < global::System.Runtime.CompilerServices.Unsafe.SizeOf<GameCardErrorInfo>())
			{
				return ResultFs.InvalidArgument.Log();
			}
			result = GetGameCardErrorInfo(out buffer.As<GameCardErrorInfo>());
			if (result.IsFailure())
			{
				return result.Miss();
			}
			bytesWritten = global::System.Runtime.CompilerServices.Unsafe.SizeOf<GameCardErrorInfo>();
			return Result.Success;
		case 6:
			if (buffer.Size < global::System.Runtime.CompilerServices.Unsafe.SizeOf<GameCardErrorReportInfo>())
			{
				return ResultFs.InvalidArgument.Log();
			}
			result = GetGameCardErrorReportInfo(out buffer.As<GameCardErrorReportInfo>());
			if (result.IsFailure())
			{
				return result.Miss();
			}
			bytesWritten = global::System.Runtime.CompilerServices.Unsafe.SizeOf<GameCardErrorReportInfo>();
			return Result.Success;
		case 11:
			if (buffer.Size < global::System.Runtime.CompilerServices.Unsafe.SizeOf<DevCardParameter>())
			{
				return ResultFs.InvalidArgument.Log();
			}
			result = ReadParamDirectly(buffer.Buffer);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			bytesWritten = global::System.Runtime.CompilerServices.Unsafe.SizeOf<DevCardParameter>();
			return Result.Success;
		case 15:
			if (buffer.Size < global::System.Runtime.CompilerServices.Unsafe.SizeOf<GameCardAsicCertificateSet>())
			{
				return ResultFs.InvalidArgument.Log();
			}
			result = GetGameCardAsicCertificate(out buffer.As<GameCardAsicCertificateSet>());
			if (result.IsFailure())
			{
				return result.Miss();
			}
			bytesWritten = global::System.Runtime.CompilerServices.Unsafe.SizeOf<GameCardAsicCertificateSet>();
			return Result.Success;
		default:
			return ResultFs.InvalidArgument.Log();
		}
	}

	public Result OperateOut2(out long bytesWrittenBuffer1, OutBuffer buffer1, out long bytesWrittenBuffer2, OutBuffer buffer2, int operationId)
	{
		UnsafeHelpers.SkipParamInit<long, long>(out bytesWrittenBuffer1, out bytesWrittenBuffer2);
		return ResultFs.NotImplemented.Log();
	}

	public Result OperateInOut(out long bytesWritten, OutBuffer outBuffer, InBuffer inBuffer, long offset, long size, int operationId)
	{
		bytesWritten = 0L;
		Result result = InitializeGcLibrary();
		if (result.IsFailure())
		{
			return result.Miss();
		}
		switch (operationId)
		{
		case 3:
			if (inBuffer.Size != 4)
			{
				return ResultFs.InvalidArgument.Log();
			}
			if (outBuffer.Size < 1)
			{
				return ResultFs.InvalidArgument.Log();
			}
			outBuffer.As<bool>() = IsGameCardActivationValid(inBuffer.As<uint>());
			bytesWritten = 1L;
			return Result.Success;
		case 8:
		{
			if (inBuffer.Size != 30720)
			{
				return ResultFs.InvalidArgument.Log();
			}
			if (outBuffer.Size < global::System.Runtime.CompilerServices.Unsafe.SizeOf<RmaInformation>())
			{
				return ResultFs.InvalidArgument.Log();
			}
			result = GetGameCardAsicInfo(out var outRmaInfo, inBuffer.Buffer);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			SpanHelpers.AsReadOnlyByteSpan(ref outRmaInfo).CopyTo(outBuffer.Buffer);
			bytesWritten = global::System.Runtime.CompilerServices.Unsafe.SizeOf<RmaInformation>();
			return Result.Success;
		}
		case 9:
			if (inBuffer.Size < 512)
			{
				return ResultFs.InvalidArgument.Log();
			}
			if (outBuffer.Size < 512)
			{
				return ResultFs.InvalidArgument.Log();
			}
			result = GetGameCardDeviceIdForProdCard(outBuffer.Buffer, inBuffer.Buffer);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			bytesWritten = 512L;
			return Result.Success;
		case 12:
			return WriteToGameCardDirectly(offset, outBuffer.Buffer.Slice(0, (int)size)).Ret();
		default:
			return ResultFs.InvalidArgument.Log();
		}
	}

	public Result OperateIn2Out(out long bytesWritten, OutBuffer outBuffer, InBuffer inBuffer1, InBuffer inBuffer2, long offset, long size, int operationId)
	{
		UnsafeHelpers.SkipParamInit<long>(out bytesWritten);
		return ResultFs.NotImplemented.Log();
	}

	private void FinalizeGcLibrary()
	{
		using (new UniqueLock<ReaderWriterLock>(_rwLock))
		{
			if (_isInitialized)
			{
				_gc.UnregisterDetectionEventCallback();
				_isFinalized = true;
				_gc.FinalizeGc();
			}
		}
	}

	private bool IsGameCardActivationValid(uint handle)
	{
		using (new UniqueLock<ReaderWriterLock>(_rwLock))
		{
			return handle == _currentHandle && _gc.IsCardActivationValid();
		}
	}

	private Result GetInitializationResult()
	{
		return _gc.GetInitializationResult();
	}

	private Result GetGameCardErrorInfo(out GameCardErrorInfo outErrorInfo)
	{
		outErrorInfo = default(GameCardErrorInfo);
		GameCardErrorReportInfo outErrorReportInfo;
		Result errorInfo = _gc.GetErrorInfo(out outErrorReportInfo);
		if (errorInfo.IsFailure())
		{
			return errorInfo.Miss();
		}
		outErrorInfo.GameCardCrcErrorNum = outErrorReportInfo.GameCardCrcErrorNum;
		outErrorInfo.AsicCrcErrorNum = outErrorReportInfo.AsicCrcErrorNum;
		outErrorInfo.RefreshNum = outErrorReportInfo.RefreshNum;
		outErrorInfo.TimeoutRetryNum = outErrorReportInfo.TimeoutRetryNum;
		outErrorInfo.RetryLimitOutNum = outErrorReportInfo.RetryLimitOutNum;
		return Result.Success;
	}

	private Result GetGameCardErrorReportInfo(out GameCardErrorReportInfo outErrorInfo)
	{
		Result errorInfo = _gc.GetErrorInfo(out outErrorInfo);
		if (errorInfo.IsFailure())
		{
			return errorInfo.Miss();
		}
		outErrorInfo.LastDeactivateReasonResult = _lastDeactivateReasonResult.Value;
		outErrorInfo.LastDeactivateReason = (byte)_lastDeactivateReason;
		return Result.Success;
	}

	private void SetVerifyEnableFlag(bool isEnabled)
	{
		_gc.Writer.SetVerifyEnableFlag(isEnabled);
	}

	private Result GetGameCardAsicInfo(out RmaInformation outRmaInfo, global::System.ReadOnlySpan<byte> asicFirmwareBuffer)
	{
		UnsafeHelpers.SkipParamInit<RmaInformation>(out outRmaInfo);
		_gc.Writer.SetUserAsicFirmwareBuffer(asicFirmwareBuffer);
		_gc.Writer.ChangeMode(AsicMode.Write);
		RmaInformation outRmaInformation;
		Result rmaInformation = _gc.Writer.GetRmaInformation(out outRmaInformation);
		if (rmaInformation.IsFailure())
		{
			return rmaInformation.Miss();
		}
		outRmaInfo = outRmaInformation;
		return Result.Success;
	}

	private Result GetGameCardDeviceIdForProdCard(global::System.Span<byte> outBuffer, global::System.ReadOnlySpan<byte> devHeaderBuffer)
	{
		Result result = InitializeGcLibrary();
		if (result.IsFailure())
		{
			return result.Miss();
		}
		using (new UniqueLock<ReaderWriterLock>(_rwLock))
		{
			int num = 512;
			using PooledBuffer pooledBuffer = new PooledBuffer(num, num);
			_gc.Writer.ChangeMode(AsicMode.Read);
			global::System.Span<byte> span = stackalloc byte[num];
			span.Clear();
			result = _gc.GetCardHeader(pooledBuffer.GetBuffer());
			if (result.IsFailure())
			{
				return result.Miss();
			}
			pooledBuffer.GetBuffer().CopyTo(span);
			_gc.Writer.ChangeMode(AsicMode.Write);
			result = ActivateGameCardForWriter();
			if (result.IsFailure())
			{
				return result.Miss();
			}
			devHeaderBuffer.CopyTo(pooledBuffer.GetBuffer());
			result = _gc.Writer.Write(global::System.Span<byte>.op_Implicit(pooledBuffer.GetBuffer()), 8u, 1u);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			_gc.Writer.ChangeMode(AsicMode.Read);
			result = _gc.Activate();
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = _gc.Read(pooledBuffer.GetBuffer(), 56u, 1u);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			global::System.Span<byte> span2 = stackalloc byte[num];
			pooledBuffer.GetBuffer().CopyTo(span2);
			_gc.Writer.ChangeMode(AsicMode.Write);
			result = ActivateGameCardForWriter();
			if (result.IsFailure())
			{
				return result.Miss();
			}
			span.CopyTo(pooledBuffer.GetBuffer());
			result = _gc.Writer.Write(global::System.Span<byte>.op_Implicit(pooledBuffer.GetBuffer()), 8u, 1u);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			span2.CopyTo(outBuffer);
			return Result.Success;
		}
	}

	private Result EraseAndWriteParamDirectly(global::System.ReadOnlySpan<byte> inBuffer)
	{
		Result result = InitializeGcLibrary();
		if (result.IsFailure())
		{
			return result.Miss();
		}
		using (new UniqueLock<ReaderWriterLock>(_rwLock))
		{
			DevCardParameter devCardParam = SpanHelpers.AsReadOnlyStruct<DevCardParameter>(inBuffer);
			return _gc.Writer.WriteDevCardParam(in devCardParam).Ret();
		}
	}

	private Result ReadParamDirectly(global::System.Span<byte> outBuffer)
	{
		Result result = InitializeGcLibrary();
		if (result.IsFailure())
		{
			return result.Miss();
		}
		using (new UniqueLock<ReaderWriterLock>(_rwLock))
		{
			result = _gc.Writer.ReadDevCardParam(out var outDevCardParam);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			SpanHelpers.AsReadOnlyByteSpan(ref outDevCardParam).CopyTo(outBuffer);
			return Result.Success;
		}
	}

	private Result WriteToGameCardDirectly(long offset, global::System.Span<byte> buffer)
	{
		Result result;
		using (new SharedLock<ReaderWriterLock>(_rwLock))
		{
			if (buffer.Length == 0)
			{
				return Result.Success;
			}
			result = _gc.Writer.Write(global::System.Span<byte>.op_Implicit(buffer), GameCardDeviceOperator.BytesToPages(offset), GameCardDeviceOperator.BytesToPages(buffer.Length));
		}
		return LockAndHandleGameCardAccessResult(result).Ret();
	}

	private Result ForceEraseGameCard()
	{
		Result result = InitializeGcLibrary();
		if (result.IsFailure())
		{
			return result.Miss();
		}
		using (new UniqueLock<ReaderWriterLock>(_rwLock))
		{
			_gc.Writer.ChangeMode(AsicMode.Write);
			result = _gc.Writer.ForceErase();
			if (result.IsFailure())
			{
				return result.Miss();
			}
			return Result.Success;
		}
	}

	private Result GetGameCardAsicCertificate(out GameCardAsicCertificateSet outCertificateSet)
	{
		UnsafeHelpers.SkipParamInit<GameCardAsicCertificateSet>(out outCertificateSet);
		Result result = InitializeGcLibrary();
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return _gc.GetAsicCertificate(out outCertificateSet).Ret();
	}

	public Result AcquireReadLock(ref SharedLock<ReaderWriterLock> outLock, uint handle)
	{
		SharedLock<ReaderWriterLock> value = new SharedLock<ReaderWriterLock>(_rwLock);
		try
		{
			if (_state == CardState.Initial || _gc.IsCardActivationValid())
			{
				if (_currentHandle == handle)
				{
					outLock.Set(ref SharedLock.Ref(in value));
					return Result.Success;
				}
				return ResultFs.GameCardFsCheckHandleInAcquireReadLock.Log();
			}
		}
		finally
		{
			((global::System.IDisposable)value).Dispose();
		}
		InvalidateImpl(DeactivateReason.AcquireReadLockInvalidHandle);
		return ResultFs.GameCardFsCheckHandleInAcquireReadLock.Log();
	}

	public Result AcquireSecureLock(ref SharedLock<ReaderWriterLock> outLock, ref uint inOutHandle, global::System.ReadOnlySpan<byte> cardDeviceId, global::System.ReadOnlySpan<byte> cardImageHash)
	{
		SharedLock<ReaderWriterLock> value = new SharedLock<ReaderWriterLock>(_rwLock);
		try
		{
			if (!IsSecureMode())
			{
				return ResultFs.GameCardFsCheckModeInAcquireSecureLock.Log();
			}
			if (_state != 0 && !_gc.IsCardActivationValid())
			{
				value.Unlock();
				InvalidateImpl(DeactivateReason.CardActivationInvalidInAcquireSecureLock);
			}
			else if (_currentHandle == inOutHandle)
			{
				outLock.Set(ref SharedLock.Ref(in value));
				return Result.Success;
			}
		}
		finally
		{
			((global::System.IDisposable)value).Dispose();
		}
		uint outHandle;
		using (new UniqueLock<ReaderWriterLock>(_rwLock))
		{
			if (!IsSecureMode())
			{
				return ResultFs.GameCardFsCheckModeInAcquireSecureLock.Log();
			}
			global::System.Span<byte> span = stackalloc byte[16];
			global::System.Span<byte> span2 = stackalloc byte[32];
			Result result = HandleGameCardAccessResult(_gc.GetCardDeviceId(span));
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = HandleGameCardAccessResult(_gc.GetCardImageHash(span2));
			if (result.IsFailure())
			{
				return result.Miss();
			}
			if (!CryptoUtil.IsSameBytes(global::System.Span<byte>.op_Implicit(span), cardDeviceId, 16) || !CryptoUtil.IsSameBytes(global::System.Span<byte>.op_Implicit(span2), cardImageHash, 32))
			{
				return ResultFs.GameCardFsCheckModeInAcquireSecureLock.Log();
			}
			result = GetHandle(out outHandle);
			if (result.IsFailure())
			{
				return result.Miss();
			}
		}
		SharedLock<ReaderWriterLock> value2 = default(SharedLock<ReaderWriterLock>);
		try
		{
			Result result2 = AcquireReadLock(ref SharedLock.Ref(in value2), outHandle);
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			inOutHandle = outHandle;
			outLock.Set(ref SharedLock.Ref(in value2));
			return Result.Success;
		}
		finally
		{
			((global::System.IDisposable)value2).Dispose();
		}
	}

	public Result AcquireWriteLock(ref UniqueLock<ReaderWriterLock> outLock)
	{
		Result result = InitializeGcLibrary();
		if (result.IsFailure())
		{
			return result.Miss();
		}
		UniqueLock<ReaderWriterLock> value = new UniqueLock<ReaderWriterLock>(_rwLock);
		try
		{
			outLock.Set(ref UniqueLock.Ref(in value));
			return Result.Success;
		}
		finally
		{
			((global::System.IDisposable)value).Dispose();
		}
	}

	public Result HandleGameCardAccessResult(Result result)
	{
		if (result.IsFailure())
		{
			DeactivateAndChangeState(DeactivateReason.GameCardAccessResultFailure);
			_lastDeactivateReasonResult = result;
		}
		return result;
	}

	public Result GetHandle(out uint outHandle)
	{
		UnsafeHelpers.SkipParamInit<uint>(out outHandle);
		if (_state == CardState.Normal || _state == CardState.Secure)
		{
			CheckGameCardAndDeactivate(DeactivateReason.CardActivationInvalidInGetHandle);
		}
		switch (_state)
		{
		case CardState.Initial:
		{
			Result result2 = ActivateGameCard();
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			break;
		}
		case CardState.Write:
		{
			DeactivateAndChangeState(DeactivateReason.WriteModeTransition);
			_gc.Writer.ChangeMode(AsicMode.Read);
			Result result = ActivateGameCard();
			if (result.IsFailure())
			{
				return result.Miss();
			}
			_state = CardState.Normal;
			break;
		}
		default:
			Abort.UnexpectedDefault("GetHandle");
			break;
		case CardState.Normal:
		case CardState.Secure:
			break;
		}
		outHandle = _currentHandle;
		return Result.Success;
	}

	public bool IsSecureMode()
	{
		return _state == CardState.Secure;
	}

	public void PresetInternalKeys(global::System.ReadOnlySpan<byte> gameCardKey, global::System.ReadOnlySpan<byte> gameCardCertificate)
	{
		if (gameCardKey.IsEmpty || gameCardCertificate.IsEmpty)
		{
			_fsServer.Hos.Diag.Impl.LogImpl(Log.EmptyModuleName, LogSeverity.Info, (global::System.ReadOnlySpan<byte>)new byte[49]
			{
				91, 102, 115, 93, 32, 87, 97, 114, 110, 105,
				110, 103, 58, 32, 115, 107, 105, 112, 112, 101,
				100, 32, 110, 110, 58, 58, 103, 99, 58, 58,
				80, 114, 101, 115, 101, 116, 73, 110, 116, 101,
				114, 110, 97, 108, 75, 101, 121, 115, 10
			}, 1231, "/_/src/LibHac/GcSrv/GameCardManager.cs", "PresetInternalKeys");
		}
		else
		{
			_gc.PresetInternalKeys(gameCardKey, gameCardCertificate);
		}
	}
}
