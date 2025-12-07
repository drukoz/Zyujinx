using System.Runtime.CompilerServices;
using LibHac.Mem;

namespace LibHac;

public abstract class MemoryResource
{
	private const int DefaultAlignment = 8;

	[MethodImpl(256)]
	public Buffer Allocate(long size, int alignment = 8)
	{
		return DoAllocate(size, alignment);
	}

	[MethodImpl(256)]
	public void Deallocate(ref Buffer buffer, int alignment = 8)
	{
		DoDeallocate(buffer, alignment);
		buffer = default(Buffer);
	}

	[MethodImpl(256)]
	public bool IsEqual(MemoryResource other)
	{
		return DoIsEqual(other);
	}

	protected abstract Buffer DoAllocate(long size, int alignment);

	protected abstract void DoDeallocate(Buffer buffer, int alignment);

	protected abstract bool DoIsEqual(MemoryResource other);
}
