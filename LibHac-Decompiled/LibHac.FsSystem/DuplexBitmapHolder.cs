using System;
using LibHac.Fs;

namespace LibHac.FsSystem;

public class DuplexBitmapHolder : global::System.IDisposable
{
	private DuplexBitmap _bitmap;

	private ValueSubStorage _updateStorage;

	private ValueSubStorage _originalStorage;

	private uint _blockCount;

	public DuplexBitmapHolder()
	{
		_bitmap = new DuplexBitmap();
		_updateStorage = new ValueSubStorage();
		_originalStorage = new ValueSubStorage();
	}

	public void Dispose()
	{
		_originalStorage.Dispose();
		_updateStorage.Dispose();
		_bitmap.Dispose();
	}

	public uint GetBlockCount()
	{
		return _blockCount;
	}

	public ref readonly ValueSubStorage GetOriginalStorage()
	{
		return ref _originalStorage;
	}

	public ref readonly ValueSubStorage GetUpdateStorage()
	{
		return ref _updateStorage;
	}

	public static Result Format(uint size, SubStorage storage, SubStorage storageOriginal)
	{
		long size2 = DuplexBitmap.QuerySize(size);
		ValueSubStorage storage2 = new ValueSubStorage(storage, 0L, size2);
		try
		{
			ValueSubStorage storageOriginal2 = new ValueSubStorage(storageOriginal, 0L, size2);
			try
			{
				Result result = DuplexBitmap.Format(size, in storage2, in storageOriginal2);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				return Result.Success;
			}
			finally
			{
				((global::System.IDisposable)storageOriginal2).Dispose();
			}
		}
		finally
		{
			((global::System.IDisposable)storage2).Dispose();
		}
	}

	public static Result Expand(uint bitCountOld, uint bitCountNew, in ValueSubStorage storage, in ValueSubStorage storageOriginal)
	{
		long size = DuplexBitmap.QuerySize(bitCountNew);
		ValueSubStorage storage2 = new ValueSubStorage(ref storage, 0L, size);
		try
		{
			ValueSubStorage storageOriginal2 = new ValueSubStorage(ref storageOriginal, 0L, size);
			try
			{
				Result result = DuplexBitmap.Expand(bitCountOld, bitCountNew, in storage2, in storageOriginal2);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				return Result.Success;
			}
			finally
			{
				((global::System.IDisposable)storageOriginal2).Dispose();
			}
		}
		finally
		{
			((global::System.IDisposable)storage2).Dispose();
		}
	}

	public void Initialize(uint blockCount, in ValueSubStorage storage1, in ValueSubStorage storage2)
	{
		long size = DuplexBitmap.QuerySize(blockCount);
		_blockCount = blockCount;
		_updateStorage.Set(in storage1, 0L, size);
		_originalStorage.Set(in storage2, 0L, size);
		_bitmap.Initialize(blockCount, in _updateStorage, in _originalStorage);
	}

	public void InitializeForRead(uint blockCount, in ValueSubStorage storage1, in ValueSubStorage storage2)
	{
		long size = DuplexBitmap.QuerySize(blockCount);
		_blockCount = blockCount;
		_updateStorage.Set(in storage1, 0L, size);
		_originalStorage.Set(in storage2, 0L, size);
		_bitmap.Initialize(blockCount, in _originalStorage, in _originalStorage);
	}

	public void RemountForWrite()
	{
		_bitmap.FinalizeObject();
		_bitmap.Initialize(_blockCount, in _updateStorage, in _originalStorage);
	}

	private void SwapDuplexBitmapForHierarchicalDuplexStorage(ref DuplexBitmapHolder outBitmap)
	{
		uint blockCount = GetBlockCount();
		ValueSubStorage storage = new ValueSubStorage(ref outBitmap.GetUpdateStorage());
		try
		{
			ValueSubStorage storage2 = new ValueSubStorage(ref outBitmap.GetOriginalStorage());
			try
			{
				outBitmap._bitmap.FinalizeObject();
				outBitmap.InitializeForRead(blockCount, in storage2, in storage);
				_bitmap.FinalizeObject();
				Initialize(blockCount, in storage, in storage);
			}
			finally
			{
				((global::System.IDisposable)storage2).Dispose();
			}
		}
		finally
		{
			((global::System.IDisposable)storage).Dispose();
		}
	}
}
