using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Fs;
using LibHac.Util;

namespace LibHac.Tools.FsSystem.RomFs;

internal class RomFsDictionary<T> where T : unmanaged
{
	[StructLayout(0, Pack = 4)]
	private struct RomFsEntry
	{
		public int Parent;

		public T Value;

		public int Next;

		public int KeyLength;
	}

	private int _count;

	private int _length;

	private int _capacity;

	private readonly int _sizeOfEntry = global::System.Runtime.CompilerServices.Unsafe.SizeOf<RomFsEntry>();

	private int[] Buckets
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	private byte[] Entries
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	public RomFsDictionary(IStorage bucketStorage, IStorage entryStorage)
	{
		Buckets = bucketStorage.ToArray<int>();
		Entries = entryStorage.ToArray();
		_length = Entries.Length;
		_capacity = Entries.Length;
		_count = CountEntries();
	}

	public RomFsDictionary()
		: this(0)
	{
	}

	public RomFsDictionary(int capacity)
	{
		int romFsPrime = HashHelpers.GetRomFsPrime(capacity);
		Buckets = new int[romFsPrime];
		MemoryExtensions.AsSpan<int>(Buckets).Fill(-1);
		Entries = new byte[EstimateEntryTableSize(romFsPrime)];
		_capacity = Entries.Length;
	}

	public global::System.ReadOnlySpan<int> GetBucketData()
	{
		return global::System.Span<int>.op_Implicit(MemoryExtensions.AsSpan<int>(Buckets));
	}

	public global::System.ReadOnlySpan<byte> GetEntryData()
	{
		return global::System.Span<byte>.op_Implicit(MemoryExtensions.AsSpan<byte>(Entries, 0, _length));
	}

	public bool TryGetValue(ref RomEntryKey key, out RomKeyValuePair<T> value)
	{
		return TryGetValue(GetOffsetFromKey(ref key), out value);
	}

	public bool TryGetValue(int offset, out RomKeyValuePair<T> value)
	{
		if (offset < 0 || offset + _sizeOfEntry > Entries.Length)
		{
			value = default(RomKeyValuePair<T>);
			return false;
		}
		value = default(RomKeyValuePair<T>);
		global::System.Span<byte> name;
		ref RomFsEntry entryReference = ref GetEntryReference(offset, out name);
		value.Key.Name = global::System.Span<byte>.op_Implicit(name);
		value.Value = entryReference.Value;
		value.Key.Parent = entryReference.Parent;
		value.Offset = offset;
		return true;
	}

	public ref T GetValueReference(int offset)
	{
		return ref global::System.Runtime.CompilerServices.Unsafe.As<byte, RomFsEntry>(ref Entries[offset]).Value;
	}

	public ref T GetValueReference(int offset, out global::System.Span<byte> name)
	{
		ref RomFsEntry reference = ref global::System.Runtime.CompilerServices.Unsafe.As<byte, RomFsEntry>(ref Entries[offset]);
		name = MemoryExtensions.AsSpan<byte>(Entries, offset + _sizeOfEntry, reference.KeyLength);
		return ref reference.Value;
	}

	public bool ContainsKey(ref RomEntryKey key)
	{
		return GetOffsetFromKey(ref key) >= 0;
	}

	public int Add(ref RomEntryKey key, ref T value)
	{
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		int offset;
		bool alreadyExists;
		global::System.Span<byte> name;
		ref T reference = ref AddOrGet(ref key, out offset, out alreadyExists, out name);
		if (alreadyExists)
		{
			throw new ArgumentException("Key already exists in dictionary.");
		}
		reference = value;
		return offset;
	}

	public ref T AddOrGet(ref RomEntryKey key, out int offset, out bool alreadyExists, out global::System.Span<byte> name)
	{
		int offsetFromKey = GetOffsetFromKey(ref key);
		if (offsetFromKey >= 0)
		{
			alreadyExists = true;
			offset = offsetFromKey;
			return ref GetEntryReference(offsetFromKey, out name).Value;
		}
		int num = CreateNewEntry(key.Name.Length);
		alreadyExists = false;
		offset = num;
		ref RomFsEntry entryReference = ref GetEntryReference(num, out name, key.Name.Length);
		entryReference.Parent = key.Parent;
		entryReference.KeyLength = key.Name.Length;
		key.Name.CopyTo(name);
		int num2 = (int)((long)key.GetRomHashCode() % (long)Buckets.Length);
		entryReference.Next = Buckets[num2];
		Buckets[num2] = num;
		_count++;
		if (Buckets.Length < _count)
		{
			Resize();
			entryReference = ref GetEntryReference(num, out name, key.Name.Length);
		}
		return ref entryReference.Value;
	}

