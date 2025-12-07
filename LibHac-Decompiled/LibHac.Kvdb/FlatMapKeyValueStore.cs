using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.Mem;

namespace LibHac.Kvdb;

/// <summary>
/// Represents a collection of keys and values that are sorted by the key,
/// and may be saved and loaded from an archive file on disk.
/// </summary>
/// <typeparam name="TKey">The type of the keys in the keys in the key-value store.</typeparam>
public class FlatMapKeyValueStore<TKey> : global::System.IDisposable where TKey : unmanaged, IEquatable<TKey>, IComparable<TKey>
{
	/// <summary>
	/// Represents a key-value pair contained in a <see cref="T:LibHac.Kvdb.FlatMapKeyValueStore`1" />.
	/// </summary>
	public struct KeyValue
	{
		public TKey Key;

		public Buffer Value;

		public KeyValue(in TKey key, Buffer value)
		{
			Key = key;
			Value = value;
		}
	}

	/// <summary>
	/// Manages the sorted list of <see cref="T:LibHac.Kvdb.FlatMapKeyValueStore`1.KeyValue" /> entries in a <see cref="T:LibHac.Kvdb.FlatMapKeyValueStore`1" />.
	/// </summary>
	private struct Index : global::System.IDisposable
	{
		private int _count;

		private int _capacity;

		private KeyValue[] _entries;

		private MemoryResource _memoryResource;

		/// <summary>
		/// The number of elements currently in the <see cref="T:LibHac.Kvdb.FlatMapKeyValueStore`1.Index" />.
		/// </summary>
		public int Count => _count;

		/// <summary>
		/// Initializes the <see cref="T:LibHac.Kvdb.FlatMapKeyValueStore`1.Index" />
		/// </summary>
		/// <param name="capacity">The maximum number of elements the <see cref="T:LibHac.Kvdb.FlatMapKeyValueStore`1.Index" /> will be able to hold.</param>
		/// <param name="memoryResource">The <see cref="T:LibHac.MemoryResource" /> that will be used to allocate
		/// memory for values added to the <see cref="T:LibHac.Kvdb.FlatMapKeyValueStore`1.Index" />.</param>
		/// <returns>The <see cref="T:LibHac.Result" /> of the operation.</returns>
		public Result Initialize(int capacity, MemoryResource memoryResource)
		{
			_entries = new KeyValue[capacity];
			_capacity = capacity;
			_memoryResource = memoryResource;
			return Result.Success;
		}

		public void Dispose()
		{
			if (_entries != null)
			{
				Clear();
				_entries = null;
			}
		}

		/// <summary>
		/// Adds the specified key and value to the <see cref="T:LibHac.Kvdb.FlatMapKeyValueStore`1.Index" />.
		/// The existing value is replaced if the key already exists.
		/// </summary>
		/// <param name="key">The key to add.</param>
		/// <param name="value">The value to add.</param>
		/// <returns>The <see cref="T:LibHac.Result" /> of the operation.</returns>
		public Result Set(in TKey key, global::System.ReadOnlySpan<byte> value)
		{
			int lowerBoundIndex = GetLowerBoundIndex(in key);
			if (lowerBoundIndex != _count && ((IEquatable<TKey>)_entries[lowerBoundIndex].Key).Equals(key))
			{
				_memoryResource.Deallocate(ref _entries[lowerBoundIndex].Value, 16);
			}
			else
			{
				if (_count >= _capacity)
				{
					return ResultKvdb.OutOfKeyResource.Log();
				}
				global::System.Array.Copy((global::System.Array)_entries, lowerBoundIndex, (global::System.Array)_entries, lowerBoundIndex + 1, _count - lowerBoundIndex);
				_count++;
			}
			Buffer value2 = _memoryResource.Allocate(value.Length, 16);
			if (value2.IsNull)
			{
				return ResultKvdb.AllocationFailed.Log();
			}
			value.CopyTo(value2.Span);
			_entries[lowerBoundIndex] = new KeyValue(in key, value2);
			return Result.Success;
		}

