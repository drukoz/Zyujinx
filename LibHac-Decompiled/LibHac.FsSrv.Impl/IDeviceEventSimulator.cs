using LibHac.Fs;
using LibHac.Os;

namespace LibHac.FsSrv.Impl;

public abstract class IDeviceEventSimulator
{
	private bool _isEventSet;

	private bool _isDetectionSimulationEnabled;

	private SdkRecursiveMutex _mutex;

	private SimulatingDeviceDetectionMode _detectionSimulationMode;

	private SimulatingDeviceAccessFailureEventType _simulatedFailureType;

	private SimulatingDeviceTargetOperation _simulatedOperation;

	private Result _failureResult;

	private bool _isRecurringEvent;

	private int _timeoutLengthMs;

	private OsState _os;

	public IDeviceEventSimulator(OsState os, int timeoutMs)
	{
		_os = os;
		_timeoutLengthMs = timeoutMs;
		_mutex = new SdkRecursiveMutex();
	}

	public virtual Result GetCorrespondingResult(SimulatingDeviceAccessFailureEventType eventType)
	{
		return Result.Success;
	}

	public void SetDeviceEvent(SimulatingDeviceTargetOperation operation, SimulatingDeviceAccessFailureEventType failureType, Result failureResult, bool isRecurringEvent)
	{
		ScopedLock<SdkRecursiveMutex> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			if (failureResult.IsFailure())
			{
				_failureResult = failureResult;
			}
			_isEventSet = true;
			_simulatedFailureType = failureType;
			_simulatedOperation = operation;
			_isRecurringEvent = isRecurringEvent;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public void ClearDeviceEvent()
	{
		ScopedLock<SdkRecursiveMutex> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			_isEventSet = false;
			_simulatedFailureType = SimulatingDeviceAccessFailureEventType.None;
			_simulatedOperation = SimulatingDeviceTargetOperation.None;
			_failureResult = Result.Success;
			_isRecurringEvent = false;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public void SetDetectionSimulationMode(SimulatingDeviceDetectionMode mode)
	{
		ScopedLock<SdkRecursiveMutex> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			_isDetectionSimulationEnabled = mode != SimulatingDeviceDetectionMode.NoSimulation;
			_detectionSimulationMode = mode;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public void ClearDetectionSimulationMode()
	{
		SetDetectionSimulationMode(SimulatingDeviceDetectionMode.NoSimulation);
	}

	public Result CheckSimulatedAccessFailureEvent(SimulatingDeviceTargetOperation operation)
	{
		if (_isEventSet)
		{
			return Result.Success;
		}
		ScopedLock<SdkRecursiveMutex> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			if ((_simulatedOperation & operation) == 0)
			{
				return Result.Success;
			}
			Result result = GetCorrespondingResult(_simulatedFailureType);
			if (result.IsFailure() && _failureResult.IsFailure())
			{
				result = _failureResult;
			}
			if (_simulatedFailureType == SimulatingDeviceAccessFailureEventType.AccessTimeoutFailure)
			{
				SimulateTimeout();
			}
			if (!_isRecurringEvent)
			{
				ClearDeviceEvent();
			}
			return result;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public bool FilterDetectionState(bool actualState)
	{
		if (!_isDetectionSimulationEnabled)
		{
			return actualState;
		}
		return _detectionSimulationMode switch
		{
			SimulatingDeviceDetectionMode.NoSimulation => actualState, 
			SimulatingDeviceDetectionMode.DeviceAttached => true, 
			SimulatingDeviceDetectionMode.DeviceRemoved => false, 
			_ => actualState, 
		};
	}

	protected virtual void SimulateTimeout()
	{
		_os.SleepThread(TimeSpan.FromMilliSeconds(_timeoutLengthMs));
	}
}
