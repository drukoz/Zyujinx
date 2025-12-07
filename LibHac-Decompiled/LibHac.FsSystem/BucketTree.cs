using System;
using System.Buffers.Binary;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Diag;
using LibHac.Fs;
using LibHac.Mem;
using LibHac.Os;
using LibHac.Util;

namespace LibHac.FsSystem;

/// <summary>
/// Allows searching and iterating the entries in a bucket tree data structure.
/// </summary>
/// <remarks>Based on nnSdk 16.2.0 (FS 16.0.0)</remarks>
public class BucketTree : global::System.IDisposable
{
	public struct ContinuousReadingInfo
	{
		private long _readSize;

		private int _skipCount;

		private bool _isDone;

		public readonly bool CanDo()
		{
			return _readSize != 0;
		}

		public bool CheckNeedScan()
		{
			return --_skipCount <= 0;
		}

		public readonly bool IsDone()
		{
			return _isDone;
		}

		public void Done()
		{
			_readSize = 0L;
			_isDone = true;
		}

		public readonly long GetReadSize()
		{
			return _readSize;
		}

		public void SetReadSize(long readSize)
		{
			_readSize = readSize;
		}

		public void Reset()
		{
			_readSize = 0L;
			_skipCount = 0;
			_isDone = false;
		}

		public void SetSkipCount(int count)
		{
			_skipCount = count;
		}
	}

	public interface IContinuousReadingEntry
	{
		static abstract int FragmentSizeMax { get; }

		long GetVirtualOffset();

		long GetPhysicalOffset();

		bool IsFragment();
	}

	private struct ContinuousReadingParam<TEntry> where TEntry : unmanaged, IContinuousReadingEntry
	{
		public long Offset;

		public long Size;

		public NodeHeader EntrySet;

		public int EntryIndex;

		public Offsets TreeOffsets;

		public TEntry Entry;
	}

	public struct NodeHeader
	{
		public int Index;

		public int EntryCount;

		public long OffsetEnd;

		public Result Verify(int nodeIndex, long nodeSize, long entrySize)
		{
			if (Index != nodeIndex)
			{
				return ResultFs.InvalidBucketTreeNodeIndex.Log();
			}
			if (entrySize == 0L || nodeSize < entrySize + NodeHeaderSize)
			{
				return ResultFs.InvalidSize.Log();
			}
			long num = (nodeSize - NodeHeaderSize) / entrySize;
			if (EntryCount <= 0 || num < EntryCount)
			{
				return ResultFs.InvalidBucketTreeNodeEntryCount.Log();
			}
			if (OffsetEnd < 0)
			{
				return ResultFs.InvalidBucketTreeNodeOffset.Log();
			}
			return Result.Success;
		}
	}

	[NonCopyable]
	private struct NodeBuffer : global::System.IDisposable
	{
		private MemoryResource _allocator;

		private Buffer _header;

		public void Dispose()
		{
		}

		public readonly MemoryResource GetAllocator()
		{
			return _allocator;
		}

		public bool Allocate(MemoryResource allocator, int nodeSize)
		{
			_allocator = allocator;
			_header = allocator.Allocate(nodeSize, BufferAlignment);
			return !_header.IsNull;
		}

		public void Free()
		{
			if (!_header.IsNull)
			{
				_allocator.Deallocate(ref _header, BufferAlignment);
				_header = Buffer.Empty;
			}
			_allocator = null;
		}

		public void FillZero()
		{
			if (!_header.IsNull)
			{
				_header.Span.Clear();
			}
		}

		public readonly ref NodeHeader GetHeader()
		{
			return ref global::System.Runtime.CompilerServices.Unsafe.As<byte, NodeHeader>(ref _header.Span[0]);
		}

		public readonly global::System.Span<byte> GetBuffer()
		{
			return _header.Span;
		}

		public readonly BucketTreeNode<TEntry> GetNode<TEntry>() where TEntry : unmanaged
		{
			return new BucketTreeNode<TEntry>(GetBuffer());
		}
	}

	private struct OffsetCache
	{
		public bool IsInitialized;

		public Offsets Offsets;

		public SdkMutexType Mutex;

		public OffsetCache()
		{
			Mutex = new SdkMutexType();
			IsInitialized = false;
			Offsets.StartOffset = -1L;
			Offsets.EndOffset = -1L;
		}
	}

	public struct Offsets
	{
		public long StartOffset;

		public long EndOffset;

		public readonly bool IsInclude(long offset)
		{
			if (StartOffset <= offset)
			{
				return offset < EndOffset;
			}
			return false;
		}

		public readonly bool IsInclude(long offset, long size)
		{
			if (size > 0 && StartOffset <= offset)
			{
				return size <= EndOffset - offset;
			}
			return false;
		}
	}

	public struct Header
	{
		public uint HeaderSignature;

		public uint Version;

		public int EntryCount;

		public int Reserved;

		public void Format(int entryCount)
		{
			HeaderSignature = 1381256002u;
			Version = 1u;
			EntryCount = entryCount;
			Reserved = 0;
		}

		public readonly Result Verify()
		{
			if (HeaderSignature != 1381256002)
			{
				return ResultFs.InvalidBucketTreeSignature.Log();
			}
			if (EntryCount < 0)
			{
				return ResultFs.InvalidBucketTreeEntryCount.Log();
			}
			if (Version > 1)
			{
				return ResultFs.UnsupportedVersion.Log();
			}
			return Result.Success;
		}
	}

