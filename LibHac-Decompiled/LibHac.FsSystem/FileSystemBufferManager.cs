using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Mem;
using LibHac.Os;
using LibHac.Util;

namespace LibHac.FsSystem;

/// <summary>
/// An <see cref="T:LibHac.Fs.IBufferManager" /> that uses a <see cref="T:LibHac.FsSystem.FileSystemBuddyHeap" /> as an allocator.
/// </summary>
/// <remarks>Based on nnSdk 13.4.0 (FS 13.1.0)</remarks>
public class FileSystemBufferManager : IBufferManager
{
	private class CacheHandleTable : global::System.IDisposable
	{
		private struct Entry
		{
			private ulong _handle;

			private Buffer _buffer;

			private BufferAttribute _attribute;

			public void Initialize(ulong handle, Buffer buffer, BufferAttribute attribute)
			{
				_handle = handle;
				_buffer = buffer;
				_attribute = attribute;
			}

			public readonly ulong GetHandle()
			{
				return _handle;
			}

			public readonly Buffer GetBuffer()
			{
				return _buffer;
			}

			public readonly int GetSize()
			{
				return _buffer.Length;
			}

			public readonly BufferAttribute GetBufferAttribute()
			{
				return _attribute;
			}
		}

		private struct AttrInfo
		{
			private int _level;

			private int _cacheCount;

			private int _cacheSize;

			public AttrInfo(int level, int cacheCount, int cacheSize)
			{
				_level = level;
				_cacheCount = cacheCount;
				_cacheSize = cacheSize;
			}

			public int GetLevel()
			{
				return _level;
			}

			public int GetCacheCount()
			{
				return _cacheCount;
			}

			public void IncrementCacheCount()
			{
				_cacheCount++;
			}

			public void DecrementCacheCount()
			{
				_cacheCount--;
			}

			public int GetCacheSize()
			{
				return _cacheSize;
			}

			public void AddCacheSize(int diff)
			{
				_cacheSize += diff;
			}

			public void SubtractCacheSize(int diff)
			{
				_cacheSize -= diff;
			}
		}

		private Entry[] _entries;

		private int _entryCount;

		private int _entryCountMax;

		private LinkedList<AttrInfo> _attrList;

		private int _cacheCountMin;

		private int _cacheSizeMin;

		private int _totalCacheSize;

		private ulong _currentHandle;

		public CacheHandleTable()
		{
			_attrList = new LinkedList<AttrInfo>();
		}

		public void Dispose()
		{
			FinalizeObject();
		}

		public static int QueryWorkBufferSize(int maxCacheCount)
		{
			int num = 8;
			int num2 = global::System.Runtime.CompilerServices.Unsafe.SizeOf<global::System.UIntPtr>();
			int num3 = global::System.Runtime.CompilerServices.Unsafe.SizeOf<Entry>() * maxCacheCount;
			int num4 = global::System.Runtime.CompilerServices.Unsafe.SizeOf<AttrInfo>() * 256;
			return (int)Alignment.AlignUp<ulong>((ulong)(num3 + num4 + num + num2), 8uL);
		}

		public Result Initialize(int maxCacheCount)
		{
			_entries = new Entry[maxCacheCount];
			if (_entries == null)
			{
				return ResultFs.AllocationMemoryFailedInFileSystemBufferManagerA.Log();
			}
			_entryCount = 0;
			_entryCountMax = maxCacheCount;
			_cacheCountMin = maxCacheCount / 16;
			_cacheSizeMin = _cacheCountMin * 256;
			return Result.Success;
		}

		public void FinalizeObject()
		{
			if (_entries != null)
			{
				_attrList.Clear();
				_entries = null;
				_totalCacheSize = 0;
			}
		}

		private int GetCacheCountMin(BufferAttribute attr)
		{
			return _cacheCountMin;
		}

		private int GetCacheSizeMin(BufferAttribute attr)
		{
			return _cacheSizeMin;
		}

