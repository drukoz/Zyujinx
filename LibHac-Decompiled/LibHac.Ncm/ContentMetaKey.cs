using System;
using System.Buffers.Binary;
using System.Runtime.CompilerServices;

namespace LibHac.Ncm;

public class ContentMetaKey : IComparable<ContentMetaKey>, IComparable, IEquatable<ContentMetaKey>
{
	private bool _isFrozen;

	[field: CompilerGenerated]
	public ulong TitleId
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		private set;
	}

	[field: CompilerGenerated]
	public uint Version
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		private set;
	}

	[field: CompilerGenerated]
	public ContentMetaType Type
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		private set;
	}

	[field: CompilerGenerated]
	public ContentMetaAttribute Attributes
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		private set;
	}

	public int ExportSize => 16;

	public void ToBytes(global::System.Span<byte> output)
	{
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		if (output.Length < ExportSize)
		{
			throw new InvalidOperationException("Output buffer is too small.");
		}
		BinaryPrimitives.WriteUInt64LittleEndian(output, TitleId);
		BinaryPrimitives.WriteUInt32LittleEndian(output.Slice(8), Version);
		output[12] = (byte)Type;
		output[13] = (byte)Attributes;
	}

	public unsafe void FromBytes(global::System.ReadOnlySpan<byte> input)
	{
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		if (_isFrozen)
		{
			throw new InvalidOperationException("Unable to modify frozen object.");
		}
		if (input.Length < ExportSize)
		{
			throw new InvalidOperationException("Input data is too short.");
		}
		TitleId = BinaryPrimitives.ReadUInt64LittleEndian(input);
		Version = BinaryPrimitives.ReadUInt32LittleEndian(input.Slice(8));
		Type = *(ContentMetaType*)input[12];
		Attributes = *(ContentMetaAttribute*)input[13];
	}

	public void Freeze()
	{
		_isFrozen = true;
	}

	public bool Equals(ContentMetaKey other)
	{
		if (other != null && TitleId == other.TitleId && Version == other.Version && Type == other.Type)
		{
			return Attributes == other.Attributes;
		}
		return false;
	}

	public override bool Equals(object obj)
	{
		if (obj is ContentMetaKey other)
		{
			return Equals(other);
		}
		return false;
	}

	public override int GetHashCode()
	{
		return HashCode.Combine<ulong, uint, ContentMetaType, ContentMetaAttribute>(TitleId, Version, Type, Attributes);
	}

	public int CompareTo(ContentMetaKey other)
	{
		if (this == other)
		{
			return 0;
		}
		if (other == null)
		{
			return 1;
		}
		int num = TitleId.CompareTo(other.TitleId);
		if (num != 0)
		{
			return num;
		}
		int num2 = Version.CompareTo(other.Version);
		if (num2 != 0)
		{
			return num2;
		}
		int num3 = ((global::System.Enum)Type).CompareTo((object)other.Type);
		if (num3 != 0)
		{
			return num3;
		}
		return ((global::System.Enum)Attributes).CompareTo((object)other.Attributes);
	}

	public int CompareTo(object obj)
	{
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		if (obj == null)
		{
			return 1;
		}
		if (!(obj is ContentMetaKey other))
		{
			throw new ArgumentException("Object must be of type ContentMetaKey");
		}
		return CompareTo(other);
	}
}
