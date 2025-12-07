using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Common.FixedArrays;
using LibHac.Crypto;
using LibHac.Diag;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.Util;

namespace LibHac.FsSystem;

/// <summary>
/// Provides the base for an <see cref="T:LibHac.Fs.Fsa.IFileSystem" /> that can read from different partition file system files.
/// A partition file system is a simple, flat file archive that can't contain any directories. The archive has
/// two main sections: the metadata located at the start of the file, and the actual file data located directly after.
/// </summary>
/// <typeparam name="TMetaData">The type of the class used to read this file system's metadata.</typeparam>
/// <typeparam name="TFormat">A traits class that provides values used to read and build the metadata.</typeparam>
/// <typeparam name="THeader">The type of the header at the beginning of the metadata.</typeparam>
/// <typeparam name="TEntry">The type of the entries in the file table in the metadata.</typeparam>
/// <remarks>Based on nnSdk 16.2.0 (FS 16.0.0)</remarks>
public class PartitionFileSystemCore<TMetaData, TFormat, THeader, TEntry> : IFileSystem where TMetaData : PartitionFileSystemMetaCore<TFormat, THeader, TEntry>, new() where TFormat : IPartitionFileSystemFormat where THeader : unmanaged, IPartitionFileSystemHeader where TEntry : unmanaged, IPartitionFileSystemEntry
{
	/// <summary>
	/// Provides access to a file from a <see cref="T:LibHac.FsSystem.PartitionFileSystemCore`4" />.
	/// </summary>
	/// <remarks>Based on nnSdk 16.2.0 (FS 16.0.0)</remarks>
	private class PartitionFile : IFile
	{
		private TEntry _partitionEntry;

		private readonly PartitionFileSystemCore<TMetaData, TFormat, THeader, TEntry> _parent;

		private readonly OpenMode _mode;

		public PartitionFile(PartitionFileSystemCore<TMetaData, TFormat, THeader, TEntry> parent, in TEntry partitionEntry, OpenMode mode)
		{
			_partitionEntry = partitionEntry;
			_parent = parent;
			_mode = mode;
		}

		protected override Result DoWrite(long offset, global::System.ReadOnlySpan<byte> source, in WriteOption option)
		{
			bool needsAppend;
			Result result = DryWrite(out needsAppend, offset, source.Length, in option, _mode);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			if (needsAppend)
			{
				return ResultFs.UnsupportedWriteForPartitionFile.Log();
			}
			if (offset > _partitionEntry.Size)
			{
				return ResultFs.OutOfRange.Log();
			}
			if (offset + source.Length > _partitionEntry.Size)
			{
				return ResultFs.InvalidSize.Log();
			}
			return _parent._baseStorage.Write(_parent._metaDataSize + _partitionEntry.Offset + offset, source).Ret();
		}

		protected override Result DoFlush()
		{
			if (!((global::System.Enum)_mode).HasFlag((global::System.Enum)OpenMode.Write))
			{
				return Result.Success;
			}
			return _parent._baseStorage.Flush().Ret();
		}

		protected override Result DoSetSize(long size)
		{
			Result result = DrySetSize(size, _mode);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			return ResultFs.UnsupportedWriteForPartitionFile.Log();
		}

		protected override Result DoGetSize(out long size)
		{
			size = _partitionEntry.Size;
			return Result.Success;
		}

		protected override Result DoOperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
		{
			long offset2;
			long size2;
			switch (operationId)
			{
			case OperationId.InvalidateCache:
				if (!((global::System.Enum)_mode).HasFlag((global::System.Enum)OpenMode.Read))
				{
					return ResultFs.ReadUnpermitted.Log();
				}
				if (((global::System.Enum)_mode).HasFlag((global::System.Enum)OpenMode.Write))
				{
					return ResultFs.UnsupportedOperateRangeForPartitionFile.Log();
				}
				offset2 = 0L;
				size2 = 9223372036854775807L;
				break;
			case OperationId.QueryRange:
				if (offset < 0 || offset > _partitionEntry.Size)
				{
					return ResultFs.OutOfRange.Log();
				}
				if (offset + size > _partitionEntry.Size || offset + size < offset)
				{
					return ResultFs.InvalidSize.Log();
				}
				offset2 = _parent._metaDataSize + _partitionEntry.Offset + offset;
				size2 = size;
				break;
			default:
				return ResultFs.UnsupportedOperateRangeForPartitionFile.Log();
			}
			return _parent._baseStorage.OperateRange(outBuffer, operationId, offset2, size2, inBuffer).Ret();
		}

