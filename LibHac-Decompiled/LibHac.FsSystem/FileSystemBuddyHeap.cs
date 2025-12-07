using System;
using System.Buffers;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Fs;
using LibHac.Mem;
using LibHac.Util;

namespace LibHac.FsSystem;

public class FileSystemBuddyHeap : global::System.IDisposable
{
	private struct PageList
	{
		[field: CompilerGenerated]
		private unsafe PageEntry* FirstPageEntry
		{
			[CompilerGenerated]
			get;
			[CompilerGenerated]
			set;
		}

		[field: CompilerGenerated]
		private unsafe PageEntry* LastPageEntry
		{
			[CompilerGenerated]
			get;
			[CompilerGenerated]
			set;
		}

		[field: CompilerGenerated]
		private int EntryCount
		{
			[CompilerGenerated]
			get;
			[CompilerGenerated]
			set;
		}

		public bool IsEmpty()
		{
			return EntryCount == 0;
		}

		public int GetSize()
		{
			return EntryCount;
		}

		public unsafe PageEntry* GetFront()
		{
			return FirstPageEntry;
		}

		public unsafe PageEntry* PopFront()
		{
			PageEntry* firstPageEntry = FirstPageEntry;
			FirstPageEntry = firstPageEntry->Next;
			firstPageEntry->Next = null;
			EntryCount--;
			if (EntryCount == 0)
			{
				LastPageEntry = null;
			}
			return firstPageEntry;
		}

		public unsafe void PushBack(PageEntry* pageEntry)
		{
			if (IsEmpty())
			{
				FirstPageEntry = pageEntry;
			}
			else
			{
				LastPageEntry->Next = pageEntry;
			}
			LastPageEntry = pageEntry;
			LastPageEntry->Next = null;
			EntryCount++;
		}

		public unsafe bool Remove(PageEntry* pageEntry)
		{
			if (IsEmpty())
			{
				return false;
			}
			PageEntry* ptr = null;
			PageEntry* ptr2 = FirstPageEntry;
			while (true)
			{
				if (ptr2 == pageEntry)
				{
					if (ptr2 == FirstPageEntry)
					{
						FirstPageEntry = ptr2->Next;
					}
					else if (ptr2 == LastPageEntry)
					{
						LastPageEntry = ptr;
						LastPageEntry->Next = null;
					}
					else
					{
						ptr->Next = ptr2->Next;
					}
					ptr2->Next = null;
					EntryCount--;
					return true;
				}
				if (ptr2->Next == null)
				{
					break;
				}
				ptr = ptr2;
				ptr2 = ptr2->Next;
			}
			return false;
		}
	}

	private struct PageEntry
	{
		public unsafe PageEntry* Next;
	}

	private static readonly global::System.UIntPtr BufferAlignment = (nuint)global::System.Runtime.CompilerServices.Unsafe.SizeOf<global::System.UIntPtr>();

	private static readonly global::System.UIntPtr BlockSizeMin = (nuint)(2 * global::System.Runtime.CompilerServices.Unsafe.SizeOf<global::System.UIntPtr>());

	private const int OrderUpperLimit = 31;

	[field: CompilerGenerated]
	private global::System.UIntPtr BlockSize
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	private int OrderMax
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	private global::System.UIntPtr HeapStart
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	private global::System.UIntPtr HeapSize
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	private unsafe PageList* FreeLists
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	private global::System.UIntPtr TotalFreeSize
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	private unsafe PageList* ExternalFreeLists
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	private PageList[] InternalFreeLists
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	private MemoryHandle PinnedHeapMemoryHandle
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	private global::System.Memory<byte> HeapBuffer
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	private MemoryHandle PinnedWorkMemoryHandle
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	public unsafe void Dispose()
	{
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		FreeLists = null;
		ExternalFreeLists = null;
		InternalFreeLists = null;
		MemoryHandle val = PinnedHeapMemoryHandle;
		((MemoryHandle)(ref val)).Dispose();
		val = PinnedWorkMemoryHandle;
		((MemoryHandle)(ref val)).Dispose();
	}

	public static int GetBlockCountFromOrder(int order)
	{
		return 1 << order;
	}

