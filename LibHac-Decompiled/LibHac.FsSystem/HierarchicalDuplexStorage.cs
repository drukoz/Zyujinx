using System;
using LibHac.Fs;
using LibHac.Os;

namespace LibHac.FsSystem;

public class HierarchicalDuplexStorage : IStorage
{
	private DuplexStorage _duplexStorageMaster;

	private DuplexStorage _duplexStorageL1;

	private DuplexStorage _duplexStorageData;

	private DuplexBitmapHolder _masterBitmapHolderWrite;

	private DuplexBitmapHolder _masterBitmapHolderRead;

	private DuplexBitmapHolder _bitmapHolder3;

	private DuplexBitmapHolder _bitmapHolderL1;

	private ValueSubStorage _trimmedStorageL1A;

	private ValueSubStorage _trimmedStorageL1B;

	private ValueSubStorage _trimmedStorageDataA;

	private ValueSubStorage _trimmedStorageDataB;

	private TruncatedSubStorage[] _storages;

	private BlockCacheBufferedStorage[] _bufferedStorages;

	private long _sizeData;

	private IBufferManager _bufferManager;

	private SdkRecursiveMutex _mutex;

	private bool _isWritten;

	public HierarchicalDuplexStorage()
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public override void Dispose()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static Result Format(in HierarchicalDuplexInformation infoDuplex, in ValueSubStorage storageMasterA, in ValueSubStorage storageMasterB, in ValueSubStorage storageL1A, in ValueSubStorage storageL1B, IBufferManager bufferManager)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static Result Expand(in HierarchicalDuplexInformation infoDuplexOld, in HierarchicalDuplexInformation infoDuplexNew, in ValueSubStorage storageMasterA, in ValueSubStorage storageMasterB, in ValueSubStorage storageL1A, in ValueSubStorage storageL1B, IBufferManager bufferManager)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result Initialize(in HierarchicalDuplexInformation infoDuplex, in ValueSubStorage storageMasterA, in ValueSubStorage storageMasterB, in ValueSubStorage storageL1A, in ValueSubStorage storageL1B, in ValueSubStorage storageDataA, in ValueSubStorage storageDataB, bool isStorageAOriginal, IBufferManager bufferManager, SdkRecursiveMutex mutex)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public void FinalizeObject()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public void ClearCommitFlag()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result SwapDuplexBitmap()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public bool NeedCommit()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public override Result GetSize(out long size)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public override Result SetSize(long size)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public override Result Read(long offset, global::System.Span<byte> destination)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public override Result Write(long offset, global::System.ReadOnlySpan<byte> source)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public override Result Flush()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public override Result OperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public void Remount()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private static Result CopyStorage(in ValueSubStorage destStorage, in ValueSubStorage sourceStorage, long size)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}
}
