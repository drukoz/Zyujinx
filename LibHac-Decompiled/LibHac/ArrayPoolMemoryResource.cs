using System;
using System.Buffers;
using LibHac.Common;
using LibHac.Mem;

namespace LibHac;

public class ArrayPoolMemoryResource : MemoryResource
{
	protected override Buffer DoAllocate(long size, int alignment)
	{
		byte[] array = ArrayPool<byte>.Shared.Rent((int)size);
		return new Buffer(MemoryExtensions.AsMemory<byte>(array, 0, (int)size), array);
	}

	protected override void DoDeallocate(Buffer buffer, int alignment)
	{
		if (buffer.Extra is byte[] array)
		{
			ArrayPool<byte>.Shared.Return(array, false);
			return;
		}
		throw new LibHacException("Buffer was not allocated by this MemoryResource.");
	}

	protected override bool DoIsEqual(MemoryResource other)
	{
		return this == other;
	}
}
