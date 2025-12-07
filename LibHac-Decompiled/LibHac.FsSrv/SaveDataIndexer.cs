using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Common.FixedArrays;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.Fs.Shim;
using LibHac.FsSrv.Sf;
using LibHac.Kvdb;
using LibHac.Os;
using LibHac.Sf;
using LibHac.Util;

namespace LibHac.FsSrv;

/// <summary>
/// Indexes metadata for persistent save data stored on disk, holding key-value pairs of types
/// <see cref="T:LibHac.Fs.SaveDataAttribute" /> and <see cref="T:LibHac.FsSrv.SaveDataIndexerValue" /> respectively.
/// </summary>
/// <remarks>
/// Each <see cref="T:LibHac.FsSrv.SaveDataIndexer" /> manages one to two save data spaces.
/// Each save data space is identified by a <see cref="T:LibHac.Fs.SaveDataSpaceId" />,
/// and has its own unique storage location on disk.
/// <para>Based on nnSdk 13.4.0 (FS 13.1.0)</para>
/// </remarks>
public class SaveDataIndexer : ISaveDataIndexer, global::System.IDisposable
{
	private delegate void SaveDataValueTransform(ref SaveDataIndexerValue value, global::System.ReadOnlySpan<byte> updateData);

	/// <summary>
	/// Mounts the storage for a <see cref="T:LibHac.FsSrv.SaveDataIndexer" />, and unmounts the storage
	/// when the <see cref="T:LibHac.FsSrv.SaveDataIndexer.ScopedMount" /> is disposed;
	/// </summary>
	/// <remarks>Based on nnSdk 13.4.0 (FS 13.1.0)</remarks>
	[Obsolete("Types with embedded references are not supported in this version of your compiler.", true)]
	[CompilerFeatureRequired("RefStructs")]
	[NonCopyableDisposable]
	private ref struct ScopedMount
	{
		private Array16<byte> _mountName;

		private bool _isMounted;

		private FileSystemClient _fsClient;

		public ScopedMount(FileSystemClient fsClient)
		{
			_mountName = default(Array16<byte>);
			_isMounted = false;
			_fsClient = fsClient;
		}

		public void Dispose()
		{
			if (_isMounted)
			{
				_fsClient.Unmount(new U8Span(_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array16<byte>, byte>(in _mountName, 16)));
				_isMounted = false;
			}
		}

		public Result Mount(global::System.ReadOnlySpan<byte> mountName, SaveDataSpaceId spaceId, ulong saveDataId)
		{
			StringUtils.Strlcpy(_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array16<byte>, byte>(ref _mountName, 16), mountName, _mountName.Length);
			_fsClient.DisableAutoSaveDataCreation();
			Result result = _fsClient.MountSystemSaveData(new U8Span(_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array16<byte>, byte>(in _mountName, 16)), spaceId, saveDataId);
			if (result.IsFailure())
			{
				if (ResultFs.TargetNotFound.Includes(result))
				{
					result = _fsClient.CreateSystemSaveData(spaceId, saveDataId, 0uL, 786432L, 786432L, SaveDataFlags.None);
					if (result.IsFailure())
					{
						return result.Miss();
					}
					result = _fsClient.MountSystemSaveData(new U8Span(_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array16<byte>, byte>(in _mountName, 16)), spaceId, saveDataId);
					if (result.IsFailure())
					{
						return result.Miss();
					}
				}
				else
				{
					if (ResultFs.SignedSystemPartitionDataCorrupted.Includes(result))
					{
						return result;
					}
					if (!ResultFs.DataCorrupted.Includes(result))
					{
						return result;
					}
					if (spaceId == SaveDataSpaceId.SdSystem)
					{
						return result;
					}
					result = _fsClient.DeleteSaveData(spaceId, saveDataId);
					if (result.IsFailure())
					{
						return result.Miss();
					}
					result = _fsClient.CreateSystemSaveData(spaceId, saveDataId, 0uL, 786432L, 786432L, SaveDataFlags.None);
					if (result.IsFailure())
					{
						return result.Miss();
					}
					result = _fsClient.MountSystemSaveData(new U8Span(_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array16<byte>, byte>(in _mountName, 16)), spaceId, saveDataId);
					if (result.IsFailure())
					{
						return result.Miss();
					}
				}
			}
			_isMounted = true;
			return Result.Success;
		}
	}