	[Obsolete("Types with embedded references are not supported in this version of your compiler.", true)]
	[CompilerFeatureRequired("RefStructs")]
	public readonly ref struct BucketTreeNode<TEntry> where TEntry : unmanaged
	{
		private readonly global::System.Span<byte> _buffer;

		public BucketTreeNode(global::System.Span<byte> buffer)
		{
			_buffer = buffer;
		}

		public int GetCount()
		{
			return GetHeader().EntryCount;
		}

		public global::System.ReadOnlySpan<TEntry> GetArray()
		{
			return global::System.Span<TEntry>.op_Implicit(GetWritableArray());
		}

		internal global::System.Span<TEntry> GetWritableArray()
		{
			return GetWritableArray<TEntry>();
		}

		public unsafe long GetBeginOffset()
		{
			return *(long*)this.GetArray<long>()[0];
		}

		public long GetEndOffset()
		{
			return GetHeader().OffsetEnd;
		}

		public unsafe long GetL2BeginOffset()
		{
			return *(long*)this.GetArray<long>()[GetCount()];
		}

		[MethodImpl(256)]
		public global::System.ReadOnlySpan<TElement> GetArray<TElement>() where TElement : unmanaged
		{
			return global::System.Span<TElement>.op_Implicit(GetWritableArray<TElement>());
		}

		[MethodImpl(256)]
		private global::System.Span<TElement> GetWritableArray<TElement>() where TElement : unmanaged
		{
			return MemoryMarshal.Cast<byte, TElement>(_buffer.Slice(global::System.Runtime.CompilerServices.Unsafe.SizeOf<NodeHeader>()));
		}

		[MethodImpl(256)]
		internal ref NodeHeader GetHeader()
		{
			return ref global::System.Runtime.CompilerServices.Unsafe.As<byte, NodeHeader>(ref MemoryMarshal.GetReference<byte>(_buffer));
		}
	}

