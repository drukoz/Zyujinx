using System;
using System.Diagnostics;
using LibHac.Util;

namespace LibHac.Common.Keys;

[DebuggerDisplay("{Name}")]
public readonly struct KeyInfo
{
	public enum KeyRangeType : byte
	{
		Single,
		Range
	}

	[Flags]
	public enum KeyType : byte
	{
		Common = 1,
		Device = 2,
		Root = 4,
		Seed = 8,
		Derived = 0x10,
		/// <summary>Specifies that a seed is different in prod and dev.</summary>
		DifferentDev = 0x20,
		CommonRoot = 0x25,
		CommonRootSame = 5,
		CommonSeed = 9,
		CommonSeedDiff = 0x29,
		CommonDrvd = 0x31,
		DeviceRoot = 6,
		DeviceDrvd = 0x12
	}

	public delegate global::System.Span<byte> KeyGetter(KeySet keySet, int i);

	public readonly string Name;

	public readonly KeyGetter Getter;

	public readonly int Group;

	public readonly KeyRangeType RangeType;

	public readonly KeyType Type;

	public readonly byte RangeStart;

	public readonly byte RangeEnd;

	public int NameLength => Name.Length + ((RangeType == KeyRangeType.Range) ? 3 : 0);

	public KeyInfo(int group, KeyType type, string name, KeyGetter retrieveFunc)
	{
		Name = name;
		RangeType = KeyRangeType.Single;
		Type = type;
		RangeStart = 0;
		RangeEnd = 0;
		Group = group;
		Getter = retrieveFunc;
	}

	public KeyInfo(int group, KeyType type, string name, byte rangeStart, byte rangeEnd, KeyGetter retrieveFunc)
	{
		Name = name;
		RangeType = KeyRangeType.Range;
		Type = type;
		RangeStart = rangeStart;
		RangeEnd = rangeEnd;
		Group = group;
		Getter = retrieveFunc;
	}

	public bool Matches(global::System.ReadOnlySpan<char> keyName, out int keyIndex, out bool isDev)
	{
		keyIndex = 0;
		isDev = false;
		return RangeType switch
		{
			KeyRangeType.Single => MatchesSingle(keyName, out isDev), 
			KeyRangeType.Range => MatchesRangedKey(keyName, ref keyIndex, out isDev), 
			_ => false, 
		};
	}

	private bool MatchesSingle(global::System.ReadOnlySpan<char> keyName, out bool isDev)
	{
		isDev = false;
		if (keyName.Length == NameLength + 4)
		{
			if (!MemoryExtensions.SequenceEqual<char>(keyName.Slice(Name.Length, 4), string.op_Implicit("_dev")))
			{
				return false;
			}
			isDev = true;
		}
		else if (keyName.Length != NameLength)
		{
			return false;
		}
		return MemoryExtensions.SequenceEqual<char>(keyName.Slice(0, Name.Length), string.op_Implicit(Name));
	}

	private unsafe bool MatchesRangedKey(global::System.ReadOnlySpan<char> keyName, ref int keyIndex, out bool isDev)
	{
		isDev = false;
		if (keyName.Length == Name.Length + 7)
		{
			if (!MemoryExtensions.SequenceEqual<char>(keyName.Slice(Name.Length, 4), string.op_Implicit("_dev")))
			{
				return false;
			}
			isDev = true;
		}
		else if (keyName.Length != Name.Length + 3)
		{
			return false;
		}
		if (!MemoryExtensions.SequenceEqual<char>(keyName.Slice(0, Name.Length), string.op_Implicit(Name)))
		{
			return false;
		}
		if (*(ushort*)keyName[keyName.Length - 3] != 95)
		{
			return false;
		}
		byte reference = 0;
		if (!StringUtils.TryFromHexString(keyName.Slice(keyName.Length - 2, 2), SpanHelpers.AsSpan<byte>(ref reference)))
		{
			return false;
		}
		if (reference < RangeStart || reference >= RangeEnd)
		{
			return false;
		}
		keyIndex = reference;
		return true;
	}

	private static bool IsKeyTypeValid(KeyType type)
	{
		KeyType keyType = type & (KeyType.Common | KeyType.Device);
		KeyType keyType2 = type & (KeyType.Root | KeyType.Seed | KeyType.Derived);
		bool num = keyType == KeyType.Common || keyType == KeyType.Device;
		bool flag = keyType2 == KeyType.Root || keyType2 == KeyType.Seed || keyType2 == KeyType.Derived;
		return num && flag;
	}
}