		public bool Register(out ulong handle, Buffer buffer, BufferAttribute attr)
		{
			UnsafeHelpers.SkipParamInit<ulong>(out handle);
			ref Entry reference = ref AcquireEntry(buffer, attr);
			if (global::System.Runtime.CompilerServices.Unsafe.IsNullRef<Entry>(ref reference))
			{
				return false;
			}
			ref AttrInfo reference2 = ref FindAttrInfo(attr);
			if (!global::System.Runtime.CompilerServices.Unsafe.IsNullRef<AttrInfo>(ref reference2))
			{
				reference2.IncrementCacheCount();
				reference2.AddCacheSize(buffer.Length);
			}
			else
			{
				AttrInfo attrInfo = new AttrInfo(attr.Level, 1, buffer.Length);
				_attrList.AddLast(attrInfo);
			}
			_totalCacheSize += buffer.Length;
			handle = reference.GetHandle();
			return true;
		}

		public bool Unregister(out Buffer buffer, ulong handle)
		{
			global::System.Runtime.CompilerServices.Unsafe.SkipInit<Buffer>(ref buffer);
			UnsafeHelpers.SkipParamInit<Buffer>(out buffer);
			for (int i = 0; i < _entryCount; i++)
			{
				if (_entries[i].GetHandle() == handle)
				{
					UnregisterCore(out buffer, ref _entries[i]);
					return true;
				}
			}
			return false;
		}

		public bool UnregisterOldest(out Buffer buffer, BufferAttribute attr, int requiredSize = 0)
		{
			global::System.Runtime.CompilerServices.Unsafe.SkipInit<Buffer>(ref buffer);
			UnsafeHelpers.SkipParamInit<Buffer>(out buffer);
			if (_entryCount == 0)
			{
				return false;
			}
			ref Entry reference = ref global::System.Runtime.CompilerServices.Unsafe.NullRef<Entry>();
			for (int i = 0; i < _entryCount; i++)
			{
				if (CanUnregister(this, ref _entries[i]))
				{
					reference = ref _entries[i];
					break;
				}
			}
			if (global::System.Runtime.CompilerServices.Unsafe.IsNullRef<Entry>(ref reference))
			{
				reference = ref _entries[0];
			}
			UnregisterCore(out buffer, ref reference);
			return true;
			[CompilerGenerated]
			static bool CanUnregister(CacheHandleTable table, ref Entry entry)
			{
				ref AttrInfo reference2 = ref table.FindAttrInfo(entry.GetBufferAttribute());
				int cacheCountMin = table.GetCacheCountMin(entry.GetBufferAttribute());
				int cacheSizeMin = table.GetCacheSizeMin(entry.GetBufferAttribute());
				if (cacheCountMin < reference2.GetCacheCount())
				{
					return cacheSizeMin + entry.GetSize() <= reference2.GetCacheSize();
				}
				return false;
			}
		}

		private void UnregisterCore(out Buffer buffer, ref Entry entry)
		{
			global::System.Runtime.CompilerServices.Unsafe.SkipInit<Buffer>(ref buffer);
			UnsafeHelpers.SkipParamInit<Buffer>(out buffer);
			ref AttrInfo reference = ref FindAttrInfo(entry.GetBufferAttribute());
			reference.DecrementCacheCount();
			reference.SubtractCacheSize(entry.GetSize());
			_totalCacheSize -= entry.GetSize();
			buffer = entry.GetBuffer();
			ReleaseEntry(ref entry);
		}

		public ulong PublishCacheHandle()
		{
			return ++_currentHandle;
		}

		public int GetTotalCacheSize()
		{
			return _totalCacheSize;
		}

		private ref Entry AcquireEntry(Buffer buffer, BufferAttribute attr)
		{
			ref Entry reference = ref global::System.Runtime.CompilerServices.Unsafe.NullRef<Entry>();
			if (_entryCount < _entryCountMax)
			{
				reference = ref _entries[_entryCount];
				reference.Initialize(PublishCacheHandle(), buffer, attr);
				_entryCount++;
			}
			return ref reference;
		}

		private void ReleaseEntry(ref Entry entry)
		{
			global::System.Span<Entry> span = global::System.Span<Entry>.op_Implicit(_entries);
			int num = global::System.Runtime.CompilerServices.Unsafe.ByteOffset<Entry>(ref MemoryMarshal.GetReference<Entry>(span), ref entry).ToInt32() / global::System.Runtime.CompilerServices.Unsafe.SizeOf<Entry>();
			global::System.Span<Entry> span2 = span.Slice(num + 1, _entryCount - (num + 1));
			global::System.Span<Entry> span3 = span.Slice(num);
			span2.CopyTo(span3);
			_entryCount--;
		}

