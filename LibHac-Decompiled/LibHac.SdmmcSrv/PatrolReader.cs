using System;
using LibHac.Common;
using LibHac.Crypto;
using LibHac.Diag;
using LibHac.Fs;
using LibHac.FsSystem;
using LibHac.Os;
using LibHac.Sdmmc;

namespace LibHac.SdmmcSrv;

/// <summary>
/// Performs regular patrol reads on the internal MMC.
/// </summary>
/// <remarks><para>The patrol reader will read sequential half-megabyte blocks of data from the internal MMC,
/// starting at the beginning of the storage, progressing to the end, and then looping back to the beginning.
/// This helps with data integrity by ensuring the entire MMC is regularly read.</para>
/// <para>Every 6 seconds the patrol reader will read a half-megabyte block from the MMC.
/// Every 2 hours it will save the current state of the patrol read to Boot Partition 1 on the MMC.
/// This state contains the next sector index to be read and the number of times the MMC has been patrolled
/// from start to finish.</para>
/// <para>Based on nnSdk 16.2.0 (FS 16.0.0)</para></remarks>
internal class PatrolReader
{
	/// <summary>
	/// The patrol reader state that's stored in Boot Partition 1.
	/// </summary>
	public struct State
	{
		public uint CurrentSector;

		public uint PatrolCount;
	}

	public enum ThreadState
	{
		Stop,
		Active,
		Sleep
	}

	private const int MacSize = 32;

	private readonly int _macSize;

	private readonly LibHac.Sdmmc.MmcPartition _statePartition;

	private readonly int _patrolStateOffset;

	private readonly int _patrolStateSize;

	private readonly int _saveStateIntervalSeconds;

	private readonly int _patrolReadSize;

	private readonly int _waitTimeAfterAllocationSuccess;

	private readonly int _waitTimeAfterAllocationFailure;

	private readonly int _firstRunDelaySeconds;

	private uint _deviceCapacitySectors;

	private State _patrolState;

	private bool _isPatrolStateLoaded;

	private SdkMutex _mutex;

	private bool _areEventsInitialized;

	private ThreadState _threadState;

	private Event _stateChangeRequestedEvent;

	private Event _stateChangeCompletedEvent;

	private ulong _allocateSuccessCount;

	private ulong _allocateFailureCount;

	private SdmmcApi _sdmmc;

	private static global::System.ReadOnlySpan<byte> PatrolStateKey => (global::System.ReadOnlySpan<byte>)new byte[32]
	{
		85, 123, 87, 53, 62, 49, 75, 113, 35, 71,
		116, 96, 102, 54, 114, 56, 54, 111, 96, 57,
		124, 42, 124, 124, 104, 84, 121, 57, 85, 50,
		67, 0
	};

	public PatrolReader(SdkMutex mutex, SdmmcApi sdmmc)
	{
		_macSize = 32;
		_statePartition = LibHac.Sdmmc.MmcPartition.BootPartition1;
		_patrolStateOffset = 1589248;
		_patrolStateSize = 512;
		_saveStateIntervalSeconds = 7200;
		_patrolReadSize = 524288;
		_waitTimeAfterAllocationSuccess = 6;
		_waitTimeAfterAllocationFailure = 1;
		_firstRunDelaySeconds = 18;
		_isPatrolStateLoaded = false;
		_mutex = mutex;
		_areEventsInitialized = false;
		_threadState = ThreadState.Stop;
		_allocateSuccessCount = 0uL;
		_allocateFailureCount = 0uL;
		_sdmmc = sdmmc;
	}

	public void Dispose()
	{
		FinalizeObject();
	}

	public static void PatrolReaderThreadEntry(object args)
	{
		if (args is PatrolReader patrolReader)
		{
			patrolReader.PatrolReaderThread();
		}
		else
		{
			Abort.DoAbort("Expected an argument of type PatrolReader in PatrolReaderThreadEntry");
		}
	}

