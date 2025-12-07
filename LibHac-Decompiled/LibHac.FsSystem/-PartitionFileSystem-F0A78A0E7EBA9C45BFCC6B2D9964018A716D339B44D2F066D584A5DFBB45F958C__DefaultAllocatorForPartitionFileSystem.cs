using System;
using System.Buffers;
using LibHac.Common;
using LibHac.Mem;

namespace LibHac.FsSystem;

internal sealed class _003CPartitionFileSystem_003EF0A78A0E7EBA9C45BFCC6B2D9964018A716D339B44D2F066D584A5DFBB45F958C__DefaultAllocatorForPartitionFileSystem : MemoryResource
{
	public static readonly _003CPartitionFileSystem_003EF0A78A0E7EBA9C45BFCC6B2D9964018A716D339B44D2F066D584A5DFBB45F958C__DefaultAllocatorForPartitionFileSystem Instance = new _003CPartitionFileSystem_003EF0A78A0E7EBA9C45BFCC6B2D9964018A716D339B44D2F066D584A5DFBB45F958C__DefaultAllocatorForPartitionFileSystem();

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
