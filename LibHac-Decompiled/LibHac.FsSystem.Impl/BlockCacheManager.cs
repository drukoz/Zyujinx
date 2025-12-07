using System;
using System.Reflection;
using LibHac.Fs;
using LibHac.Mem;

namespace LibHac.FsSystem.Impl;

/// <summary>
/// Handles caching buffers with the given <see cref="T:LibHac.Fs.IBufferManager" />.
/// </summary>
/// <typeparam name="TEntry">The type of the entries to be stores in the cache manager.</typeparam>
/// <typeparam name="TRange">The type that <typeparamref name="TEntry" /> uses
/// to represent the range cached by an entry.</typeparam>
/// <remarks>Based on nnSdk 13.4.0 (FS 13.1.0)</remarks>
[DefaultMember("Item")]
public class BlockCacheManager<TEntry, TRange> : global::System.IDisposable where TEntry : struct, IBlockCacheManagerEntry<TRange> where TRange : struct, IBlockCacheManagerRange
{
	private IBufferManager _allocator;

	private TEntry[] _cacheEntries;

	private int _cacheEntriesCount;

	public ref readonly TEntry this[int index] => ref _cacheEntries[index];

	public void Dispose()
	{
	}

	public Result Initialize(IBufferManager allocator, int maxCacheEntries)
	{
		if (maxCacheEntries > 0)
		{
			_cacheEntries = new TEntry[maxCacheEntries];
		}
		_allocator = allocator;
		_cacheEntriesCount = maxCacheEntries;
		return Result.Success;
	}

	public void FinalizeObject()
	{
		_allocator = null;
		_cacheEntries = null;
		_cacheEntriesCount = 0;
	}

	public bool IsInitialized()
	{
		return _allocator != null;
	}

	public IBufferManager GetAllocator()
	{
		return _allocator;
	}

	public int GetCount()
	{
		return _cacheEntriesCount;
	}

	public void GetEmptyCacheIndex(out int emptyIndex, out int leastRecentlyUsedIndex)
	{
		int num = -1;
		int num2 = -1;
		for (int i = 0; i < GetCount(); i++)
		{
			if (!_cacheEntries[i].IsValid)
			{
				if (num < 0)
				{
					num = i;
				}
				continue;
			}
			if (_cacheEntries[i].Age != 32767)
			{
				_cacheEntries[i].Age++;
			}
			if (num2 < 0 || _cacheEntries[num2].Age < _cacheEntries[i].Age)
			{
				num2 = i;
			}
		}
		emptyIndex = num;
		leastRecentlyUsedIndex = num2;
	}

	public void InvalidateCacheEntry(int index)
	{
		ref TEntry reference = ref _cacheEntries[index];
		if (reference.IsWriteBack)
		{
			_allocator.DeallocateBuffer(reference.Buffer);
			reference.Buffer = default(Buffer);
		}
		else
		{
			Buffer buffer = _allocator.AcquireCache(reference.Handle);
			if (!buffer.IsNull)
			{
				_allocator.DeallocateBuffer(buffer);
			}
		}
		reference.IsValid = false;
		reference.Invalidate();
	}

	public void Invalidate()
	{
		int cacheEntriesCount = _cacheEntriesCount;
		for (int i = 0; i < cacheEntriesCount; i++)
		{
			if (_cacheEntries[i].IsValid)
			{
				InvalidateCacheEntry(i);
			}
		}
	}

	public void ReleaseCacheEntry(int index, Buffer buffer)
	{
		ReleaseCacheEntry(ref _cacheEntries[index], buffer);
	}

	public void ReleaseCacheEntry(ref TEntry entry, Buffer buffer)
	{
		_allocator.DeallocateBuffer(buffer);
		entry.IsValid = false;
		entry.IsCached = false;
	}

	public void RegisterCacheEntry(int index, Buffer buffer, IBufferManager.BufferAttribute attribute)
	{
		ref TEntry reference = ref _cacheEntries[index];
		if (reference.IsWriteBack)
		{
			reference.Handle = 0uL;
			reference.Buffer = buffer;
		}
		else
		{
			reference.Handle = _allocator.RegisterCache(buffer, attribute);
			reference.Buffer = default(Buffer);
		}
	}

	public void AcquireCacheEntry(out TEntry outEntry, out Buffer outBuffer, int index)
	{
		ref TEntry reference = ref _cacheEntries[index];
		if (reference.IsWriteBack)
		{
			outBuffer = reference.Buffer;
		}
		else
		{
			outBuffer = _allocator.AcquireCache(reference.Handle);
		}
		outEntry = reference;
		reference.IsValid = false;
		reference.Handle = 0uL;
		reference.Buffer = default(Buffer);
		reference.Age = 0;
		outEntry.IsValid = true;
		outEntry.Handle = 0uL;
		outEntry.Buffer = default(Buffer);
		outEntry.Age = 0;
	}

	private bool ExistsRedundantCacheEntry(in TEntry entry)
	{
		for (int i = 0; i < GetCount(); i++)
		{
			ref TEntry reference = ref _cacheEntries[i];
			if (!reference.IsAllocated())
			{
				continue;
			}
			long offset = reference.Range.Offset;
			TEntry val = entry;
			if (offset < val.Range.GetEndOffset())
			{
				val = entry;
				if (val.Range.Offset < reference.Range.GetEndOffset())
				{
					return true;
				}
			}
		}
		return false;
	}

	public bool SetCacheEntry(int index, in TEntry entry, Buffer buffer)
	{
		return SetCacheEntry(index, in entry, buffer, default(IBufferManager.BufferAttribute));
	}

	public bool SetCacheEntry(int index, in TEntry entry, Buffer buffer, IBufferManager.BufferAttribute attribute)
	{
		_cacheEntries[index] = entry;
		if (ExistsRedundantCacheEntry(in entry))
		{
			ReleaseCacheEntry(index, buffer);
			return false;
		}
		RegisterCacheEntry(index, buffer, attribute);
		return true;
	}

	public void SetFlushing(int index, bool isFlushing)
	{
		_cacheEntries[index].IsFlushing = isFlushing;
	}

	public void SetWriteBack(int index, bool isWriteBack)
	{
		_cacheEntries[index].IsWriteBack = isWriteBack;
	}
}
