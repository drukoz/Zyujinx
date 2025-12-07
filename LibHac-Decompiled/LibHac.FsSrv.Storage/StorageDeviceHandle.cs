using System;
using LibHac.Common.FixedArrays;

namespace LibHac.FsSrv.Storage;

public readonly struct StorageDeviceHandle : IEquatable<StorageDeviceHandle>
{
	public readonly uint Value;

	public readonly StorageDevicePortId PortId;

	public readonly Array11<byte> Reserved;

	public StorageDeviceHandle(uint value, StorageDevicePortId portId)
	{
		Value = value;
		PortId = portId;
		Reserved = default(Array11<byte>);
	}

	public override bool Equals(object obj)
	{
		if (obj is StorageDeviceHandle other)
		{
			return Equals(other);
		}
		return false;
	}

	public bool Equals(StorageDeviceHandle other)
	{
		if (Value == other.Value)
		{
			return PortId == other.PortId;
		}
		return false;
	}

	public static bool operator ==(StorageDeviceHandle left, StorageDeviceHandle right)
	{
		return left.Equals(right);
	}

	public static bool operator !=(StorageDeviceHandle left, StorageDeviceHandle right)
	{
		return !(left == right);
	}

	public override int GetHashCode()
	{
		return HashCode.Combine<uint, int>(Value, (int)PortId);
	}
}
