using System;
using System.IO;
using System.Runtime.CompilerServices;
using LibHac.Fs;
using LibHac.Util;

namespace LibHac.Tools.FsSystem.Save;

public class AllocationTableStorage : IStorage
{
	private long _length;

	[field: CompilerGenerated]
	private IStorage BaseStorage
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	private int BlockSize
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	internal int InitialBlock
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		private set;
	}

	[field: CompilerGenerated]
	private AllocationTable Fat
	{
		[CompilerGenerated]
		get;
	}

	public AllocationTableStorage(IStorage data, AllocationTable table, int blockSize, int initialBlock)
	{
		BaseStorage = data;
		BlockSize = blockSize;
		Fat = table;
		InitialBlock = initialBlock;
		_length = ((initialBlock == -1) ? 0 : ((long)table.GetListLength(initialBlock) * (long)blockSize));
	}

	public override Result Read(long offset, global::System.Span<byte> destination)
	{
		AllocationTableIterator allocationTableIterator = new AllocationTableIterator(Fat, InitialBlock);
		long num = offset;
		int num2 = 0;
		int num3 = destination.Length;
		while (num3 > 0)
		{
			int block = (int)(num / BlockSize);
			if (!allocationTableIterator.Seek(block))
			{
				return ResultFs.InvalidAllocationTableOffset.Log();
			}
			int num4 = (int)(num - (long)allocationTableIterator.VirtualBlock * (long)BlockSize);
			long offset2 = (long)allocationTableIterator.PhysicalBlock * (long)BlockSize + num4;
			int num5 = allocationTableIterator.CurrentSegmentSize * BlockSize - num4;
			int num6 = Math.Min(num3, num5);
			Result result = BaseStorage.Read(offset2, destination.Slice(num2, num6));
			if (result.IsFailure())
			{
				return result.Miss();
			}
			num2 += num6;
			num += num6;
			num3 -= num6;
		}
		return Result.Success;
	}

	public override Result Write(long offset, global::System.ReadOnlySpan<byte> source)
	{
		AllocationTableIterator allocationTableIterator = new AllocationTableIterator(Fat, InitialBlock);
		long num = offset;
		int num2 = 0;
		int num3 = source.Length;
		while (num3 > 0)
		{
			int block = (int)(num / BlockSize);
			if (!allocationTableIterator.Seek(block))
			{
				return ResultFs.InvalidAllocationTableOffset.Log();
			}
			int num4 = (int)(num - (long)allocationTableIterator.VirtualBlock * (long)BlockSize);
			long offset2 = (long)allocationTableIterator.PhysicalBlock * (long)BlockSize + num4;
			int num5 = allocationTableIterator.CurrentSegmentSize * BlockSize - num4;
			int num6 = Math.Min(num3, num5);
			Result result = BaseStorage.Write(offset2, source.Slice(num2, num6));
			if (result.IsFailure())
			{
				return result.Miss();
			}
			num2 += num6;
			num += num6;
			num3 -= num6;
		}
		return Result.Success;
	}

	public override Result Flush()
	{
		return BaseStorage.Flush();
	}

	public override Result GetSize(out long size)
	{
		size = _length;
		return Result.Success;
	}

	public override Result SetSize(long size)
	{
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b5: Unknown result type (might be due to invalid IL or missing references)
		int num = (int)BitUtil.DivideUp<long>(_length, (long)BlockSize);
		int num2 = (int)BitUtil.DivideUp<long>(size, (long)BlockSize);
		if (num == num2)
		{
			return Result.Success;
		}
		if (num == 0)
		{
			InitialBlock = Fat.Allocate(num2);
			if (InitialBlock == -1)
			{
				throw new IOException("Not enough space to resize file.");
			}
			_length = (long)num2 * (long)BlockSize;
			return Result.Success;
		}
		if (num2 == 0)
		{
			Fat.Free(InitialBlock);
			InitialBlock = -2147483648;
			_length = 0L;
			return Result.Success;
		}
		if (num2 > num)
		{
			int num3 = Fat.Allocate(num2 - num);
			if (num3 == -1)
			{
				throw new IOException("Not enough space to resize file.");
			}
			Fat.Join(InitialBlock, num3);
		}
		else
		{
			int listBlockIndex = Fat.Trim(InitialBlock, num2);
			Fat.Free(listBlockIndex);
		}
		_length = (long)num2 * (long)BlockSize;
		return Result.Success;
	}

	public override Result OperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}
}