		protected override Result DoRead(out long bytesRead, long offset, global::System.Span<byte> destination, in ReadOption option)
		{
			if (this is PartitionFileSystemCore<PartitionFileSystemMeta, LibHac.FsSystem.Impl.PartitionFileSystemFormat, LibHac.FsSystem.Impl.PartitionFileSystemFormat.PartitionFileSystemHeaderImpl, LibHac.FsSystem.Impl.PartitionFileSystemFormat.PartitionEntry>.PartitionFile fs)
			{
				return DoRead(fs, out bytesRead, offset, destination, in option).Ret();
			}
			if (this is PartitionFileSystemCore<Sha256PartitionFileSystemMeta, LibHac.FsSystem.Impl.Sha256PartitionFileSystemFormat, LibHac.FsSystem.Impl.PartitionFileSystemFormat.PartitionFileSystemHeaderImpl, LibHac.FsSystem.Impl.Sha256PartitionFileSystemFormat.PartitionEntry>.PartitionFile fs2)
			{
				return DoRead(fs2, out bytesRead, offset, destination, in option).Ret();
			}
			UnsafeHelpers.SkipParamInit<long>(out bytesRead);
			Abort.DoAbort("PartitionFileSystemCore.PartitionFile type is not supported.");
			return ResultFs.NotImplemented.Log();
		}

		private static Result DoRead(PartitionFileSystemCore<Sha256PartitionFileSystemMeta, LibHac.FsSystem.Impl.Sha256PartitionFileSystemFormat, LibHac.FsSystem.Impl.PartitionFileSystemFormat.PartitionFileSystemHeaderImpl, LibHac.FsSystem.Impl.Sha256PartitionFileSystemFormat.PartitionEntry>.PartitionFile fs, out long bytesRead, long offset, global::System.Span<byte> destination, in ReadOption option)
		{
			UnsafeHelpers.SkipParamInit<long>(out bytesRead);
			Result result = fs.DryRead(out var outReadSize, offset, destination.Length, in option, fs._mode);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			long num = fs._parent._metaDataSize + fs._partitionEntry.Offset;
			long num2 = offset + outReadSize;
			long hashTargetOffset = fs._partitionEntry.HashTargetOffset;
			long num3 = hashTargetOffset + fs._partitionEntry.HashTargetSize;
			if (num2 > hashTargetOffset && num3 > offset)
			{
				if (hashTargetOffset != 0L)
				{
					return ResultFs.InvalidSha256PartitionHashTarget.Log();
				}
				if (num3 > fs._partitionEntry.Size)
				{
					return ResultFs.InvalidSha256PartitionHashTarget.Log();
				}
				long num4 = num + offset;
				if (num4 < offset)
				{
					return ResultFs.OutOfRange.Log();
				}
				global::System.Span<byte> span = stackalloc byte[32];
				Sha256Generator sha256Generator = new Sha256Generator();
				if (offset <= hashTargetOffset && num3 <= num2)
				{
					sha256Generator.Initialize();
					result = fs._parent._baseStorage.Read(num4, destination.Slice(0, (int)outReadSize));
					if (result.IsFailure())
					{
						return result.Miss();
					}
					sha256Generator.Update(global::System.Span<byte>.op_Implicit(destination.Slice((int)(hashTargetOffset - offset), fs._partitionEntry.HashTargetSize)));
					sha256Generator.GetHash(span);
				}
				else
				{
					if (hashTargetOffset > offset || num2 > num3)
					{
						return ResultFs.InvalidSha256PartitionHashTarget.Log();
					}
					int num5 = fs._partitionEntry.HashTargetSize;
					long num6 = num + hashTargetOffset;
					long num7 = outReadSize;
					int num8 = 0;
					sha256Generator.Initialize();
					global::System.Span<byte> span2 = stackalloc byte[512];
					while (num5 > 0)
					{
						int num9 = Math.Min(512, num5);
						global::System.Span<byte> span3 = span2.Slice(0, num9);
						result = fs._parent._baseStorage.Read(num6, span3);
						if (result.IsFailure())
						{
							return result.Miss();
						}
						sha256Generator.Update(global::System.Span<byte>.op_Implicit(span3));
						if (num4 <= num6 + num9 && num7 > 0)
						{
							int num10 = (int)Math.Max(num4 - num6, 0L);
							int num11 = (int)Math.Min((long)(num9 - num10), num7);
							span2.Slice(num10, num11).CopyTo(destination.Slice(num8));
							num7 -= num11;
							num8 += num11;
						}
						num5 -= num9;
						num6 += num9;
					}
					sha256Generator.GetHash(span);
				}
				if (!CryptoUtil.IsSameBytes(_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array32<byte>, byte>(in fs._partitionEntry.Hash, 32), global::System.Span<byte>.op_Implicit(span), span.Length))
				{
					destination.Slice(0, (int)outReadSize).Clear();
					return ResultFs.Sha256PartitionHashVerificationFailed.Log();
				}
			}
			else
			{
				result = fs._parent._baseStorage.Read(num + offset, destination.Slice(0, (int)outReadSize));
				if (result.IsFailure())
				{
					return result.Miss();
				}
			}
			bytesRead = outReadSize;
			return Result.Success;
		}

