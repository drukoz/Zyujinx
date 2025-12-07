using System;
using System.IO;
using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Fsa;

namespace LibHac.Tools.FsSystem.Save;

public class SaveDataFile : IFile
{
	[field: CompilerGenerated]
	private AllocationTableStorage BaseStorage
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	private U8String Path
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	private HierarchicalSaveFileTable FileTable
	{
		[CompilerGenerated]
		get;
	}

	[field: CompilerGenerated]
	private long Size
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	private OpenMode Mode
	{
		[CompilerGenerated]
		get;
	}

	public SaveDataFile(AllocationTableStorage baseStorage, U8Span path, HierarchicalSaveFileTable fileTable, long size, OpenMode mode)
	{
		Mode = mode;
		BaseStorage = baseStorage;
		Path = path.ToU8String();
		FileTable = fileTable;
		Size = size;
	}

	protected override Result DoRead(out long bytesRead, long offset, global::System.Span<byte> destination, in ReadOption option)
	{
		UnsafeHelpers.SkipParamInit<long>(out bytesRead);
		Result result = DryRead(out var outReadSize, offset, destination.Length, in option, Mode);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (outReadSize == 0L)
		{
			bytesRead = 0L;
			return Result.Success;
		}
		result = BaseStorage.Read(offset, destination.Slice(0, (int)outReadSize));
		if (result.IsFailure())
		{
			return result.Miss();
		}
		bytesRead = outReadSize;
		return Result.Success;
	}

	protected override Result DoWrite(long offset, global::System.ReadOnlySpan<byte> source, in WriteOption option)
	{
		Result result = DryWrite(out var needsAppend, offset, source.Length, in option, Mode);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (needsAppend)
		{
			result = DoSetSize(offset + source.Length);
			if (result.IsFailure())
			{
				return result.Miss();
			}
		}
		result = BaseStorage.Write(offset, source);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (option.HasFlushFlag())
		{
			return Flush();
		}
		return Result.Success;
	}

	protected override Result DoFlush()
	{
		return BaseStorage.Flush();
	}

	protected override Result DoGetSize(out long size)
	{
		size = Size;
		return Result.Success;
	}

	protected override Result DoSetSize(long size)
	{
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0057: Unknown result type (might be due to invalid IL or missing references)
		if (size < 0)
		{
			throw new ArgumentOutOfRangeException("size");
		}
		if (Size == size)
		{
			return Result.Success;
		}
		Result result = BaseStorage.SetSize(size);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (!FileTable.TryOpenFile(Path, out var fileInfo))
		{
			throw new FileNotFoundException();
		}
		fileInfo.StartBlock = BaseStorage.InitialBlock;
		fileInfo.Length = size;
		FileTable.AddFile(Path, ref fileInfo);
		Size = size;
		return Result.Success;
	}

	protected override Result DoOperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
	{
		return ResultFs.NotImplemented.Log();
	}
}
