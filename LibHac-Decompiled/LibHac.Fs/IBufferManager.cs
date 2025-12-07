using System;
using System.Runtime.CompilerServices;
using LibHac.Mem;

namespace LibHac.Fs;

/// <summary>
/// Handles buffer allocation, deallocation, and caching.<br />
/// An allocated buffer may be placed in the cache using <see cref="M:LibHac.Fs.IBufferManager.RegisterCache(LibHac.Mem.Buffer,LibHac.Fs.IBufferManager.BufferAttribute)" />.
/// Caching a buffer saves the buffer for later retrieval, but tells the buffer manager that it can deallocate the
/// buffer if the memory is needed elsewhere. Any cached buffer may be evicted from the cache if there is no free
/// space for a requested allocation or if the cache is full when caching a new buffer.
/// A cached buffer can be retrieved using <see cref="M:LibHac.Fs.IBufferManager.AcquireCache(System.UInt64)" />.
/// </summary>
public abstract class IBufferManager : global::System.IDisposable
{
	public readonly struct BufferAttribute
	{
		[field: CompilerGenerated]
		public int Level
		{
			[CompilerGenerated]
			get;
		}

		public BufferAttribute(int level)
		{
			Level = level;
		}
	}

	public const int BufferLevelMin = 0;

	public virtual void Dispose()
	{
	}

	public Buffer AllocateBuffer(int size, BufferAttribute attribute)
	{
		return DoAllocateBuffer(size, attribute);
	}

	/// <summary>
	/// Allocates a new buffer with an attribute of level 0.
	/// </summary>
	/// <param name="size">The minimum size of the buffer to allocate</param>
	/// <returns>The allocated <see cref="T:LibHac.Mem.Buffer" /> if successful. Otherwise a null <see cref="T:LibHac.Mem.Buffer" />.</returns>
	public Buffer AllocateBuffer(int size)
	{
		return DoAllocateBuffer(size, default(BufferAttribute));
	}

	/// <summary>
	/// Deallocates the provided <see cref="T:LibHac.Mem.Buffer" />.
	/// </summary>
	/// <param name="buffer">The Buffer to deallocate.</param>
	public void DeallocateBuffer(Buffer buffer)
	{
		DoDeallocateBuffer(buffer);
	}

	/// <summary>
	/// Adds a <see cref="T:LibHac.Mem.Buffer" /> to the cache.
	/// The buffer must have been allocated from this <see cref="T:LibHac.Fs.IBufferManager" />.<br />
	/// The buffer must not be used after adding it to the cache.
	/// </summary>
	/// <param name="buffer">The buffer to cache.</param>
	/// <param name="attribute">The buffer attribute.</param>
	/// <returns>A handle that can be used to retrieve the buffer at a later time.</returns>
	public ulong RegisterCache(Buffer buffer, BufferAttribute attribute)
	{
		return DoRegisterCache(buffer, attribute);
	}

	/// <summary>
	/// Attempts to acquire a cached <see cref="T:LibHac.Mem.Buffer" />.
	/// If the buffer was evicted from the cache, a null buffer is returned.
	/// </summary>
	/// <param name="handle">The handle received when registering the buffer.</param>
	/// <returns>The requested <see cref="T:LibHac.Mem.Buffer" /> if it's still in the cache;
	/// otherwise a null <see cref="T:LibHac.Mem.Buffer" /></returns>
	public Buffer AcquireCache(ulong handle)
	{
		return DoAcquireCache(handle);
	}

	/// <summary>
	/// Gets the total size of the <see cref="T:LibHac.Fs.IBufferManager" />'s heap.
	/// </summary>
	/// <returns>The total size of the heap.</returns>
	public int GetTotalSize()
	{
		return DoGetTotalSize();
	}

	/// <summary>
	/// Gets the amount of free space in the heap that is not currently allocated or cached.
	/// </summary>
	/// <returns>The amount of free space.</returns>
	public int GetFreeSize()
	{
		return DoGetFreeSize();
	}

	/// <summary>
	/// Gets the amount of space that can be used for new allocations.
	/// This includes free space and space used by cached buffers.
	/// </summary>
	/// <returns>The amount of allocatable space.</returns>
	public int GetTotalAllocatableSize()
	{
		return DoGetTotalAllocatableSize();
	}

	/// <summary>
	/// Gets the largest amount of free space there's been at one time since the peak was last cleared.
	/// </summary>
	/// <returns>The peak amount of free space.</returns>
	public int GetFreeSizePeak()
	{
		return DoGetFreeSizePeak();
	}

	/// <summary>
	/// Gets the largest amount of allocatable space there's been at one time since the peak was last cleared.
	/// </summary>
	/// <returns>The peak amount of allocatable space.</returns>
	public int GetTotalAllocatableSizePeak()
	{
		return DoGetTotalAllocatableSizePeak();
	}

	/// <summary>
	/// Gets the number of times an allocation or cache registration needed to be retried after deallocating
	/// a cache entry because of insufficient heap space or cache space.
	/// </summary>
	/// <returns>The number of retries.</returns>
	public int GetRetriedCount()
	{
		return DoGetRetriedCount();
	}

	/// <summary>
	/// Resets the free and allocatable peak sizes, setting the peak sizes to the actual current sizes.
	/// </summary>
	public void ClearPeak()
	{
		DoClearPeak();
	}

	protected abstract Buffer DoAllocateBuffer(int size, BufferAttribute attribute);

	protected abstract void DoDeallocateBuffer(Buffer buffer);

	protected abstract ulong DoRegisterCache(Buffer buffer, BufferAttribute attribute);

	protected abstract Buffer DoAcquireCache(ulong handle);

	protected abstract int DoGetTotalSize();

	protected abstract int DoGetFreeSize();

	protected abstract int DoGetTotalAllocatableSize();

	protected abstract int DoGetFreeSizePeak();

	protected abstract int DoGetTotalAllocatableSizePeak();

	protected abstract int DoGetRetriedCount();

	protected abstract void DoClearPeak();
}