		private ref AttrInfo FindAttrInfo(BufferAttribute attr)
		{
			for (LinkedListNode<AttrInfo> val = _attrList.First; val != null; val = val.Next)
			{
				if (val.ValueRef.GetLevel() == attr.Level)
				{
					return ref val.ValueRef;
				}
			}
			return ref global::System.Runtime.CompilerServices.Unsafe.NullRef<AttrInfo>();
		}
	}

	private FileSystemBuddyHeap _buddyHeap;

	private CacheHandleTable _cacheTable;

	private int _totalSize;

	private int _peakFreeSize;

	private int _peakTotalAllocatableSize;

	private int _retriedCount;

	private SdkMutexType _mutex;

	public FileSystemBufferManager()
	{
		_buddyHeap = new FileSystemBuddyHeap();
		_cacheTable = new CacheHandleTable();
		_mutex = new SdkMutexType();
	}

	public override void Dispose()
	{
		_cacheTable.Dispose();
		_buddyHeap.Dispose();
		base.Dispose();
	}

	public Result Initialize(int maxCacheCount, global::System.Memory<byte> heapBuffer, int blockSize)
	{
		Result result = _cacheTable.Initialize(maxCacheCount);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = _buddyHeap.Initialize(heapBuffer, blockSize);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		_totalSize = (int)(nuint)_buddyHeap.GetTotalFreeSize();
		_peakFreeSize = _totalSize;
		_peakTotalAllocatableSize = _totalSize;
		return Result.Success;
	}

	public Result Initialize(int maxCacheCount, global::System.Memory<byte> heapBuffer, int blockSize, int maxOrder)
	{
		Result result = _cacheTable.Initialize(maxCacheCount);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = _buddyHeap.Initialize(heapBuffer, blockSize, maxOrder);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		_totalSize = (int)(nuint)_buddyHeap.GetTotalFreeSize();
		_peakFreeSize = _totalSize;
		_peakTotalAllocatableSize = _totalSize;
		return Result.Success;
	}

	public Result Initialize(int maxCacheCount, global::System.Memory<byte> heapBuffer, int blockSize, global::System.Memory<byte> workBuffer)
	{
		Result result = _cacheTable.Initialize(maxCacheCount);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = _buddyHeap.Initialize(heapBuffer, blockSize, workBuffer);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		_totalSize = (int)(nuint)_buddyHeap.GetTotalFreeSize();
		_peakFreeSize = _totalSize;
		_peakTotalAllocatableSize = _totalSize;
		return Result.Success;
	}

	public Result Initialize(int maxCacheCount, global::System.Memory<byte> heapBuffer, int blockSize, int maxOrder, global::System.Memory<byte> workBuffer)
	{
		Result result = _cacheTable.Initialize(maxCacheCount);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = _buddyHeap.Initialize(heapBuffer, blockSize, maxOrder, workBuffer);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		_totalSize = (int)(nuint)_buddyHeap.GetTotalFreeSize();
		_peakFreeSize = _totalSize;
		_peakTotalAllocatableSize = _totalSize;
		return Result.Success;
	}

