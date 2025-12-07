using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.FsSystem.Buffers;
using LibHac.Mem;
using LibHac.Os;
using LibHac.Util;

namespace LibHac.FsSystem;

/// <summary>
/// An <see cref="T:LibHac.Fs.IStorage" /> that provides buffered access to a base <see cref="T:LibHac.Fs.IStorage" />.
/// </summary>
/// <remarks>Based on nnSdk 13.4.0 (FS 13.1.0)</remarks>
public class BufferedStorage : IStorage
{
	/// <summary>
	/// Caches a single block of data for a <see cref="T:LibHac.FsSystem.BufferedStorage" />
	/// </summary>
	private struct Cache : global::System.IDisposable
	{
		[Obsolete("Types with embedded references are not supported in this version of your compiler.", true)]
		[CompilerFeatureRequired("RefStructs")]
		private ref struct FetchParameter
		{
			public long Offset;

			public global::System.Span<byte> Buffer;
		}

		private BufferedStorage _bufferedStorage;

		private Buffer _memoryRange;

		private ulong _cacheHandle;

		private long _offset;

		private bool _isValid;

		private bool _isDirty;

		private int _referenceCount;

		private int _index;

		private int _nextIndex;

		private int _prevIndex;

		private ref Cache Next => ref _bufferedStorage._caches[_nextIndex];

		private ref Cache Prev => ref _bufferedStorage._caches[_prevIndex];

		public Cache(int index)
		{
			_bufferedStorage = null;
			_memoryRange = Buffer.Empty;
			_cacheHandle = 0uL;
			_offset = 9223372036854775807L;
			_isValid = false;
			_isDirty = false;
			_referenceCount = 1;
			_index = index;
			_nextIndex = -1;
			_prevIndex = -1;
		}

		public void Dispose()
		{
			FinalizeObject();
		}

		public void Initialize(BufferedStorage bufferedStorage)
		{
			_bufferedStorage = bufferedStorage;
			Link();
		}

		public void FinalizeObject()
		{
			if (IsValid())
			{
				IBufferManager bufferManager = _bufferedStorage._bufferManager;
				if (!_isDirty)
				{
					_memoryRange = bufferManager.AcquireCache(_cacheHandle);
				}
				if (!_memoryRange.IsNull)
				{
					bufferManager.DeallocateBuffer(_memoryRange);
					_memoryRange = Buffer.Empty;
				}
			}
			_bufferedStorage = null;
			_offset = 9223372036854775807L;
			_isValid = false;
			_isDirty = false;
			_nextIndex = -1;
			_prevIndex = -1;
		}

		/// <summary>
		/// Decrements the ref-count and adds the <see cref="T:LibHac.FsSystem.BufferedStorage.Cache" /> to its <see cref="T:LibHac.FsSystem.BufferedStorage" />'s
		/// fetch list if the <see cref="T:LibHac.FsSystem.BufferedStorage.Cache" /> has no more references, and registering the buffer with
		/// the <see cref="T:LibHac.Fs.IBufferManager" /> if not dirty.
		/// </summary>
		public void Link()
		{
			_referenceCount--;
			if (_referenceCount != 0)
			{
				return;
			}
			if (_bufferedStorage._nextFetchCacheIndex == -1)
			{
				_bufferedStorage._nextFetchCacheIndex = _index;
				_nextIndex = _index;
				_prevIndex = _index;
			}
			else
			{
				ref Cache reference = ref _bufferedStorage.NextFetchCache;
				do
				{
					if (reference.IsValid() && Hits(reference._offset, _bufferedStorage._blockSize))
					{
						_isValid = false;
						break;
					}
					reference = ref reference.Next;
				}
				while (reference._index != _bufferedStorage._nextFetchCacheIndex);
				_nextIndex = _bufferedStorage._nextFetchCacheIndex;
				_prevIndex = _bufferedStorage.NextFetchCache._prevIndex;
				Next._prevIndex = _index;
				Prev._nextIndex = _index;
				if (!IsValid())
				{
					_bufferedStorage._nextFetchCacheIndex = _index;
				}
			}
			if (!IsValid())
			{
				_offset = 9223372036854775807L;
				_isDirty = false;
			}
			if (!_memoryRange.IsNull && !IsDirty())
			{
				if (IsValid())
				{
					_cacheHandle = _bufferedStorage._bufferManager.RegisterCache(_memoryRange, default(IBufferManager.BufferAttribute));
				}
				else
				{
					_bufferedStorage._bufferManager.DeallocateBuffer(_memoryRange);
				}
				_memoryRange = default(Buffer);
			}
		}

		/// <summary>
		/// Increments the ref-count and removes the <see cref="T:LibHac.FsSystem.BufferedStorage.Cache" /> from its
		/// <see cref="T:LibHac.FsSystem.BufferedStorage" />'s fetch list if needed.
		/// </summary>
		public void Unlink()
		{
			_referenceCount++;
			if (_referenceCount != 1)
			{
				return;
			}
			if (_bufferedStorage._nextFetchCacheIndex == _index)
			{
				if (_nextIndex != _index)
				{
					_bufferedStorage._nextFetchCacheIndex = _nextIndex;
				}
				else
				{
					_bufferedStorage._nextFetchCacheIndex = -1;
				}
			}
			_bufferedStorage._nextAcquireCacheIndex = _index;
			Next._prevIndex = _prevIndex;
			Prev._nextIndex = _nextIndex;
			_nextIndex = -1;
			_prevIndex = -1;
		}

		/// <summary>
		/// Reads the data from the base <see cref="T:LibHac.Fs.IStorage" /> contained in this <see cref="T:LibHac.FsSystem.BufferedStorage.Cache" />'s buffer.
		/// The <see cref="T:LibHac.FsSystem.BufferedStorage.Cache" /> must contain valid data before calling, and the <paramref name="offset" />
		/// must be inside the block of data held by this <see cref="T:LibHac.FsSystem.BufferedStorage.Cache" />.
		/// </summary>
		/// <param name="offset">The offset in the base <see cref="T:LibHac.Fs.IStorage" /> to be read from.</param>
		/// <param name="buffer">The buffer in which to place the read data.</param>
		public readonly void Read(long offset, global::System.Span<byte> buffer)
		{
			long num = offset - _offset;
			_ = _bufferedStorage._blockSize;
			_ = buffer.Length;
			_memoryRange.Span.Slice((int)num, buffer.Length).CopyTo(buffer);
		}

		/// <summary>
		/// Buffers data to be written to the base <see cref="T:LibHac.Fs.IStorage" /> when this <see cref="T:LibHac.FsSystem.BufferedStorage.Cache" /> is flushed.
		/// The <see cref="T:LibHac.FsSystem.BufferedStorage.Cache" /> must contain valid data before calling, and the <paramref name="offset" />
		/// must be inside the block of data held by this <see cref="T:LibHac.FsSystem.BufferedStorage.Cache" />.
		/// </summary>
		/// <param name="offset">The offset in the base <see cref="T:LibHac.Fs.IStorage" /> to be written to.</param>
		/// <param name="buffer">The buffer containing the data to be written.</param>
		public void Write(long offset, global::System.ReadOnlySpan<byte> buffer)
		{
			long num = offset - _offset;
			_ = _bufferedStorage._blockSize;
			_ = buffer.Length;
			global::System.Span<byte> span = _memoryRange.Span.Slice((int)num, buffer.Length);
			buffer.CopyTo(span);
			_isDirty = true;
		}

