using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using LibHac.Fs;

namespace LibHac.Tools.FsSystem;

public class ConcatenationStorage : IStorage
{
	private class ConcatSource
	{
		[field: CompilerGenerated]
		public IStorage Storage
		{
			[CompilerGenerated]
			get;
		}

		[field: CompilerGenerated]
		public long StartOffset
		{
			[CompilerGenerated]
			get;
		}

		[field: CompilerGenerated]
		public long Size
		{
			[CompilerGenerated]
			get;
		}

		public ConcatSource(IStorage storage, long startOffset, long length)
		{
			Storage = storage;
			StartOffset = startOffset;
			Size = length;
		}
	}

	[field: CompilerGenerated]
	private ConcatSource[] Sources
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	private long Length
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

	public ConcatenationStorage(global::System.Collections.Generic.IList<IStorage> sources, bool leaveOpen)
	{
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		Sources = new ConcatSource[((global::System.Collections.Generic.ICollection<IStorage>)sources).Count];
		LeaveOpen = leaveOpen;
		long num = 0L;
		for (int i = 0; i < ((global::System.Collections.Generic.ICollection<IStorage>)sources).Count; i++)
		{
			sources[i].GetSize(out var size).ThrowIfFailure();
			if (size < 0)
			{
				throw new ArgumentException("Sources must have an explicit length.");
			}
			Sources[i] = new ConcatSource(sources[i], num, size);
			num += size;
		}
		Length = num;
	}

	public override Result Read(long offset, global::System.Span<byte> destination)
	{
		long num = offset;
		int num2 = 0;
		int num3 = destination.Length;
		Result result = IStorage.CheckAccessRange(offset, destination.Length, Length);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		int num4 = FindSource(num);
		while (num3 > 0)
		{
			ConcatSource concatSource = Sources[num4];
			long offset2 = num - concatSource.StartOffset;
			int num5 = (int)Math.Min(concatSource.StartOffset + concatSource.Size - num, (long)num3);
			result = concatSource.Storage.Read(offset2, destination.Slice(num2, num5));
			if (result.IsFailure())
			{
				return result.Miss();
			}
			num2 += num5;
			num += num5;
			num3 -= num5;
			num4++;
		}
		return Result.Success;
	}

	public override Result Write(long offset, global::System.ReadOnlySpan<byte> source)
	{
		long num = offset;
		int num2 = 0;
		int num3 = source.Length;
		Result result = IStorage.CheckAccessRange(offset, source.Length, Length);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		int num4 = FindSource(num);
		while (num3 > 0)
		{
			ConcatSource concatSource = Sources[num4];
			long offset2 = num - concatSource.StartOffset;
			int num5 = (int)Math.Min(concatSource.StartOffset + concatSource.Size - num, (long)num3);
			result = concatSource.Storage.Write(offset2, source.Slice(num2, num5));
			if (result.IsFailure())
			{
				return result.Miss();
			}
			num2 += num5;
			num += num5;
			num3 -= num5;
			num4++;
		}
		return Result.Success;
	}

	public override Result Flush()
	{
		ConcatSource[] sources = Sources;
		for (int i = 0; i < sources.Length; i++)
		{
			Result result = sources[i].Storage.Flush();
			if (result.IsFailure())
			{
				return result.Miss();
			}
		}
		return Result.Success;
	}

	public override Result SetSize(long size)
	{
		return ResultFs.NotImplemented.Log();
	}

	public override Result GetSize(out long size)
	{
		size = Length;
		return Result.Success;
	}

	public override Result OperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public override void Dispose()
	{
		if (!LeaveOpen && Sources != null)
		{
			ConcatSource[] sources = Sources;
			for (int i = 0; i < sources.Length; i++)
			{
				sources[i]?.Storage?.Dispose();
			}
		}
		base.Dispose();
	}

	private int FindSource(long offset)
	{
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		if (offset < 0 || offset >= Length)
		{
			throw new ArgumentOutOfRangeException("offset", (object)offset, "The Storage does not contain this offset.");
		}
		int num = 0;
		int num2 = Sources.Length - 1;
		while (num <= num2)
		{
			int num3 = num + (num2 - num >> 1);
			long startOffset = Sources[num3].StartOffset;
			if (startOffset == offset)
			{
				return num3;
			}
			if (startOffset < offset)
			{
				num = num3 + 1;
			}
			else
			{
				num2 = num3 - 1;
			}
		}
		return num - 1;
	}
}
