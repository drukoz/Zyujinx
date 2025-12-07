using System;
using System.Buffers;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.FsSystem;
using LibHac.Util;

namespace LibHac.Tools.FsSystem;

internal class CompressedStorage : IStorage
{
	public struct Entry
	{
		public long VirtualOffset;

		public long PhysicalOffset;

		public CompressionType CompressionType;

		public sbyte CompressionLevel;

		public uint PhysicalSize;
	}

	public static readonly int NodeSize = 16384;

	private readonly BucketTree _bucketTree;

	private ValueSubStorage _dataStorage;

	public static long QueryEntryStorageSize(int entryCount)
	{
		return BucketTree.QueryEntryStorageSize(NodeSize, global::System.Runtime.CompilerServices.Unsafe.SizeOf<Entry>(), entryCount);
	}

	public static long QueryNodeStorageSize(int entryCount)
	{
		return BucketTree.QueryNodeStorageSize(NodeSize, global::System.Runtime.CompilerServices.Unsafe.SizeOf<Entry>(), entryCount);
	}

	public CompressedStorage()
	{
		_bucketTree = new BucketTree();
		_dataStorage = new ValueSubStorage();
	}

	public Result Initialize(MemoryResource allocatorForBucketTree, [In][RequiresLocation] ref ValueSubStorage dataStorage, [In][RequiresLocation] ref ValueSubStorage nodeStorage, [In][RequiresLocation] ref ValueSubStorage entryStorage, int bucketTreeEntryCount)
	{
		Result result = _bucketTree.Initialize(allocatorForBucketTree, ref nodeStorage, ref entryStorage, NodeSize, global::System.Runtime.CompilerServices.Unsafe.SizeOf<Entry>(), bucketTreeEntryCount);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		_dataStorage.Set(ref dataStorage);
		return Result.Success;
	}

	public override Result Read(long offset, global::System.Span<byte> destination)
	{
		Result offsets2 = _bucketTree.GetOffsets(out var offsets);
		if (offsets2.IsFailure())
		{
			return offsets2.Miss();
		}
		if (!offsets.IsInclude(offset, destination.Length))
		{
			return ResultFs.OutOfRange.Log();
		}
		using (BucketTree.Visitor visitor = new BucketTree.Visitor())
		{
			offsets2 = _bucketTree.Find(ref visitor.Ref, offset);
			if (offsets2.IsFailure())
			{
				return offsets2.Miss();
			}
			long virtualOffset = visitor.Get<Entry>().VirtualOffset;
			if (virtualOffset < 0 || !offsets.IsInclude(virtualOffset))
			{
				return ResultFs.UnexpectedInCompressedStorageA.Log();
			}
			long num = offset;
			long num2 = offset + destination.Length;
			byte[] buffer2 = null;
			byte[] buffer3 = null;
			long num6;
			for (; num < num2; num += num6)
			{
				Entry entry = visitor.Get<Entry>();
				long virtualOffset2 = entry.VirtualOffset;
				if (virtualOffset2 > num)
				{
					return ResultFs.UnexpectedInCompressedStorageA.Log();
				}
				long num3;
				if (visitor.CanMoveNext())
				{
					offsets2 = visitor.MoveNext();
					if (offsets2.IsFailure())
					{
						return offsets2.Miss();
					}
					num3 = visitor.Get<Entry>().VirtualOffset;
					if (!offsets.IsInclude(num3))
					{
						return ResultFs.UnexpectedInCompressedStorageA.Log();
					}
				}
				else
				{
					num3 = offsets.EndOffset;
				}
				if (num >= num3)
				{
					return ResultFs.UnexpectedInCompressedStorageA.Log();
				}
				long num4 = num - virtualOffset2;
				long num5 = num3 - virtualOffset2;
				num6 = Math.Min(num2 - num, num5 - num4);
				global::System.Span<byte> span = destination.Slice((int)(num - offset), (int)num6);
				if (entry.CompressionType == CompressionType.Lz4)
				{
					EnsureBufferSize(ref buffer2, (int)entry.PhysicalSize);
					EnsureBufferSize(ref buffer3, (int)num5);
					global::System.Span<byte> span2 = MemoryExtensions.AsSpan<byte>(buffer2, 0, (int)entry.PhysicalSize);
					global::System.Span<byte> dec = MemoryExtensions.AsSpan<byte>(buffer3, 0, (int)num5);
					offsets2 = _dataStorage.Read(entry.PhysicalOffset, span2);
					if (offsets2.IsFailure())
					{
						return offsets2.Miss();
					}
					Lz4.Decompress(global::System.Span<byte>.op_Implicit(span2), dec);
					dec.Slice((int)num4, (int)num6).CopyTo(span);
				}
				else if (entry.CompressionType == CompressionType.None)
				{
					offsets2 = _dataStorage.Read(entry.PhysicalOffset + num4, span);
					if (offsets2.IsFailure())
					{
						return offsets2.Miss();
					}
				}
				else if (entry.CompressionType == CompressionType.Zeroed)
				{
					span.Clear();
				}
			}
			if (buffer3 != null)
			{
				ArrayPool<byte>.Shared.Return(buffer3, false);
			}
			if (buffer2 != null)
			{
				ArrayPool<byte>.Shared.Return(buffer2, false);
			}
			return Result.Success;
		}
		[CompilerGenerated]
		static void EnsureBufferSize(ref byte[] buffer, int requiredSize)
		{
			if (buffer == null || buffer.Length < requiredSize)
			{
				if (buffer != null)
				{
					ArrayPool<byte>.Shared.Return(buffer, false);
				}
				buffer = ArrayPool<byte>.Shared.Rent(requiredSize);
			}
		}
	}

	public override Result Write(long offset, global::System.ReadOnlySpan<byte> source)
	{
		return ResultFs.UnsupportedWriteForCompressedStorage.Log();
	}

	public override Result Flush()
	{
		return Result.Success;
	}

	public override Result SetSize(long size)
	{
		return ResultFs.UnsupportedSetSizeForIndirectStorage.Log();
	}

	public override Result GetSize(out long size)
	{
		UnsafeHelpers.SkipParamInit<long>(out size);
		BucketTree.Offsets offsets;
		Result offsets2 = _bucketTree.GetOffsets(out offsets);
		if (offsets2.IsFailure())
		{
			return offsets2.Miss();
		}
		size = offsets.EndOffset;
		return Result.Success;
	}

	public override Result OperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}
}