	[Obsolete("Types with embedded references are not supported in this version of your compiler.", true)]
	[CompilerFeatureRequired("RefStructs")]
	public ref struct Visitor
	{
		[StructLayout(2)]
		private struct EntrySetHeader
		{
			public struct EntrySetInfo
			{
				public int Index;

				public int Count;

				public long End;

				public long Start;
			}

			[FieldOffset(0)]
			public NodeHeader Header;

			[FieldOffset(0)]
			public EntrySetInfo Info;
		}

		private BucketTree _tree;

		private Offsets _treeOffsets;

		private Buffer _entry;

		private int _entryIndex;

		private int _entrySetCount;

		private EntrySetHeader _entrySet;

		/// <summary>
		/// Returns a writable reference to this <see cref="T:LibHac.FsSystem.BucketTree.Visitor" />.
		/// </summary>
		/// <remarks><para>This property allows using a <see langword="using" /> expression with <see cref="T:LibHac.FsSystem.BucketTree.Visitor" />s
		/// while still being able to pass it by reference.</para></remarks>
		/// <returns>A reference to this <see cref="T:LibHac.FsSystem.BucketTree.Visitor" />.</returns>
		[UnscopedRef]
		public ref Visitor Ref => ref this;

		public Visitor()
		{
			_tree = null;
			_entry = Buffer.Empty;
			_treeOffsets = default(Offsets);
			_entryIndex = -1;
			_entrySetCount = 0;
			_entrySet = default(EntrySetHeader);
		}

		public void Dispose()
		{
			if (!_entry.IsNull)
			{
				_tree.GetAllocator().Deallocate(ref _entry);
				_tree = null;
				_entry = Buffer.Empty;
			}
		}

		internal Result Initialize(BucketTree tree, in Offsets offsets)
		{
			if (_entry.IsNull)
			{
				_entry = tree.GetAllocator().Allocate(tree._entrySize, BufferAlignment);
				if (_entry.IsNull)
				{
					return ResultFs.BufferAllocationFailed.Log();
				}
				_tree = tree;
				_treeOffsets = offsets;
			}
			return Result.Success;
		}

		public readonly bool IsValid()
		{
			return _entryIndex >= 0;
		}

		[UnscopedRef]
		public readonly ref readonly Offsets GetTreeOffsets()
		{
			return ref _treeOffsets;
		}

		public readonly bool CanMoveNext()
		{
			if (IsValid())
			{
				if (_entryIndex + 1 >= _entrySet.Info.Count)
				{
					return _entrySet.Info.Index + 1 < _entrySetCount;
				}
				return true;
			}
			return false;
		}

		public readonly bool CanMovePrevious()
		{
			if (IsValid())
			{
				if (_entryIndex <= 0)
				{
					return _entrySet.Info.Index > 0;
				}
				return true;
			}
			return false;
		}

		public readonly ref readonly T Get<T>() where T : unmanaged
		{
			return ref MemoryMarshal.Cast<byte, T>(_entry.Span)[0];
		}

		internal Result Find(long virtualAddress)
		{
			BucketTreeNode<long> node = _tree._nodeL1.GetNode<long>();
			if (virtualAddress >= node.GetEndOffset())
			{
				return ResultFs.OutOfRange.Log();
			}
			int entrySetIndex;
			Result result;
			if (_tree.IsExistOffsetL2OnL1() && virtualAddress < node.GetBeginOffset())
			{
				int num = MemoryExtensions.BinarySearch<long, long>(node.GetArray<long>().Slice(node.GetCount()), virtualAddress);
				if (num < 0)
				{
					num = ~num - 1;
				}
				if (num < 0)
				{
					return ResultFs.OutOfRange.Log();
				}
				entrySetIndex = num;
			}
			else
			{
				int num2 = MemoryExtensions.BinarySearch<long, long>(node.GetArray<long>().Slice(0, node.GetCount()), virtualAddress);
				if (num2 < 0)
				{
					num2 = ~num2 - 1;
				}
				if (num2 < 0)
				{
					return ResultFs.OutOfRange.Log();
				}
				if (_tree.IsExistL2())
				{
					if (num2 >= _tree._offsetCount)
					{
						return ResultFs.InvalidBucketTreeNodeOffset.Log();
					}
					result = FindEntrySet(out entrySetIndex, virtualAddress, num2);
					if (result.IsFailure())
					{
						return result.Miss();
					}
				}
				else
				{
					entrySetIndex = num2;
				}
			}
			if (entrySetIndex < 0 || entrySetIndex >= _tree._entrySetCount)
			{
				return ResultFs.InvalidBucketTreeNodeOffset.Log();
			}
			result = FindEntry(virtualAddress, entrySetIndex);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			_entrySetCount = _tree._entrySetCount;
			return Result.Success;
		}

		private Result FindEntrySet(out int entrySetIndex, long virtualAddress, int nodeIndex)
		{
			long nodeSize = _tree._nodeSize;
			using PooledBuffer pooledBuffer = new PooledBuffer((int)nodeSize, 1);
			if (nodeSize <= pooledBuffer.GetSize())
			{
				return FindEntrySetWithBuffer(out entrySetIndex, virtualAddress, nodeIndex, pooledBuffer.GetBuffer());
			}
			pooledBuffer.Deallocate();
			return FindEntrySetWithoutBuffer(out entrySetIndex, virtualAddress, nodeIndex);
		}

		private Result FindEntrySetWithBuffer(out int entrySetIndex, long virtualAddress, int nodeIndex, global::System.Span<byte> buffer)
		{
			UnsafeHelpers.SkipParamInit<int>(out entrySetIndex);
			long nodeSize = _tree._nodeSize;
			long offset = (nodeIndex + 1) * nodeSize;
			Result result = _tree._nodeStorage.Read(offset, buffer.Slice(0, (int)nodeSize));
			if (result.IsFailure())
			{
				return result.Miss();
			}
			NodeHeader nodeHeader = MemoryMarshal.Cast<byte, NodeHeader>(buffer)[0];
			result = nodeHeader.Verify(nodeIndex, nodeSize, 8L);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			_003CBucketTree_003EF3A4F7308956CCE4A451CBDEB3DC0C0B6A2DE9F2161BEF9B1468185E5F1478C4D__StorageNode _003CBucketTree_003EF3A4F7308956CCE4A451CBDEB3DC0C0B6A2DE9F2161BEF9B1468185E5F1478C4D__StorageNode2 = new _003CBucketTree_003EF3A4F7308956CCE4A451CBDEB3DC0C0B6A2DE9F2161BEF9B1468185E5F1478C4D__StorageNode(8L, nodeHeader.EntryCount);
			_003CBucketTree_003EF3A4F7308956CCE4A451CBDEB3DC0C0B6A2DE9F2161BEF9B1468185E5F1478C4D__StorageNode2.Find(global::System.Span<byte>.op_Implicit(buffer), virtualAddress);
			if (_003CBucketTree_003EF3A4F7308956CCE4A451CBDEB3DC0C0B6A2DE9F2161BEF9B1468185E5F1478C4D__StorageNode2.GetIndex() < 0)
			{
				return ResultFs.InvalidBucketTreeVirtualOffset.Log();
			}
			entrySetIndex = _tree.GetEntrySetIndex(nodeHeader.Index, _003CBucketTree_003EF3A4F7308956CCE4A451CBDEB3DC0C0B6A2DE9F2161BEF9B1468185E5F1478C4D__StorageNode2.GetIndex());
			return Result.Success;
		}

		private Result FindEntrySetWithoutBuffer(out int outIndex, long virtualAddress, int nodeIndex)
		{
			UnsafeHelpers.SkipParamInit<int>(out outIndex);
			long nodeSize = _tree._nodeSize;
			long offset = nodeSize * (nodeIndex + 1);
			ref ValueSubStorage nodeStorage = ref _tree._nodeStorage;
			NodeHeader reference = default(NodeHeader);
			global::System.Runtime.CompilerServices.Unsafe.SkipInit<NodeHeader>(ref reference);
			Result result = nodeStorage.Read(offset, SpanHelpers.AsByteSpan(ref reference));
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = reference.Verify(nodeIndex, nodeSize, 8L);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			_003CBucketTree_003EF3A4F7308956CCE4A451CBDEB3DC0C0B6A2DE9F2161BEF9B1468185E5F1478C4D__StorageNode _003CBucketTree_003EF3A4F7308956CCE4A451CBDEB3DC0C0B6A2DE9F2161BEF9B1468185E5F1478C4D__StorageNode2 = new _003CBucketTree_003EF3A4F7308956CCE4A451CBDEB3DC0C0B6A2DE9F2161BEF9B1468185E5F1478C4D__StorageNode(offset, 8L, reference.EntryCount);
			result = _003CBucketTree_003EF3A4F7308956CCE4A451CBDEB3DC0C0B6A2DE9F2161BEF9B1468185E5F1478C4D__StorageNode2.Find(ref nodeStorage, virtualAddress);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			if (_003CBucketTree_003EF3A4F7308956CCE4A451CBDEB3DC0C0B6A2DE9F2161BEF9B1468185E5F1478C4D__StorageNode2.GetIndex() < 0)
			{
				return ResultFs.InvalidBucketTreeVirtualOffset.Log();
			}
			outIndex = _tree.GetEntrySetIndex(reference.Index, _003CBucketTree_003EF3A4F7308956CCE4A451CBDEB3DC0C0B6A2DE9F2161BEF9B1468185E5F1478C4D__StorageNode2.GetIndex());
			return Result.Success;
		}

		private Result FindEntry(long virtualAddress, int entrySetIndex)
		{
			long nodeSize = _tree._nodeSize;
			using PooledBuffer pooledBuffer = new PooledBuffer((int)nodeSize, 1);
			if (nodeSize <= pooledBuffer.GetSize())
			{
				return FindEntryWithBuffer(virtualAddress, entrySetIndex, pooledBuffer.GetBuffer());
			}
			pooledBuffer.Deallocate();
			return FindEntryWithoutBuffer(virtualAddress, entrySetIndex);
		}

		private Result FindEntryWithBuffer(long virtualAddress, int entrySetIndex, global::System.Span<byte> buffer)
		{
			long entrySize = _tree._entrySize;
			long nodeSize = _tree._nodeSize;
			long offset = entrySetIndex * nodeSize;
			Result result = _tree._entryStorage.Read(offset, buffer.Slice(0, (int)nodeSize));
			if (result.IsFailure())
			{
				return result.Miss();
			}
			EntrySetHeader entrySet = MemoryMarshal.Cast<byte, EntrySetHeader>(buffer)[0];
			result = entrySet.Header.Verify(entrySetIndex, nodeSize, entrySize);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			_003CBucketTree_003EF3A4F7308956CCE4A451CBDEB3DC0C0B6A2DE9F2161BEF9B1468185E5F1478C4D__StorageNode _003CBucketTree_003EF3A4F7308956CCE4A451CBDEB3DC0C0B6A2DE9F2161BEF9B1468185E5F1478C4D__StorageNode2 = new _003CBucketTree_003EF3A4F7308956CCE4A451CBDEB3DC0C0B6A2DE9F2161BEF9B1468185E5F1478C4D__StorageNode(entrySize, entrySet.Info.Count);
			_003CBucketTree_003EF3A4F7308956CCE4A451CBDEB3DC0C0B6A2DE9F2161BEF9B1468185E5F1478C4D__StorageNode2.Find(global::System.Span<byte>.op_Implicit(buffer), virtualAddress);
			if (_003CBucketTree_003EF3A4F7308956CCE4A451CBDEB3DC0C0B6A2DE9F2161BEF9B1468185E5F1478C4D__StorageNode2.GetIndex() < 0)
			{
				return ResultFs.InvalidBucketTreeVirtualOffset.Log();
			}
			int index = _003CBucketTree_003EF3A4F7308956CCE4A451CBDEB3DC0C0B6A2DE9F2161BEF9B1468185E5F1478C4D__StorageNode2.GetIndex();
			long bucketTreeEntryOffset = GetBucketTreeEntryOffset(0L, entrySize, index);
			buffer.Slice((int)bucketTreeEntryOffset, (int)entrySize).CopyTo(_entry.Span);
			_entrySet = entrySet;
			_entryIndex = index;
			return Result.Success;
		}

		private Result FindEntryWithoutBuffer(long virtualAddress, int entrySetIndex)
		{
			long entrySize = _tree._entrySize;
			long nodeSize = _tree._nodeSize;
			long num = nodeSize * entrySetIndex;
			ref ValueSubStorage entryStorage = ref _tree._entryStorage;
			EntrySetHeader reference = default(EntrySetHeader);
			global::System.Runtime.CompilerServices.Unsafe.SkipInit<EntrySetHeader>(ref reference);
			Result result = entryStorage.Read(num, SpanHelpers.AsByteSpan(ref reference));
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = reference.Header.Verify(entrySetIndex, nodeSize, entrySize);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			_003CBucketTree_003EF3A4F7308956CCE4A451CBDEB3DC0C0B6A2DE9F2161BEF9B1468185E5F1478C4D__StorageNode _003CBucketTree_003EF3A4F7308956CCE4A451CBDEB3DC0C0B6A2DE9F2161BEF9B1468185E5F1478C4D__StorageNode2 = new _003CBucketTree_003EF3A4F7308956CCE4A451CBDEB3DC0C0B6A2DE9F2161BEF9B1468185E5F1478C4D__StorageNode(num, entrySize, reference.Info.Count);
			result = _003CBucketTree_003EF3A4F7308956CCE4A451CBDEB3DC0C0B6A2DE9F2161BEF9B1468185E5F1478C4D__StorageNode2.Find(ref entryStorage, virtualAddress);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			if (_003CBucketTree_003EF3A4F7308956CCE4A451CBDEB3DC0C0B6A2DE9F2161BEF9B1468185E5F1478C4D__StorageNode2.GetIndex() < 0)
			{
				return ResultFs.InvalidBucketTreeVirtualOffset.Log();
			}
			_entryIndex = -1;
			int index = _003CBucketTree_003EF3A4F7308956CCE4A451CBDEB3DC0C0B6A2DE9F2161BEF9B1468185E5F1478C4D__StorageNode2.GetIndex();
			long bucketTreeEntryOffset = GetBucketTreeEntryOffset(num, entrySize, index);
			result = entryStorage.Read(bucketTreeEntryOffset, _entry.Span);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			_entrySet = reference;
			_entryIndex = index;
			return Result.Success;
		}

		public Result MoveNext()
		{
			if (!IsValid())
			{
				return ResultFs.OutOfRange.Log();
			}
			int num = _entryIndex + 1;
			Result result;
			if (num == _entrySet.Info.Count)
			{
				int num2 = _entrySet.Info.Index + 1;
				if (num2 >= _entrySetCount)
				{
					return ResultFs.OutOfRange.Log();
				}
				_entryIndex = -1;
				long end = _entrySet.Info.End;
				long nodeSize = _tree._nodeSize;
				long offset = num2 * nodeSize;
				result = _tree._entryStorage.Read(offset, SpanHelpers.AsByteSpan(ref _entrySet));
				if (result.IsFailure())
				{
					return result.Miss();
				}
				result = _entrySet.Header.Verify(num2, nodeSize, _tree._entrySize);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				if (_entrySet.Info.Start != end || _entrySet.Info.Start >= _entrySet.Info.End)
				{
					return ResultFs.InvalidBucketTreeEntrySetOffset.Log();
				}
				num = 0;
			}
			else
			{
				_entryIndex = -1;
			}
			long entrySize = _tree._entrySize;
			long bucketTreeEntryOffset = GetBucketTreeEntryOffset(_entrySet.Info.Index, _tree._nodeSize, entrySize, num);
			result = _tree._entryStorage.Read(bucketTreeEntryOffset, _entry.Span);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			_entryIndex = num;
			return Result.Success;
		}

		public Result MovePrevious()
		{
			if (!IsValid())
			{
				return ResultFs.OutOfRange.Log();
			}
			int num = _entryIndex;
			Result result;
			if (num == 0)
			{
				if (_entrySet.Info.Index <= 0)
				{
					return ResultFs.OutOfRange.Log();
				}
				_entryIndex = -1;
				long start = _entrySet.Info.Start;
				long nodeSize = _tree._nodeSize;
				int num2 = _entrySet.Info.Index - 1;
				long offset = num2 * nodeSize;
				result = _tree._entryStorage.Read(offset, SpanHelpers.AsByteSpan(ref _entrySet));
				if (result.IsFailure())
				{
					return result.Miss();
				}
				result = _entrySet.Header.Verify(num2, nodeSize, _tree._entrySize);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				if (_entrySet.Info.End != start || _entrySet.Info.Start >= _entrySet.Info.End)
				{
					return ResultFs.InvalidBucketTreeEntrySetOffset.Log();
				}
				num = _entrySet.Info.Count;
			}
			else
			{
				_entryIndex = -1;
			}
			num--;
			long entrySize = _tree._entrySize;
			long bucketTreeEntryOffset = GetBucketTreeEntryOffset(_entrySet.Info.Index, _tree._nodeSize, entrySize, num);
			result = _tree._entryStorage.Read(bucketTreeEntryOffset, _entry.Span);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			_entryIndex = num;
			return Result.Success;
		}

		public readonly Result ScanContinuousReading<TEntry>(out ContinuousReadingInfo info, long offset, long size) where TEntry : unmanaged, IContinuousReadingEntry
		{
			ContinuousReadingParam<TEntry> continuousReadingParam = default(ContinuousReadingParam<TEntry>);
			continuousReadingParam.Offset = offset;
			continuousReadingParam.Size = size;
			continuousReadingParam.EntrySet = _entrySet.Header;
			continuousReadingParam.EntryIndex = _entryIndex;
			continuousReadingParam.TreeOffsets = _treeOffsets;
			ContinuousReadingParam<TEntry> param = continuousReadingParam;
			_entry.Span.CopyTo(SpanHelpers.AsByteSpan(ref param.Entry));
			return _tree.ScanContinuousReading(out info, ref param);
		}
	}

