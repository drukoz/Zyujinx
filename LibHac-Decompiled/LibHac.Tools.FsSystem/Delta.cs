using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using LibHac.Fs;

namespace LibHac.Tools.FsSystem;

public class Delta
{
	private const string Ndv0Magic = "NDV0";

	[field: CompilerGenerated]
	private IStorage OriginalStorage
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	private IStorage DeltaStorage
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public DeltaHeader Header
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	private List<DeltaSegment> Segments
	{
		[CompilerGenerated]
		get;
	} = new List<DeltaSegment>();


	public Delta(IStorage deltaStorage, IStorage originalData)
		: this(deltaStorage)
	{
		SetBaseStorage(originalData);
	}

	public Delta(IStorage deltaStorage)
	{
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ba: Unknown result type (might be due to invalid IL or missing references)
		DeltaStorage = deltaStorage;
		deltaStorage.GetSize(out var size).ThrowIfFailure();
		if (size < 64)
		{
			throw new InvalidDataException("Delta file is too small.");
		}
		Header = new DeltaHeader(deltaStorage.AsFile(OpenMode.Read));
		if (Header.Magic != "NDV0")
		{
			throw new InvalidDataException("NDV0 magic value is missing.");
		}
		long num = Header.HeaderSize + Header.BodySize;
		if (size < num)
		{
			throw new InvalidDataException($"Delta file is smaller than the header indicates. (0x{num} bytes)");
		}
		ParseDeltaStructure();
	}

	public void SetBaseStorage(IStorage baseStorage)
	{
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		OriginalStorage = baseStorage;
		baseStorage.GetSize(out var size).ThrowIfFailure();
		if (size != Header.OriginalSize)
		{
			throw new InvalidDataException($"Original file size does not match the size in the delta header. (0x{Header.OriginalSize} bytes)");
		}
	}

	public IStorage GetPatchedStorage()
	{
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		if (OriginalStorage == null)
		{
			throw new InvalidOperationException("Cannot apply a delta patch without a base file.");
		}
		List<IStorage> val = new List<IStorage>();
		Enumerator<DeltaSegment> enumerator = Segments.GetEnumerator();
		try
		{
			while (enumerator.MoveNext())
			{
				DeltaSegment current = enumerator.Current;
				IStorage storage = (current.IsInOriginal ? OriginalStorage : DeltaStorage).Slice(current.SourceOffset, current.Size);
				val.Add(storage);
			}
		}
		finally
		{
			((global::System.IDisposable)enumerator).Dispose();
		}
		return new ConcatenationStorage((global::System.Collections.Generic.IList<IStorage>)val, leaveOpen: true);
	}

	private void ParseDeltaStructure()
	{
		FileReader fileReader = new FileReader(DeltaStorage.AsFile(OpenMode.Read));
		fileReader.Position = Header.HeaderSize;
		long num = 0L;
		while (num < Header.NewSize)
		{
			ReadSegmentHeader(fileReader, out var size, out var seek);
			if (seek > 0)
			{
				DeltaSegment deltaSegment = new DeltaSegment
				{
					SourceOffset = num,
					Size = seek,
					IsInOriginal = true
				};
				Segments.Add(deltaSegment);
				num += seek;
			}
			if (size > 0)
			{
				DeltaSegment deltaSegment2 = new DeltaSegment
				{
					SourceOffset = fileReader.Position,
					Size = size,
					IsInOriginal = false
				};
				Segments.Add(deltaSegment2);
				num += size;
			}
			fileReader.Position += size;
		}
	}

	private static void ReadSegmentHeader(FileReader reader, out int size, out int seek)
	{
		byte num = reader.ReadUInt8();
		int bytes = (num & 3) + 1;
		int bytes2 = ((num >> 3) & 3) + 1;
		size = ReadInt(reader, bytes2);
		seek = ReadInt(reader, bytes);
	}

	private static int ReadInt(FileReader reader, int bytes)
	{
		return bytes switch
		{
			1 => reader.ReadUInt8(), 
			2 => reader.ReadUInt16(), 
			3 => reader.ReadUInt24(), 
			4 => reader.ReadInt32(), 
			_ => 0, 
		};
	}
}