		private static Result DoRead(PartitionFileSystemCore<PartitionFileSystemMeta, LibHac.FsSystem.Impl.PartitionFileSystemFormat, LibHac.FsSystem.Impl.PartitionFileSystemFormat.PartitionFileSystemHeaderImpl, LibHac.FsSystem.Impl.PartitionFileSystemFormat.PartitionEntry>.PartitionFile fs, out long bytesRead, long offset, global::System.Span<byte> destination, in ReadOption option)
		{
			UnsafeHelpers.SkipParamInit<long>(out bytesRead);
			Result result = fs.DryRead(out var outReadSize, offset, destination.Length, in option, fs._mode);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = fs._parent._baseStorage.Read(fs._parent._metaDataSize + fs._partitionEntry.Offset + offset, destination.Slice(0, (int)outReadSize));
			if (result.IsFailure())
			{
				return result.Miss();
			}
			bytesRead = outReadSize;
			return Result.Success;
		}
	}

	/// <summary>
	/// Provides access to the root directory from a <see cref="T:LibHac.FsSystem.PartitionFileSystemCore`4" />.
	/// </summary>
	/// <remarks><para>A <see cref="T:LibHac.FsSystem.PartitionFileSystemCore`4" /> cannot contain any
	/// subdirectories, so a <see cref="T:LibHac.FsSystem.PartitionFileSystemCore`4.PartitionDirectory" /> will only access the root directory.</para>
	/// <para>Based on nnSdk 16.2.0 (FS 16.0.0)</para></remarks>
	private class PartitionDirectory : IDirectory
	{
		private int _currentIndex;

		private readonly PartitionFileSystemCore<TMetaData, TFormat, THeader, TEntry> _parent;

		private readonly OpenDirectoryMode _mode;

		public PartitionDirectory(PartitionFileSystemCore<TMetaData, TFormat, THeader, TEntry> parent, OpenDirectoryMode mode)
		{
			_currentIndex = 0;
			_parent = parent;
			_mode = mode;
		}

		protected override Result DoRead(out long entriesRead, global::System.Span<DirectoryEntry> entryBuffer)
		{
			if (!((global::System.Enum)_mode).HasFlag((global::System.Enum)OpenDirectoryMode.File))
			{
				entriesRead = 0L;
				return Result.Success;
			}
			int num = Math.Min(entryBuffer.Length, _parent._metaData.GetEntryCount() - _currentIndex);
			for (int i = 0; i < num; i++)
			{
				ref readonly TEntry entry = ref _parent._metaData.GetEntry(_currentIndex);
				ref DirectoryEntry reference = ref entryBuffer[i];
				reference.Type = DirectoryEntryType.File;
				TEntry val = entry;
				reference.Size = val.Size;
				U8Span value = _parent._metaData.GetEntryName(_currentIndex);
				StringUtils.Strlcpy(_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array769<byte>, byte>(ref reference.Name, 769), value, _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array769<byte>, byte>(ref reference.Name, 769).Length - 1);
				_currentIndex++;
			}
			entriesRead = num;
			return Result.Success;
		}