	public class Builder
	{
		private NodeBuffer _l1Node;

		private NodeBuffer _l2Node;

		private NodeBuffer _entrySet;

		private ValueSubStorage _nodeStorage;

		private ValueSubStorage _entryStorage;

		private int _nodeSize;

		private int _entrySize;

		private int _entryCount;

		private int _entriesPerEntrySet;

		private int _offsetsPerNode;

		private int _currentL2OffsetIndex;

		private int _currentEntryIndex;

		private long _currentOffset;

		public Builder()
		{
			_currentOffset = -1L;
		}

		/// <summary>
		/// Initializes the bucket tree builder.
		/// </summary>
		/// <param name="allocator">The <see cref="T:LibHac.MemoryResource" /> to use for buffer allocation.</param>
		/// <param name="headerStorage">The <see cref="T:LibHac.Fs.ValueSubStorage" /> the tree's header will be written to.Must be at least the size in bytes returned by <see cref="M:LibHac.FsSystem.BucketTree.QueryHeaderStorageSize" />.</param>
		/// <param name="nodeStorage">The <see cref="T:LibHac.Fs.ValueSubStorage" /> the tree's nodes will be written to. Must be at least the size in bytes returned by <see cref="M:LibHac.FsSystem.BucketTree.QueryNodeStorageSize(System.Int64,System.Int64,System.Int32)" />.</param>
		/// <param name="entryStorage">The <see cref="T:LibHac.Fs.ValueSubStorage" /> the tree's entries will be written to. Must be at least the size in bytes returned by <see cref="M:LibHac.FsSystem.BucketTree.QueryEntryStorageSize(System.Int64,System.Int64,System.Int32)" />.</param>
		/// <param name="nodeSize">The size of each node in the bucket tree. Must be a power of 2.</param>
		/// <param name="entrySize">The size of each entry that will be stored in the bucket tree.</param>
		/// <param name="entryCount">The exact number of entries that will be added to the bucket tree.</param>
		/// <returns>The <see cref="T:LibHac.Result" /> of the operation.</returns>
		public Result Initialize(MemoryResource allocator, [In][RequiresLocation] ref ValueSubStorage headerStorage, [In][RequiresLocation] ref ValueSubStorage nodeStorage, [In][RequiresLocation] ref ValueSubStorage entryStorage, int nodeSize, int entrySize, int entryCount)
		{
			_nodeSize = nodeSize;
			_entrySize = entrySize;
			_entryCount = entryCount;
			_entriesPerEntrySet = GetEntryCount(nodeSize, entrySize);
			_offsetsPerNode = GetOffsetCount(nodeSize);
			_currentL2OffsetIndex = GetNodeL2Count(nodeSize, entrySize, entryCount);
			Header reference = default(Header);
			reference.Format(entryCount);
			Result result = headerStorage.Write(0L, global::System.Span<byte>.op_Implicit(SpanHelpers.AsByteSpan(ref reference)));
			if (result.IsFailure())
			{
				return result.Miss();
			}
			_l1Node.Allocate(allocator, nodeSize);
			_entrySet.Allocate(allocator, nodeSize);
			int entrySetCount = GetEntrySetCount(nodeSize, entrySize, entryCount);
			if (_offsetsPerNode < entrySetCount)
			{
				_l2Node.Allocate(allocator, nodeSize);
			}
			_l1Node.FillZero();
			_l2Node.FillZero();
			_entrySet.FillZero();
			_nodeStorage.Set(ref nodeStorage);
			_entryStorage.Set(ref entryStorage);
			_currentEntryIndex = 0;
			_currentOffset = -1L;
			return Result.Success;
		}

