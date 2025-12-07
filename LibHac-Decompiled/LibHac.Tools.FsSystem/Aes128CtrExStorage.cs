using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Fs;
using LibHac.FsSystem;

namespace LibHac.Tools.FsSystem;

public class Aes128CtrExStorage : Aes128CtrStorage
{
	[StructLayout(0, Size = 16)]
	public struct Entry
	{
		public long Offset;

		public int Reserved;

		public int Generation;
	}

	public static readonly int NodeSize = 16384;

	private readonly object _locker = new object();

	[field: CompilerGenerated]
	private BucketTree Table
	{
		[CompilerGenerated]
		get;
	} = new BucketTree();


	public Aes128CtrExStorage(IStorage baseStorage, SubStorage nodeStorage, SubStorage entryStorage, int entryCount, byte[] key, byte[] counter, bool leaveOpen)
		: base(baseStorage, key, counter, leaveOpen)
	{
		nodeStorage.GetSize(out var size).ThrowIfFailure();
		entryStorage.GetSize(out var size2).ThrowIfFailure();
		ValueSubStorage nodeStorage2 = new ValueSubStorage(nodeStorage, 0L, size);
		try
		{
			ValueSubStorage entryStorage2 = new ValueSubStorage(entryStorage, 0L, size2);
			try
			{
				if (entryCount == 0)
				{
					Table.Initialize(NodeSize, 0L);
				}
				else
				{
					Table.Initialize(new ArrayPoolMemoryResource(), ref nodeStorage2, ref entryStorage2, NodeSize, global::System.Runtime.CompilerServices.Unsafe.SizeOf<Entry>(), entryCount).ThrowIfFailure();
				}
			}
			finally
			{
				((global::System.IDisposable)entryStorage2).Dispose();
			}
		}
		finally
		{
			((global::System.IDisposable)nodeStorage2).Dispose();
		}
	}

	public override Result Read(long offset, global::System.Span<byte> destination)
	{
		if (destination.Length == 0)
		{
			return Result.Success;
		}
		Result offsets2 = Table.GetOffsets(out var offsets);
		if (offsets2.IsFailure())
		{
			return offsets2.Miss();
		}
		if (!offsets.IsInclude(offset, destination.Length))
		{
			return ResultFs.OutOfRange.Log();
		}
		using BucketTree.Visitor visitor = new BucketTree.Visitor();
		offsets2 = Table.Find(ref visitor.Ref, offset);
		if (offsets2.IsFailure())
		{
			return offsets2.Miss();
		}
		long num = offset;
		int num2 = 0;
		int num3 = destination.Length;
		while (num3 > 0)
		{
			Entry entry = visitor.Get<Entry>();
			long num4;
			if (visitor.CanMoveNext())
			{
				offsets2 = visitor.MoveNext();
				if (offsets2.IsFailure())
				{
					return offsets2.Miss();
				}
				num4 = visitor.Get<Entry>().Offset;
				if (!offsets.IsInclude(num4))
				{
					return ResultFs.InvalidIndirectEntryOffset.Log();
				}
			}
			else
			{
				num4 = offsets.EndOffset;
			}
			int num5 = (int)Math.Min(num4 - num, (long)num3);
			lock (_locker)
			{
				UpdateCounterSubsection((uint)entry.Generation);
				offsets2 = base.Read(num, destination.Slice(num2, num5));
				if (offsets2.IsFailure())
				{
					return offsets2.Miss();
				}
			}
			num2 += num5;
			num += num5;
			num3 -= num5;
		}
		return Result.Success;
	}

	public override Result Write(long offset, global::System.ReadOnlySpan<byte> source)
	{
		return ResultFs.UnsupportedWriteForAesCtrCounterExtendedStorage.Log();
	}

	public override Result Flush()
	{
		return Result.Success;
	}

	private void UpdateCounterSubsection(uint value)
	{
		Counter[7] = (byte)value;
		Counter[6] = (byte)(value >> 8);
		Counter[5] = (byte)(value >> 16);
		Counter[4] = (byte)(value >> 24);
	}
}