		protected override Result DoGetEntryCount(out long entryCount)
		{
			if (((global::System.Enum)_mode).HasFlag((global::System.Enum)OpenDirectoryMode.File))
			{
				entryCount = _parent._metaData.GetEntryCount();
			}
			else
			{
				entryCount = 0L;
			}
			return Result.Success;
		}
	}

	private IStorage _baseStorage;

	private TMetaData _metaData;

	private bool _isInitialized;

	private long _metaDataSize;

	private UniqueRef<TMetaData> _uniqueMetaData;

	private SharedRef<IStorage> _sharedStorage;

	private static global::System.ReadOnlySpan<byte> RootPath => (global::System.ReadOnlySpan<byte>)new byte[1] { 47 };

	public PartitionFileSystemCore()
	{
		_isInitialized = false;
	}

	public override void Dispose()
	{
		_sharedStorage.Destroy();
		_uniqueMetaData.Destroy();
		base.Dispose();
	}

	public Result Initialize([In][RequiresLocation] ref SharedRef<IStorage> baseStorage)
	{
		_sharedStorage.SetByCopy(ref baseStorage);
		return Initialize(_sharedStorage.Get).Ret();
	}

	public Result Initialize([In][RequiresLocation] ref SharedRef<IStorage> baseStorage, MemoryResource allocator)
	{
		_sharedStorage.SetByCopy(ref baseStorage);
		return Initialize(_sharedStorage.Get, allocator).Ret();
	}

	public Result Initialize(IStorage baseStorage)
	{
		return Initialize(baseStorage, _003CPartitionFileSystem_003EF0A78A0E7EBA9C45BFCC6B2D9964018A716D339B44D2F066D584A5DFBB45F958C__DefaultAllocatorForPartitionFileSystem.Instance).Ret();
	}

	private Result Initialize(IStorage baseStorage, MemoryResource allocator)
	{
		if (_isInitialized)
		{
			return ResultFs.PreconditionViolation.Log();
		}
		_uniqueMetaData.Reset(new TMetaData());
		if (!_uniqueMetaData.HasValue)
		{
			return ResultFs.AllocationMemoryFailedInPartitionFileSystemA.Log();
		}
		TMetaData get = _uniqueMetaData.Get;
		Result result = get.Initialize(baseStorage, allocator);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		_metaData = _uniqueMetaData.Get;
		_baseStorage = baseStorage;
		_metaDataSize = _metaData.GetMetaDataSize();
		_isInitialized = true;
		return Result.Success;
	}

	public Result Initialize(ref UniqueRef<TMetaData> metaData, [In][RequiresLocation] ref SharedRef<IStorage> baseStorage)
	{
		_uniqueMetaData.Set(ref metaData);
		return Initialize(_uniqueMetaData.Get, ref baseStorage).Ret();
	}

	public Result Initialize(TMetaData metaData, [In][RequiresLocation] ref SharedRef<IStorage> baseStorage)
	{
		if (_isInitialized)
		{
			return ResultFs.PreconditionViolation.Log();
		}
		_sharedStorage.SetByCopy(ref baseStorage);
		_baseStorage = _sharedStorage.Get;
		_metaData = metaData;
		_metaDataSize = _metaData.GetMetaDataSize();
		_isInitialized = true;
		return Result.Success;
	}

	public Result GetFileBaseOffset(out long outOffset, U8Span path)
	{
		UnsafeHelpers.SkipParamInit<long>(out outOffset);
		if (!_isInitialized)
		{
			return ResultFs.PreconditionViolation.Log();
		}
		if (path.Length == 0)
		{
			return ResultFs.PathNotFound.Log();
		}
		int entryIndex = _metaData.GetEntryIndex(path.Slice(1));
		if (entryIndex < 0)
		{
			return ResultFs.PathNotFound.Log();
		}
		long metaDataSize = _metaDataSize;
		TEntry entry = _metaData.GetEntry(entryIndex);
		outOffset = metaDataSize + entry.Offset;
		return Result.Success;
	}