		/// <summary>
		/// If this <see cref="T:LibHac.FsSystem.BufferedStorage.Cache" /> is dirty, flushes its data to the base <see cref="T:LibHac.Fs.IStorage" />.
		/// The <see cref="T:LibHac.FsSystem.BufferedStorage.Cache" /> must contain valid data before calling.
		/// </summary>
		/// <returns>The <see cref="T:LibHac.Result" /> of the operation.</returns>
		public Result Flush()
		{
			if (_isDirty)
			{
				long baseStorageSize = _bufferedStorage._baseStorageSize;
				Math.Min(_bufferedStorage._blockSize, baseStorageSize - _offset);
				Result result = _bufferedStorage._baseStorage.Write(source: global::System.Span<byte>.op_Implicit(_memoryRange.Span), offset: _offset);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				_isDirty = false;
				BufferManagerUtility.EnableBlockingBufferManagerAllocation();
			}
			return Result.Success;
		}

		/// <summary>
		/// Prepares this <see cref="T:LibHac.FsSystem.BufferedStorage.Cache" /> to fetch a new block from the base <see cref="T:LibHac.Fs.IStorage" />.
		/// If the caller has the only reference to this Cache,
		/// the Cache's buffer will be flushed and the Cache invalidated. While the Cache is
		/// prepared to fetch, <see cref="T:LibHac.FsSystem.BufferedStorage.SharedCache" /> will skip it when iterating all the Caches.
		/// </summary>
		/// <returns>The <see cref="T:LibHac.Result" /> of any attempted flush, and <see langword="true" /> if the
		/// <see cref="T:LibHac.FsSystem.BufferedStorage.Cache" /> is prepared to fetch; <see langword="false" /> if not.</returns>
		public ValueTuple<Result, bool> PrepareFetch()
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			//IL_000b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0046: Unknown result type (might be due to invalid IL or missing references)
			ValueTuple<Result, bool> result = new ValueTuple<Result, bool>(Result.Success, false);
			if (_referenceCount == 1)
			{
				result.Item1 = Flush();
				if (result.Item1.IsSuccess())
				{
					_isValid = false;
					_referenceCount = 0;
					result.Item2 = true;
				}
			}
			return result;
		}

		/// <summary>
		/// Marks the <see cref="T:LibHac.FsSystem.BufferedStorage.Cache" /> as unprepared to cache a new block,
		/// allowing <see cref="T:LibHac.FsSystem.BufferedStorage.SharedCache" /> to acquire it while iterating.
		/// </summary>
		public void UnprepareFetch()
		{
			_isValid = true;
			_referenceCount = 1;
		}

		/// <summary>
		/// Reads the storage block containing the specified offset into this <see cref="T:LibHac.FsSystem.BufferedStorage.Cache" />'s buffer.
		/// </summary>
		/// <param name="offset">An offset in the block to fetch.</param>
		/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.<br />
		/// <see cref="P:LibHac.Fs.ResultFs.BufferAllocationFailed" />: A buffer could not be allocated.</returns>
		public Result Fetch(long offset)
		{
			Result result;
			if (_memoryRange.IsNull)
			{
				result = AllocateFetchBuffer();
				if (result.IsFailure())
				{
					return result.Miss();
				}
			}
			CalcFetchParameter(out var fetchParam, offset);
			result = _bufferedStorage._baseStorage.Read(fetchParam.Offset, fetchParam.Buffer);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			_offset = fetchParam.Offset;
			return Result.Success;
		}

		/// <summary>
		/// Fills this <see cref="T:LibHac.FsSystem.BufferedStorage.Cache" />'s buffer from an input buffer containing a block of data
		/// read from the base <see cref="T:LibHac.Fs.IStorage" />.
		/// </summary>
		/// <param name="offset">The start offset of the block in the base <see cref="T:LibHac.Fs.IStorage" />
		/// that the data was read from.</param>
		/// <param name="buffer">A buffer containing the data read from the base <see cref="T:LibHac.Fs.IStorage" />.</param>
		/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.<br />
		/// <see cref="P:LibHac.Fs.ResultFs.BufferAllocationFailed" />: A buffer could not be allocated.</returns>
		public Result FetchFromBuffer(long offset, global::System.ReadOnlySpan<byte> buffer)
		{
			if (_memoryRange.IsNull)
			{
				Result result = AllocateFetchBuffer();
				if (result.IsFailure())
				{
					return result.Miss();
				}
			}
			CalcFetchParameter(out var fetchParam, offset);
			buffer.Slice(0, fetchParam.Buffer.Length).CopyTo(fetchParam.Buffer);
			_offset = fetchParam.Offset;
			return Result.Success;
		}

		/// <summary>
		/// Tries to retrieve the cache's memory buffer from the <see cref="T:LibHac.Fs.IBufferManager" />.
		/// </summary>
		/// <returns><see langword="true" /> if the memory buffer was available.
		/// <see langword="false" /> if the buffer has been evicted from the <see cref="T:LibHac.Fs.IBufferManager" /> cache.</returns>
		public bool TryAcquireCache()
		{
			if (!_memoryRange.IsNull)
			{
				return true;
			}
			_memoryRange = _bufferedStorage._bufferManager.AcquireCache(_cacheHandle);
			_isValid = !_memoryRange.IsNull;
			return _isValid;
		}

		/// <summary>
		/// Invalidates the data in this <see cref="T:LibHac.FsSystem.BufferedStorage.Cache" />.
		/// </summary>
		public void Invalidate()
		{
			_isValid = false;
		}

		/// <summary>
		/// Does this <see cref="T:LibHac.FsSystem.BufferedStorage.Cache" /> have a valid buffer or are there any references to this Cache?
		/// </summary>
		/// <returns><see langword="true" /> if this <see cref="T:LibHac.FsSystem.BufferedStorage.Cache" /> has a valid buffer
		/// or if anybody currently has a reference to this Cache. Otherwise, <see langword="false" />.</returns>
		public readonly bool IsValid()
		{
			if (!_isValid)
			{
				return _referenceCount > 0;
			}
			return true;
		}

		/// <summary>
		/// Does this <see cref="T:LibHac.FsSystem.BufferedStorage.Cache" /> have modified data that needs
		/// to be flushed to the base <see cref="T:LibHac.Fs.IStorage" />?
		/// </summary>
		/// <returns><see langword="true" /> if this <see cref="T:LibHac.FsSystem.BufferedStorage.Cache" /> has unflushed data.
		/// Otherwise, <see langword="false" />.</returns>
		public readonly bool IsDirty()
		{
			return _isDirty;
		}