	/// <summary>
	/// Iterates through all the save data indexed in a <see cref="T:LibHac.FsSrv.SaveDataIndexer" />.
	/// </summary>
	/// <remarks>Based on nnSdk 13.4.0 (FS 13.1.0)</remarks>
	private class Reader : SaveDataInfoReaderImpl, ISaveDataInfoReader, global::System.IDisposable
	{
		private readonly SaveDataIndexer _indexer;

		private FlatMapKeyValueStore<SaveDataAttribute>.Iterator _iterator;

		private readonly int _handle;

		public Reader(SaveDataIndexer indexer)
		{
			_indexer = indexer;
			_iterator = indexer.GetBeginIterator();
			_handle = indexer.GetHandle();
		}

		public void Dispose()
		{
			_indexer.UnregisterReader();
		}

		public Result Read(out long readCount, OutBuffer saveDataInfoBuffer)
		{
			UnsafeHelpers.SkipParamInit<long>(out readCount);
			UniqueLockRef<SdkMutexType> scopedLock = _indexer.GetScopedLock();
			try
			{
				if (_handle != _indexer.GetHandle())
				{
					return ResultFs.InvalidHandle.Log();
				}
				global::System.Span<SaveDataInfo> span = saveDataInfoBuffer.AsSpan<SaveDataInfo>();
				int num = 0;
				while (!_iterator.IsEnd() && num < span.Length)
				{
					ref SaveDataAttribute key = ref _iterator.Get().Key;
					ref SaveDataIndexerValue value = ref _iterator.GetValue<SaveDataIndexerValue>();
					GenerateSaveDataInfo(out span[num], in key, in value);
					_iterator.Next();
					num++;
				}
				readCount = num;
				return Result.Success;
			}
			finally
			{
				scopedLock.Dispose();
			}
		}

		public void Fix(in SaveDataAttribute key)
		{
			if (_handle == _indexer.GetHandle())
			{
				_indexer.FixIterator(ref _iterator, in key);
			}
		}
	}

	private class ReaderAccessor : global::System.IDisposable
	{
		private WeakRef<Reader> _reader;

		public ReaderAccessor([In][RequiresLocation] ref SharedRef<Reader> reader)
		{
			_reader = new WeakRef<Reader>(ref reader);
		}

		public void Dispose()
		{
			_reader.Destroy();
		}

		public bool IsExpired()
		{
			return _reader.Expired;
		}

		public SharedRef<Reader> Lock()
		{
			return _reader.Lock();
		}
	}

	private const int KvDatabaseCapacity = 4224;

	private const int KvDatabaseReservedEntryCount = 128;

	private const int SaveDataAvailableSize = 786432;

	private const int SaveDataJournalSize = 786432;

	private const long LastPublishedIdFileSize = 8L;

	private const int MaxPathLength = 48;

	private Array48<byte> _mountName;

	private ulong _indexerSaveDataId;

	private SaveDataSpaceId _spaceId;

	private MemoryResource _memoryResource;

	private MemoryResource _bufferMemoryResource;

	private FlatMapKeyValueStore<SaveDataAttribute> _kvDatabase;

	private SdkMutexType _mutex;

	private bool _isInitialized;

	private bool _isLoaded;

	private ulong _lastPublishedId;

	private int _handle;

	private LinkedList<ReaderAccessor> _openReaders;

	private bool _isDelayedReaderUnregistrationRequired;

	private FileSystemClient _fsClient;

	private static global::System.ReadOnlySpan<byte> LastPublishedIdFileName => (global::System.ReadOnlySpan<byte>)new byte[15]
	{
		108, 97, 115, 116, 80, 117, 98, 108, 105, 115,
		104, 101, 100, 73, 100
	};

	private static global::System.ReadOnlySpan<byte> MountDelimiter => (global::System.ReadOnlySpan<byte>)new byte[2] { 58, 47 };