		/// <summary>
		/// Adds the specified key and value to the end of the list.
		/// Does not verify that the list will be sorted properly. The caller must make sure the sorting will be correct.
		/// Used when populating a new <see cref="T:LibHac.Kvdb.FlatMapKeyValueStore`1.Index" /> with already sorted entries.
		/// </summary>
		/// <param name="key">The key to add.</param>
		/// <param name="value">The value to add.</param>
		/// <returns>The <see cref="T:LibHac.Result" /> of the operation.</returns>
		public Result AppendUnsafe(in TKey key, Buffer value)
		{
			if (_count >= _capacity)
			{
				return ResultKvdb.OutOfKeyResource.Log();
			}
			_ = _count;
			_ = 0;
			_entries[_count] = new KeyValue(in key, value);
			_count++;
			return Result.Success;
		}

		/// <summary>
		/// Removes all keys and values from the <see cref="T:LibHac.Kvdb.FlatMapKeyValueStore`1.Index" />.
		/// </summary>
		public unsafe void Clear()
		{
			global::System.Span<KeyValue> span = MemoryExtensions.AsSpan<KeyValue>(_entries, 0, _count);
			for (int i = 0; i < ((global::System.Span<FlatMapKeyValueStore<KeyValue>.KeyValue>*)(&span))->Length; i++)
			{
				_memoryResource.Deallocate(ref (*(global::System.Span<FlatMapKeyValueStore<KeyValue>.KeyValue>*)(&span))[i].Value, 16);
			}
			_count = 0;
		}

		/// <summary>
		/// Deletes an element from the <see cref="T:LibHac.Kvdb.FlatMapKeyValueStore`1.Index" />.
		/// </summary>
		/// <param name="key">The key of the element to delete.</param>
		/// <returns><see langword="true" /> if the item was found and deleted.
		/// <see langword="false" /> if the key was not in the store.</returns>
		public bool Delete(in TKey key)
		{
			int lowerBoundIndex = GetLowerBoundIndex(in key);
			if (lowerBoundIndex == _count || !((IEquatable<TKey>)_entries[lowerBoundIndex].Key).Equals(key))
			{
				return false;
			}
			_memoryResource.Deallocate(ref _entries[lowerBoundIndex].Value, 16);
			global::System.Array.Copy((global::System.Array)_entries, lowerBoundIndex + 1, (global::System.Array)_entries, lowerBoundIndex, _count - (lowerBoundIndex + 1));
			_count--;
			return true;
		}

		/// <summary>
		/// Returns an iterator starting at the first element in the <see cref="T:LibHac.Kvdb.FlatMapKeyValueStore`1.Index" />.
		/// </summary>
		/// <returns>The created iterator.</returns>
		public Iterator GetBeginIterator()
		{
			return new Iterator(_entries, 0, _count);
		}

		/// <summary>
		/// Returns a read-only iterator starting at the first element in the <see cref="T:LibHac.Kvdb.FlatMapKeyValueStore`1.Index" />.
		/// </summary>
		/// <returns>The created iterator.</returns>
		public ConstIterator GetBeginConstIterator()
		{
			return new ConstIterator(_entries, 0, _count);
		}

		/// <summary>
		/// Returns an iterator starting at the first element greater than or equal to <paramref name="key" />.
		/// </summary>
		/// <param name="key">The key at which to begin iteration.</param>
		/// <returns>The created iterator.</returns>
		public Iterator GetLowerBoundIterator(in TKey key)
		{
			int lowerBoundIndex = GetLowerBoundIndex(in key);
			return new Iterator(_entries, lowerBoundIndex, _count);
		}

		/// <summary>
		/// Returns a read-only iterator starting at the first element greater than or equal to <paramref name="key" />.
		/// </summary>
		/// <param name="key">The key at which to begin iteration.</param>
		/// <returns>The created iterator.</returns>
		public ConstIterator GetLowerBoundConstIterator(in TKey key)
		{
			int lowerBoundIndex = GetLowerBoundIndex(in key);
			return new ConstIterator(_entries, lowerBoundIndex, _count);
		}

		/// <summary>
		/// Fixes an iterator's current position and total length so that after an entry
		/// is added or removed, the iterator will still be on the same entry.
		/// </summary>
		/// <param name="iterator">The iterator to fix.</param>
		/// <param name="key">The key that was added or removed.</param>
		public void FixIterator(ref Iterator iterator, in TKey key)
		{
			int lowerBoundIndex = GetLowerBoundIndex(in key);
			iterator.Fix(lowerBoundIndex, _count);
		}

