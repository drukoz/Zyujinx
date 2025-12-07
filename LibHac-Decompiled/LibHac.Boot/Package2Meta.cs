using System;
using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Common.FixedArrays;
using LibHac.Util;

namespace LibHac.Boot;

public struct Package2Meta
{
	public static readonly uint ExpectedMagicValue = 825379664u;

	public Array16<byte> HeaderIv;

	public Array3<Array16<byte>> PayloadIvs;

	public Array16<byte> Padding40;

	public uint Magic;

	public uint EntryPoint;

	public Array4<byte> Padding58;

	public byte Package2Version;

	public byte BootloaderVersion;

	public Array3<uint> PayloadSizes;

	public Array4<byte> Padding6C;

	public Array3<uint> PayloadOffsets;

	public Array4<byte> Padding7C;

	public Array3<Array32<byte>> PayloadHashes;

	public Array32<byte> PaddingE0;

	public unsafe readonly uint GetSize()
	{
		global::System.ReadOnlySpan<uint> readOnlySpan = SpanHelpers.AsReadOnlySpan<Array16<byte>, uint>(ref HeaderIv);
		return *(uint*)readOnlySpan[0] ^ *(uint*)readOnlySpan[2] ^ *(uint*)readOnlySpan[3];
	}

	public readonly byte GetKeyGeneration()
	{
		return (byte)Math.Max(0, (_003CPrivateImplementationDetails_003E.InlineArrayElementRefReadOnly<Array16<byte>, byte>(in HeaderIv, 4) ^ _003CPrivateImplementationDetails_003E.InlineArrayElementRefReadOnly<Array16<byte>, byte>(in HeaderIv, 6) ^ _003CPrivateImplementationDetails_003E.InlineArrayElementRefReadOnly<Array16<byte>, byte>(in HeaderIv, 7)) - 1);
	}

	public unsafe readonly int GetPayloadFileOffset(int index)
	{
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		if ((uint)index >= 3u)
		{
			throw new IndexOutOfRangeException("Invalid payload index.");
		}
		int num = global::System.Runtime.CompilerServices.Unsafe.SizeOf<Package2Header>();
		for (int i = 0; i < index; i++)
		{
			num += (int)(*(uint*)_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array3<uint>, uint>(in PayloadSizes, 3)[i]);
		}
		return num;
	}

	public unsafe readonly Result Verify()
	{
		uint size = GetSize();
		byte keyGeneration = GetKeyGeneration();
		if (size < global::System.Runtime.CompilerServices.Unsafe.SizeOf<Package2Header>())
		{
			return ResultLibHac.InvalidPackage2MetaSizeA.Log();
		}
		if (size > 8372224)
		{
			return ResultLibHac.InvalidPackage2MetaSizeB.Log();
		}
		if (keyGeneration >= 32)
		{
			return ResultLibHac.InvalidPackage2MetaKeyGeneration.Log();
		}
		if (Magic != ExpectedMagicValue)
		{
			return ResultLibHac.InvalidPackage2MetaMagic.Log();
		}
		if (EntryPoint % 4u != 0)
		{
			return ResultLibHac.InvalidPackage2MetaEntryPointAlignment.Log();
		}
		for (int i = 0; i < 3; i++)
		{
			if (*(uint*)_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array3<uint>, uint>(in PayloadSizes, 3)[i] % 4u != 0)
			{
				return ResultLibHac.InvalidPackage2MetaPayloadSizeAlignment.Log();
			}
		}
		if (GetSize() != global::System.Runtime.CompilerServices.Unsafe.SizeOf<Package2Header>() + _003CPrivateImplementationDetails_003E.InlineArrayFirstElementRefReadOnly<Array3<uint>, uint>(in PayloadSizes) + _003CPrivateImplementationDetails_003E.InlineArrayElementRefReadOnly<Array3<uint>, uint>(in PayloadSizes, 1) + _003CPrivateImplementationDetails_003E.InlineArrayElementRefReadOnly<Array3<uint>, uint>(in PayloadSizes, 2))
		{
			return ResultLibHac.InvalidPackage2MetaTotalSize.Log();
		}
		for (int j = 0; j < 3; j++)
		{
			if (*(uint*)_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array3<uint>, uint>(in PayloadOffsets, 3)[j] > *(uint*)_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array3<uint>, uint>(in PayloadOffsets, 3)[j] + *(uint*)_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array3<uint>, uint>(in PayloadSizes, 3)[j])
			{
				return ResultLibHac.InvalidPackage2MetaPayloadSize.Log();
			}
		}
		for (int k = 0; k < 2; k++)
		{
			for (int l = k + 1; l < 3; l++)
			{
				if (Overlap.HasOverlap(*(uint*)_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array3<uint>, uint>(in PayloadOffsets, 3)[k], *(uint*)_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array3<uint>, uint>(in PayloadSizes, 3)[k], *(uint*)_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array3<uint>, uint>(in PayloadOffsets, 3)[l], *(uint*)_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array3<uint>, uint>(in PayloadSizes, 3)[l]))
				{
					return ResultLibHac.InvalidPackage2MetaPayloadsOverlap.Log();
				}
			}
		}
		for (int m = 0; m < 3; m++)
		{
			if (Overlap.Contains(*(uint*)_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array3<uint>, uint>(in PayloadOffsets, 3)[m], *(uint*)_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array3<uint>, uint>(in PayloadSizes, 3)[m], EntryPoint))
			{
				return Result.Success;
			}
		}
		return ResultLibHac.InvalidPackage2MetaEntryPointNotFound.Log();
	}
}
