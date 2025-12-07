using System;
using System.Runtime.CompilerServices;
using LibHac.Fs;
using LibHac.Util;

namespace LibHac.Tools.FsSystem;

public class SectorStorage : IStorage
{
	[field: CompilerGenerated]
	protected IStorage BaseStorage
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public int SectorSize
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	public int SectorCount
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		private set;
	}

	[field: CompilerGenerated]
	private long Length
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	private bool LeaveOpen
	{
		[CompilerGenerated]
		get;
	}

	public SectorStorage(IStorage baseStorage, int sectorSize, bool leaveOpen)
	{
		BaseStorage = baseStorage;
		SectorSize = sectorSize;
		baseStorage.GetSize(out var size).ThrowIfFailure();
		SectorCount = (int)BitUtil.DivideUp<long>(size, (long)SectorSize);
		Length = size;
		LeaveOpen = leaveOpen;
	}

	public override Result Read(long offset, global::System.Span<byte> destination)
	{
		ValidateSize(destination.Length, offset);
		return BaseStorage.Read(offset, destination);
	}

	public override Result Write(long offset, global::System.ReadOnlySpan<byte> source)
	{
		ValidateSize(source.Length, offset);
		return BaseStorage.Write(offset, source);
	}

	public override Result Flush()
	{
		return BaseStorage.Flush();
	}

	public override Result GetSize(out long size)
	{
		size = Length;
		return Result.Success;
	}

	public override Result SetSize(long size)
	{
		Result result = BaseStorage.SetSize(size);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = BaseStorage.GetSize(out var size2);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		SectorCount = (int)BitUtil.DivideUp<long>(size2, (long)SectorSize);
		Length = size2;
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

	/// <summary>
	/// Validates that the size is a multiple of the sector size
	/// </summary>
	protected void ValidateSize(long size, long offset)
	{
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		if (size < 0)
		{
			throw new ArgumentException("Size must be non-negative");
		}
		if (offset < 0)
		{
			throw new ArgumentException("Offset must be non-negative");
		}
		if (offset % SectorSize != 0L)
		{
			throw new ArgumentException($"Offset must be a multiple of {SectorSize}");
		}
	}
}
