using System;
using LibHac.Common;
using LibHac.Util;

namespace LibHac.Sm;

public readonly struct ServiceName : IEquatable<ServiceName>
{
	private const int MaxLength = 8;

	public readonly ulong Name;

	public unsafe static ServiceName Encode(global::System.ReadOnlySpan<char> name)
	{
		ServiceName reference = default(ServiceName);
		int num = Math.Min(8, name.Length);
		for (int i = 0; i < num; i++)
		{
			SpanHelpers.AsByteSpan(ref reference)[i] = (byte)(*(ushort*)name[i]);
		}
		return reference;
	}

	public override bool Equals(object obj)
	{
		if (obj is ServiceName other)
		{
			return Equals(other);
		}
		return false;
	}

	public bool Equals(ServiceName other)
	{
		return Name == other.Name;
	}

	public override int GetHashCode()
	{
		return Name.GetHashCode();
	}

	public static bool operator ==(ServiceName left, ServiceName right)
	{
		return left.Equals(right);
	}

	public static bool operator !=(ServiceName left, ServiceName right)
	{
		return !(left == right);
	}

	public override string ToString()
	{
		ulong reference = Name;
		return StringUtils.Utf8ZToString(SpanHelpers.AsReadOnlyByteSpan<ulong>(ref reference));
	}
}
