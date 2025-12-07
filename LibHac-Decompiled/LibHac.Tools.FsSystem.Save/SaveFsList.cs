using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Util;

namespace LibHac.Tools.FsSystem.Save;

internal class SaveFsList<T> where T : struct
{
	[StructLayout(0, Pack = 1)]
	private struct SaveFsEntry
	{
		public int Parent;

		private NameDummy Name;

		public T Value;

		public int Next;
	}

	[StructLayout(0, Size = 64)]
	private struct NameDummy
	{
	}

	private const int FreeListHeadIndex = 0;

	private const int UsedListHeadIndex = 1;

	private const int CapacityIncrement = 16384;

	private readonly int _sizeOfEntry = global::System.Runtime.CompilerServices.Unsafe.SizeOf<SaveFsEntry>();

	public int MaxNameLength
	{
		[CompilerGenerated]
		get;
	} = 64;


	private IStorage Storage
	{
		[CompilerGenerated]
		get;
	}

	public SaveFsList(IStorage tableStorage)
	{
		Storage = tableStorage;
	}

	public ValueTuple<int, int> GetIndexFromKey(ref SaveEntryKey key)
	{
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_0086: Unknown result type (might be due to invalid IL or missing references)
		//IL_009f: Unknown result type (might be due to invalid IL or missing references)
		global::System.Span<byte> entry = stackalloc byte[_sizeOfEntry];
		global::System.Span<byte> span = entry.Slice(4, MaxNameLength);
		ref SaveFsEntry entryFromBytes = ref GetEntryFromBytes(entry);
		int listCapacity = GetListCapacity();
		ReadEntry(1, entry);
		int num = 1;
		for (int next = entryFromBytes.Next; next > 0; next = entryFromBytes.Next)
		{
			if (next > listCapacity)
			{
				throw new IndexOutOfRangeException("Save entry index out of range");
			}
			ReadEntry(next, out entryFromBytes);
			if (entryFromBytes.Parent == key.Parent && StringUtils.Compare(global::System.Span<byte>.op_Implicit(span), key.Name) == 0)
			{
				return new ValueTuple<int, int>(next, num);
			}
			num = next;
		}
		return new ValueTuple<int, int>(-1, -1);
	}