	public static global::System.UIntPtr QueryWorkBufferSize(int orderMax)
	{
		nint num = global::System.Runtime.CompilerServices.Unsafe.SizeOf<PageList>();
		uint num2 = (uint)global::System.Runtime.CompilerServices.Unsafe.SizeOf<global::System.IntPtr>();
		return (nuint)Alignment.AlignUp<long>(num * (orderMax + 1) + num2, 8uL);
	}

	public static int QueryOrderMax(global::System.UIntPtr size, global::System.UIntPtr blockSize)
	{
		int num = (int)((nuint)Alignment.AlignUp<global::System.UIntPtr>(size, (ulong)(uint)(nuint)blockSize) / (nuint)blockSize);
		int i;
		for (i = 1; num > GetBlockCountFromOrder(i); i++)
		{
		}
		return i;
	}

	public unsafe Result Initialize(global::System.UIntPtr address, global::System.UIntPtr size, global::System.UIntPtr blockSize, void* workBuffer, global::System.UIntPtr workBufferSize)
	{
		return Initialize(address, size, blockSize, QueryOrderMax(size, blockSize), workBuffer, workBufferSize);
	}

	public unsafe Result Initialize(global::System.UIntPtr address, global::System.UIntPtr size, global::System.UIntPtr blockSize, int orderMax, void* workBuffer, global::System.UIntPtr workBufferSize)
	{
		uint num = (uint)global::System.Runtime.CompilerServices.Unsafe.SizeOf<global::System.IntPtr>();
		void* externalFreeLists = (void*)Alignment.AlignUp<ulong>((ulong)workBuffer, (ulong)num);
		ExternalFreeLists = (PageList*)externalFreeLists;
		return Initialize(address, size, blockSize, orderMax);
	}

	public Result Initialize(global::System.UIntPtr address, global::System.UIntPtr size, global::System.UIntPtr blockSize)
	{
		return Initialize(address, size, blockSize, QueryOrderMax(size, blockSize));
	}

	public unsafe Result Initialize(global::System.UIntPtr address, global::System.UIntPtr size, global::System.UIntPtr blockSize, int orderMax)
	{
		BlockSize = blockSize;
		OrderMax = orderMax;
		HeapStart = address;
		HeapSize = size;
		TotalFreeSize = (nuint)0u;
		nuint num = (nuint)((nint)(nuint)BlockSize << OrderMax);
		nuint num2 = (nuint)Alignment.AlignUp<global::System.UIntPtr>(HeapSize, (ulong)(uint)num) / num;
		if (ExternalFreeLists != null)
		{
			FreeLists = ExternalFreeLists;
		}
		else
		{
			InternalFreeLists = GC.AllocateArray<PageList>(OrderMax + 1, true);
			FreeLists = (PageList*)global::System.Runtime.CompilerServices.Unsafe.AsPointer<PageList>(ref MemoryMarshal.GetArrayDataReference<PageList>(InternalFreeLists));
			if (InternalFreeLists == null)
			{
				return ResultFs.AllocationMemoryFailedInFileSystemBuddyHeapA.Log();
			}
		}
		for (nuint num3 = 0u; num3 < num2 - 1; num3++)
		{
			PageEntry* pageEntryFromAddress = GetPageEntryFromAddress((nuint)(nint)(nuint)HeapStart + num3 * num);
			FreeLists[orderMax].PushBack(pageEntryFromAddress);
		}
		TotalFreeSize += (nuint)(FreeLists[orderMax].GetSize() * (nint)(nuint)GetBytesFromOrder(orderMax));
		nuint num4 = (nuint)(nint)(nuint)HeapSize - (num2 - 1) * num;
		nuint num5 = (nuint)(nint)(nuint)HeapStart - (num2 - 1) * num;
		do
		{
			int num6 = GetOrderFromBytes(num4 + 1);
			if (num6 < 0)
			{
				num6 = OrderMax + 1;
			}
			FreeLists[num6 - 1].PushBack(GetPageEntryFromAddress(num5));
			TotalFreeSize += (nuint)(nint)(nuint)GetBytesFromOrder(num6 - 1);
			nuint bytesFromOrder = GetBytesFromOrder(num6 - 1);
			num5 += bytesFromOrder;
			num4 -= bytesFromOrder;
		}
		while ((nuint)BlockSize <= num4);
		return Result.Success;
	}

	public unsafe void* AllocateByOrder(int order)
	{
		PageEntry* freePageEntry = GetFreePageEntry(order);
		if (freePageEntry != null)
		{
			return (void*)GetAddressFromPageEntry(freePageEntry);
		}
		return null;
	}