		private unsafe int GetLowerBoundIndex(in TKey key)
		{
			global::System.ReadOnlySpan<KeyValue> readOnlySpan = global::System.Span<FlatMapKeyValueStore<KeyValue>.KeyValue>.op_Implicit((global::System.Span<FlatMapKeyValueStore<KeyValue>.KeyValue>)MemoryExtensions.AsSpan<KeyValue>(_entries, 0, _count));
			return BinarySearch(ref MemoryMarshal.GetReference<KeyValue>(readOnlySpan), ((global::System.ReadOnlySpan<FlatMapKeyValueStore<KeyValue>.KeyValue>*)(&readOnlySpan))->Length, in key);
		}

		private static int BinarySearch(ref KeyValue spanStart, int length, in TKey item)
		{
			int num = 0;
			int num2 = length - 1;
			TKey val = item;
			while (num <= num2)
			{
				int num3 = (int)((uint)(num2 + num) >> 1);
				int num4 = ((IComparable<TKey>)val).CompareTo(global::System.Runtime.CompilerServices.Unsafe.Add<KeyValue>(ref spanStart, num3).Key);
				if (num4 == 0)
				{
					return num3;
				}
				if (num4 > 0)
				{
					num = num3 + 1;
				}
				else
				{
					num2 = num3 - 1;
				}
			}
			return num;
		}
	}

	/// <summary>
	/// Iterates through the elements in a <see cref="T:LibHac.Kvdb.FlatMapKeyValueStore`1" />.
	/// </summary>
	public struct Iterator
	{
		private KeyValue[] _entries;

		private int _index;

		private int _length;

		internal Iterator(KeyValue[] entries, int startIndex, int length)
		{
			_entries = entries;
			_index = startIndex;
			_length = length;
		}

		public ref KeyValue Get()
		{
			return ref _entries[_index];
		}

		public global::System.Span<byte> GetValue()
		{
			return _entries[_index].Value.Span;
		}

		public ref T GetValue<T>() where T : unmanaged
		{
			return ref SpanHelpers.AsStruct<T>(_entries[_index].Value.Span);
		}

		public void Next()
		{
			_index++;
		}

		public bool IsEnd()
		{
			return _index == _length;
		}

		/// <summary>
		/// Fixes the iterator current position and total length so that after an entry
		/// is added or removed, the iterator will still be on the same entry.
		/// </summary>
		/// <param name="entryIndex">The index of the added or removed entry.</param>
		/// <param name="newLength">The new length of the list.</param>
		/// <remarks></remarks>
		public void Fix(int entryIndex, int newLength)
		{
			if (newLength > _length)
			{
				if (entryIndex <= _index)
				{
					_index++;
				}
				_length = newLength;
			}
			else if (newLength < _length)
			{
				if (entryIndex < _index)
				{
					_index--;
				}
				_length = newLength;
			}
		}
	}

	/// <summary>
	/// Iterates through the elements in a <see cref="T:LibHac.Kvdb.FlatMapKeyValueStore`1" />.
	/// </summary>
	public struct ConstIterator
	{
		private KeyValue[] _entries;

		private int _index;

		private int _length;

		public ConstIterator(KeyValue[] entries, int startIndex, int length)
		{
			_entries = entries;
			_index = startIndex;
			_length = length;
		}

		public ref readonly KeyValue Get()
		{
			return ref _entries[_index];
		}

		public global::System.ReadOnlySpan<byte> GetValue()
		{
			return global::System.Span<byte>.op_Implicit(_entries[_index].Value.Span);
		}

		public void Next()
		{
			_index++;
		}

		public bool IsEnd()
		{
			return _index == _length;
		}
	}

	private const int Alignment = 16;

	private FileSystemClient _fsClient;

	private Index _index;

	private BoundedString<Size768> _archivePath;

	private MemoryResource _memoryResource;

	private MemoryResource _memoryResourceForAutoBuffers;

	private static global::System.ReadOnlySpan<byte> ArchiveFileName => (global::System.ReadOnlySpan<byte>)new byte[11]
	{
		47, 105, 109, 107, 118, 100, 98, 46, 97, 114,
		99
	};

	public int Count => _index.Count;

	public FlatMapKeyValueStore()
	{
		_index = default(Index);
		global::System.Runtime.CompilerServices.Unsafe.SkipInit<BoundedString<Size768>>(ref _archivePath);
		_archivePath.Get()[0] = 0;
	}

