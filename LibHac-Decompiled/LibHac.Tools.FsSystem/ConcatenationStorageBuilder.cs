using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using LibHac.Fs;

namespace LibHac.Tools.FsSystem;

public class ConcatenationStorageBuilder
{
	[field: CompilerGenerated]
	private List<ConcatenationStorageSegment> Segments
	{
		[CompilerGenerated]
		get;
	}

	public ConcatenationStorageBuilder()
	{
		Segments = new List<ConcatenationStorageSegment>();
	}

	public ConcatenationStorageBuilder(global::System.Collections.Generic.IEnumerable<ConcatenationStorageSegment> segments)
	{
		Segments = Enumerable.ToList<ConcatenationStorageSegment>(segments);
	}

	public void Add(IStorage storage, long offset)
	{
		Segments.Add(new ConcatenationStorageSegment(storage, offset));
	}

	public ConcatenationStorage Build()
	{
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		List<ConcatenationStorageSegment> obj = Enumerable.ToList<ConcatenationStorageSegment>((global::System.Collections.Generic.IEnumerable<ConcatenationStorageSegment>)Enumerable.OrderBy<ConcatenationStorageSegment, long>((global::System.Collections.Generic.IEnumerable<ConcatenationStorageSegment>)Segments, (Func<ConcatenationStorageSegment, long>)((ConcatenationStorageSegment x) => x.Offset)));
		List<IStorage> val = new List<IStorage>();
		long num = 0L;
		Enumerator<ConcatenationStorageSegment> enumerator = obj.GetEnumerator();
		try
		{
			while (enumerator.MoveNext())
			{
				ConcatenationStorageSegment current = enumerator.Current;
				long num2 = current.Offset - num;
				if (num2 < 0)
				{
					throw new InvalidDataException("Builder has segments that overlap.");
				}
				if (num2 > 0)
				{
					val.Add((IStorage)new NullStorage(num2));
				}
				current.Storage.GetSize(out var size).ThrowIfFailure();
				val.Add(current.Storage);
				num = current.Offset + size;
			}
		}
		finally
		{
			((global::System.IDisposable)enumerator).Dispose();
		}
		return new ConcatenationStorage((global::System.Collections.Generic.IList<IStorage>)val, leaveOpen: true);
	}
}
