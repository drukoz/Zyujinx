using System;
using System.Buffers;
using System.Runtime.InteropServices;

namespace LibHac.FsSystem;

public struct PooledBuffer : global::System.IDisposable
{
	private const int RentThresholdBytes = 512;

	private const int HeapBlockSize = 4096;

	private const int HeapOrderMax = 7;

	private const int HeapOrderMaxForLarge = 10;

	private const int HeapAllocatableSizeMax = 524288;

	private const int HeapAllocatableSizeMaxForLarge = 4194304;

	private byte[] _array;

	private int _length;

	public static int GetAllocatableParticularlyLargeSizeMax => GetAllocatableSizeMaxCore(enableLargeCapacity: true);

	public PooledBuffer(int idealSize, int requiredSize)
	{
		_array = null;
		_length = 0;
		Allocate(idealSize, requiredSize);
	}

	public global::System.Span<byte> GetBuffer()
	{
		return MemoryExtensions.AsSpan<byte>(_array, 0, _length);
	}

	public global::System.Span<T> GetBuffer<T>() where T : unmanaged
	{
		return MemoryMarshal.Cast<byte, T>(MemoryExtensions.AsSpan<byte>(_array, 0, _length));
	}

	public int GetSize()
	{
		return _length;
	}

	public static int GetAllocatableSizeMax()
	{
		return GetAllocatableSizeMaxCore(enableLargeCapacity: false);
	}

	private static int GetAllocatableSizeMaxCore(bool enableLargeCapacity)
	{
		if (!enableLargeCapacity)
		{
			return 524288;
		}
		return 4194304;
	}

	public void Allocate(int idealSize, int requiredSize)
	{
		AllocateCore(idealSize, requiredSize, enableLargeCapacity: false);
	}

	public void AllocateParticularlyLarge(int idealSize, int requiredSize)
	{
		AllocateCore(idealSize, requiredSize, enableLargeCapacity: true);
	}

	private void AllocateCore(int idealSize, int requiredSize, bool enableLargeCapacity)
	{
		int num = Math.Min(Math.Max(idealSize, requiredSize), GetAllocatableSizeMaxCore(enableLargeCapacity));
		if (num >= 512)
		{
			_array = ArrayPool<byte>.Shared.Rent(num);
		}
		else
		{
			_array = new byte[num];
		}
		_length = _array.Length;
	}

	public void Deallocate()
	{
		Shrink(0);
	}

	public void Shrink(int idealSize)
	{
		if (_length <= idealSize)
		{
			return;
		}
		_length = idealSize;
		if (_length == 0)
		{
			byte[] array = _array;
			if (array != null && array.Length >= 512)
			{
				ArrayPool<byte>.Shared.Return(_array, false);
			}
			_array = null;
		}
	}

	public void Dispose()
	{
		Deallocate();
	}
}