	public SaveDataIndexer(FileSystemClient fsClient, U8Span mountName, SaveDataSpaceId spaceId, ulong saveDataId, MemoryResource memoryResource)
	{
		_indexerSaveDataId = saveDataId;
		_spaceId = spaceId;
		_memoryResource = memoryResource;
		_bufferMemoryResource = memoryResource;
		_kvDatabase = new FlatMapKeyValueStore<SaveDataAttribute>();
		_mutex = new SdkMutexType();
		_isInitialized = false;
		_isLoaded = false;
		_handle = 1;
		_openReaders = new LinkedList<ReaderAccessor>();
		_isDelayedReaderUnregistrationRequired = false;
		StringUtils.Copy(_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array48<byte>, byte>(ref _mountName, 48), mountName);
		_fsClient = fsClient;
	}

	public void Dispose()
	{
		_kvDatabase?.Dispose();
	}

	private static void MakeLastPublishedIdSaveFilePath(global::System.Span<byte> buffer, global::System.ReadOnlySpan<byte> mountName)
	{
		U8StringBuilder sb = new U8StringBuilder(buffer);
		_ = ref sb.Append(mountName);
		_ = ref sb.Append(MountDelimiter);
		_ = ref sb.Append(LastPublishedIdFileName);
	}

	private static void MakeRootPath(global::System.Span<byte> buffer, global::System.ReadOnlySpan<byte> mountName)
	{
		U8StringBuilder sb = new U8StringBuilder(buffer);
		_ = ref sb.Append(mountName);
		_ = ref sb.Append(MountDelimiter);
	}

	/// <summary>
	/// Generates a <see cref="T:LibHac.Fs.SaveDataInfo" /> from the provided <see cref="T:LibHac.Fs.SaveDataAttribute" /> and <see cref="T:LibHac.FsSrv.SaveDataIndexerValue" />.
	/// </summary>
	/// <param name="info">When this method returns, contains the generated <see cref="T:LibHac.Fs.SaveDataInfo" />.</param>
	/// <param name="key">The key used to generate the <see cref="T:LibHac.Fs.SaveDataInfo" />.</param>
	/// <param name="value">The value used to generate the <see cref="T:LibHac.Fs.SaveDataInfo" />.</param>
	public static void GenerateSaveDataInfo(out SaveDataInfo info, in SaveDataAttribute key, in SaveDataIndexerValue value)
	{
		info = new SaveDataInfo
		{
			SaveDataId = value.SaveDataId,
			SpaceId = value.SpaceId,
			Size = value.Size,
			State = value.State,
			StaticSaveDataId = key.StaticSaveDataId,
			ProgramId = key.ProgramId,
			Type = key.Type,
			UserId = key.UserId,
			Index = key.Index,
			Rank = key.Rank
		};
	}

	public UniqueLockRef<SdkMutexType> GetScopedLock()
	{
		return new UniqueLockRef<SdkMutexType>(ref _mutex);
	}

	/// <summary>
	/// Initializes <see cref="F:LibHac.FsSrv.SaveDataIndexer._kvDatabase" /> and ensures that the indexer's save data is created.
	/// Does nothing if this <see cref="T:LibHac.FsSrv.SaveDataIndexer" /> has already been initialized.
	/// </summary>
	/// <returns>The <see cref="T:LibHac.Result" /> of the operation.</returns>
	private Result TryInitializeDatabase()
	{
		if (_isInitialized)
		{
			return Result.Success;
		}
		using ScopedMount scopedMount = new ScopedMount(_fsClient);
		Result result = scopedMount.Mount(_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array48<byte>, byte>(in _mountName, 48), _spaceId, _indexerSaveDataId);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		global::System.Span<byte> span = stackalloc byte[48];
		MakeRootPath(span, _003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array48<byte>, byte>(in _mountName, 48));
		result = _kvDatabase.Initialize(_fsClient, new U8Span(global::System.Span<byte>.op_Implicit(span)), 4224, _memoryResource, _bufferMemoryResource);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		_isInitialized = true;
		return Result.Success;
	}

