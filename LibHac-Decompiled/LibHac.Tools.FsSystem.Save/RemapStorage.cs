using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using LibHac.Fs;

namespace LibHac.Tools.FsSystem.Save;

public class RemapStorage : IStorage
{
	private const int MapEntryLength = 32;

	[field: CompilerGenerated]
	private IStorage BaseStorage
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	private IStorage HeaderStorage
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	private IStorage MapEntryStorage
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	private bool LeaveOpen
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	private RemapHeader Header
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public MapEntry[] MapEntries
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public RemapSegment[] Segments
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	/// <summary>
	/// Creates a new <see cref="T:LibHac.Tools.FsSystem.Save.RemapStorage" />
	/// </summary>
	/// <param name="storage">A <see cref="T:LibHac.Fs.IStorage" /> of the main data of the RemapStream.
	/// The <see cref="T:LibHac.Tools.FsSystem.Save.RemapStorage" /> object assumes complete ownership of the Storage.</param>
	/// <param name="header">The header for this RemapStorage.</param>
	/// <param name="mapEntries">The remapping entries for this RemapStorage.</param>
	/// <param name="leaveOpen"><see langword="true" /> to leave the storage open after the <see cref="T:LibHac.Tools.FsSystem.Save.RemapStorage" /> object is disposed; otherwise, <see langword="false" />.</param>
	public RemapStorage(IStorage storage, IStorage header, IStorage mapEntries, bool leaveOpen)
	{
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Expected O, but got Unknown
		BaseStorage = storage;
		HeaderStorage = header;
		MapEntryStorage = mapEntries;
		Header = new RemapHeader(HeaderStorage);
		MapEntries = new MapEntry[Header.MapEntryCount];
		BinaryReader reader = new BinaryReader(MapEntryStorage.AsStream());
		for (int i = 0; i < Header.MapEntryCount; i++)
		{
			MapEntries[i] = new MapEntry(reader);
		}
		LeaveOpen = leaveOpen;
		Segments = InitSegments(Header, MapEntries);
	}

	public override Result Read(long offset, global::System.Span<byte> destination)
	{
		if (destination.Length == 0)
		{
			return Result.Success;
		}
		MapEntry mapEntry = GetMapEntry(offset);
		long num = offset;
		int num2 = 0;
		int num3 = destination.Length;
		while (num3 > 0)
		{
			long num4 = num - mapEntry.VirtualOffset;
			int num5 = (int)Math.Min(mapEntry.VirtualOffsetEnd - num, (long)num3);
			BaseStorage.Read(mapEntry.PhysicalOffset + num4, destination.Slice(num2, num5));
			num2 += num5;
			num += num5;
			num3 -= num5;
			if (num >= mapEntry.VirtualOffsetEnd)
			{
				mapEntry = mapEntry.Next;
			}
		}
		return Result.Success;
	}

	public override Result Write(long offset, global::System.ReadOnlySpan<byte> source)
	{
		if (source.Length == 0)
		{
			return Result.Success;
		}
		MapEntry mapEntry = GetMapEntry(offset);
		long num = offset;
		int num2 = 0;
		int num3 = source.Length;
		while (num3 > 0)
		{
			long num4 = num - mapEntry.VirtualOffset;
			int num5 = (int)Math.Min(mapEntry.VirtualOffsetEnd - num, (long)num3);
			Result result = BaseStorage.Write(mapEntry.PhysicalOffset + num4, source.Slice(num2, num5));
			if (result.IsFailure())
			{
				return result.Miss();
			}
			num2 += num5;
			num += num5;
			num3 -= num5;
			if (num >= mapEntry.VirtualOffsetEnd)
			{
				mapEntry = mapEntry.Next;
			}
		}
		return Result.Success;
	}

	public override Result Flush()
	{
		return BaseStorage.Flush();
	}

	public override Result SetSize(long size)
	{
		return ResultFs.UnsupportedSetSizeForHierarchicalIntegrityVerificationStorage.Log();
	}

	public override Result GetSize(out long size)
	{
		size = -1L;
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

	public IStorage GetBaseStorage()
	{
		return BaseStorage;
	}

	public IStorage GetHeaderStorage()
	{
		return HeaderStorage;
	}

	public IStorage GetMapEntryStorage()
	{
		return MapEntryStorage;
	}

	private static RemapSegment[] InitSegments(RemapHeader header, MapEntry[] mapEntries)
	{
		RemapSegment[] array = new RemapSegment[header.MapSegmentCount];
		int i = 0;
		for (int j = 0; j < header.MapSegmentCount; j++)
		{
			RemapSegment remapSegment = new RemapSegment();
			remapSegment.Entries.Add(mapEntries[i]);
			remapSegment.Offset = mapEntries[i].VirtualOffset;
			mapEntries[i].Segment = remapSegment;
			for (i++; i < mapEntries.Length && mapEntries[i - 1].VirtualOffsetEnd == mapEntries[i].VirtualOffset; i++)
			{
				mapEntries[i].Segment = remapSegment;
				mapEntries[i - 1].Next = mapEntries[i];
				remapSegment.Entries.Add(mapEntries[i]);
			}
			remapSegment.Length = remapSegment.Entries[remapSegment.Entries.Count - 1].VirtualOffsetEnd - remapSegment.Entries[0].VirtualOffset;
			array[j] = remapSegment;
		}
		return array;
	}

	private MapEntry GetMapEntry(long offset)
	{
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		int segmentFromVirtualOffset = GetSegmentFromVirtualOffset(offset);
		if (segmentFromVirtualOffset < Segments.Length)
		{
			Enumerator<MapEntry> enumerator = Segments[segmentFromVirtualOffset].Entries.GetEnumerator();
			try
			{
				while (enumerator.MoveNext())
				{
					MapEntry current = enumerator.Current;
					if (current.VirtualOffsetEnd > offset)
					{
						return current;
					}
				}
			}
			finally
			{
				((global::System.IDisposable)enumerator).Dispose();
			}
		}
		throw new ArgumentOutOfRangeException("offset");
	}

	public int GetSegmentFromVirtualOffset(long virtualOffset)
	{
		return (int)((ulong)virtualOffset >> 64 - Header.SegmentBits);
	}

	public long GetOffsetFromVirtualOffset(long virtualOffset)
	{
		return virtualOffset & GetOffsetMask();
	}

	public long ToVirtualOffset(int segment, long offset)
	{
		long num = (segment << 64 - Header.SegmentBits) & GetSegmentMask();
		long num2 = offset & GetOffsetMask();
		return num | num2;
	}

	private long GetOffsetMask()
	{
		return (1L << 64 - Header.SegmentBits) - 1;
	}

	private long GetSegmentMask()
	{
		return ~GetOffsetMask();
	}

	public void FsTrim()
	{
		int num = Header.MapEntryCount * 32;
		long start = Enumerable.Max<MapEntry>((global::System.Collections.Generic.IEnumerable<MapEntry>)MapEntries, (Func<MapEntry, long>)((MapEntry x) => x.PhysicalOffsetEnd));
		MapEntryStorage.Slice(num).Fill(0);
		BaseStorage.Slice(start).Fill(0);
	}
}