	public int Add(ref SaveEntryKey key, ref T value)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		int item = GetIndexFromKey(ref key).Item1;
		if (item != -1)
		{
			SetValue(item, ref value);
			return item;
		}
		item = AllocateEntry();
		ReadEntry(item, out var entry);
		entry.Value = value;
		WriteEntry(item, ref entry, ref key);
		return item;
	}

	private int AllocateEntry()
	{
		ReadEntry(0, out var entry);
		ReadEntry(1, out var entry2);
		if (entry.Next != 0)
		{
			ReadEntry(entry.Next, out var entry3);
			int next = entry.Next;
			entry.Next = entry3.Next;
			entry3.Next = entry2.Next;
			entry2.Next = next;
			WriteEntry(0, ref entry);
			WriteEntry(1, ref entry2);
			WriteEntry(next, ref entry3);
			return next;
		}
		int listLength = GetListLength();
		int listCapacity = GetListCapacity();
		if (listCapacity == 0 || listLength >= listCapacity)
		{
			Storage.GetSize(out var size).ThrowIfFailure();
			Storage.SetSize(size + 16384);
			Storage.GetSize(out var size2).ThrowIfFailure();
			SetListCapacity((int)(size2 / _sizeOfEntry));
		}
		SetListLength(listLength + 1);
		ReadEntry(listLength, out var entry4);
		entry4.Next = entry2.Next;
		entry2.Next = listLength;
		WriteEntry(1, ref entry2);
		WriteEntry(listLength, ref entry4);
		return listLength;
	}

	private void Free(int entryIndex)
	{
		ReadEntry(0, out var entry);
		ReadEntry(entryIndex, out var entry2);
		entry2.Next = entry.Next;
		entry.Next = entryIndex;
		WriteEntry(0, ref entry);
		WriteEntry(entryIndex, ref entry2);
	}

	public bool TryGetValue(ref SaveEntryKey key, out T value)
	{
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		UnsafeHelpers.SkipParamInit<T>(out value);
		int item = GetIndexFromKey(ref key).Item1;
		if (item < 0)
		{
			return false;
		}
		return TryGetValue(item, out value);
	}

	public bool TryGetValue(int index, out T value)
	{
		UnsafeHelpers.SkipParamInit<T>(out value);
		if (index < 0 || index >= GetListCapacity())
		{
			return false;
		}
		GetValue(index, out value);
		return true;
	}

	public void GetValue(int index, out T value)
	{
		ReadEntry(index, out var entry);
		value = entry.Value;
	}

	/// <summary>
	/// Gets the value and name associated with the specific index.
	/// </summary>
	/// <param name="index">The index of the value to get.</param>
	/// <param name="value">Contains the corresponding value if the method returns <see langword="true" />.</param>
	/// <param name="name">The name of the given index will be written to this span if the method returns <see langword="true" />.
	/// This span must be at least <see cref="P:LibHac.Tools.FsSystem.Save.SaveFsList`1.MaxNameLength" /> bytes long.</param>
	/// <returns><see langword="true" /> if the <see cref="T:LibHac.Tools.FsSystem.Save.SaveFsList`1" /> contains an element with
	/// the specified key; otherwise, <see langword="false" />.</returns>
	public bool TryGetValue(int index, out T value, ref global::System.Span<byte> name)
	{
		UnsafeHelpers.SkipParamInit<T>(out value);
		if (index < 0 || index >= GetListCapacity())
		{
			return false;
		}
		GetValue(index, out value, ref name);
		return true;
	}

	/// <summary>
	/// Gets the value and name associated with the specific index.
	/// </summary>
	/// <param name="index">The index of the value to get.</param>
	/// <param name="value">Contains the corresponding value when the method returns.</param>
	/// <param name="name">The name of the given index will be written to this span when the method returns.
	/// This span must be at least <see cref="P:LibHac.Tools.FsSystem.Save.SaveFsList`1.MaxNameLength" /> bytes long.</param>
	public void GetValue(int index, out T value, ref global::System.Span<byte> name)
	{
		global::System.Span<byte> entry = stackalloc byte[_sizeOfEntry];
		global::System.Span<byte> span = entry.Slice(4, MaxNameLength);
		ref SaveFsEntry entryFromBytes = ref GetEntryFromBytes(entry);
		ReadEntry(index, out entryFromBytes);
		span.CopyTo(name);
		value = entryFromBytes.Value;
	}

	public void SetValue(int index, ref T value)
	{
		global::System.Span<byte> entry = stackalloc byte[_sizeOfEntry];
		ref SaveFsEntry entryFromBytes = ref GetEntryFromBytes(entry);
		ReadEntry(index, out entryFromBytes);
		entryFromBytes.Value = value;
		WriteEntry(index, ref entryFromBytes);
	}

	public void Remove(ref SaveEntryKey key)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		ValueTuple<int, int> indexFromKey = GetIndexFromKey(ref key);
		int item = indexFromKey.Item1;
		int item2 = indexFromKey.Item2;
		ReadEntry(item2, out var entry);
		ReadEntry(item, out var entry2);
		entry.Next = entry2.Next;
		WriteEntry(item2, ref entry);
		Free(item);
	}

	public void ChangeKey(ref SaveEntryKey oldKey, ref SaveEntryKey newKey)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		int item = GetIndexFromKey(ref oldKey).Item1;
		int item2 = GetIndexFromKey(ref newKey).Item1;
		if (item == -1)
		{
			throw new KeyNotFoundException("Old key was not found.");
		}
		if (item2 != -1)
		{
			throw new KeyNotFoundException("New key already exists.");
		}
		global::System.Span<byte> entry = stackalloc byte[_sizeOfEntry];
		global::System.Span<byte> span = entry.Slice(4, MaxNameLength);
		ref SaveFsEntry entryFromBytes = ref GetEntryFromBytes(entry);
		ReadEntry(item, entry);
		entryFromBytes.Parent = newKey.Parent;
		newKey.Name.CopyTo(span);
		WriteEntry(item, entry);
	}

	public void TrimFreeEntries()
	{
		global::System.Span<byte> entry = stackalloc byte[_sizeOfEntry];
		global::System.Span<byte> span = entry.Slice(4, MaxNameLength);
		ref SaveFsEntry entryFromBytes = ref GetEntryFromBytes(entry);
		ReadEntry(0, out entryFromBytes);
		int next = entryFromBytes.Next;
		while (entryFromBytes.Next > 0)
		{
			ReadEntry(next, out entryFromBytes);
			entryFromBytes.Parent = 0;
			entryFromBytes.Value = new T();
			span.Fill((byte)0);
			WriteEntry(next, ref entryFromBytes);
			next = entryFromBytes.Next;
		}
	}

	private int GetListCapacity()
	{
		global::System.Span<byte> span = stackalloc byte[4];
		Storage.Read(4L, span).ThrowIfFailure();
		return MemoryMarshal.Read<int>(global::System.Span<byte>.op_Implicit(span));
	}

	private int GetListLength()
	{
		global::System.Span<byte> span = stackalloc byte[4];
		Storage.Read(0L, span).ThrowIfFailure();
		return MemoryMarshal.Read<int>(global::System.Span<byte>.op_Implicit(span));
	}

	private void SetListCapacity(int capacity)
	{
		global::System.Span<byte> span = stackalloc byte[4];
		MemoryMarshal.Write<int>(span, ref capacity);
		Storage.Write(4L, global::System.Span<byte>.op_Implicit(span)).ThrowIfFailure();
	}

	private void SetListLength(int length)
	{
		global::System.Span<byte> span = stackalloc byte[4];
		MemoryMarshal.Write<int>(span, ref length);
		Storage.Write(0L, global::System.Span<byte>.op_Implicit(span)).ThrowIfFailure();
	}

	private void ReadEntry(int index, out SaveFsEntry entry)
	{
		global::System.Span<byte> entry2 = stackalloc byte[_sizeOfEntry];
		ReadEntry(index, entry2);
		entry = GetEntryFromBytes(entry2);
	}

	private void WriteEntry(int index, ref SaveFsEntry entry, ref SaveEntryKey key)
	{
		global::System.Span<byte> entry2 = stackalloc byte[_sizeOfEntry];
		global::System.Span<byte> span = entry2.Slice(4, MaxNameLength);
		ref SaveFsEntry entryFromBytes = ref GetEntryFromBytes(entry2);
		entryFromBytes = entry;
		entryFromBytes.Parent = key.Parent;
		key.Name.CopyTo(span);
		span.Slice(key.Name.Length).Fill((byte)0);
		WriteEntry(index, entry2);
	}

	private void WriteEntry(int index, ref SaveFsEntry entry)
	{
		global::System.Span<byte> entry2 = stackalloc byte[_sizeOfEntry];
		GetEntryFromBytes(entry2) = entry;
		WriteEntry(index, entry2);
	}

	private void ReadEntry(int index, global::System.Span<byte> entry)
	{
		int num = index * _sizeOfEntry;
		Storage.Read(num, entry);
	}

	private void WriteEntry(int index, global::System.Span<byte> entry)
	{
		int num = index * _sizeOfEntry;
		Storage.Write(num, global::System.Span<byte>.op_Implicit(entry));
	}

	private ref SaveFsEntry GetEntryFromBytes(global::System.Span<byte> entry)
	{
		return ref ((global::System.Span<SaveFsList<SaveFsEntry>.SaveFsEntry>)MemoryMarshal.Cast<byte, SaveFsEntry>(entry))[0];
	}
}