	/// <summary>
	/// Ensures that the database file exists and loads any existing entries.
	/// Does nothing if the database has already been loaded and <paramref name="forceLoad" /> is <see langword="true" />.
	/// </summary>
	/// <param name="forceLoad">If <see langword="true" />, forces the database to be reloaded,
	/// even it it was already loaded previously.</param>
	/// <returns>The <see cref="T:LibHac.Result" /> of the operation.</returns>
	private Result TryLoadDatabase(bool forceLoad)
	{
		if (forceLoad)
		{
			_isLoaded = false;
		}
		if (_isLoaded)
		{
			return Result.Success;
		}
		using ScopedMount scopedMount = new ScopedMount(_fsClient);
		Result result = scopedMount.Mount(_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array48<byte>, byte>(in _mountName, 48), _spaceId, _indexerSaveDataId);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = _kvDatabase.Load();
		if (result.IsFailure())
		{
			return result.Miss();
		}
		bool flag = false;
		global::System.Span<byte> span = stackalloc byte[48];
		MakeLastPublishedIdSaveFilePath(span, _003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array48<byte>, byte>(in _mountName, 48));
		try
		{
			result = _fsClient.OpenFile(out var handle, new U8Span(global::System.Span<byte>.op_Implicit(span)), OpenMode.Read);
			if (result.IsFailure())
			{
				if (!ResultFs.PathNotFound.Includes(result))
				{
					return result;
				}
				result = _fsClient.CreateFile(new U8Span(global::System.Span<byte>.op_Implicit(span)), 8L);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				result = _fsClient.OpenFile(out handle, new U8Span(global::System.Span<byte>.op_Implicit(span)), OpenMode.Read);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				flag = true;
			}
			try
			{
				if (!flag)
				{
					result = _fsClient.ReadFile(handle, 0L, SpanHelpers.AsByteSpan<ulong>(ref _lastPublishedId));
					if (result.IsFailure())
					{
						return result.Miss();
					}
				}
				else
				{
					_lastPublishedId = 0uL;
				}
				_isLoaded = true;
				return Result.Success;
			}
			finally
			{
				_fsClient.CloseFile(handle);
			}
		}
		finally
		{
			if (flag)
			{
				_fsClient.CommitSaveData(new U8Span(_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array48<byte>, byte>(in _mountName, 48))).IgnoreResult();
			}
		}
	}