		/// <summary>
		/// Checks if the <see cref="T:LibHac.FsSystem.BufferedStorage.Cache" /> covers any of the specified range.
		/// </summary>
		/// <param name="offset">The start offset of the range to check.</param>
		/// <param name="size">The size of the range to check.</param>
		/// <returns><see langword="true" /> if this <see cref="T:LibHac.FsSystem.BufferedStorage.Cache" />'s range covers any of the input range.
		/// Otherwise, <see langword="false" />.</returns>
		public readonly bool Hits(long offset, long size)
		{
			long blockSize = _bufferedStorage._blockSize;
			if (offset < _offset + blockSize)
			{
				return _offset < offset + size;
			}
			return false;
		}

		/// <summary>
		/// Allocates a buffer for this <see cref="T:LibHac.FsSystem.BufferedStorage.Cache" />.
		/// Should only be called when there is not already an allocated buffer.
		/// </summary>
		/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.<br />
		/// <see cref="P:LibHac.Fs.ResultFs.BufferAllocationFailed" />: A buffer could not be allocated.</returns>
		private Result AllocateFetchBuffer()
		{
			IBufferManager bufferManager = _bufferedStorage._bufferManager;
			Result result = BufferManagerUtility.AllocateBufferUsingBufferManagerContext(out _memoryRange, bufferManager, (int)_bufferedStorage._blockSize, default(IBufferManager.BufferAttribute), delegate(in Buffer buffer)
			{
				return !buffer.IsNull;
			}, "AllocateFetchBuffer");
			if (result.IsFailure())
			{
				_memoryRange = Buffer.Empty;
				return result.Log();
			}
			return Result.Success;
		}