	/// <summary>
	/// Initializes a <see cref="T:LibHac.Kvdb.FlatMapKeyValueStore`1" />. Reads and writes the store to and from the file imkvdb.arc
	/// in the specified <paramref name="rootPath" /> directory. This directory must exist when calling <see cref="M:LibHac.Kvdb.FlatMapKeyValueStore`1.Initialize(LibHac.Fs.FileSystemClient,LibHac.Common.U8Span,System.Int32,LibHac.MemoryResource,LibHac.MemoryResource)" />,
	/// but it is not required for the imkvdb.arc file to exist.
	/// </summary>
	/// <param name="fsClient">The <see cref="T:LibHac.Fs.FileSystemClient" /> to use for reading and writing the archive.</param>
	/// <param name="rootPath">The directory path used to load and save the archive file. Directory must already exist.</param>
	/// <param name="capacity">The maximum number of entries that can be stored.</param>
	/// <param name="memoryResource"><see cref="T:LibHac.MemoryResource" /> for allocating buffers to hold entries and values.</param>
	/// <param name="autoBufferMemoryResource"><see cref="T:LibHac.MemoryResource" /> for allocating temporary buffers
	/// when reading and writing the store to a file.</param>
	/// <returns>The <see cref="T:LibHac.Result" /> of the operation.</returns>
	public Result Initialize(FileSystemClient fsClient, U8Span rootPath, int capacity, MemoryResource memoryResource, MemoryResource autoBufferMemoryResource)
	{
		Result entryType = fsClient.GetEntryType(out var type, rootPath);
		if (entryType.IsFailure())
		{
			return entryType.Miss();
		}
		if (type == DirectoryEntryType.File)
		{
			return ResultFs.PathNotFound.Log();
		}
		U8StringBuilder sb = new U8StringBuilder(_archivePath.Get());
		_ = ref sb.Append(rootPath).Append(ArchiveFileName);
		entryType = _index.Initialize(capacity, memoryResource);
		if (entryType.IsFailure())
		{
			return entryType.Miss();
		}
		_fsClient = fsClient;
		_memoryResource = memoryResource;
		_memoryResourceForAutoBuffers = autoBufferMemoryResource;
		return Result.Success;
	}

	public void Dispose()
	{
		_index.Dispose();
	}

	/// <summary>
	/// Clears all entries in the <see cref="T:LibHac.Kvdb.FlatMapKeyValueStore`1" /> and loads all entries
	/// from the database archive file, if it exists.
	/// </summary>
	/// <returns>The <see cref="T:LibHac.Result" /> of the operation.</returns>
	public Result Load()
	{
		_index.Clear();
		AutoBuffer buffer = default(AutoBuffer);
		Result result2;
		try
		{
			Result result = ReadArchive(ref buffer);
			if (result.IsFailure())
			{
				if (ResultFs.PathNotFound.Includes(result))
				{
					result2 = Result.Success;
					result2 = result2.LogConverted(result);
				}
				else
				{
					result2 = result;
				}
			}
			else
			{
				result = LoadFrom(global::System.Span<byte>.op_Implicit(buffer.Get()));
				result2 = ((!result.IsFailure()) ? Result.Success : result.Miss());
			}
		}
		finally
		{
			buffer.Dispose();
		}
		return result2;
	}

	/// <summary>
	/// Writes all entries in the <see cref="T:LibHac.Kvdb.FlatMapKeyValueStore`1" /> to a database archive file.
	/// </summary>
	/// <returns>The <see cref="T:LibHac.Result" /> of the operation.</returns>
	public Result Save()
	{
		AutoBuffer autoBuffer = default(AutoBuffer);
		Result result = autoBuffer.Initialize(CalculateArchiveSize(), _memoryResourceForAutoBuffers);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		try
		{
			global::System.Span<byte> span = autoBuffer.Get();
			KeyValueArchiveBufferWriter writer = new KeyValueArchiveBufferWriter(span);
			SaveTo(ref writer);
			return CommitArchive(global::System.Span<byte>.op_Implicit(span));
		}
		finally
		{
			autoBuffer.Dispose();
		}
	}

