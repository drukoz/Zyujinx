using System;
using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Common.FixedArrays;
using LibHac.Fs;
using LibHac.Os;

namespace LibHac.FsSystem;

public class RemapStorage : IStorage
{
	private struct ControlArea
	{
		public uint Magic;

		public int Version;

		public int CountMapEntries;

		public int SegmentCount;

		public int SegmentBits;

		public Array44<byte> Reserved;
	}

	[NonCopyableDisposable]
	private struct StorageEntry
	{
		private long _offsetPhysicalNextSmall;

		private long _offsetPhysicalNextLarge;

		private ValueSubStorage _storage;

		private bool _isRegistered;

		public StorageEntry(in StorageEntry other)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public StorageEntry()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public void Dispose()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public void Initialize(long offsetPhysicalNextSmall, long offsetPhysicalNextLarge, long alignmentSmall, long alignmentLarge)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public void Set(in StorageEntry other)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public readonly bool IsRegistered()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public long GetOffsetPhysicalNextLarge()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public long GetOffsetPhysicalNextSmall()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public void SetOffsetPhysicalNextLarge(long offset)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public void SetOffsetPhysicalNextSmall(long offset)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public ref ValueSubStorage GetStorage()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public void SetStorage(in ValueSubStorage storage)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}
	}

	private delegate Result IterateMappingEntriesFunc(IStorage storage, long offset, long sizeAccess, long sizeAccessed, ref IterateMappingEntriesClosure closure);

	[Obsolete("Types with embedded references are not supported in this version of your compiler.", true)]
	[CompilerFeatureRequired("RefStructs")]
	private ref struct IterateMappingEntriesClosure
	{
		public global::System.ReadOnlySpan<byte> InBuffer;

		public global::System.Span<byte> OutBuffer;

		public OperationId OperationId;
	}

	private struct MapEntry
	{
		public long OffsetVirtual;

		public long OffsetPhysical;

		public long Size;

		public int Alignment;

		public int StorageType;
	}

	private struct MapEntryHolder
	{
		public MapEntry Entry;

		public int Index;
	}

	private struct MapIterator
	{
		private RemapStorage _remapStorage;

		private MapEntry _entry;

		private int _indexMapEntryCache;

		private int _storageType;

		private Result _lastResult;

		public MapIterator(RemapStorage remapStorage, long offset)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public bool MoveNext(long maxOffset)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public readonly ref readonly MapEntry GetMapEntry()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public readonly IStorage GetStorage()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public readonly Result GetLastResult()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}
	}

	private class MapEntryCache
	{
		private Array20<MapEntryHolder> _entries;

		private int _startIndex;

		private SdkMutex _mutex;

		public MapEntryCache()
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public bool SetMapEntry(in MapEntry entry, int index)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public bool GetMapEntry(out MapEntry outMapEntry, out int outIndexMapEntry, long offset)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public void Clear()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}
	}

	private ControlArea _controlArea;

	private ValueSubStorage _controlAreaStorage;

	private ValueSubStorage _mapEntryStorage;

	private MapEntryCache _mapEntryCache;

	private Array4<StorageEntry> _storageEntries;

	private bool _isInitialized;

	private bool _isDirty;

	public RemapStorage()
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public override void Dispose()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static long QueryMetaSize()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static long QueryEntryTableSize(int countMapUpdate)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static long GetMapUpdateCountLowerBound(long sizeEntry)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static long GetMapUpdateCountUpperBound(long sizeEntry)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static Result Format(ref ValueSubStorage storageMeta, int countMaxMaps)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result Initialize(in ValueSubStorage storageMeta, in ValueSubStorage storageEntry, long alignmentSmall, long alignmentLarge)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public void FinalizeObject()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result RegisterMap(out long outOffsetVirtual, long size, long alignment, int storageType)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public long GetEntryTableSize()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public long GetMapUpdateCount()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public long GetMapSizeMax()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public long GetAlignmentSmall()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public long GetAlignmentLarge()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public override Result Read(long offset, global::System.Span<byte> destination)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public override Result Write(long offset, global::System.ReadOnlySpan<byte> source)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public override Result Flush()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public override Result SetSize(long size)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public override Result GetSize(out long size)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public override Result OperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result InitializeStorageEntries()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result ReadMapEntry(out MapEntry outEntry, int index)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result WriteMapEntry(in MapEntry entry, int index)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private long MakeVirtualOffset(long higherBits, long lowerBits)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private long GetVirtualOffsetLowerBitsMask()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private long GetVirtualOffsetHigherBitsMask()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private long GetMapEntriesCountMax()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result RegisterMapCore(long offset, long sizeNew, long sizeOld, long alignment, int storageType)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result MakeMapEntry(out MapEntry outMapEntry, ref StorageEntry storageEntry, ref ControlArea controlArea, long offset, long size, long alignment, int storageType)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result AddMapEntries(global::System.ReadOnlySpan<MapEntry> mapEntries)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result IterateMappingEntries(long offset, long size, IterateMappingEntriesFunc func, ref IterateMappingEntriesClosure closure)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private ref MapEntryCache GetCache(long offset)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private void ClearAllCaches()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}
}