		/// <summary>
		/// Adds a new entry to the bucket tree.
		/// </summary>
		/// <typeparam name="T">The type of the entry to add. Added entries should all be the same type.</typeparam>
		/// <param name="entry">The entry to add.</param>
		/// <returns>The <see cref="T:LibHac.Result" /> of the operation.</returns>
		public Result Add<T>(in T entry) where T : unmanaged
		{
			if (_currentEntryIndex >= _entryCount)
			{
				return ResultFs.OutOfRange.Log();
			}
			long num = BinaryPrimitives.ReadInt64LittleEndian(SpanHelpers.AsReadOnlyByteSpan(ref entry));
			if (num <= _currentOffset)
			{
				return ResultFs.InvalidOffset.Log();
			}
			Result result = FinalizePreviousEntrySet(num);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			AddEntryOffset(num);
			int num2 = _currentEntryIndex % _entriesPerEntrySet;
			_entrySet.GetNode<T>().GetWritableArray()[num2] = entry;
			_currentOffset = num;
			_currentEntryIndex++;
			return Result.Success;
		}

		/// <summary>
		/// Checks if a new entry set is being started. If so, sets the end offset of the previous
		/// entry set and writes it to the output storage.
		/// </summary>
		/// <param name="endOffset">The end offset of the previous entry.</param>
		/// <returns>The <see cref="T:LibHac.Result" /> of the operation.</returns>
		private Result FinalizePreviousEntrySet(long endOffset)
		{
			int num = _currentEntryIndex / _entriesPerEntrySet - 1;
			int num2 = _currentEntryIndex % _entriesPerEntrySet;
			if (_currentEntryIndex > 0 && num2 == 0)
			{
				ref NodeHeader header = ref _entrySet.GetHeader();
				header.Index = num;
				header.EntryCount = _entriesPerEntrySet;
				header.OffsetEnd = endOffset;
				long offset = (long)_nodeSize * (long)num;
				Result result = _entryStorage.Write(offset, global::System.Span<byte>.op_Implicit(_entrySet.GetBuffer()));
				if (result.IsFailure())
				{
					return result.Miss();
				}
				_entrySet.FillZero();
				if (_currentL2OffsetIndex > _offsetsPerNode)
				{
					int num3 = _currentL2OffsetIndex / _offsetsPerNode - 2;
					if (_currentL2OffsetIndex % _offsetsPerNode == 0)
					{
						ref NodeHeader header2 = ref _l2Node.GetHeader();
						header2.Index = num3;
						header2.EntryCount = _offsetsPerNode;
						header2.OffsetEnd = endOffset;
						long offset2 = (long)_nodeSize * (long)(num3 + 1);
						result = _nodeStorage.Write(offset2, global::System.Span<byte>.op_Implicit(_l2Node.GetBuffer()));
						if (result.IsFailure())
						{
							return result.Miss();
						}
						_l2Node.FillZero();
					}
				}
			}
			return Result.Success;
		}