	private int CreateNewEntry(int nameLength)
	{
		int num = Alignment.AlignUp<int>(_sizeOfEntry + nameLength, 4uL);
		if (_length + num > _capacity)
		{
			EnsureCapacityBytes(_length + num);
		}
		int length = _length;
		_length += num;
		return length;
	}

	public int GetOffsetFromKey(ref RomEntryKey key)
	{
		int num = (int)((long)key.GetRomHashCode() % (long)Buckets.Length);
		int num2 = Buckets[num];
		while (num2 != -1)
		{
			global::System.Span<byte> name;
			ref RomFsEntry entryReference = ref GetEntryReference(num2, out name);
			if (key.Parent == entryReference.Parent && MemoryExtensions.SequenceEqual<byte>(key.Name, global::System.Span<byte>.op_Implicit(name)))
			{
				break;
			}
			num2 = entryReference.Next;
		}
		return num2;
	}

	private void EnsureCapacityBytes(int value)
	{
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		if (value < 0)
		{
			throw new ArgumentOutOfRangeException("value");
		}
		if (value > _capacity)
		{
			long num = Math.Max(value, 256);
			num = Math.Max(num, (long)(_capacity * 2));
			SetCapacity((int)Math.Min(num, 2147483647L));
		}
	}

	private void SetCapacity(int value)
	{
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		if (value < _length)
		{
			throw new ArgumentOutOfRangeException("value", "Capacity is smaller than the current length.");
		}
		if (value != _capacity)
		{
			byte[] array = new byte[value];
			Buffer.BlockCopy((global::System.Array)Entries, 0, (global::System.Array)array, 0, _length);
			Entries = array;
			_capacity = value;
		}
	}

	private int CountEntries()
	{
		int num = 0;
		int num2 = (4 + global::System.Runtime.CompilerServices.Unsafe.SizeOf<T>()) / 4;
		global::System.Span<int> span = MemoryMarshal.Cast<byte, int>(MemoryExtensions.AsSpan<byte>(Entries));
		for (int i = 0; i < Buckets.Length; i++)
		{
			int num3 = Buckets[i];
			while (num3 != -1)
			{
				num3 = span[num3 / 4 + num2];
				num++;
			}
		}
		return num;
	}

	private void Resize()
	{
		Resize(HashHelpers.ExpandPrime(_count));
	}

	private void Resize(int newSize)
	{
		int[] array = new int[newSize];
		MemoryExtensions.AsSpan<int>(array).Fill(-1);
		List<int> entryOffsets = GetEntryOffsets();
		for (int i = 0; i < entryOffsets.Count; i++)
		{
			global::System.Span<byte> name;
			ref RomFsEntry entryReference = ref GetEntryReference(entryOffsets[i], out name);
			int num = (int)((long)RomEntryKey.GetRomHashCode(entryReference.Parent, global::System.Span<byte>.op_Implicit(name)) % (long)newSize);
			entryReference.Next = array[num];
			array[num] = entryOffsets[i];
		}
		Buckets = array;
	}

	public void TrimExcess()
	{
		Resize(HashHelpers.GetRomFsPrime(_count));
		SetCapacity(_length);
	}

	private ref RomFsEntry GetEntryReference(int offset, out global::System.Span<byte> name)
	{
		ref RomFsEntry reference = ref global::System.Runtime.CompilerServices.Unsafe.As<byte, RomFsEntry>(ref Entries[offset]);
		name = MemoryExtensions.AsSpan<byte>(Entries, offset + _sizeOfEntry, reference.KeyLength);
		return ref reference;
	}

	private ref RomFsEntry GetEntryReference(int offset, out global::System.Span<byte> name, int nameLength)
	{
		ref RomFsEntry result = ref global::System.Runtime.CompilerServices.Unsafe.As<byte, RomFsEntry>(ref Entries[offset]);
		name = MemoryExtensions.AsSpan<byte>(Entries, offset + _sizeOfEntry, nameLength);
		return ref result;
	}

	private List<int> GetEntryOffsets()
	{
		List<int> val = new List<int>(_count);
		int num = (4 + global::System.Runtime.CompilerServices.Unsafe.SizeOf<T>()) / 4;
		global::System.Span<int> span = MemoryMarshal.Cast<byte, int>(MemoryExtensions.AsSpan<byte>(Entries));
		for (int i = 0; i < Buckets.Length; i++)
		{
			for (int num2 = Buckets[i]; num2 != -1; num2 = span[num2 / 4 + num])
			{
				val.Add(num2);
			}
		}
		val.Sort();
		return val;
	}

	private int EstimateEntryTableSize(int count)
	{
		return (_sizeOfEntry + 16) * count;
	}
}