	public unsafe void Free(void* pointer, int order)
	{
		if (pointer != null)
		{
			PageEntry* pageEntryFromAddress = GetPageEntryFromAddress((global::System.UIntPtr)pointer);
			JoinBuddies(pageEntryFromAddress, order);
		}
	}

	public global::System.UIntPtr GetTotalFreeSize()
	{
		return TotalFreeSize;
	}

	public unsafe global::System.UIntPtr GetAllocatableSizeMax()
	{
		for (int num = GetOrderMax(); num >= 0; num--)
		{
			if (FreeLists[num].IsEmpty())
			{
				return GetBytesFromOrder(num);
			}
		}
		return (nuint)0u;
	}

	public void Dump()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public int GetOrderFromBytes(global::System.UIntPtr size)
	{
		return GetOrderFromBlockCount(GetBlockCountFromSize(size));
	}

	public global::System.UIntPtr GetBytesFromOrder(int order)
	{
		return (nuint)((nint)(nuint)GetBlockSize() << order);
	}

	public int GetOrderMax()
	{
		return OrderMax;
	}

	public global::System.UIntPtr GetBlockSize()
	{
		return BlockSize;
	}

	private unsafe void DivideBuddies(PageEntry* pageEntry, int requiredOrder, int chosenOrder)
	{
		nuint num = (nuint)((nint)(nuint)GetAddressFromPageEntry(pageEntry) + (nint)(nuint)GetBytesFromOrder(chosenOrder));
		for (int num2 = chosenOrder; num2 > requiredOrder; num2--)
		{
			num -= (nuint)(nint)(nuint)GetBytesFromOrder(num2 - 1);
			PageEntry* pageEntryFromAddress = GetPageEntryFromAddress(num);
			FreeLists[num2 - 1].PushBack(pageEntryFromAddress);
			TotalFreeSize += (nuint)(nint)(nuint)GetBytesFromOrder(num2 - 1);
		}
	}

	private unsafe void JoinBuddies(PageEntry* pageEntry, int order)
	{
		PageEntry* pageEntry2 = pageEntry;
		int i;
		for (i = order; i < GetOrderMax(); i++)
		{
			PageEntry* buddy = GetBuddy(pageEntry2, i);
			if (buddy == null || !FreeLists[i].Remove(buddy))
			{
				break;
			}
			TotalFreeSize -= (nuint)(nint)(nuint)GetBytesFromOrder(i);
			if (!IsAlignedToOrder(pageEntry2, i + 1))
			{
				pageEntry2 = buddy;
			}
		}
		FreeLists[i].PushBack(pageEntry2);
		TotalFreeSize += (nuint)(nint)(nuint)GetBytesFromOrder(i);
	}

	private unsafe PageEntry* GetBuddy(PageEntry* pageEntry, int order)
	{
		nuint addressFromPageEntry = GetAddressFromPageEntry(pageEntry);
		nuint num = (nuint)(GetBlockCountFromOrder(order) * (nint)(nuint)GetBlockSize());
		if (IsAlignedToOrder(pageEntry, order + 1))
		{
			if (addressFromPageEntry + num >= (nuint)((nint)(nuint)HeapStart + (nint)(nuint)HeapSize))
			{
				return null;
			}
			return GetPageEntryFromAddress(addressFromPageEntry + num);
		}
		if ((nuint)HeapStart > addressFromPageEntry - num)
		{
			return null;
		}
		return GetPageEntryFromAddress(addressFromPageEntry - num);
	}

	private unsafe PageEntry* GetFreePageEntry(int order)
	{
		for (int i = order; i <= GetOrderMax(); i++)
		{
			ref PageList reference = ref FreeLists[i];
			if (!reference.IsEmpty())
			{
				PageEntry* ptr = reference.PopFront();
				TotalFreeSize -= (nuint)(nint)(nuint)GetBytesFromOrder(i);
				DivideBuddies(ptr, order, i);
				return ptr;
			}
		}
		return null;
	}

	private int GetOrderFromBlockCount(int blockCount)
	{
		for (int i = 0; i <= GetOrderMax(); i++)
		{
			if (blockCount <= GetBlockCountFromOrder(i))
			{
				return i;
			}
		}
		return -1;
	}