	/// <summary>
	/// Gets the value associated with the specified key.
	/// </summary>
	/// <param name="valueSize">If the method returns successfully, contains the size of
	/// the value written to <paramref name="valueBuffer" />. This may be smaller than the
	/// actual length of the value if <paramref name="valueBuffer" /> was not large enough.</param>
	/// <param name="key">The key of the value to get.</param>
	/// <param name="valueBuffer">If the method returns successfully, contains the value
	/// associated with the specified key. Otherwise, the buffer will not be modified.</param>
	/// <returns>The <see cref="T:LibHac.Result" /> of the operation.</returns>
	/// <remarks>Possible <see cref="T:LibHac.Result" />s:<br />
	/// <see cref="P:LibHac.Kvdb.ResultKvdb.KeyNotFound" />
	/// The specified key was not found in the <see cref="T:LibHac.Kvdb.FlatMapKeyValueStore`1" />.</remarks>
	public Result Get(out int valueSize, in TKey key, global::System.Span<byte> valueBuffer)
	{
		UnsafeHelpers.SkipParamInit<int>(out valueSize);
		ConstIterator lowerBoundConstIterator = _index.GetLowerBoundConstIterator(in key);
		if (lowerBoundConstIterator.IsEnd())
		{
			return ResultKvdb.KeyNotFound.Log();
		}
		TKey val = key;
		if (!((IEquatable<TKey>)val).Equals(lowerBoundConstIterator.Get().Key))
		{
			return ResultKvdb.KeyNotFound.Log();
		}
		global::System.ReadOnlySpan<byte> value = lowerBoundConstIterator.GetValue();
		int num = Math.Min(valueBuffer.Length, value.Length);
		value.Slice(0, num).CopyTo(valueBuffer);
		valueSize = num;
		return Result.Success;
	}

	/// <summary>
	/// Adds the specified key and value to the <see cref="T:LibHac.Kvdb.FlatMapKeyValueStore`1" />.
	/// The existing value is replaced if the key already exists.
	/// </summary>
	/// <param name="key">The key to add.</param>
	/// <param name="value">The value to add.</param>
	/// <returns>The <see cref="T:LibHac.Result" /> of the operation.</returns>
	public Result Set(in TKey key, global::System.ReadOnlySpan<byte> value)
	{
		return _index.Set(in key, value);
	}

	/// <summary>
	/// Deletes an element from the <see cref="T:LibHac.Kvdb.FlatMapKeyValueStore`1" />.
	/// </summary>
	/// <param name="key">The key of the element to delete.</param>
	/// <returns>The <see cref="T:LibHac.Result" /> of the operation.</returns>
	/// <remarks>Possible <see cref="T:LibHac.Result" />s:<br />
	/// <see cref="P:LibHac.Kvdb.ResultKvdb.KeyNotFound" />
	/// The specified key was not found in the <see cref="T:LibHac.Kvdb.FlatMapKeyValueStore`1" />.</remarks>
	public Result Delete(in TKey key)
	{
		if (!_index.Delete(in key))
		{
			return ResultKvdb.KeyNotFound.Log();
		}
		return Result.Success;
	}

	/// <summary>
	/// Creates an <see cref="T:LibHac.Kvdb.FlatMapKeyValueStore`1.Iterator" /> that starts at the first element in the <see cref="T:LibHac.Kvdb.FlatMapKeyValueStore`1" />.
	/// </summary>
	/// <returns>The created iterator.</returns>
	public Iterator GetBeginIterator()
	{
		return _index.GetBeginIterator();
	}

	/// <summary>
	/// Creates an <see cref="T:LibHac.Kvdb.FlatMapKeyValueStore`1.Iterator" /> that starts at the first element equal to or greater than
	/// <paramref name="key" /> in the <see cref="T:LibHac.Kvdb.FlatMapKeyValueStore`1" />.
	/// </summary>
	/// <param name="key">The key at which to begin iteration.</param>
	/// <returns>The created iterator.</returns>
	public Iterator GetLowerBoundIterator(in TKey key)
	{
		return _index.GetLowerBoundIterator(in key);
	}

	/// <summary>
	/// Fixes an iterator's current position and total length so that after an entry
	/// is added or removed, the iterator will still be on the same entry.
	/// </summary>
	/// <param name="iterator">The iterator to fix.</param>
	/// <param name="key">The key that was added or removed.</param>
	public void FixIterator(ref Iterator iterator, in TKey key)
	{
		_index.FixIterator(ref iterator, in key);
	}

