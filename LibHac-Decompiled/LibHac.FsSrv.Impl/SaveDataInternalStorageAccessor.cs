using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Common.FixedArrays;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.FsSystem;
using LibHac.Util;

namespace LibHac.FsSrv.Impl;

public class SaveDataInternalStorageAccessor : global::System.IDisposable
{
	public class InternalFile : InternalFileWithDigest
	{
		public InternalFile([In][RequiresLocation] ref SharedRef<IFile> file)
			: base(ref file, ref file, 1L, 1L)
		{
			//IL_000c: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}
	}

	public class InternalFileWithDigest : global::System.IDisposable
	{
		private SharedRef<IFile> _file;

		private SharedRef<IFile> _digestFile;

		private long _blockSize;

		private long _digestSize;

		public InternalFileWithDigest([In][RequiresLocation] ref SharedRef<IFile> file, [In][RequiresLocation] ref SharedRef<IFile> digestFile, long blockSize, long digestSize)
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public void Dispose()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public long GetBlockSize()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public SharedRef<IFile> GetFile()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public SharedRef<IFile> GetDigestFile()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public long GetFileSize()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public long GetDigestFileSize()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public long GetDigestSize()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}
	}

	public class PaddingFile : IFile
	{
		private long _paddingSize;

		public PaddingFile(long size)
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		protected override Result DoRead(out long bytesRead, long offset, global::System.Span<byte> destination, in ReadOption option)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		protected override Result DoWrite(long offset, global::System.ReadOnlySpan<byte> source, in WriteOption option)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		protected override Result DoFlush()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		protected override Result DoSetSize(long size)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		protected override Result DoGetSize(out long size)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		protected override Result DoOperateRange(global::System.Span<byte> outBuffer, OperationId operationId, long offset, long size, global::System.ReadOnlySpan<byte> inBuffer)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}
	}

	private SaveDataSpaceId _spaceId;

	private ulong _saveDataId;

	private Array5<SharedRef<InternalFileWithDigest>> _internalFileWithDigestArray;

	private SharedRef<IFileSystem> _internalStorageFs;

	private SharedRef<ProxyStorage> _concatenationStorage;

	private SharedRef<ProxyStorage> _concatenationDigestStorage;

	private bool _isValid;

	public SaveDataInternalStorageAccessor(SaveDataSpaceId spaceId, ulong saveDataId)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public void Dispose()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result InitializeInternalFs(ISaveDataTransferCoreInterface coreInterface, bool isTemporaryTransferSave)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result Initialize(ISaveDataTransferCoreInterface coreInterface, bool isTemporaryTransferSave, in Optional<HashSalt> hashSalt)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result InitializeForTest(in Array5<SharedRef<InternalFileWithDigest>> files)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public bool IsValid()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result Invalidate()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public SharedRef<IFileSystem> GetSaveDataInternalFileSystem()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result CommitSaveDataInternalFileSystem(bool isTemporaryTransferSave)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result OpenConcatenationStorage(ref SharedRef<IStorage> outStorage)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result CalculateThumbnailHash(ref InitialDataVersion2Detail.Hash outHash)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result OpenConcatenationSubStorage(ref SharedRef<IStorage> outStorage, long offset, long size)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result OpenConcatenationDigestStorage(ref SharedRef<IStorage> outStorage)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result OpenConcatenationDigestSubStorage(ref SharedRef<IStorage> outStorage, long offset, long size)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result GetIntegrityParam(ref IntegrityParam outParam)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result ReadSaveDataExtraData(ref SaveDataExtraData outExtraData)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result WriteSaveDataExtraData(in SaveDataExtraData extraData)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result ConvertToDigestOffsetAndSize(out long outDigestOffset, out long outDigestSize, long offset, long size)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}
}