		/// <summary>
		/// If needed, adds a new entry set's start offset to the L1 or L2 nodes.
		/// </summary>
		/// <param name="entryOffset">The start offset of the entry being added.</param>
		private void AddEntryOffset(long entryOffset)
		{
			int num = _currentEntryIndex / _entriesPerEntrySet;
			if (_currentEntryIndex % _entriesPerEntrySet != 0)
			{
				return;
			}
			global::System.Span<long> writableArray = _l1Node.GetNode<long>().GetWritableArray();
			if (_currentL2OffsetIndex == 0)
			{
				writableArray[num] = entryOffset;
				return;
			}
			if (_currentL2OffsetIndex < _offsetsPerNode)
			{
				writableArray[_currentL2OffsetIndex] = entryOffset;
			}
			else
			{
				int num2 = _currentL2OffsetIndex / _offsetsPerNode;
				int num3 = _currentL2OffsetIndex % _offsetsPerNode;
				_l2Node.GetNode<long>().GetWritableArray()[num3] = entryOffset;
				if (num3 == 0)
				{
					writableArray[num2 - 1] = entryOffset;
				}
			}
			_currentL2OffsetIndex++;
		}

		/// <summary>
		/// Finalizes the bucket tree. Must be called after all entries are added.
		/// </summary>
		/// <param name="endOffset">The end offset of the bucket tree.</param>
		/// <returns>The <see cref="T:LibHac.Result" /> of the operation.</returns>
		public Result Finalize(long endOffset)
		{
			if (_entryCount != _currentEntryIndex)
			{
				return ResultFs.OutOfRange.Log();
			}
			if (endOffset <= _currentOffset)
			{
				return ResultFs.InvalidOffset.Log();
			}
			if (_currentOffset == -1)
			{
				return Result.Success;
			}
			Result result = FinalizePreviousEntrySet(endOffset);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			int num = _currentEntryIndex / _entriesPerEntrySet;
			int num2 = _currentEntryIndex % _entriesPerEntrySet;
			if (num2 != 0)
			{
				ref NodeHeader header = ref _entrySet.GetHeader();
				header.Index = num;
				header.EntryCount = num2;
				header.OffsetEnd = endOffset;
				long offset = (long)_nodeSize * (long)num;
				result = _entryStorage.Write(offset, global::System.Span<byte>.op_Implicit(_entrySet.GetBuffer()));
				if (result.IsFailure())
				{
					return result.Miss();
				}
			}
			int num3 = BitUtil.DivideUp<int>(_currentL2OffsetIndex, _offsetsPerNode) - 2;
			int num4 = _currentL2OffsetIndex % _offsetsPerNode;
			if (_currentL2OffsetIndex > _offsetsPerNode && (num2 != 0 || num4 != 0))
			{
				ref NodeHeader header2 = ref _l2Node.GetHeader();
				header2.Index = num3;
				header2.EntryCount = ((num4 != 0) ? num4 : _offsetsPerNode);
				header2.OffsetEnd = endOffset;
				long offset2 = (long)_nodeSize * (long)(num3 + 1);
				result = _nodeStorage.Write(offset2, global::System.Span<byte>.op_Implicit(_l2Node.GetBuffer()));
				if (result.IsFailure())
				{
					return result.Miss();
				}
			}
			ref NodeHeader header3 = ref _l1Node.GetHeader();
			header3.Index = 0;
			header3.OffsetEnd = endOffset;
			if (_currentL2OffsetIndex == 0)
			{
				header3.EntryCount = BitUtil.DivideUp<int>(_currentEntryIndex, _entriesPerEntrySet);
			}
			else
			{
				header3.EntryCount = num3 + 1;
			}
			result = _nodeStorage.Write(0L, global::System.Span<byte>.op_Implicit(_l1Node.GetBuffer()));
			if (result.IsFailure())
			{
				return result.Miss();
			}
			_currentOffset = 9223372036854775807L;
			return Result.Success;
		}
	}

	public const uint Signature = 1381256002u;

	private const int MaxVersion = 1;

	private const int NodeSizeMin = 1024;

	private const int NodeSizeMax = 524288;

	private static readonly int BufferAlignment = 8;

	private ValueSubStorage _nodeStorage;

	private ValueSubStorage _entryStorage;

	private NodeBuffer _nodeL1;

	private long _nodeSize;

	private long _entrySize;

	private int _entryCount;

	private int _offsetCount;

	private int _entrySetCount;

	private OffsetCache _offsetCache;

	private static int NodeHeaderSize => global::System.Runtime.CompilerServices.Unsafe.SizeOf<NodeHeader>();

	private static int GetEntryCount(long nodeSize, long entrySize)
	{
		return (int)((nodeSize - global::System.Runtime.CompilerServices.Unsafe.SizeOf<NodeHeader>()) / entrySize);
	}

