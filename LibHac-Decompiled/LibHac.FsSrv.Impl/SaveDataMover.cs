using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Common.FixedArrays;
using LibHac.Fs;
using LibHac.FsSrv.Sf;
using LibHac.Os;
using LibHac.Sf;
using LibHac.Util;

namespace LibHac.FsSrv.Impl;

public class SaveDataMover : ISaveDataMover, global::System.IDisposable
{
	private enum State
	{
		Initial,
		Registered,
		Copying,
		Finished,
		Fatal,
		Canceled
	}

	private SharedRef<ISaveDataTransferCoreInterface> _transferInterface;

	private Optional<StorageDuplicator> _duplicator;

	private SaveDataSpaceId _sourceSpaceId;

	private Array128<ulong> _sourceSaveIds;

	private SaveDataSpaceId _destinationSpaceId;

	private Array128<ulong> _destinationSaveIds;

	private global::System.Memory<byte> _workBuffer;

	private int _saveCount;

	private int _currentSaveIndex;

	private long _remainingSize;

	private State _state;

	private SdkMutex _mutex;

	public SaveDataMover([In][RequiresLocation] ref SharedRef<ISaveDataTransferCoreInterface> transferInterface, SaveDataSpaceId sourceSpaceId, SaveDataSpaceId destinationSpaceId, NativeHandle transferMemoryHandle, ulong transferMemorySize)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public void Dispose()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result OpenDuplicator()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result Initialize()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result Register(ulong saveDataId)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result Process(out long remainingSize, long sizeToProcess)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result FinalizeObject()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result Cancel()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private void ChangeStateToFatal()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}
}