	/// <summary>
	/// Reads the database archive file into the provided buffer.
	/// </summary>
	/// <param name="buffer">The buffer the file will be read into.</param>
	/// <returns>The <see cref="T:LibHac.Result" /> of the operation.</returns>
	private Result ReadArchive(ref AutoBuffer buffer)
	{
		Result result = _fsClient.OpenFile(out var handle, new U8Span(global::System.Span<byte>.op_Implicit(_archivePath.Get())), OpenMode.Read);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		try
		{
			result = _fsClient.GetFileSize(out var size, handle);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = buffer.Initialize(size, _memoryResourceForAutoBuffers);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			result = _fsClient.ReadFile(handle, 0L, buffer.Get());
			if (result.IsFailure())
			{
				return result.Miss();
			}
			return Result.Success;
		}
		finally
		{
			_fsClient.CloseFile(handle);
		}
	}

	/// <summary>
	/// Loads all key-value pairs from a key-value archive.
	/// All keys in the archive are assumed to be in ascending order.
	/// </summary>
	/// <param name="buffer">The buffer containing the key-value archive.</param>
	/// <returns>The <see cref="T:LibHac.Result" /> of the operation.</returns>
	private Result LoadFrom(global::System.ReadOnlySpan<byte> buffer)
	{
		KeyValueArchiveBufferReader keyValueArchiveBufferReader = new KeyValueArchiveBufferReader(buffer);
		Result result = keyValueArchiveBufferReader.ReadEntryCount(out var count);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		TKey reference = default(TKey);
		for (int i = 0; i < count; i++)
		{
			result = keyValueArchiveBufferReader.GetKeyValueSize(out var _, out var valueSize);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			Buffer buffer2 = _memoryResource.Allocate(valueSize, 16);
			if (buffer2.IsNull)
			{
				return ResultKvdb.AllocationFailed.Log();
			}
			bool flag = false;
			try
			{
				global::System.Runtime.CompilerServices.Unsafe.SkipInit<TKey>(ref reference);
				result = keyValueArchiveBufferReader.ReadKeyValue(SpanHelpers.AsByteSpan(ref reference), buffer2.Span);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				result = _index.AppendUnsafe(in reference, buffer2);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				flag = true;
			}
			finally
			{
				if (!flag)
				{
					_memoryResource.Deallocate(ref buffer2, 16);
				}
			}
		}
		return Result.Success;
	}

	private void SaveTo(ref KeyValueArchiveBufferWriter writer)
	{
		writer.WriteHeader(_index.Count);
		ConstIterator beginConstIterator = _index.GetBeginConstIterator();
		while (!beginConstIterator.IsEnd())
		{
			global::System.ReadOnlySpan<byte> key = SpanHelpers.AsReadOnlyByteSpan(ref beginConstIterator.Get().Key);
			writer.WriteEntry(key, beginConstIterator.GetValue());
			beginConstIterator.Next();
		}
	}

	private Result CommitArchive(global::System.ReadOnlySpan<byte> buffer)
	{
		U8Span path = new U8Span(global::System.Span<byte>.op_Implicit(_archivePath.Get()));
		_fsClient.DeleteFile(path).IgnoreResult();
		Result result = _fsClient.CreateFile(path, buffer.Length);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = _fsClient.OpenFile(out var handle, path, OpenMode.Write);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		try
		{
			FileSystemClient fsClient = _fsClient;
			FileHandle handle2 = handle;
			long offset = 0L;
			global::System.ReadOnlySpan<byte> source = buffer;
			WriteOption option = WriteOption.Flush;
			result = fsClient.WriteFile(handle2, offset, source, in option);
			if (result.IsFailure())
			{
				return result.Miss();
			}
		}
		finally
		{
			_fsClient.CloseFile(handle);
		}
		return Result.Success;
	}

	private long CalculateArchiveSize()
	{
		KeyValueArchiveSizeCalculator keyValueArchiveSizeCalculator = default(KeyValueArchiveSizeCalculator);
		keyValueArchiveSizeCalculator.Initialize();
		ConstIterator beginConstIterator = _index.GetBeginConstIterator();
		while (!beginConstIterator.IsEnd())
		{
			keyValueArchiveSizeCalculator.AddEntry(global::System.Runtime.CompilerServices.Unsafe.SizeOf<TKey>(), beginConstIterator.GetValue().Length);
			beginConstIterator.Next();
		}
		return keyValueArchiveSizeCalculator.Size;
	}
}