	private static int GetOffsetCount(long nodeSize)
	{
		return (int)((nodeSize - global::System.Runtime.CompilerServices.Unsafe.SizeOf<NodeHeader>()) / 8);
	}

	private static int GetEntrySetCount(long nodeSize, long entrySize, int entryCount)
	{
		int entryCount2 = GetEntryCount(nodeSize, entrySize);
		return BitUtil.DivideUp<int>(entryCount, entryCount2);
	}

	private static int GetNodeL2Count(long nodeSize, long entrySize, int entryCount)
	{
		int offsetCount = GetOffsetCount(nodeSize);
		int entrySetCount = GetEntrySetCount(nodeSize, entrySize, entryCount);
		if (entrySetCount <= offsetCount)
		{
			return 0;
		}
		int num = BitUtil.DivideUp<int>(entrySetCount, offsetCount);
		Abort.DoAbortUnless(num <= offsetCount);
		return BitUtil.DivideUp<int>(entrySetCount - (offsetCount - (num - 1)), offsetCount);
	}

	public static int QueryHeaderStorageSize()
	{
		return global::System.Runtime.CompilerServices.Unsafe.SizeOf<Header>();
	}

	public static long QueryNodeStorageSize(long nodeSize, long entrySize, int entryCount)
	{
		if (entryCount <= 0)
		{
			return 0L;
		}
		return (1 + GetNodeL2Count(nodeSize, entrySize, entryCount)) * nodeSize;
	}

	public static long QueryEntryStorageSize(long nodeSize, long entrySize, int entryCount)
	{
		if (entryCount <= 0)
		{
			return 0L;
		}
		return GetEntrySetCount(nodeSize, entrySize, entryCount) * nodeSize;
	}

	private static long GetBucketTreeEntryOffset(long entrySetOffset, long entrySize, int entryIndex)
	{
		return entrySetOffset + global::System.Runtime.CompilerServices.Unsafe.SizeOf<NodeHeader>() + entryIndex * entrySize;
	}

	private static long GetBucketTreeEntryOffset(int entrySetIndex, long nodeSize, long entrySize, int entryIndex)
	{
		return GetBucketTreeEntryOffset(entrySetIndex * nodeSize, entrySize, entryIndex);
	}

	public BucketTree()
	{
		_offsetCache = new OffsetCache();
	}

	public void Dispose()
	{
		FinalizeObject();
		_nodeL1.Dispose();
	}

	public MemoryResource GetAllocator()
	{
		return _nodeL1.GetAllocator();
	}

	public int GetEntryCount()
	{
		return _entryCount;
	}

	public Result GetOffsets(out Offsets offsets)
	{
		UnsafeHelpers.SkipParamInit<Offsets>(out offsets);
		Result result = EnsureOffsetCache();
		if (result.IsFailure())
		{
			return result.Miss();
		}
		offsets = _offsetCache.Offsets;
		return Result.Success;
	}

	public Result Initialize(MemoryResource allocator, [In][RequiresLocation] ref ValueSubStorage nodeStorage, [In][RequiresLocation] ref ValueSubStorage entryStorage, int nodeSize, int entrySize, int entryCount)
	{
		if (entryCount <= 0)
		{
			return ResultFs.InvalidArgument.Log();
		}
		Result result = ResultFs.BufferAllocationFailed.Value;
		if (_nodeL1.Allocate(allocator, nodeSize))
		{
			result = nodeStorage.Read(0L, _nodeL1.GetBuffer());
			if (result.IsSuccess())
			{
				result = _nodeL1.GetHeader().Verify(0, nodeSize, 8L);
				if (result.IsSuccess())
				{
					int offsetCount = GetOffsetCount(nodeSize);
					int entrySetCount = GetEntrySetCount(nodeSize, entrySize, entryCount);
					BucketTreeNode<long> node = _nodeL1.GetNode<long>();
					long num = ((offsetCount >= entrySetCount || node.GetCount() >= offsetCount) ? node.GetBeginOffset() : node.GetL2BeginOffset());
					if (num == 0L && num <= node.GetBeginOffset())
					{
						long endOffset = node.GetEndOffset();
						if (num < endOffset)
						{
							_nodeStorage.Set(ref nodeStorage);
							_entryStorage.Set(ref entryStorage);
							_nodeSize = nodeSize;
							_entrySize = entrySize;
							_entryCount = entryCount;
							_offsetCount = offsetCount;
							_entrySetCount = entrySetCount;
							_offsetCache.IsInitialized = true;
							_offsetCache.Offsets.StartOffset = num;
							_offsetCache.Offsets.EndOffset = endOffset;
							return Result.Success;
						}
					}
					result = ResultFs.InvalidBucketTreeEntryOffset.Value;
				}
			}
			_nodeL1.Free();
		}
		if (result.IsFailure())
		{
			return result.Log();
		}
		return Result.Success;
	}

	public void Initialize(long nodeSize, long endOffset)
	{
		_nodeSize = nodeSize;
		_offsetCache.IsInitialized = true;
		_offsetCache.Offsets.StartOffset = 0L;
		_offsetCache.Offsets.EndOffset = endOffset;
	}

	public void FinalizeObject()
	{
		if (IsInitialized())
		{
			_nodeStorage.Dispose();
			_entryStorage.Dispose();
			_nodeL1.Free();
			_nodeSize = 0L;
			_entrySize = 0L;
			_entryCount = 0;
			_offsetCount = 0;
			_entrySetCount = 0;
			_offsetCache.IsInitialized = false;
			_offsetCache.Offsets = default(Offsets);
		}
	}

	public bool IsInitialized()
	{
		return _nodeSize > 0;
	}

	public bool IsEmpty()
	{
		return _entrySize == 0;
	}

	public Result Find(ref Visitor visitor, long virtualAddress)
	{
		if (virtualAddress < 0)
		{
			return ResultFs.InvalidOffset.Log();
		}
		if (IsEmpty())
		{
			return ResultFs.OutOfRange.Log();
		}
		Result offsets2 = GetOffsets(out var offsets);
		if (offsets2.IsFailure())
		{
			return offsets2.Miss();
		}
		offsets2 = visitor.Initialize(this, in offsets);
		if (offsets2.IsFailure())
		{
			return offsets2.Miss();
		}
		return visitor.Find(virtualAddress);
	}