		/// <summary>
		/// Calculates the parameters used to fetch the block containing the
		/// specified offset in the base <see cref="T:LibHac.Fs.IStorage" />.
		/// </summary>
		/// <param name="fetchParam">When this function returns, contains
		/// the parameters that can be used to fetch the block.</param>
		/// <param name="offset">The offset to be fetched.</param>
		private readonly void CalcFetchParameter(out FetchParameter fetchParam, long offset)
		{
			long blockSize = _bufferedStorage._blockSize;
			long num = Alignment.AlignDown<long>(offset, (long)(uint)_bufferedStorage._blockSize);
			long num2 = _bufferedStorage._baseStorageSize - num;
			long num3 = Math.Min(blockSize, num2);
			global::System.Span<byte> buffer = _memoryRange.Span.Slice(0, (int)num3);
			fetchParam = new FetchParameter
			{
				Offset = num,
				Buffer = buffer
			};
		}
	}

	/// <summary>
	/// Allows iteration over the <see cref="P:LibHac.FsSystem.BufferedStorage.SharedCache.Cache" /> in a <see cref="T:LibHac.FsSystem.BufferedStorage" />.
	/// Several options exist for which Caches to iterate.
	/// </summary>
	[Obsolete("Types with embedded references are not supported in this version of your compiler.", true)]
	[CompilerFeatureRequired("RefStructs")]
	private ref struct SharedCache
	{
		[field: CompilerGenerated]
		public Ref<Cache> Cache
		{
			[CompilerGenerated]
			get;
			[CompilerGenerated]
			private set;
		}

		[field: CompilerGenerated]
		private Ref<Cache> StartCache
		{
			[CompilerGenerated]
			get;
		}

		[field: CompilerGenerated]
		public BufferedStorage BufferedStorage
		{
			[CompilerGenerated]
			get;
		}

		public SharedCache(BufferedStorage bufferedStorage)
		{
			Cache = default(Ref<Cache>);
			StartCache = new Ref<Cache>(ref bufferedStorage.NextAcquireCache);
			BufferedStorage = bufferedStorage;
		}

		public void Dispose()
		{
			ScopedLock<SdkMutexType> scopedLock = new ScopedLock<SdkMutexType>(ref BufferedStorage._mutex);
			try
			{
				Release();
			}
			finally
			{
				scopedLock.Dispose();
			}
		}

		/// <summary>
		/// Moves to the next <see cref="T:LibHac.FsSystem.BufferedStorage.Cache" /> that contains data from the specified range.
		/// </summary>
		/// <param name="offset">The start offset of the range.</param>
		/// <param name="size">The size of the range.</param>
		/// <returns><see langword="true" /> if a <see cref="T:LibHac.FsSystem.BufferedStorage.Cache" /> from the
		/// specified range was found. <see langword="false" /> if no matching Caches exist,
		/// or if all matching Caches have already been iterated.</returns>
		public bool AcquireNextOverlappedCache(long offset, long size)
		{
			Ref<Cache> @ref = Cache;
			bool flag = @ref.IsNull;
			ref Cache reference;
			if (!flag)
			{
				@ref = Cache;
				reference = ref global::System.Runtime.CompilerServices.Unsafe.Add<Cache>(ref @ref.Value, 1);
			}
			else
			{
				@ref = StartCache;
				reference = ref @ref.Value;
			}
			ref Cache reference2 = ref reference;
			ScopedLock<SdkMutexType> scopedLock = new ScopedLock<SdkMutexType>(ref BufferedStorage._mutex);
			try
			{
				Release();
				ref Cache reference3 = ref reference2;
				while (true)
				{
					if (!global::System.Runtime.CompilerServices.Unsafe.IsAddressLessThan<Cache>(ref reference3, ref global::System.Runtime.CompilerServices.Unsafe.Add<Cache>(ref MemoryMarshal.GetArrayDataReference<Cache>(BufferedStorage._caches), BufferedStorage._cacheCount)))
					{
						reference3 = ref MemoryMarshal.GetArrayDataReference<Cache>(BufferedStorage._caches);
					}
					if (!flag)
					{
						ref Cache reference4 = ref reference3;
						@ref = StartCache;
						if (global::System.Runtime.CompilerServices.Unsafe.AreSame<Cache>(ref reference4, ref @ref.Value))
						{
							break;
						}
					}
					if (reference3.IsValid() && reference3.Hits(offset, size) && reference3.TryAcquireCache())
					{
						reference3.Unlink();
						Cache = new Ref<Cache>(ref reference3);
						return true;
					}
					flag = false;
					reference3 = ref global::System.Runtime.CompilerServices.Unsafe.Add<Cache>(ref reference3, 1);
				}
				@ref = (Cache = default(Ref<Cache>));
				return false;
			}
			finally
			{
				scopedLock.Dispose();
			}
		}

		/// <summary>
		/// Moves to the next dirty <see cref="T:LibHac.FsSystem.BufferedStorage.Cache" />.
		/// </summary>
		/// <returns><see langword="true" /> if a dirty <see cref="T:LibHac.FsSystem.BufferedStorage.Cache" /> was found.
		/// <see langword="false" /> if no dirty Caches exist,
		/// or if all dirty Caches have already been iterated.</returns>
		public bool AcquireNextDirtyCache()
		{
			Ref<Cache> @ref = Cache;
			ref Cache reference;
			if (!@ref.IsNull)
			{
				@ref = Cache;
				reference = ref global::System.Runtime.CompilerServices.Unsafe.Add<Cache>(ref @ref.Value, 1);
			}
			else
			{
				reference = ref MemoryMarshal.GetArrayDataReference<Cache>(BufferedStorage._caches);
			}
			ref Cache reference2 = ref reference;
			ref Cache reference3 = ref global::System.Runtime.CompilerServices.Unsafe.Add<Cache>(ref MemoryMarshal.GetArrayDataReference<Cache>(BufferedStorage._caches), BufferedStorage._cacheCount);
			ScopedLock<SdkMutexType> scopedLock = new ScopedLock<SdkMutexType>(ref BufferedStorage._mutex);
			try
			{
				Release();
				ref Cache reference4 = ref reference2;
				while (global::System.Runtime.CompilerServices.Unsafe.IsAddressLessThan<Cache>(ref reference4, ref reference3))
				{
					if (reference4.IsValid() && reference4.IsDirty() && reference4.TryAcquireCache())
					{
						reference4.Unlink();
						Cache = new Ref<Cache>(ref reference4);
						return true;
					}
					reference4 = ref global::System.Runtime.CompilerServices.Unsafe.Add<Cache>(ref reference4, 1);
				}
				@ref = (Cache = default(Ref<Cache>));
				return false;
			}
			finally
			{
				scopedLock.Dispose();
			}
		}

		/// <summary>
		/// Moves to the next valid <see cref="T:LibHac.FsSystem.BufferedStorage.Cache" />.
		/// </summary>
		/// <returns><see langword="true" /> if a valid <see cref="T:LibHac.FsSystem.BufferedStorage.Cache" /> was found.
		/// <see langword="false" /> if no valid Caches exist,
		/// or if all valid Caches have already been iterated.</returns>
		public bool AcquireNextValidCache()
		{
			Ref<Cache> @ref = Cache;
			ref Cache reference;
			if (!@ref.IsNull)
			{
				@ref = Cache;
				reference = ref global::System.Runtime.CompilerServices.Unsafe.Add<Cache>(ref @ref.Value, 1);
			}
			else
			{
				reference = ref MemoryMarshal.GetArrayDataReference<Cache>(BufferedStorage._caches);
			}
			ref Cache reference2 = ref reference;
			ref Cache reference3 = ref global::System.Runtime.CompilerServices.Unsafe.Add<Cache>(ref MemoryMarshal.GetArrayDataReference<Cache>(BufferedStorage._caches), BufferedStorage._cacheCount);
			ScopedLock<SdkMutexType> scopedLock = new ScopedLock<SdkMutexType>(ref BufferedStorage._mutex);
			try
			{
				Release();
				ref Cache reference4 = ref reference2;
				while (global::System.Runtime.CompilerServices.Unsafe.IsAddressLessThan<Cache>(ref reference4, ref reference3))
				{
					if (reference4.IsValid() && reference4.TryAcquireCache())
					{
						reference4.Unlink();
						Cache = new Ref<Cache>(ref reference4);
						return true;
					}
					reference4 = ref global::System.Runtime.CompilerServices.Unsafe.Add<Cache>(ref reference4, 1);
				}
				@ref = (Cache = default(Ref<Cache>));
				return false;
			}
			finally
			{
				scopedLock.Dispose();
			}
		}

		/// <summary>
		/// Moves to a <see cref="T:LibHac.FsSystem.BufferedStorage.Cache" /> that can be used for
		/// fetching a new block from the base <see cref="T:LibHac.Fs.IStorage" />.
		/// </summary>
		/// <returns><see langword="true" /> if a <see cref="T:LibHac.FsSystem.BufferedStorage.Cache" /> was acquired.
		/// Otherwise, <see langword="false" />.</returns>
		public bool AcquireFetchableCache()
		{
			ScopedLock<SdkMutexType> scopedLock = new ScopedLock<SdkMutexType>(ref BufferedStorage._mutex);
			try
			{
				Release();
				Cache = new Ref<Cache>(ref BufferedStorage.NextFetchCache);
				if (!Cache.IsNull)
				{
					if (Cache.Value.IsValid())
					{
						Cache.Value.TryAcquireCache();
					}
					Cache.Value.Unlink();
				}
				return !Cache.IsNull;
			}
			finally
			{
				scopedLock.Dispose();
			}
		}

		/// <summary>
		/// Reads from the current <see cref="T:LibHac.FsSystem.BufferedStorage.Cache" />'s buffer.
		/// The provided <paramref name="offset" /> must be inside the block of
		/// data held by the <see cref="T:LibHac.FsSystem.BufferedStorage.Cache" />.
		/// </summary>
		/// <param name="offset">The offset in the base <see cref="T:LibHac.Fs.IStorage" /> to be read from.</param>
		/// <param name="buffer">The buffer in which to place the read data.</param>
		public void Read(long offset, global::System.Span<byte> buffer)
		{
			Cache.Value.Read(offset, buffer);
		}

		/// <summary>
		/// Buffers data to be written to the base <see cref="T:LibHac.Fs.IStorage" /> when the current
		/// <see cref="T:LibHac.FsSystem.BufferedStorage.Cache" /> is flushed. The provided <paramref name="offset" />
		/// must be contained by the block of data held by the <see cref="T:LibHac.FsSystem.BufferedStorage.Cache" />.
		/// </summary>
		/// <param name="offset">The offset in the base <see cref="T:LibHac.Fs.IStorage" /> to be written to.</param>
		/// <param name="buffer">The buffer containing the data to be written.</param>
		public void Write(long offset, global::System.ReadOnlySpan<byte> buffer)
		{
			Cache.Value.Write(offset, buffer);
		}

		/// <summary>
		/// If the current <see cref="T:LibHac.FsSystem.BufferedStorage.Cache" /> is dirty,
		/// flushes its data to the base <see cref="T:LibHac.Fs.IStorage" />.
		/// </summary>
		/// <returns>The <see cref="T:LibHac.Result" /> of the operation.</returns>
		public Result Flush()
		{
			return Cache.Value.Flush();
		}

		/// <summary>
		/// Invalidates the data in the current <see cref="T:LibHac.FsSystem.BufferedStorage.Cache" />.
		/// Any dirty data will be discarded.
		/// </summary>
		public void Invalidate()
		{
			Cache.Value.Invalidate();
		}

		/// <summary>
		/// Checks if the current <see cref="T:LibHac.FsSystem.BufferedStorage.Cache" /> covers any of the specified range.
		/// </summary>
		/// <param name="offset">The start offset of the range to check.</param>
		/// <param name="size">The size of the range to check.</param>
		/// <returns><see langword="true" /> if the current <see cref="T:LibHac.FsSystem.BufferedStorage.Cache" />'s range
		/// covers any of the input range. Otherwise, <see langword="false" />.</returns>
		public bool Hits(long offset, long size)
		{
			return Cache.Value.Hits(offset, size);
		}

		/// <summary>
		/// Releases the current <see cref="T:LibHac.FsSystem.BufferedStorage.Cache" /> to return to the fetch list.
		/// </summary>
		private void Release()
		{
			if (!Cache.IsNull)
			{
				Cache.Value.Link();
				Cache = default(Ref<Cache>);
			}
		}
	}

	/// <summary>
	/// Provides exclusive access to a <see cref="T:LibHac.FsSystem.BufferedStorage.Cache" />
	/// entry in a <see cref="T:LibHac.FsSystem.BufferedStorage" />.
	/// </summary>
	[Obsolete("Types with embedded references are not supported in this version of your compiler.", true)]
	[CompilerFeatureRequired("RefStructs")]
	private ref struct UniqueCache
	{
		private Ref<Cache> _cache;

		private BufferedStorage _bufferedStorage;

		public UniqueCache(BufferedStorage bufferedStorage)
		{
			_cache = default(Ref<Cache>);
			_bufferedStorage = bufferedStorage;
		}

		/// <summary>
		/// Disposes the <see cref="T:LibHac.FsSystem.BufferedStorage.UniqueCache" />, releasing any held <see cref="T:LibHac.FsSystem.BufferedStorage.Cache" />.
		/// </summary>
		public void Dispose()
		{
			if (!_cache.IsNull)
			{
				ScopedLock<SdkMutexType> scopedLock = new ScopedLock<SdkMutexType>(ref _bufferedStorage._mutex);
				try
				{
					_cache.Value.UnprepareFetch();
				}
				finally
				{
					scopedLock.Dispose();
				}
			}
		}

		/// <summary>
		/// Attempts to gain exclusive access to the <see cref="T:LibHac.FsSystem.BufferedStorage.Cache" /> held by
		/// <paramref name="sharedCache" /> and prepare it to read a new block from the base <see cref="T:LibHac.Fs.IStorage" />.
		/// </summary>
		/// <param name="sharedCache">The <see cref="T:LibHac.FsSystem.BufferedStorage.SharedCache" /> to gain exclusive access to.</param>
		/// <returns>The <see cref="T:LibHac.Result" /> of the operation, and <see langword="true" /> if exclusive
		/// access to the <see cref="F:LibHac.FsSystem.BufferedStorage.UniqueCache._cache" /> was gained; <see langword="false" /> if not.</returns>
		public ValueTuple<Result, bool> Upgrade([In][RequiresLocation] ref SharedCache sharedCache)
		{
			//IL_001f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0024: Unknown result type (might be due to invalid IL or missing references)
			//IL_0033: Unknown result type (might be due to invalid IL or missing references)
			//IL_0047: Unknown result type (might be due to invalid IL or missing references)
			//IL_0048: Unknown result type (might be due to invalid IL or missing references)
			//IL_0053: Unknown result type (might be due to invalid IL or missing references)
			ScopedLock<SdkMutexType> scopedLock = new ScopedLock<SdkMutexType>(ref _bufferedStorage._mutex);
			try
			{
				ValueTuple<Result, bool> result = sharedCache.Cache.Value.PrepareFetch();
				if (result.Item1.IsSuccess() && result.Item2)
				{
					_cache = sharedCache.Cache;
				}
				return result;
			}
			finally
			{
				scopedLock.Dispose();
			}
		}

		/// <summary>
		/// Reads the storage block containing the specified offset into the
		/// <see cref="T:LibHac.FsSystem.BufferedStorage.Cache" />'s buffer, and sets the Cache to that offset.
		/// </summary>
		/// <param name="offset">An offset in the block to fetch.</param>
		/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.<br />
		/// <see cref="P:LibHac.Fs.ResultFs.BufferAllocationFailed" />: A buffer could not be allocated.</returns>
		public Result Fetch(long offset)
		{
			return _cache.Value.Fetch(offset);
		}

		/// <summary>
		/// Fills the <see cref="T:LibHac.FsSystem.BufferedStorage.Cache" />'s buffer from an input buffer containing a block of data
		/// read from the base <see cref="T:LibHac.Fs.IStorage" />, and sets the Cache to that offset.
		/// </summary>
		/// <param name="offset">The start offset of the block in the base <see cref="T:LibHac.Fs.IStorage" />
		/// that the data was read from.</param>
		/// <param name="buffer">A buffer containing the data read from the base <see cref="T:LibHac.Fs.IStorage" />.</param>
		/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.<br />
		/// <see cref="P:LibHac.Fs.ResultFs.BufferAllocationFailed" />: A buffer could not be allocated.</returns>
		public Result FetchFromBuffer(long offset, global::System.ReadOnlySpan<byte> buffer)
		{
			return _cache.Value.FetchFromBuffer(offset, buffer).Miss();
		}
	}

	private const long InvalidOffset = 9223372036854775807L;

	private const int InvalidIndex = -1;

	private ValueSubStorage _baseStorage;

	private IBufferManager _bufferManager;

	private long _blockSize;

	private long _baseStorageSize;

	private Cache[] _caches;

	private int _cacheCount;

	private int _nextAcquireCacheIndex;

	private int _nextFetchCacheIndex;

	private SdkMutexType _mutex;

	private bool _bulkReadEnabled;

	/// <summary>
	/// The <see cref="T:LibHac.FsSystem.BufferedStorage.Cache" /> at which new <see cref="T:LibHac.FsSystem.BufferedStorage.SharedCache" />s will begin iterating.
	/// </summary>
	private ref Cache NextAcquireCache => ref _caches[_nextAcquireCacheIndex];

	/// <summary>
	/// A list of <see cref="T:LibHac.FsSystem.BufferedStorage.Cache" />s that can be used for fetching
	/// new blocks of data from the base <see cref="T:LibHac.Fs.IStorage" />.
	/// </summary>
	private ref Cache NextFetchCache => ref _caches[_nextFetchCacheIndex];

	/// <summary>
	/// Creates an uninitialized <see cref="T:LibHac.FsSystem.BufferedStorage" />.
	/// </summary>
	public BufferedStorage()
	{
		_nextAcquireCacheIndex = -1;
		_nextFetchCacheIndex = -1;
		_mutex = new SdkMutexType();
	}

	/// <summary>
	/// Disposes the <see cref="T:LibHac.FsSystem.BufferedStorage" />, flushing any cached data.
	/// </summary>
	public override void Dispose()
	{
		FinalizeObject();
		_baseStorage.Dispose();
		base.Dispose();
	}

	/// <summary>
	/// Initializes the <see cref="T:LibHac.FsSystem.BufferedStorage" />.
	/// Calling this method again afterwards will flush the current cache and
	/// reinitialize the <see cref="T:LibHac.FsSystem.BufferedStorage" /> with the new parameters.
	/// </summary>
	/// <param name="baseStorage">The base storage to use.</param>
	/// <param name="bufferManager">The buffer manager used to allocate and cache memory.</param>
	/// <param name="blockSize">The size of each cached block. Must be a power of 2.</param>
	/// <param name="bufferCount">The maximum number of blocks that can be cached at one time.</param>
	/// <returns></returns>
	public Result Initialize([In][RequiresLocation] ref ValueSubStorage baseStorage, IBufferManager bufferManager, int blockSize, int bufferCount)
	{
		Result size = baseStorage.GetSize(out _baseStorageSize);
		if (size.IsFailure())
		{
			return size.Miss();
		}
		_baseStorage.Set(ref baseStorage);
		_bufferManager = bufferManager;
		_blockSize = blockSize;
		_cacheCount = bufferCount;
		if (_caches != null)
		{
			for (int i = 0; i < _caches.Length; i++)
			{
				_caches[i].FinalizeObject();
			}
		}
		_caches = new Cache[bufferCount];
		if (_caches == null)
		{
			return ResultFs.AllocationMemoryFailedInBufferedStorageA.Log();
		}
		for (int j = 0; j < _caches.Length; j++)
		{
			_caches[j] = new Cache(j);
		}
		for (int k = 0; k < _caches.Length; k++)
		{
			_caches[k].Initialize(this);
		}
		_nextFetchCacheIndex = 0;
		_nextAcquireCacheIndex = 0;
		return Result.Success;
	}

	/// <summary>
	/// Finalizes this <see cref="T:LibHac.FsSystem.BufferedStorage" />, flushing all buffers and leaving it in an uninitialized state.
	/// </summary>
	public void FinalizeObject()
	{
		ValueSubStorage other = new ValueSubStorage();
		try
		{
			_baseStorage.Set(ref other);
		}
		finally
		{
			((global::System.IDisposable)other).Dispose();
		}
		_baseStorageSize = 0L;
		Cache[] caches = _caches;
		foreach (Cache cache in caches)
		{
			cache.Dispose();
		}
		_caches = null;
		_cacheCount = 0;
		_nextFetchCacheIndex = -1;
	}

	/// <summary>
	/// Has this <see cref="T:LibHac.FsSystem.BufferedStorage" /> been initialized?
	/// </summary>
	/// <returns><see langword="true" /> if this <see cref="T:LibHac.FsSystem.BufferedStorage" /> is initialized.
	/// Otherwise, <see langword="false" />.</returns>
	public bool IsInitialized()
	{
		return _caches != null;
	}

	public override Result Read(long offset, global::System.Span<byte> destination)
	{
		if (destination.Length == 0)
		{
			return Result.Success;
		}
		return ReadCore(offset, destination).Miss();
	}

	public override Result Write(long offset, global::System.ReadOnlySpan<byte> source)
	{
		if (source.Length == 0)
		{
			return Result.Success;
		}
		return WriteCore(offset, source).Miss();
	}

	public override Result GetSize(out long size)
	{
		size = _baseStorageSize;
		return Result.Success;
	}

	public override Result SetSize(long size)
	{
		long baseStorageSize = _baseStorageSize;
		Result result;
		if (baseStorageSize < size)
		{
			if (!Alignment.IsAligned<long>(baseStorageSize, (ulong)(uint)_blockSize))
			{
				using SharedCache sharedCache = new SharedCache(this);
				long offset = baseStorageSize;
				long size2 = size - baseStorageSize;
				if (sharedCache.AcquireNextOverlappedCache(offset, size2))
				{
					result = sharedCache.Flush();
					if (result.IsFailure())
					{
						return result.Miss();
					}
					sharedCache.Invalidate();
				}
			}
		}
		else if (size < baseStorageSize)
		{
			using SharedCache sharedCache2 = new SharedCache(this);
			long offset2 = baseStorageSize;
			long size3 = size - baseStorageSize;
			bool flag = Alignment.IsAligned<long>(size, (ulong)(uint)_blockSize);
			while (sharedCache2.AcquireNextOverlappedCache(offset2, size3))
			{
				if (flag && sharedCache2.Hits(offset2, 1L))
				{
					result = sharedCache2.Flush();
					if (result.IsFailure())
					{
						return result.Miss();
					}
				}
				sharedCache2.Invalidate();
			}
		}
		result = _baseStorage.SetSize(size);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = _baseStorage.GetSize(out var size4);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		_baseStorageSize = size4;
		return Result.Success;
	}

	public override Result OperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
	{
		if (operationId == OperationId.InvalidateCache)
		{
			InvalidateCaches();
		}
		return _baseStorage.OperateRange(outBuffer, operationId, offset, size, inBuffer);
	}

	public override Result Flush()
	{
		using SharedCache sharedCache = new SharedCache(this);
		while (sharedCache.AcquireNextDirtyCache())
		{
			Result result = sharedCache.Flush();
			if (result.IsFailure())
			{
				return result.Miss();
			}
		}
		return _baseStorage.Flush().Miss();
	}

	/// <summary>
	/// Invalidates all cached data. Any unflushed data will be discarded.
	/// </summary>
	public void InvalidateCaches()
	{
		using SharedCache sharedCache = new SharedCache(this);
		while (sharedCache.AcquireNextValidCache())
		{
			sharedCache.Invalidate();
		}
	}

	/// <summary>
	/// Gets the <see cref="T:LibHac.Fs.IBufferManager" /> used by this <see cref="T:LibHac.FsSystem.BufferedStorage" />.
	/// </summary>
	/// <returns>The buffer manager.</returns>
	public IBufferManager GetBufferManager()
	{
		return _bufferManager;
	}

	public void EnableBulkRead()
	{
		_bulkReadEnabled = true;
	}

	/// <summary>
	/// Flushes the cache to the base <see cref="T:LibHac.Fs.IStorage" /> if less than 1/8 of the
	/// <see cref="T:LibHac.Fs.IBufferManager" />'s space can be used for allocation.
	/// </summary>
	/// <returns>The <see cref="T:LibHac.Result" /> of the operation.</returns>
	private Result PrepareAllocation()
	{
		uint num = (uint)_bufferManager.GetTotalSize() / 8u;
		if (_bufferManager.GetTotalAllocatableSize() < num)
		{
			Result result = Flush();
			if (result.IsFailure())
			{
				return result.Miss();
			}
		}
		return Result.Success;
	}

	/// <summary>
	/// Flushes all dirty caches if less than 25% of the space
	/// in the <see cref="T:LibHac.Fs.IBufferManager" /> is allocatable.
	/// </summary>
	/// <returns></returns>
	private Result ControlDirtiness()
	{
		uint num = (uint)_bufferManager.GetTotalSize() / 4u;
		if (_bufferManager.GetTotalAllocatableSize() < num)
		{
			using SharedCache sharedCache = new SharedCache(this);
			int num2 = 0;
			while (sharedCache.AcquireNextDirtyCache())
			{
				if (++num2 > 1)
				{
					Result result = sharedCache.Flush();
					if (result.IsFailure())
					{
						return result.Miss();
					}
					sharedCache.Invalidate();
				}
			}
		}
		return Result.Success;
	}

	/// <summary>
	/// Reads data from the base <see cref="T:LibHac.Fs.IStorage" /> into the destination buffer.
	/// </summary>
	/// <param name="offset">The offset in the <see cref="T:LibHac.Fs.IStorage" /> at which to begin reading.</param>
	/// <param name="destination">The buffer where the read bytes will be stored.
	/// The number of bytes read will be equal to the length of the buffer.</param>
	/// <returns>The <see cref="T:LibHac.Result" /> of the operation.</returns>
	private Result ReadCore(long offset, global::System.Span<byte> destination)
	{
		//IL_0178: Unknown result type (might be due to invalid IL or missing references)
		//IL_017d: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a0: Unknown result type (might be due to invalid IL or missing references)
		long baseStorageSize = _baseStorageSize;
		if (offset < 0 || offset > baseStorageSize)
		{
			return ResultFs.InvalidOffset.Log();
		}
		long size = Math.Min((long)destination.Length, baseStorageSize - offset);
		long offset2 = offset;
		long bufferOffset = 0L;
		if (_bulkReadEnabled)
		{
			bool isHeadCacheNeeded = ReadHeadCache(ref offset2, destination, ref size, ref bufferOffset);
			if (size == 0L)
			{
				return Result.Success;
			}
			bool isTailCacheNeeded = ReadTailCache(offset2, destination, ref size, bufferOffset);
			if (size == 0L)
			{
				return Result.Success;
			}
			if (size <= 2097152)
			{
				Result result = BulkRead(offset2, destination.Slice((int)bufferOffset, (int)size), isHeadCacheNeeded, isTailCacheNeeded);
				if (!ResultFs.AllocationPooledBufferNotEnoughSize.Includes(result))
				{
					return result.Miss();
				}
			}
		}
		while (size > 0)
		{
			int num = (int)((!Alignment.IsAligned<long>(offset2, (ulong)(uint)_blockSize)) ? Math.Min(_blockSize - (offset2 & (_blockSize - 1)), size) : ((size >= _blockSize) ? Alignment.AlignDown<long>(size, (long)(uint)_blockSize) : size));
			global::System.Span<byte> span = destination.Slice((int)bufferOffset, num);
			if (num <= _blockSize)
			{
				SharedCache sharedCache = new SharedCache(this);
				try
				{
					if (!sharedCache.AcquireNextOverlappedCache(offset2, num))
					{
						Result result2 = PrepareAllocation();
						if (result2.IsFailure())
						{
							return result2.Miss();
						}
						while (true)
						{
							if (!sharedCache.AcquireFetchableCache())
							{
								return ResultFs.OutOfResource.Log();
							}
							using UniqueCache uniqueCache = new UniqueCache(this);
							ValueTuple<Result, bool> val = uniqueCache.Upgrade(ref sharedCache);
							if (val.Item1.IsFailure())
							{
								return val.Item1.Miss();
							}
							if (val.Item2)
							{
								result2 = uniqueCache.Fetch(offset2);
								if (result2.IsFailure())
								{
									return result2.Miss();
								}
								break;
							}
						}
						result2 = ControlDirtiness();
						if (result2.IsFailure())
						{
							return result2.Miss();
						}
					}
					sharedCache.Read(offset2, span);
				}
				finally
				{
					sharedCache.Dispose();
				}
			}
			else
			{
				using (SharedCache sharedCache2 = new SharedCache(this))
				{
					while (sharedCache2.AcquireNextOverlappedCache(offset2, num))
					{
						Result result3 = sharedCache2.Flush();
						if (result3.IsFailure())
						{
							return result3.Miss();
						}
						sharedCache2.Invalidate();
					}
				}
				Result result4 = _baseStorage.Read(offset2, span);
				if (result4.IsFailure())
				{
					return result4.Miss();
				}
			}
			size -= num;
			offset2 += num;
			bufferOffset += num;
		}
		return Result.Success;
	}

	/// <summary>
	/// Reads as much data into the beginning of the buffer that can be found in the cache. Returns
	/// <see langword="true" /> if the next uncached data to read from the base <see cref="T:LibHac.Fs.IStorage" />
	/// is not aligned to the beginning of a block.
	/// </summary>
	/// <param name="offset">The storage offset at which to begin reading. When this function returns, contains
	/// the new offset at which to begin reading if any data was read by this function.</param>
	/// <param name="buffer">The buffer to read data into.</param>
	/// <param name="size">The size of the data to read. When this function returns, contains the new size
	/// if any data was read by this function.</param>
	/// <param name="bufferOffset">The offset of the buffer to begin writing data to. When this function returns,
	/// contains the new offset to write data to if any data was read by this function.</param>
	/// <returns><see langword="true" /> if the remaining data to read contains a partial block at the start.
	/// Otherwise, <see langword="false" />.</returns>
	private bool ReadHeadCache(ref long offset, global::System.Span<byte> buffer, ref long size, ref long bufferOffset)
	{
		bool result = !Alignment.IsAligned<long>(offset, (ulong)(uint)_blockSize);
		while (size > 0)
		{
			long num = ((!Alignment.IsAligned<long>(offset, (ulong)(uint)_blockSize)) ? Math.Min(Alignment.AlignUp<long>(offset, (ulong)(uint)_blockSize) - offset, size) : ((size >= _blockSize) ? _blockSize : size));
			using SharedCache sharedCache = new SharedCache(this);
			if (!sharedCache.AcquireNextOverlappedCache(offset, num))
			{
				break;
			}
			sharedCache.Read(offset, buffer.Slice((int)bufferOffset, (int)num));
			offset += num;
			bufferOffset += num;
			size -= num;
			result = false;
			continue;
		}
		return result;
	}

	private bool ReadTailCache(long offset, global::System.Span<byte> buffer, ref long size, long bufferOffset)
	{
		bool result = !Alignment.IsAligned<long>(offset + size, (ulong)(uint)_blockSize);
		while (size > 0)
		{
			long num = offset + size;
			long num2 = ((!Alignment.IsAligned<long>(num, (ulong)(uint)_blockSize)) ? Math.Min(num - Alignment.AlignDown<long>(num, (long)(uint)_blockSize), size) : ((size >= _blockSize) ? _blockSize : size));
			long num3 = num - num2;
			using SharedCache sharedCache = new SharedCache(this);
			if (!sharedCache.AcquireNextOverlappedCache(num3, num2))
			{
				break;
			}
			int num4 = (int)(bufferOffset + num3 - offset);
			sharedCache.Read(num3, buffer.Slice(num4, (int)num2));
			size -= num2;
			result = false;
			continue;
		}
		return result;
	}

	/// <summary>
	/// Reads directly from the base <see cref="T:LibHac.Fs.IStorage" /> to the destination
	/// <paramref name="buffer" /> using a single read.
	/// </summary>
	/// <param name="offset">The offset at which to begin reading</param>
	/// <param name="buffer">The buffer where the read bytes will be stored.
	/// The number of bytes read will be equal to the length of the buffer.</param>
	/// <param name="isHeadCacheNeeded">Should the head block of the read data be cached?</param>
	/// <param name="isTailCacheNeeded">Should the tail block of the read data be cached?</param>
	/// <returns>The <see cref="T:LibHac.Result" /> of the operation.</returns>
	private Result BulkRead(long offset, global::System.Span<byte> buffer, bool isHeadCacheNeeded, bool isTailCacheNeeded)
	{
		//IL_0172: Unknown result type (might be due to invalid IL or missing references)
		//IL_0177: Unknown result type (might be due to invalid IL or missing references)
		//IL_019a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0258: Unknown result type (might be due to invalid IL or missing references)
		//IL_025d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0280: Unknown result type (might be due to invalid IL or missing references)
		long num = Alignment.AlignDown<long>(offset, (long)(uint)_blockSize);
		long num2 = Math.Min(Alignment.AlignUp<long>(offset + buffer.Length, (ulong)(uint)_blockSize), _baseStorageSize) - num;
		using PooledBuffer pooledBuffer = default(PooledBuffer);
		global::System.Span<byte> span;
		if (offset == num && buffer.Length == num2)
		{
			span = buffer;
		}
		else
		{
			pooledBuffer.AllocateParticularlyLarge((int)num2, 1);
			if (pooledBuffer.GetSize() < num2)
			{
				return ResultFs.AllocationPooledBufferNotEnoughSize.Log();
			}
			span = pooledBuffer.GetBuffer();
		}
		Result result;
		using (SharedCache sharedCache = new SharedCache(this))
		{
			while (sharedCache.AcquireNextOverlappedCache(num, num2))
			{
				result = sharedCache.Flush();
				if (result.IsFailure())
				{
					return result.Miss();
				}
				sharedCache.Invalidate();
			}
		}
		result = _baseStorage.Read(num, span.Slice(0, (int)num2));
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (span != buffer)
		{
			span.Slice((int)(offset - num), buffer.Length).CopyTo(buffer);
		}
		bool flag = false;
		if (isHeadCacheNeeded)
		{
			result = PrepareAllocation();
			if (result.IsFailure())
			{
				return result.Miss();
			}
			SharedCache sharedCache2 = new SharedCache(this);
			try
			{
				while (true)
				{
					if (!sharedCache2.AcquireFetchableCache())
					{
						return ResultFs.OutOfResource.Log();
					}
					using UniqueCache uniqueCache = new UniqueCache(this);
					ValueTuple<Result, bool> val = uniqueCache.Upgrade(ref sharedCache2);
					if (val.Item1.IsFailure())
					{
						return val.Item1.Miss();
					}
					if (val.Item2)
					{
						result = uniqueCache.FetchFromBuffer(num, global::System.Span<byte>.op_Implicit(span.Slice(0, (int)num2)));
						if (result.IsFailure())
						{
							return result.Miss();
						}
						break;
					}
				}
				flag = true;
			}
			finally
			{
				sharedCache2.Dispose();
			}
		}
		if (isTailCacheNeeded && (!isHeadCacheNeeded || num2 > _blockSize))
		{
			if (!flag)
			{
				result = PrepareAllocation();
				if (result.IsFailure())
				{
					return result.Miss();
				}
			}
			SharedCache sharedCache3 = new SharedCache(this);
			try
			{
				while (true)
				{
					if (!sharedCache3.AcquireFetchableCache())
					{
						return ResultFs.OutOfResource.Log();
					}
					using UniqueCache uniqueCache2 = new UniqueCache(this);
					ValueTuple<Result, bool> val2 = uniqueCache2.Upgrade(ref sharedCache3);
					if (val2.Item1.IsFailure())
					{
						return val2.Item1.Miss();
					}
					if (val2.Item2)
					{
						long num3 = Alignment.AlignDown<long>(offset + buffer.Length, (long)(uint)_blockSize);
						long num4 = num2 - num3 + num;
						result = uniqueCache2.FetchFromBuffer(num3, global::System.Span<byte>.op_Implicit(span.Slice((int)(num3 - num), (int)num4)));
						if (result.IsFailure())
						{
							return result.Miss();
						}
						break;
					}
				}
			}
			finally
			{
				sharedCache3.Dispose();
			}
		}
		if (flag)
		{
			result = ControlDirtiness();
			if (result.IsFailure())
			{
				return result.Miss();
			}
		}
		return Result.Success;
	}

	private Result WriteCore(long offset, global::System.ReadOnlySpan<byte> source)
	{
		//IL_00ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_0104: Unknown result type (might be due to invalid IL or missing references)
		//IL_0127: Unknown result type (might be due to invalid IL or missing references)
		long baseStorageSize = _baseStorageSize;
		if (offset < 0 || baseStorageSize < offset)
		{
			return ResultFs.InvalidOffset.Log();
		}
		int num = (int)Math.Min((long)source.Length, baseStorageSize - offset);
		long num2 = offset;
		int num3 = 0;
		while (num > 0)
		{
			global::System.ReadOnlySpan<byte> readOnlySpan = source.Slice(num3);
			int num4 = ((!Alignment.IsAligned<long>(num2, (ulong)(uint)_blockSize)) ? Math.Min((int)(_blockSize - (num2 & (_blockSize - 1))), num) : ((num >= _blockSize) ? Alignment.AlignDown<int>(num, (long)(uint)_blockSize) : num));
			if (num4 <= _blockSize)
			{
				SharedCache sharedCache = new SharedCache(this);
				try
				{
					Result result;
					if (!sharedCache.AcquireNextOverlappedCache(num2, num4))
					{
						result = PrepareAllocation();
						if (result.IsFailure())
						{
							return result.Miss();
						}
						while (true)
						{
							if (!sharedCache.AcquireFetchableCache())
							{
								return ResultFs.OutOfResource.Log();
							}
							using UniqueCache uniqueCache = new UniqueCache(this);
							ValueTuple<Result, bool> val = uniqueCache.Upgrade(ref sharedCache);
							if (val.Item1.IsFailure())
							{
								return val.Item1.Miss();
							}
							if (val.Item2)
							{
								result = uniqueCache.Fetch(num2);
								if (result.IsFailure())
								{
									return result.Miss();
								}
								break;
							}
						}
					}
					sharedCache.Write(num2, readOnlySpan.Slice(0, num4));
					BufferManagerUtility.EnableBlockingBufferManagerAllocation();
					result = ControlDirtiness();
					if (result.IsFailure())
					{
						return result.Miss();
					}
				}
				finally
				{
					sharedCache.Dispose();
				}
			}
			else
			{
				Result result;
				using (SharedCache sharedCache2 = new SharedCache(this))
				{
					while (sharedCache2.AcquireNextOverlappedCache(num2, num4))
					{
						result = sharedCache2.Flush();
						if (result.IsFailure())
						{
							return result.Miss();
						}
						sharedCache2.Invalidate();
					}
				}
				result = _baseStorage.Write(num2, readOnlySpan.Slice(0, num4));
				if (result.IsFailure())
				{
					return result.Miss();
				}
				BufferManagerUtility.EnableBlockingBufferManagerAllocation();
			}
			num -= num4;
			num2 += num4;
			num3 += num4;
		}
		return Result.Success;
	}
}
