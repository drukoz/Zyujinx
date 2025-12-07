using System;
using System.Collections;
using System.Runtime.CompilerServices;
using LibHac.Fs;

namespace LibHac.Tools.FsSystem.Save;

public class JournalStorage : IStorage
{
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
	public JournalMap Map
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public JournalHeader Header
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public int BlockSize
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

	public JournalStorage(IStorage baseStorage, IStorage header, JournalMapParams mapInfo, bool leaveOpen)
	{
		BaseStorage = baseStorage;
		HeaderStorage = header;
		Header = new JournalHeader(HeaderStorage);
		IStorage header2 = header.Slice(32L, 16L);
		Map = new JournalMap(header2, mapInfo);
		BlockSize = (int)Header.BlockSize;
		Length = Header.TotalSize - Header.JournalSize;
		LeaveOpen = leaveOpen;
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
		while (num3 > 0)
		{
			int virtualBlock = (int)(num / BlockSize);
			int num4 = (int)(num % BlockSize);
			long offset2 = (long)Map.GetPhysicalBlock(virtualBlock) * (long)BlockSize + num4;
			int num5 = Math.Min(num3, BlockSize - num4);
			result = BaseStorage.Read(offset2, destination.Slice(num2, num5));
			if (result.IsFailure())
			{
				return result.Miss();
			}
			num2 += num5;
			num += num5;
			num3 -= num5;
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
		while (num3 > 0)
		{
			int virtualBlock = (int)(num / BlockSize);
			int num4 = (int)(num % BlockSize);
			long offset2 = (long)Map.GetPhysicalBlock(virtualBlock) * (long)BlockSize + num4;
			int num5 = Math.Min(num3, BlockSize - num4);
			result = BaseStorage.Write(offset2, source.Slice(num2, num5));
			if (result.IsFailure())
			{
				return result.Miss();
			}
			num2 += num5;
			num += num5;
			num3 -= num5;
		}
		return Result.Success;
	}

	public override Result Flush()
	{
		return BaseStorage.Flush();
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

	public void FsTrim()
	{
		BitArray bitmap = new DuplexBitmap(Map.GetFreeBlocksStorage(), Map.Header.JournalBlockCount + Map.Header.MainDataBlockCount).Bitmap;
		for (int i = 0; i < bitmap.Length; i++)
		{
			if (bitmap[i])
			{
				BaseStorage.Fill(0, i * BlockSize, BlockSize);
			}
		}
		Map.FsTrim();
	}
}
