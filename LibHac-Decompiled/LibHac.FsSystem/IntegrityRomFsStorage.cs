using System;
using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.FsSrv;
using LibHac.Os;

namespace LibHac.FsSystem;

/// <summary>
/// An <see cref="T:LibHac.Fs.IStorage" /> that handles initializing a <see cref="T:LibHac.FsSystem.HierarchicalIntegrityVerificationStorage" />
/// from a RomFs.
/// </summary>
/// <remarks>Based on nnSdk 14.3.0 (FS 14.1.0)</remarks>
public class IntegrityRomFsStorage : IStorage
{
	private HierarchicalIntegrityVerificationStorage _integrityStorage;

	private FileSystemBufferManagerSet _bufferManagerSet;

	private SdkRecursiveMutex _mutex;

	private byte[] _masterHash;

	private UniqueRef<MemoryStorage> _masterHashStorage;

	public IntegrityRomFsStorage(FileSystemServer fsServer)
	{
		_integrityStorage = new HierarchicalIntegrityVerificationStorage(fsServer);
		_mutex = new SdkRecursiveMutex();
		_bufferManagerSet = new FileSystemBufferManagerSet();
	}

	public override void Dispose()
	{
		FinalizeObject();
		_masterHashStorage.Destroy();
		_integrityStorage.Dispose();
		base.Dispose();
	}

	public Result Initialize(ref HierarchicalIntegrityVerificationInformation info, Hash masterHash, ref HierarchicalIntegrityVerificationStorage.HierarchicalStorageInformation storageInfo, IBufferManager bufferManager, int maxDataCacheEntries, int maxHashCacheEntries, sbyte bufferLevel, IHash256GeneratorFactory hashGeneratorFactory)
	{
		_masterHash = SpanHelpers.AsReadOnlyByteSpan(ref masterHash).ToArray();
		_masterHashStorage.Reset(new MemoryStorage(_masterHash));
		if (!_masterHashStorage.HasValue)
		{
			return ResultFs.AllocationMemoryFailedInIntegrityRomFsStorageA.Log();
		}
		ValueSubStorage other = new ValueSubStorage(_masterHashStorage.Get, 0L, global::System.Runtime.CompilerServices.Unsafe.SizeOf<Hash>());
		try
		{
			storageInfo[0].Set(ref other);
			for (int i = 0; i < _bufferManagerSet.Buffers.Length; i++)
			{
				_bufferManagerSet.Buffers[i] = bufferManager;
			}
			Result result = _integrityStorage.Initialize(in info, ref storageInfo, _bufferManagerSet, hashGeneratorFactory, isHashSaltEnabled: false, _mutex, maxDataCacheEntries, maxHashCacheEntries, bufferLevel, isWritable: false, allowClearedBlocks: false);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			return Result.Success;
		}
		finally
		{
			((global::System.IDisposable)other).Dispose();
		}
	}

	public void FinalizeObject()
	{
		_integrityStorage.FinalizeObject();
	}

	public override Result Read(long offset, global::System.Span<byte> destination)
	{
		return _integrityStorage.Read(offset, destination);
	}

	public override Result Write(long offset, global::System.ReadOnlySpan<byte> source)
	{
		return _integrityStorage.Write(offset, source);
	}

	public override Result Flush()
	{
		return _integrityStorage.Flush();
	}

	public override Result SetSize(long size)
	{
		return ResultFs.UnsupportedSetSizeForIntegrityRomFsStorage.Log();
	}

	public override Result GetSize(out long size)
	{
		return _integrityStorage.GetSize(out size);
	}

	public override Result OperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
	{
		return _integrityStorage.OperateRange(outBuffer, operationId, offset, size, inBuffer);
	}
}