	protected unsafe override Result DoGetEntryType(out DirectoryEntryType entryType, [In][RequiresLocation] ref Path path)
	{
		global::System.Runtime.CompilerServices.Unsafe.SkipInit<DirectoryEntryType>(ref entryType);
		if (!_isInitialized)
		{
			return ResultFs.PreconditionViolation.Log();
		}
		global::System.ReadOnlySpan<byte> span = path.GetString();
		if (span.At(0) != *(byte*)RootPath[0])
		{
			return ResultFs.InvalidPathFormat.Log();
		}
		if (StringUtils.Compare(RootPath, span, RootPath.Length + 1) == 0)
		{
			entryType = DirectoryEntryType.Directory;
			return Result.Success;
		}
		if (_metaData.GetEntryIndex(span.Slice(1)) >= 0)
		{
			entryType = DirectoryEntryType.File;
			return Result.Success;
		}
		return ResultFs.PathNotFound.Log();
	}

	protected override Result DoOpenFile(ref UniqueRef<IFile> outFile, [In][RequiresLocation] ref Path path, OpenMode mode)
	{
		if (!_isInitialized)
		{
			return ResultFs.PreconditionViolation.Log();
		}
		if (path.GetString().Length == 0)
		{
			return ResultFs.PathNotFound.Log();
		}
		int entryIndex = _metaData.GetEntryIndex(path.GetString().Slice(1));
		if (entryIndex < 0)
		{
			return ResultFs.PathNotFound.Log();
		}
		using UniqueRef<PartitionFile> uniqueRef = new UniqueRef<PartitionFile>(new PartitionFile(this, in _metaData.GetEntry(entryIndex), mode));
		if (!uniqueRef.HasValue)
		{
			return ResultFs.AllocationMemoryFailedInPartitionFileSystemB.Log();
		}
		outFile.Set(ref uniqueRef.Ref);
		return Result.Success;
	}

	protected override Result DoOpenDirectory(ref UniqueRef<IDirectory> outDirectory, [In][RequiresLocation] ref Path path, OpenDirectoryMode mode)
	{
		if (!_isInitialized)
		{
			return ResultFs.PreconditionViolation.Log();
		}
		if (path != RootPath)
		{
			return ResultFs.PathNotFound.Log();
		}
		using UniqueRef<PartitionDirectory> uniqueRef = new UniqueRef<PartitionDirectory>(new PartitionDirectory(this, mode));
		if (!uniqueRef.HasValue)
		{
			return ResultFs.AllocationMemoryFailedInPartitionFileSystemC.Log();
		}
		outDirectory.Set(ref uniqueRef.Ref);
		return Result.Success;
	}

	protected override Result DoCreateFile([In][RequiresLocation] ref Path path, long size, CreateFileOptions option)
	{
		return ResultFs.UnsupportedWriteForPartitionFileSystem.Log();
	}

	protected override Result DoDeleteFile([In][RequiresLocation] ref Path path)
	{
		return ResultFs.UnsupportedWriteForPartitionFileSystem.Log();
	}

	protected override Result DoCreateDirectory([In][RequiresLocation] ref Path path)
	{
		return ResultFs.UnsupportedWriteForPartitionFileSystem.Log();
	}

	protected override Result DoDeleteDirectory([In][RequiresLocation] ref Path path)
	{
		return ResultFs.UnsupportedWriteForPartitionFileSystem.Log();
	}

	protected override Result DoDeleteDirectoryRecursively([In][RequiresLocation] ref Path path)
	{
		return ResultFs.UnsupportedWriteForPartitionFileSystem.Log();
	}

	protected override Result DoCleanDirectoryRecursively([In][RequiresLocation] ref Path path)
	{
		return ResultFs.UnsupportedWriteForPartitionFileSystem.Log();
	}

	protected override Result DoRenameFile([In][RequiresLocation] ref Path currentPath, [In][RequiresLocation] ref Path newPath)
	{
		return ResultFs.UnsupportedWriteForPartitionFileSystem.Log();
	}

	protected override Result DoRenameDirectory([In][RequiresLocation] ref Path currentPath, [In][RequiresLocation] ref Path newPath)
	{
		return ResultFs.UnsupportedWriteForPartitionFileSystem.Log();
	}

	protected override Result DoCommit()
	{
		return Result.Success;
	}

	protected override Result DoCommitProvisionally(long counter)
	{
		return ResultFs.UnsupportedCommitProvisionallyForPartitionFileSystem.Log();
	}
}
