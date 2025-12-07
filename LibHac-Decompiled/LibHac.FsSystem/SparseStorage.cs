using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Fs;

namespace LibHac.FsSystem;

/// <summary>
/// Represents a sparse <see cref="T:LibHac.Fs.IStorage" /> where blocks of empty data containing all
/// zeros are not written to disk in order to save space.
/// </summary>
/// <remarks><para>The <see cref="T:LibHac.FsSystem.SparseStorage" />'s <see cref="T:LibHac.FsSystem.BucketTree" /> contains <see cref="T:LibHac.FsSystem.IndirectStorage.Entry" />
/// values describing which portions of the storage are empty. This is accomplished by using a standard
/// <see cref="T:LibHac.FsSystem.IndirectStorage" /> where the second <see cref="T:LibHac.Fs.IStorage" /> contains only zeros.</para>
/// <para>Based on nnSdk 13.4.0 (FS 13.1.0)</para></remarks>
public class SparseStorage : IndirectStorage
{
	private class ZeroStorage : IStorage
	{
		public override Result Read(long offset, global::System.Span<byte> destination)
		{
			if (destination.Length > 0)
			{
				destination.Clear();
			}
			return Result.Success;
		}

		public override Result Write(long offset, global::System.ReadOnlySpan<byte> source)
		{
			return ResultFs.UnsupportedWriteForZeroStorage.Log();
		}

		public override Result Flush()
		{
			return Result.Success;
		}

		public override Result GetSize(out long size)
		{
			size = 9223372036854775807L;
			return Result.Success;
		}

		public override Result SetSize(long size)
		{
			return ResultFs.UnsupportedSetSizeForZeroStorage.Log();
		}

		public override Result OperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
		{
			return Result.Success;
		}
	}

	private ZeroStorage _zeroStorage;

	public SparseStorage()
	{
		_zeroStorage = new ZeroStorage();
	}

	public override void Dispose()
	{
		_zeroStorage.Dispose();
		base.Dispose();
	}

	public void Initialize(long size)
	{
		GetEntryTable().Initialize(IndirectStorage.NodeSize, size);
		SetZeroStorage();
	}

	public void SetDataStorage([In][RequiresLocation] ref ValueSubStorage storage)
	{
		SetStorage(0, ref storage);
		SetZeroStorage();
	}

	private void SetZeroStorage()
	{
		SetStorage(1, _zeroStorage, 0L, 9223372036854775807L);
	}

	public override Result Read(long offset, global::System.Span<byte> destination)
	{
		if (destination.Length == 0)
		{
			return Result.Success;
		}
		if (GetEntryTable().IsEmpty())
		{
			BucketTree.Offsets offsets;
			Result offsets2 = GetEntryTable().GetOffsets(out offsets);
			if (offsets2.IsFailure())
			{
				return offsets2.Miss();
			}
			if (!offsets.IsInclude(offset, destination.Length))
			{
				return ResultFs.OutOfRange.Log();
			}
			destination.Clear();
		}
		else
		{
			OperatePerEntryClosure operatePerEntryClosure = default(OperatePerEntryClosure);
			operatePerEntryClosure.OutBuffer = destination;
			operatePerEntryClosure.Offset = offset;
			OperatePerEntryClosure closure2 = operatePerEntryClosure;
			Result result = OperatePerEntry(offset, destination.Length, enableContinuousReading: false, verifyEntryRanges: true, ref closure2, delegate(ref ValueSubStorage storage, long physicalOffset, long virtualOffset, long size, ref OperatePerEntryClosure closure)
			{
				int num = (int)(virtualOffset - closure.Offset);
				Result result2 = storage.Read(physicalOffset, closure.OutBuffer.Slice(num, (int)size));
				return result2.IsFailure() ? result2.Miss() : Result.Success;
			});
			if (result.IsFailure())
			{
				return result.Miss();
			}
		}
		return Result.Success;
	}
}
