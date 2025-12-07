using System;
using System.Buffers.Binary;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;

namespace LibHac.FsSystem;

internal struct _003CBucketTree_003EF3A4F7308956CCE4A451CBDEB3DC0C0B6A2DE9F2161BEF9B1468185E5F1478C4D__StorageNode
{
	private readonly struct Offset
	{
		private readonly long _offset;

		private readonly int _stride;

		public Offset(long offset, int stride)
		{
			_offset = offset;
			_stride = stride;
		}

		public long Get()
		{
			return _offset;
		}

		public static Offset operator ++(Offset left)
		{
			return left + 1L;
		}

		public static Offset operator --(Offset left)
		{
			return left - 1L;
		}

		public static Offset operator +(Offset left, long right)
		{
			return new Offset(left._offset + right * left._stride, left._stride);
		}

		public static Offset operator -(Offset left, long right)
		{
			return new Offset(left._offset - right * left._stride, left._stride);
		}

		public static long operator -(Offset left, Offset right)
		{
			return (left._offset - right._offset) / left._stride;
		}

		public static bool operator ==(Offset left, Offset right)
		{
			return left._offset == right._offset;
		}

		public static bool operator !=(Offset left, Offset right)
		{
			return left._offset != right._offset;
		}

		public bool Equals(Offset other)
		{
			return _offset == other._offset;
		}

		public bool Equals(object obj)
		{
			if (obj is Offset other)
			{
				return Equals(other);
			}
			return false;
		}

		public int GetHashCode()
		{
			return _offset.GetHashCode();
		}
	}

	private Offset _start;

	private int _count;

	private int _index;

	private static int NodeHeaderSize => global::System.Runtime.CompilerServices.Unsafe.SizeOf<BucketTree.NodeHeader>();

	public _003CBucketTree_003EF3A4F7308956CCE4A451CBDEB3DC0C0B6A2DE9F2161BEF9B1468185E5F1478C4D__StorageNode(long offset, long size, int count)
	{
		_start = new Offset(offset + NodeHeaderSize, (int)size);
		_count = count;
		_index = -1;
	}

	public _003CBucketTree_003EF3A4F7308956CCE4A451CBDEB3DC0C0B6A2DE9F2161BEF9B1468185E5F1478C4D__StorageNode(long size, int count)
	{
		_start = new Offset(NodeHeaderSize, (int)size);
		_count = count;
		_index = -1;
	}

	public readonly int GetIndex()
	{
		return _index;
	}

	public void Find(global::System.ReadOnlySpan<byte> buffer, long virtualAddress)
	{
		int num = _count;
		Offset offset = _start;
		while (num > 0)
		{
			int num2 = num / 2;
			Offset offset2 = offset + num2;
			if (BinaryPrimitives.ReadInt64LittleEndian(buffer.Slice((int)offset2.Get())) <= virtualAddress)
			{
				offset = offset2 + 1L;
				num -= num2 + 1;
			}
			else
			{
				num = num2;
			}
		}
		_index = (int)(offset - _start) - 1;
	}

	public Result Find([In][RequiresLocation] ref ValueSubStorage storage, long virtualAddress)
	{
		int num = _count;
		Offset offset = _start;
		while (num > 0)
		{
			int num2 = num / 2;
			Offset offset2 = offset + num2;
			long reference = 0L;
			Result result = storage.Read(offset2.Get(), SpanHelpers.AsByteSpan<long>(ref reference));
			if (result.IsFailure())
			{
				return result.Miss();
			}
			if (reference <= virtualAddress)
			{
				offset = offset2 + 1L;
				num -= num2 + 1;
			}
			else
			{
				num = num2;
			}
		}
		_index = (int)(offset - _start) - 1;
		return Result.Success;
	}
}