	private void FinalizeObject()
	{
		if (_areEventsInitialized)
		{
			if (_threadState == ThreadState.Sleep)
			{
				Resume();
			}
			if (_threadState == ThreadState.Active)
			{
				Stop();
			}
			_stateChangeRequestedEvent.Dispose();
			_stateChangeCompletedEvent.Dispose();
			_areEventsInitialized = false;
		}
	}

	public Result GetPatrolCount(out uint outCount)
	{
		UnsafeHelpers.SkipParamInit<uint>(out outCount);
		if (!_isPatrolStateLoaded)
		{
			return ResultFs.HasNotGottenPatrolCount.Log();
		}
		outCount = _patrolState.PatrolCount;
		return Result.Success;
	}

	public void GetAndClearAllocateCount(out ulong outSuccessCount, out ulong outFailureCount)
	{
		ScopedLock<SdkMutex> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			outSuccessCount = _allocateSuccessCount;
			outFailureCount = _allocateFailureCount;
			_allocateSuccessCount = 0uL;
			_allocateFailureCount = 0uL;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	private bool LoadState()
	{
		using PooledBuffer pooledBuffer = new PooledBuffer(_patrolStateSize, 1);
		if (pooledBuffer.GetSize() < _patrolStateSize)
		{
			return false;
		}
		ScopedLock<SdkMutex> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			Abort.DoAbortUnlessSuccess(_sdmmc.SelectMmcPartition(Port.Mmc0, _statePartition));
			try
			{
				if (_sdmmc.GetDeviceMemoryCapacity(out _deviceCapacitySectors, Port.Mmc0).IsFailure())
				{
					return false;
				}
				global::System.Span<byte> span = pooledBuffer.GetBuffer().Slice(0, _patrolStateSize);
				if (_sdmmc.Read(span, Port.Mmc0, Common.BytesToSectors(_patrolStateOffset), Common.BytesToSectors(_patrolStateSize)).IsFailure())
				{
					return false;
				}
				global::System.Span<byte> obj = stackalloc byte[32];
				_patrolState = default(State);
				HmacSha256.GenerateHmacSha256(obj, global::System.Span<byte>.op_Implicit(span.Slice(_macSize)), PatrolStateKey);
				if (CryptoUtil.IsSameBytes(global::System.Span<byte>.op_Implicit(obj), global::System.Span<byte>.op_Implicit(span), _macSize))
				{
					ref State reference = ref SpanHelpers.AsStruct<State>(span.Slice(_macSize));
					if (reference.CurrentSector + Common.BytesToSectors(_patrolReadSize) <= _deviceCapacitySectors)
					{
						_patrolState = reference;
					}
				}
				return true;
			}
			finally
			{
				Abort.DoAbortUnlessSuccess(_sdmmc.SelectMmcPartition(Port.Mmc0, LibHac.Sdmmc.MmcPartition.UserData));
			}
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	private void SaveState()
	{
		using PooledBuffer pooledBuffer = new PooledBuffer(_patrolStateSize, 1);
		if (pooledBuffer.GetSize() < _patrolStateSize)
		{
			return;
		}
		ScopedLock<SdkMutex> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			global::System.Span<byte> span = pooledBuffer.GetBuffer().Slice(0, _patrolStateSize);
			span.Clear();
			SpanHelpers.AsStruct<State>(span) = _patrolState;
			HmacSha256.GenerateHmacSha256(span.Slice(0, _macSize), global::System.Span<byte>.op_Implicit(span.Slice(_macSize)), PatrolStateKey);
			Abort.DoAbortUnlessSuccess(_sdmmc.SelectMmcPartition(Port.Mmc0, _statePartition));
			try
			{
				_sdmmc.Write(Port.Mmc0, Common.BytesToSectors(_patrolStateOffset), Common.BytesToSectors(_patrolStateSize), global::System.Span<byte>.op_Implicit(span));
			}
			finally
			{
				Abort.DoAbortUnlessSuccess(_sdmmc.SelectMmcPartition(Port.Mmc0, LibHac.Sdmmc.MmcPartition.UserData));
			}
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	private bool DoPatrolRead()
	{
		using PooledBuffer pooledBuffer = new PooledBuffer(_patrolReadSize, 1);
		ScopedLock<SdkMutex> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			if (pooledBuffer.GetSize() < _patrolReadSize)
			{
				if (_allocateFailureCount != 18446744073709551615uL)
				{
					_allocateFailureCount++;
				}
				return false;
			}
			if (_allocateSuccessCount != 18446744073709551615uL)
			{
				_allocateSuccessCount++;
			}
			_sdmmc.Read(pooledBuffer.GetBuffer().Slice(0, _patrolReadSize), Port.Mmc0, _patrolState.CurrentSector, Common.BytesToSectors(_patrolReadSize)).IgnoreResult();
			_patrolState.CurrentSector += Common.BytesToSectors(_patrolReadSize);
			if (_patrolState.CurrentSector + Common.BytesToSectors(_patrolReadSize) > _deviceCapacitySectors)
			{
				_patrolState.CurrentSector = 0u;
				_patrolState.PatrolCount++;
			}
			return true;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public void Start()
	{
		if (_threadState == ThreadState.Stop)
		{
			if (!_areEventsInitialized)
			{
				_areEventsInitialized = true;
				_threadState = ThreadState.Stop;
				_stateChangeRequestedEvent = new Event(_sdmmc.Hos.Os, EventClearMode.AutoClear);
				_stateChangeCompletedEvent = new Event(_sdmmc.Hos.Os, EventClearMode.AutoClear);
			}
			_threadState = ThreadState.Active;
		}
	}

	public void Stop()
	{
		if (_threadState != 0)
		{
			_threadState = ThreadState.Stop;
			_stateChangeRequestedEvent.Signal();
		}
	}

	public void Sleep()
	{
		if (_threadState == ThreadState.Active)
		{
			_threadState = ThreadState.Sleep;
			_stateChangeRequestedEvent.Signal();
			_stateChangeCompletedEvent.Wait();
		}
	}

	public void Resume()
	{
		if (_threadState == ThreadState.Sleep)
		{
			_threadState = ThreadState.Active;
			_stateChangeRequestedEvent.Signal();
			_stateChangeCompletedEvent.Wait();
		}
	}

	private void PatrolReaderThread()
	{
		using TimerEvent timerEvent = new TimerEvent(_sdmmc.Hos.Os, EventClearMode.AutoClear);
		timerEvent.StartPeriodic(TimeSpan.FromSeconds(_firstRunDelaySeconds), TimeSpan.FromSeconds(_saveStateIntervalSeconds));
		int num = _waitTimeAfterAllocationSuccess;
		while (true)
		{
			if (_stateChangeRequestedEvent.TimedWait(TimeSpan.FromSeconds(num)))
			{
				if (_threadState == ThreadState.Stop)
				{
					break;
				}
				if (_threadState == ThreadState.Sleep)
				{
					_stateChangeCompletedEvent.Signal();
					_stateChangeRequestedEvent.Wait();
					if (_threadState == ThreadState.Stop)
					{
						break;
					}
					if (_threadState == ThreadState.Active)
					{
						_stateChangeCompletedEvent.Signal();
						continue;
					}
				}
			}
			if (!_isPatrolStateLoaded)
			{
				if (!timerEvent.TryWait() || !LoadState())
				{
					continue;
				}
				_isPatrolStateLoaded = true;
			}
			num = ((!DoPatrolRead()) ? _waitTimeAfterAllocationFailure : _waitTimeAfterAllocationSuccess);
			if (timerEvent.TryWait())
			{
				SaveState();
			}
		}
		if (_isPatrolStateLoaded)
		{
			SaveState();
		}
	}
}
