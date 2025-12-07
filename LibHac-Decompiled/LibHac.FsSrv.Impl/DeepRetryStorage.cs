using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Common.FixedArrays;
using LibHac.Crypto;
using LibHac.Diag;
using LibHac.Fs;
using LibHac.FsSystem;
using LibHac.Ncm;
using LibHac.Os;

namespace LibHac.FsSrv.Impl;

public class DeepRetryStorage : IStorage
{
	private struct DataStorageContext
	{
		private Hash _digest;

		private ulong _programId;

		private StorageId _storageId;

		private bool _isValid;

		public DataStorageContext()
		{
			_digest = default(Hash);
			_programId = 0uL;
			_storageId = StorageId.None;
			_isValid = false;
		}

		public DataStorageContext(in Hash digest, ulong programId, StorageId storageId)
		{
			_digest = digest;
			_programId = programId;
			_storageId = storageId;
			_isValid = true;
		}

		public readonly bool IsValid()
		{
			return _isValid;
		}

		public readonly Hash GetDigest()
		{
			return _digest;
		}

		public readonly ulong GetProgramIdValue()
		{
			return _programId;
		}

		public readonly StorageId GetStorageId()
		{
			return _storageId;
		}
	}

	private AsynchronousAccessStorage _asyncStorage;

	private SharedRef<IAsynchronousAccessSplitter> _accessSplitter;

	private SharedRef<IRomFileSystemAccessFailureManager> _parent;

	private UniqueRef<IUniqueLock> _mountCountLock;

	private DataStorageContext _dataStorageContext;

	private bool _deepRetryEnabled;

	private ReaderWriterLock _readWriteLock;

	private FileSystemServer _fsServer;

	public DeepRetryStorage([In][RequiresLocation] ref SharedRef<IStorage> baseStorage, [In][RequiresLocation] ref SharedRef<IAsynchronousAccessSplitter> accessSplitter, [In][RequiresLocation] ref SharedRef<IRomFileSystemAccessFailureManager> parent, ref UniqueRef<IUniqueLock> mountCountSemaphore, bool deepRetryEnabled, FileSystemServer fsServer)
	{
		_asyncStorage = new AsynchronousAccessStorage(ref baseStorage, accessSplitter.Get);
		_accessSplitter = SharedRef<IAsynchronousAccessSplitter>.CreateCopy(ref accessSplitter);
		_parent = SharedRef<IRomFileSystemAccessFailureManager>.CreateCopy(ref parent);
		_mountCountLock = UniqueRef<IUniqueLock>.Create(ref mountCountSemaphore);
		_dataStorageContext = new DataStorageContext();
		_deepRetryEnabled = deepRetryEnabled;
		_readWriteLock = new ReaderWriterLock(fsServer.Hos.Os);
		_fsServer = fsServer;
	}

	public DeepRetryStorage([In][RequiresLocation] ref SharedRef<IStorage> baseStorage, [In][RequiresLocation] ref SharedRef<IAsynchronousAccessSplitter> accessSplitter, [In][RequiresLocation] ref SharedRef<IRomFileSystemAccessFailureManager> parent, ref UniqueRef<IUniqueLock> mountCountSemaphore, in Hash hash, ulong programId, StorageId storageId, FileSystemServer fsServer)
	{
		_asyncStorage = new AsynchronousAccessStorage(ref baseStorage, accessSplitter.Get);
		_accessSplitter = SharedRef<IAsynchronousAccessSplitter>.CreateCopy(ref accessSplitter);
		_parent = SharedRef<IRomFileSystemAccessFailureManager>.CreateCopy(ref parent);
		_mountCountLock = UniqueRef<IUniqueLock>.Create(ref mountCountSemaphore);
		_dataStorageContext = new DataStorageContext(in hash, programId, storageId);
		_deepRetryEnabled = true;
		_readWriteLock = new ReaderWriterLock(fsServer.Hos.Os);
		_fsServer = fsServer;
	}

	public override void Dispose()
	{
		_readWriteLock.Dispose();
		_mountCountLock.Destroy();
		_parent.Destroy();
		_accessSplitter.Destroy();
		_asyncStorage.Dispose();
		base.Dispose();
	}

	public override Result Read(long offset, global::System.Span<byte> destination)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public override Result Write(long offset, global::System.ReadOnlySpan<byte> source)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public override Result Flush()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public override Result SetSize(long size)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public override Result GetSize(out long size)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public override Result OperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	private Result InvalidateCacheOnStorage(bool remount)
	{
		Abort.DoAbortUnless(_deepRetryEnabled);
		Result result;
		using (new UniqueLock<ReaderWriterLock>(_readWriteLock))
		{
			if (!remount || !_dataStorageContext.IsValid())
			{
				result = _asyncStorage.OperateRange(default(global::System.Span<byte>), OperationId.InvalidateCache, 0L, 9223372036854775807L, default(global::System.ReadOnlySpan<byte>));
				result.IgnoreResult();
				result = Result.Success;
			}
			else
			{
				SharedRef<IStorage> baseStorage = default(SharedRef<IStorage>);
				try
				{
					using SharedRef<IAsynchronousAccessSplitter> sharedRef = default(SharedRef<IAsynchronousAccessSplitter>);
					Result result2 = Result.Success;
					Hash outNcaDigest = default(Hash);
					for (int i = 0; i < 2; i++)
					{
						result2 = _parent.Get.OpenDataStorageCore(ref baseStorage.Ref, ref sharedRef.Ref, ref outNcaDigest, _dataStorageContext.GetProgramIdValue(), _dataStorageContext.GetStorageId());
						if (!ResultFs.DataCorrupted.Includes(result2))
						{
							break;
						}
					}
					if (result2.IsFailure())
					{
						result = result2.Miss();
					}
					else
					{
						Hash digest = _dataStorageContext.GetDigest();
						if (!CryptoUtil.IsSameBytes(_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array32<byte>, byte>(in digest.Value, 32), _003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array32<byte>, byte>(in outNcaDigest.Value, 32), outNcaDigest.Value.Length))
						{
							result = ResultFs.NcaDigestInconsistent.Log();
						}
						else
						{
							_accessSplitter.SetByMove(ref sharedRef.Ref);
							_asyncStorage.SetBaseStorage(ref baseStorage, _accessSplitter.Get);
							result = Result.Success;
						}
					}
				}
				finally
				{
					((global::System.IDisposable)baseStorage).Dispose();
				}
			}
		}
		return result;
	}

	private void AcquireReaderLockForCacheInvalidation(ref SharedLock<ReaderWriterLock> outReaderLock)
	{
		outReaderLock.Reset(_readWriteLock);
	}
}
