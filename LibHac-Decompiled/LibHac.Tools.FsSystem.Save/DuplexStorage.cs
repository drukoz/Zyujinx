using System;
using System.Runtime.CompilerServices;
using LibHac.Fs;

namespace LibHac.Tools.FsSystem.Save;

public class DuplexStorage : IStorage
{
	[field: CompilerGenerated]
	private int BlockSize
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	private IStorage BitmapStorage
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	private IStorage DataA
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	private IStorage DataB
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	private DuplexBitmap Bitmap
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

	public DuplexStorage(IStorage dataA, IStorage dataB, IStorage bitmap, int blockSize)
	{
		DataA = dataA;
		DataB = dataB;
		BitmapStorage = bitmap;
		BlockSize = blockSize;
		bitmap.GetSize(out var size).ThrowIfFailure();
		Bitmap = new DuplexBitmap(BitmapStorage, (int)(size * 8));
		DataA.GetSize(out var size2).ThrowIfFailure();
		Length = size2;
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
			int num4 = (int)(num / BlockSize);
			int num5 = (int)(num % BlockSize);
			int num6 = Math.Min(num3, BlockSize - num5);
			result = (Bitmap.Bitmap[num4] ? DataB : DataA).Read(num, destination.Slice(num2, num6));
			if (result.IsFailure())
			{
				return result.Miss();
			}
			num2 += num6;
			num += num6;
			num3 -= num6;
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
			int num4 = (int)(num / BlockSize);
			int num5 = (int)(num % BlockSize);
			int num6 = Math.Min(num3, BlockSize - num5);
			result = (Bitmap.Bitmap[num4] ? DataB : DataA).Write(num, source.Slice(num2, num6));
			if (result.IsFailure())
			{
				return result.Miss();
			}
			num2 += num6;
			num += num6;
			num3 -= num6;
		}
		return Result.Success;
	}

	public override Result Flush()
	{
		Result result = BitmapStorage.Flush();
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = DataA.Flush();
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = DataB.Flush();
		if (result.IsFailure())
		{
			return result.Miss();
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

	public void FsTrim()
	{
		DataA.GetSize(out var size).ThrowIfFailure();
		int num = (int)(size / BlockSize);
		for (int i = 0; i < num; i++)
		{
			(Bitmap.Bitmap[i] ? DataA : DataB).Slice(i * BlockSize, BlockSize).Fill(0);
		}
	}
}