	protected override Buffer DoAllocateBuffer(int size, BufferAttribute attribute)
	{
		ScopedLock<SdkMutexType> scopedLock = new ScopedLock<SdkMutexType>(ref _mutex);
		try
		{
			return AllocateBufferImpl(size, attribute);
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	private Buffer AllocateBufferImpl(int size, BufferAttribute attribute)
	{
		int orderFromBytes = _buddyHeap.GetOrderFromBytes((nuint)size);
		Buffer result;
		while (true)
		{
			Buffer buffer = (result = _buddyHeap.AllocateBufferByOrder(orderFromBytes));
			if (!buffer.IsNull)
			{
				break;
			}
			_retriedCount++;
			if (!_cacheTable.UnregisterOldest(out var buffer2, attribute, size))
			{
				return Buffer.Empty;
			}
			DeallocateBufferImpl(buffer2);
		}
		_buddyHeap.GetBytesFromOrder(orderFromBytes);
		int num = (int)(nuint)_buddyHeap.GetTotalFreeSize();
		_peakFreeSize = Math.Min(_peakFreeSize, num);
		int num2 = num + _cacheTable.GetTotalCacheSize();
		_peakTotalAllocatableSize = Math.Min(_peakTotalAllocatableSize, num2);
		return result;
	}

	protected override void DoDeallocateBuffer(Buffer buffer)
	{
		ScopedLock<SdkMutexType> scopedLock = new ScopedLock<SdkMutexType>(ref _mutex);
		try
		{
			DeallocateBufferImpl(buffer);
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	private void DeallocateBufferImpl(Buffer buffer)
	{
		_buddyHeap.Free(buffer);
	}

	protected override ulong DoRegisterCache(Buffer buffer, BufferAttribute attribute)
	{
		ScopedLock<SdkMutexType> scopedLock = new ScopedLock<SdkMutexType>(ref _mutex);
		try
		{
			return RegisterCacheImpl(buffer, attribute);
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	private ulong RegisterCacheImpl(Buffer buffer, BufferAttribute attribute)
	{
		ulong handle = 0uL;
		while (!_cacheTable.Register(out handle, buffer, attribute))
		{
			_retriedCount++;
			if (!_cacheTable.UnregisterOldest(out var buffer2, attribute))
			{
				DeallocateBufferImpl(buffer);
				return _cacheTable.PublishCacheHandle();
			}
			DeallocateBufferImpl(buffer2);
		}
		return handle;
	}

	protected override Buffer DoAcquireCache(ulong handle)
	{
		ScopedLock<SdkMutexType> scopedLock = new ScopedLock<SdkMutexType>(ref _mutex);
		try
		{
			return AcquireCacheImpl(handle);
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	private Buffer AcquireCacheImpl(ulong handle)
	{
		if (_cacheTable.Unregister(out var buffer, handle))
		{
			int num = (int)(nuint)_buddyHeap.GetTotalFreeSize() + _cacheTable.GetTotalCacheSize();
			_peakTotalAllocatableSize = Math.Min(_peakTotalAllocatableSize, num);
			return buffer;
		}
		return Buffer.Empty;
	}

	protected override int DoGetTotalSize()
	{
		return _totalSize;
	}

	protected override int DoGetFreeSize()
	{
		ScopedLock<SdkMutexType> scopedLock = new ScopedLock<SdkMutexType>(ref _mutex);
		try
		{
			return GetFreeSizeImpl();
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	private int GetFreeSizeImpl()
	{
		return (int)(nuint)_buddyHeap.GetTotalFreeSize();
	}

	protected override int DoGetTotalAllocatableSize()
	{
		ScopedLock<SdkMutexType> scopedLock = new ScopedLock<SdkMutexType>(ref _mutex);
		try
		{
			return GetTotalAllocatableSizeImpl();
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	private int GetTotalAllocatableSizeImpl()
	{
		return GetFreeSizeImpl() + _cacheTable.GetTotalCacheSize();
	}

	protected override int DoGetFreeSizePeak()
	{
		ScopedLock<SdkMutexType> scopedLock = new ScopedLock<SdkMutexType>(ref _mutex);
		try
		{
			return GetFreeSizePeakImpl();
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	private int GetFreeSizePeakImpl()
	{
		return _peakFreeSize;
	}

	protected override int DoGetTotalAllocatableSizePeak()
	{
		ScopedLock<SdkMutexType> scopedLock = new ScopedLock<SdkMutexType>(ref _mutex);
		try
		{
			return GetTotalAllocatableSizePeakImpl();
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	private int GetTotalAllocatableSizePeakImpl()
	{
		return _peakTotalAllocatableSize;
	}

	protected override int DoGetRetriedCount()
	{
		ScopedLock<SdkMutexType> scopedLock = new ScopedLock<SdkMutexType>(ref _mutex);
		try
		{
			return GetRetriedCountImpl();
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	private int GetRetriedCountImpl()
	{
		return _retriedCount;
	}

	protected override void DoClearPeak()
	{
		ScopedLock<SdkMutexType> scopedLock = new ScopedLock<SdkMutexType>(ref _mutex);
		try
		{
			ClearPeakImpl();
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	private void ClearPeakImpl()
	{
		_peakFreeSize = GetFreeSizeImpl();
		_peakTotalAllocatableSize = GetTotalAllocatableSizeImpl();
		_retriedCount = 0;
	}
}