	public Result Publish(out ulong saveDataId, in SaveDataAttribute key)
	{
		UnsafeHelpers.SkipParamInit<ulong>(out saveDataId);
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			Result result = TryInitializeDatabase();
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = TryLoadDatabase(forceLoad: false);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			SaveDataIndexerValue reference = default(SaveDataIndexerValue);
			if (_kvDatabase.Get(out var _, in key, SpanHelpers.AsByteSpan(ref reference)).IsSuccess())
			{
				return ResultFs.AlreadyExists.Log();
			}
			_lastPublishedId++;
			ulong lastPublishedId = _lastPublishedId;
			SaveDataIndexerValue saveDataIndexerValue = default(SaveDataIndexerValue);
			saveDataIndexerValue.SaveDataId = lastPublishedId;
			reference = saveDataIndexerValue;
			result = _kvDatabase.Set(in key, global::System.Span<byte>.op_Implicit(SpanHelpers.AsByteSpan(ref reference)));
			if (result.IsFailure())
			{
				_lastPublishedId--;
				return result;
			}
			result = FixReader(in key);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			saveDataId = reference.SaveDataId;
			return Result.Success;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public Result PutStaticSaveDataIdIndex(in SaveDataAttribute key)
	{
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			Result result = TryInitializeDatabase();
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = TryLoadDatabase(forceLoad: false);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			FlatMapKeyValueStore<SaveDataAttribute>.Iterator beginIterator = _kvDatabase.GetBeginIterator();
			while (!beginIterator.IsEnd())
			{
				if (beginIterator.GetValue<SaveDataIndexerValue>().SaveDataId == key.StaticSaveDataId)
				{
					return ResultFs.AlreadyExists.Log();
				}
				beginIterator.Next();
			}
			SaveDataIndexerValue saveDataIndexerValue = default(SaveDataIndexerValue);
			saveDataIndexerValue.SaveDataId = key.StaticSaveDataId;
			SaveDataIndexerValue reference = saveDataIndexerValue;
			result = _kvDatabase.Set(in key, SpanHelpers.AsReadOnlyByteSpan(ref reference));
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = FixReader(in key);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			return Result.Success;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public bool IsRemainedReservedOnly()
	{
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			return _kvDatabase.Count >= 4096;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public Result Delete(ulong saveDataId)
	{
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			Result result = TryInitializeDatabase();
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = TryLoadDatabase(forceLoad: false);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			FlatMapKeyValueStore<SaveDataAttribute>.Iterator beginIterator = _kvDatabase.GetBeginIterator();
			while (true)
			{
				if (beginIterator.IsEnd())
				{
					return ResultFs.TargetNotFound.Log();
				}
				if (beginIterator.GetValue<SaveDataIndexerValue>().SaveDataId == saveDataId)
				{
					break;
				}
				beginIterator.Next();
			}
			SaveDataAttribute key = beginIterator.Get().Key;
			result = _kvDatabase.Delete(in key);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = FixReader(in key);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			return Result.Success;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public Result Commit()
	{
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			Result result = TryInitializeDatabase();
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = TryLoadDatabase(forceLoad: false);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			using ScopedMount scopedMount = new ScopedMount(_fsClient);
			result = scopedMount.Mount(_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array48<byte>, byte>(in _mountName, 48), _spaceId, _indexerSaveDataId);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = _kvDatabase.Save();
			if (result.IsFailure())
			{
				return result.Miss();
			}
			global::System.Span<byte> span = stackalloc byte[48];
			MakeLastPublishedIdSaveFilePath(span, _003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array48<byte>, byte>(in _mountName, 48));
			result = _fsClient.OpenFile(out var handle, new U8Span(global::System.Span<byte>.op_Implicit(span)), OpenMode.Write);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			bool flag = false;
			try
			{
				FileSystemClient fsClient = _fsClient;
				FileHandle handle2 = handle;
				long offset = 0L;
				global::System.ReadOnlySpan<byte> source = global::System.Span<byte>.op_Implicit(SpanHelpers.AsByteSpan<ulong>(ref _lastPublishedId));
				WriteOption option = WriteOption.None;
				result = fsClient.WriteFile(handle2, offset, source, in option);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				result = _fsClient.FlushFile(handle);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				_fsClient.CloseFile(handle);
				flag = true;
				return _fsClient.CommitSaveData(new U8Span(_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array48<byte>, byte>(in _mountName, 48)));
			}
			finally
			{
				if (!flag)
				{
					_fsClient.CloseFile(handle);
				}
			}
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public Result Rollback()
	{
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			Result result = TryInitializeDatabase();
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = TryLoadDatabase(forceLoad: true);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			UpdateHandle();
			return Result.Success;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public Result Reset()
	{
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			if (_isLoaded)
			{
				_isLoaded = false;
			}
			Result result = _fsClient.DeleteSaveData(_indexerSaveDataId);
			if (result.IsSuccess() || ResultFs.TargetNotFound.Includes(result))
			{
				UpdateHandle();
			}
			return result;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public Result Get(out SaveDataIndexerValue value, in SaveDataAttribute key)
	{
		UnsafeHelpers.SkipParamInit<SaveDataIndexerValue>(out value);
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			Result result = TryInitializeDatabase();
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = TryLoadDatabase(forceLoad: false);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = _kvDatabase.Get(out var _, in key, SpanHelpers.AsByteSpan(ref value));
			if (result.IsFailure())
			{
				return ResultFs.TargetNotFound.LogConverted(result);
			}
			return Result.Success;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public unsafe Result SetSpaceId(ulong saveDataId, SaveDataSpaceId spaceId)
	{
		return UpdateValueBySaveDataId(saveDataId, delegate(ref SaveDataIndexerValue value, global::System.ReadOnlySpan<byte> data)
		{
			value.SpaceId = *(SaveDataSpaceId*)data[0];
		}, SpanHelpers.AsReadOnlyByteSpan(ref spaceId));
	}

	public Result SetSize(ulong saveDataId, long size)
	{
		return UpdateValueBySaveDataId(saveDataId, delegate(ref SaveDataIndexerValue value, global::System.ReadOnlySpan<byte> data)
		{
			value.Size = BinaryPrimitives.ReadInt64LittleEndian(data);
		}, SpanHelpers.AsReadOnlyByteSpan<long>(ref size));
	}

	public unsafe Result SetState(ulong saveDataId, SaveDataState state)
	{
		return UpdateValueBySaveDataId(saveDataId, delegate(ref SaveDataIndexerValue value, global::System.ReadOnlySpan<byte> data)
		{
			value.State = *(SaveDataState*)data[0];
		}, SpanHelpers.AsReadOnlyByteSpan(ref state));
	}

	public Result GetKey(out SaveDataAttribute key, ulong saveDataId)
	{
		UnsafeHelpers.SkipParamInit<SaveDataAttribute>(out key);
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			Result result = TryInitializeDatabase();
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = TryLoadDatabase(forceLoad: false);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			FlatMapKeyValueStore<SaveDataAttribute>.Iterator beginIterator = _kvDatabase.GetBeginIterator();
			while (!beginIterator.IsEnd())
			{
				if (beginIterator.GetValue<SaveDataIndexerValue>().SaveDataId == saveDataId)
				{
					key = beginIterator.Get().Key;
					return Result.Success;
				}
				beginIterator.Next();
			}
			return ResultFs.TargetNotFound.Log();
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public Result GetValue(out SaveDataIndexerValue value, ulong saveDataId)
	{
		UnsafeHelpers.SkipParamInit<SaveDataIndexerValue>(out value);
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			Result result = TryInitializeDatabase();
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = TryLoadDatabase(forceLoad: false);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			FlatMapKeyValueStore<SaveDataAttribute>.Iterator beginIterator = _kvDatabase.GetBeginIterator();
			while (!beginIterator.IsEnd())
			{
				ref SaveDataIndexerValue value2 = ref beginIterator.GetValue<SaveDataIndexerValue>();
				if (value2.SaveDataId == saveDataId)
				{
					value = value2;
					return Result.Success;
				}
				beginIterator.Next();
			}
			return ResultFs.TargetNotFound.Log();
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public Result SetValue(in SaveDataAttribute key, in SaveDataIndexerValue value)
	{
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			Result result = TryInitializeDatabase();
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = TryLoadDatabase(forceLoad: false);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			FlatMapKeyValueStore<SaveDataAttribute>.Iterator lowerBoundIterator = _kvDatabase.GetLowerBoundIterator(in key);
			if (lowerBoundIterator.IsEnd())
			{
				return ResultFs.TargetNotFound.Log();
			}
			lowerBoundIterator.GetValue<SaveDataIndexerValue>() = value;
			return Result.Success;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public int GetIndexCount()
	{
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			return _kvDatabase.Count;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	/// <summary>
	/// Adds a <see cref="T:LibHac.FsSrv.SaveDataIndexer.Reader" /> to the list of registered readers.
	/// </summary>
	/// <param name="reader">The reader to add.</param>
	/// <returns>The <see cref="T:LibHac.Result" /> of the operation.</returns>
	private Result RegisterReader([In][RequiresLocation] ref SharedRef<Reader> reader)
	{
		_openReaders.AddLast(new ReaderAccessor(ref reader));
		return Result.Success;
	}

	public void UnregisterReader()
	{
		if (_mutex.IsLockedByCurrentThread())
		{
			_isDelayedReaderUnregistrationRequired = true;
			return;
		}
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			UnregisterReaderImpl();
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	/// <summary>
	/// Removes any <see cref="T:LibHac.FsSrv.SaveDataIndexer.Reader" />s that are no longer in use from the registered readers.
	/// </summary>
	private void UnregisterReaderImpl()
	{
		_isDelayedReaderUnregistrationRequired = false;
		LinkedListNode<ReaderAccessor> val = _openReaders.First;
		while (val != null)
		{
			LinkedListNode<ReaderAccessor> val2 = val;
			val = val.Next;
			if (val2.Value.IsExpired())
			{
				_openReaders.Remove(val2);
			}
		}
	}

	/// <summary>
	/// Adjusts the position of any opened <see cref="T:LibHac.FsSrv.SaveDataIndexer.Reader" />s so that they still point to the
	/// same element after the addition or removal of another element. If the reader was on the
	/// element that was removed, it will now point to the element that was next in the list.
	/// </summary>
	/// <param name="key">The key of the element that was removed or added.</param>
	/// <returns>The <see cref="T:LibHac.Result" /> of the operation.</returns>
	private Result FixReader(in SaveDataAttribute key)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		Enumerator<ReaderAccessor> enumerator = _openReaders.GetEnumerator();
		try
		{
			while (enumerator.MoveNext())
			{
				using SharedRef<Reader> sharedRef = enumerator.Current.Lock();
				if (sharedRef.HasValue)
				{
					sharedRef.Get.Fix(in key);
				}
			}
		}
		finally
		{
			((global::System.IDisposable)enumerator).Dispose();
		}
		if (_isDelayedReaderUnregistrationRequired)
		{
			UnregisterReaderImpl();
		}
		return Result.Success;
	}

	public Result OpenSaveDataInfoReader(ref SharedRef<SaveDataInfoReaderImpl> outInfoReader)
	{
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			Result result = TryInitializeDatabase();
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = TryLoadDatabase(forceLoad: false);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			SharedRef<Reader> reader = new SharedRef<Reader>(new Reader(this));
			try
			{
				result = RegisterReader(ref reader);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				outInfoReader.SetByMove(ref reader.Ref);
				return Result.Success;
			}
			finally
			{
				((global::System.IDisposable)reader).Dispose();
			}
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	private void FixIterator(ref FlatMapKeyValueStore<SaveDataAttribute>.Iterator iterator, in SaveDataAttribute key)
	{
		_kvDatabase.FixIterator(ref iterator, in key);
	}

	private FlatMapKeyValueStore<SaveDataAttribute>.Iterator GetBeginIterator()
	{
		return _kvDatabase.GetBeginIterator();
	}

	public int GetHandle()
	{
		return _handle;
	}

	private void UpdateHandle()
	{
		_handle++;
	}

	private Result UpdateValueBySaveDataId(ulong saveDataId, SaveDataValueTransform func, global::System.ReadOnlySpan<byte> data)
	{
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			Result result = TryInitializeDatabase();
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = TryLoadDatabase(forceLoad: false);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			FlatMapKeyValueStore<SaveDataAttribute>.Iterator beginIterator = _kvDatabase.GetBeginIterator();
			ref SaveDataIndexerValue value;
			while (true)
			{
				if (beginIterator.IsEnd())
				{
					return ResultFs.TargetNotFound.Log();
				}
				value = ref beginIterator.GetValue<SaveDataIndexerValue>();
				if (value.SaveDataId == saveDataId)
				{
					break;
				}
				beginIterator.Next();
			}
			SaveDataIndexerValue value2 = value;
			func(ref value2, data);
			result = _kvDatabase.Set(in beginIterator.Get().Key, SpanHelpers.AsReadOnlyByteSpan(ref value2));
			if (result.IsFailure())
			{
				return result.Miss();
			}
			return Result.Success;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	Result ISaveDataIndexer.Publish(out ulong saveDataId, in SaveDataAttribute key)
	{
		return Publish(out saveDataId, in key);
	}

	Result ISaveDataIndexer.Get(out SaveDataIndexerValue value, in SaveDataAttribute key)
	{
		return Get(out value, in key);
	}

	Result ISaveDataIndexer.PutStaticSaveDataIdIndex(in SaveDataAttribute key)
	{
		return PutStaticSaveDataIdIndex(in key);
	}

	Result ISaveDataIndexer.SetValue(in SaveDataAttribute key, in SaveDataIndexerValue value)
	{
		return SetValue(in key, in value);
	}
}
