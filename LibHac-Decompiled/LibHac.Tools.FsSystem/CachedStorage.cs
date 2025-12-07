using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using LibHac.Fs;

namespace LibHac.Tools.FsSystem;

public class CachedStorage : IStorage
{
	private class CacheBlock
	{
		[field: CompilerGenerated]
		public long Index
		{
			[CompilerGenerated]
			get;
			[CompilerGenerated]
			set;
		}

		[field: CompilerGenerated]
		public byte[] Buffer
		{
			[CompilerGenerated]
			get;
			[CompilerGenerated]
			set;
		}

		[field: CompilerGenerated]
		public int Length
		{
			[CompilerGenerated]
			get;
			[CompilerGenerated]
			set;
		}

		[field: CompilerGenerated]
		public bool Dirty
		{
			[CompilerGenerated]
			get;
			[CompilerGenerated]
			set;
		}
	}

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
	private long Length
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	private bool LeaveOpen
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	private LinkedList<CacheBlock> Blocks
	{
		[CompilerGenerated]
		get;
	} = new LinkedList<CacheBlock>();


	[field: CompilerGenerated]
	private Dictionary<long, LinkedListNode<CacheBlock>> BlockDict
	{
		[CompilerGenerated]
		get;
	} = new Dictionary<long, LinkedListNode<CacheBlock>>();


	public CachedStorage(IStorage baseStorage, int blockSize, int cacheSize, bool leaveOpen)
	{
		BaseStorage = baseStorage;
		BlockSize = blockSize;
		LeaveOpen = leaveOpen;
		BaseStorage.GetSize(out var size).ThrowIfFailure();
		Length = size;
		for (int i = 0; i < cacheSize; i++)
		{
			CacheBlock cacheBlock = new CacheBlock
			{
				Buffer = new byte[blockSize],
				Index = -1L
			};
			Blocks.AddLast(cacheBlock);
		}
	}

	public CachedStorage(SectorStorage baseStorage, int cacheSize, bool leaveOpen)
		: this(baseStorage, baseStorage.SectorSize, cacheSize, leaveOpen)
	{
	}

	public override Result Read(long offset, global::System.Span<byte> destination)
	{
		long num = destination.Length;
		long num2 = offset;
		int num3 = 0;
		Result result = IStorage.CheckAccessRange(offset, destination.Length, Length);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		lock (Blocks)
		{
			while (num > 0)
			{
				long blockIndex = num2 / BlockSize;
				int num4 = (int)(num2 % BlockSize);
				CacheBlock block = GetBlock(blockIndex);
				int num5 = (int)Math.Min(num, (long)(BlockSize - num4));
				MemoryExtensions.AsSpan<byte>(block.Buffer, num4, num5).CopyTo(destination.Slice(num3));
				num3 += num5;
				num2 += num5;
				num -= num5;
			}
		}
		return Result.Success;
	}

	public override Result Write(long offset, global::System.ReadOnlySpan<byte> source)
	{
		long num = source.Length;
		long num2 = offset;
		int num3 = 0;
		Result result = IStorage.CheckAccessRange(offset, source.Length, Length);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		lock (Blocks)
		{
			while (num > 0)
			{
				long blockIndex = num2 / BlockSize;
				int num4 = (int)(num2 % BlockSize);
				CacheBlock block = GetBlock(blockIndex);
				int num5 = (int)Math.Min(num, (long)(BlockSize - num4));
				source.Slice(num3, num5).CopyTo(MemoryExtensions.AsSpan<byte>(block.Buffer, num4));
				block.Dirty = true;
				num3 += num5;
				num2 += num5;
				num -= num5;
			}
		}
		return Result.Success;
	}

	public override Result Flush()
	{
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		lock (Blocks)
		{
			Enumerator<CacheBlock> enumerator = Blocks.GetEnumerator();
			try
			{
				while (enumerator.MoveNext())
				{
					CacheBlock current = enumerator.Current;
					FlushBlock(current);
				}
			}
			finally
			{
				((global::System.IDisposable)enumerator).Dispose();
			}
		}
		return BaseStorage.Flush();
	}

	public override Result GetSize(out long size)
	{
		size = Length;
		return Result.Success;
	}

	public override Result SetSize(long size)
	{
		Result result = BaseStorage.SetSize(size);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = BaseStorage.GetSize(out var size2);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		Length = size2;
		return Result.Success;
	}

	public override Result OperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public override void Dispose()
	{
		if (!LeaveOpen)
		{
			BaseStorage?.Dispose();
		}
		base.Dispose();
	}

	private CacheBlock GetBlock(long blockIndex)
	{
		LinkedListNode<CacheBlock> val = default(LinkedListNode<CacheBlock>);
		if (BlockDict.TryGetValue(blockIndex, ref val))
		{
			if (Blocks.First != val)
			{
				Blocks.Remove(val);
				Blocks.AddFirst(val);
			}
			return val.Value;
		}
		val = Blocks.Last ?? new LinkedListNode<CacheBlock>(new CacheBlock
		{
			Buffer = new byte[BlockSize],
			Index = -1L
		});
		FlushBlock(val.Value);
		CacheBlock value = val.Value;
		Blocks.RemoveLast();
		if (value.Index != -1)
		{
			BlockDict.Remove(value.Index);
		}
		FlushBlock(value);
		ReadBlock(value, blockIndex);
		Blocks.AddFirst(val);
		BlockDict.Add(blockIndex, val);
		return value;
	}

	private void ReadBlock(CacheBlock block, long index)
	{
		long num = index * BlockSize;
		int num2 = BlockSize;
		if (Length != -1)
		{
			num2 = (int)Math.Min(Length - num, (long)num2);
		}
		BaseStorage.Read(num, MemoryExtensions.AsSpan<byte>(block.Buffer, 0, num2)).ThrowIfFailure();
		block.Length = num2;
		block.Index = index;
		block.Dirty = false;
	}

	private void FlushBlock(CacheBlock block)
	{
		if (block.Dirty)
		{
			long offset = block.Index * BlockSize;
			BaseStorage.Write(offset, global::System.Span<byte>.op_Implicit(MemoryExtensions.AsSpan<byte>(block.Buffer, 0, block.Length))).ThrowIfFailure();
			block.Dirty = false;
		}
	}
}