	public Result InvalidateCache()
	{
		Result result = _nodeStorage.OperateRange(OperationId.InvalidateCache, 0L, 9223372036854775807L);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = _entryStorage.OperateRange(OperationId.InvalidateCache, 0L, 9223372036854775807L);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		_offsetCache.IsInitialized = false;
		return Result.Success;
	}

	private Result EnsureOffsetCache()
	{
		if (_offsetCache.IsInitialized)
		{
			return Result.Success;
		}
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _offsetCache.Mutex);
		try
		{
			if (_offsetCache.IsInitialized)
			{
				return Result.Success;
			}
			Result result = _nodeStorage.Read(0L, _nodeL1.GetBuffer());
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = _nodeL1.GetHeader().Verify(0, _nodeSize, 8L);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			BucketTreeNode<long> node = _nodeL1.GetNode<long>();
			long num = ((_offsetCount >= _entrySetCount || node.GetCount() >= _offsetCount) ? node.GetBeginOffset() : node.GetL2BeginOffset());
			if (num < 0 || num > node.GetBeginOffset())
			{
				return ResultFs.InvalidBucketTreeEntryOffset.Log();
			}
			long endOffset = node.GetEndOffset();
			if (num >= endOffset)
			{
				return ResultFs.InvalidBucketTreeEntryOffset.Log();
			}
			_offsetCache.IsInitialized = true;
			_offsetCache.Offsets.StartOffset = num;
			_offsetCache.Offsets.EndOffset = endOffset;
			return Result.Success;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	private bool IsExistL2()
	{
		return _offsetCount < _entrySetCount;
	}

	private bool IsExistOffsetL2OnL1()
	{
		if (IsExistL2())
		{
			return _nodeL1.GetHeader().EntryCount < _offsetCount;
		}
		return false;
	}

	private int GetEntrySetIndex(int nodeIndex, int offsetIndex)
	{
		return _offsetCount - _nodeL1.GetHeader().EntryCount + _offsetCount * nodeIndex + offsetIndex;
	}

	private Result ScanContinuousReading<TEntry>(out ContinuousReadingInfo info, [In][RequiresLocation] ref ContinuousReadingParam<TEntry> param) where TEntry : unmanaged, IContinuousReadingEntry
	{
		info = default(ContinuousReadingInfo);
		if (param.Size == 0L)
		{
			return Result.Success;
		}
		if (global::System.Runtime.CompilerServices.Unsafe.AsRef<TEntry>(ref param.Entry).IsFragment())
		{
			return Result.Success;
		}
		TEntry val = param.Entry;
		long num = param.Offset;
		if (val.GetVirtualOffset() > num)
		{
			return ResultFs.OutOfRange.Log();
		}
		using PooledBuffer pooledBuffer = new PooledBuffer((int)_nodeSize, 1);
		global::System.Span<byte> span = global::System.Span<byte>.Empty;
		Result size2 = _entryStorage.GetSize(out var size);
		if (size2.IsFailure())
		{
			return size2.Miss();
		}
		if (_nodeSize <= pooledBuffer.GetSize())
		{
			span = pooledBuffer.GetBuffer();
			long num2 = param.EntrySet.Index * _nodeSize;
			if (_nodeSize + num2 > size)
			{
				return ResultFs.InvalidBucketTreeNodeEntryCount.Log();
			}
			size2 = _entryStorage.Read(num2, span.Slice(0, (int)_nodeSize));
			if (size2.IsFailure())
			{
				return size2.Miss();
			}
		}
		long num3 = param.Size + num;
		long num4 = val.GetPhysicalOffset();
		long num5 = 0L;
		long num6 = 0L;
		bool flag = false;
		int i = param.EntryIndex;
		for (int entryCount = param.EntrySet.EntryCount; i < entryCount; i++)
		{
			if (num3 <= num)
			{
				break;
			}
			long virtualOffset = val.GetVirtualOffset();
			if (virtualOffset > num)
			{
				return ResultFs.InvalidIndirectEntryOffset.Log();
			}
			TEntry reference = default(TEntry);
			long num7;
			if (i + 1 < entryCount)
			{
				if (span.IsEmpty)
				{
					long bucketTreeEntryOffset = GetBucketTreeEntryOffset(param.EntrySet.Index, _nodeSize, _entrySize, i + 1);
					if (_entrySize + bucketTreeEntryOffset > size)
					{
						return ResultFs.InvalidBucketTreeEntryOffset.Log();
					}
					size2 = _entryStorage.Read(bucketTreeEntryOffset, SpanHelpers.AsByteSpan(ref reference));
					if (size2.IsFailure())
					{
						return size2.Miss();
					}
				}
				else
				{
					long bucketTreeEntryOffset2 = GetBucketTreeEntryOffset(0L, _entrySize, i + 1);
					span.Slice((int)bucketTreeEntryOffset2, (int)_entrySize).CopyTo(SpanHelpers.AsByteSpan(ref reference));
				}
				num7 = reference.GetVirtualOffset();
				if (!param.TreeOffsets.IsInclude(num7))
				{
					return ResultFs.InvalidIndirectEntryOffset.Log();
				}
			}
			else
			{
				num7 = param.EntrySet.OffsetEnd;
			}
			if (num >= num7)
			{
				return ResultFs.InvalidIndirectEntryOffset.Log();
			}
			long num8 = num7 - num;
			long num9 = num3 - num;
			long num10 = Math.Min(num9, num8);
			if (val.IsFragment())
			{
				if (num10 >= TEntry.FragmentSizeMax || num9 <= num8)
				{
					break;
				}
				num5 += num10;
			}
			else
			{
				if (num4 != val.GetPhysicalOffset())
				{
					break;
				}
				num6 += num10 + num5;
				flag = flag || num5 > 0;
				num5 = 0L;
			}
			num += num10;
			num4 += num7 - virtualOffset;
			val = reference;
		}
		if (flag)
		{
			info.SetReadSize(num6);
		}
		info.SetSkipCount(i - param.EntryIndex);
		return Result.Success;
	}
}