	private int GetBlockCountFromSize(global::System.UIntPtr size)
	{
		nuint blockSize = GetBlockSize();
		return (int)((nuint)Alignment.AlignUp<global::System.UIntPtr>(size, (ulong)(uint)blockSize) / blockSize);
	}

	private unsafe global::System.UIntPtr GetAddressFromPageEntry(PageEntry* pageEntry)
	{
		return new global::System.UIntPtr((void*)pageEntry);
	}

	private unsafe PageEntry* GetPageEntryFromAddress(global::System.UIntPtr address)
	{
		return (PageEntry*)((ulong)(nint)(nuint)HeapStart + (ulong)(nint)(nuint)Alignment.AlignDown<global::System.UIntPtr>((global::System.UIntPtr)(nuint)((nint)(nuint)address - (nint)(nuint)HeapStart), (long)(uint)(nuint)GetBlockSize()));
	}

	private unsafe int GetIndexFromPageEntry(PageEntry* pageEntry)
	{
		return (int)((nuint)((byte*)pageEntry - (nuint)HeapStart) / (nuint)GetBlockSize());
	}

	private unsafe bool IsAlignedToOrder(PageEntry* pageEntry, int order)
	{
		return Alignment.IsAligned<int>(GetIndexFromPageEntry(pageEntry), (ulong)(uint)GetBlockCountFromOrder(order));
	}

	public Result Initialize(global::System.Memory<byte> heapBuffer, int blockSize, global::System.Memory<byte> workBuffer)
	{
		return Initialize(heapBuffer, blockSize, QueryOrderMax((nuint)heapBuffer.Length, (nuint)blockSize), workBuffer);
	}

	public unsafe Result Initialize(global::System.Memory<byte> heapBuffer, int blockSize, int orderMax, global::System.Memory<byte> workBuffer)
	{
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		PinnedWorkMemoryHandle = workBuffer.Pin();
		PinnedHeapMemoryHandle = heapBuffer.Pin();
		HeapBuffer = heapBuffer;
		MemoryHandle val = PinnedHeapMemoryHandle;
		global::System.UIntPtr pointer = (global::System.UIntPtr)((MemoryHandle)(ref val)).Pointer;
		nuint size = (nuint)heapBuffer.Length;
		val = PinnedWorkMemoryHandle;
		void* pointer2 = ((MemoryHandle)(ref val)).Pointer;
		nuint workBufferSize = (nuint)workBuffer.Length;
		return Initialize(pointer, size, (nuint)blockSize, orderMax, pointer2, workBufferSize);
	}

	public Result Initialize(global::System.Memory<byte> heapBuffer, int blockSize)
	{
		return Initialize(heapBuffer, blockSize, QueryOrderMax((nuint)heapBuffer.Length, (nuint)blockSize));
	}

	public unsafe Result Initialize(global::System.Memory<byte> heapBuffer, int blockSize, int orderMax)
	{
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		PinnedHeapMemoryHandle = heapBuffer.Pin();
		HeapBuffer = heapBuffer;
		MemoryHandle pinnedHeapMemoryHandle = PinnedHeapMemoryHandle;
		global::System.UIntPtr pointer = (global::System.UIntPtr)((MemoryHandle)(ref pinnedHeapMemoryHandle)).Pointer;
		nuint size = (nuint)heapBuffer.Length;
		return Initialize(pointer, size, (nuint)blockSize, orderMax);
	}

	public unsafe Buffer AllocateBufferByOrder(int order)
	{
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		void* ptr = AllocateByOrder(order);
		if (ptr == null)
		{
			return Buffer.Empty;
		}
		global::System.UIntPtr bytesFromOrder = GetBytesFromOrder(order);
		MemoryHandle pinnedHeapMemoryHandle = PinnedHeapMemoryHandle;
		nuint num = (nuint)((byte*)ptr - (nuint)((MemoryHandle)(ref pinnedHeapMemoryHandle)).Pointer);
		return new Buffer(HeapBuffer.Slice((int)num, (int)(nuint)bytesFromOrder));
	}

	public unsafe void Free(Buffer buffer)
	{
		int orderFromBytes = GetOrderFromBytes((nuint)buffer.Length);
		void* pointer = global::System.Runtime.CompilerServices.Unsafe.AsPointer<byte>(ref MemoryMarshal.GetReference<byte>(buffer.Span));
		Free(pointer, orderFromBytes);
	}
}
