using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Common.FixedArrays;
using LibHac.Fs;
using LibHac.Util;

namespace LibHac.FsSystem;

/// <summary>
/// The structure used as the header for an NCA file system.
/// </summary>
/// <remarks>Based on nnSdk 14.3.0 (FS 14.1.0)</remarks>
public struct NcaFsHeader
{
	public enum FsType : byte
	{
		RomFs,
		PartitionFs
	}

	public enum EncryptionType : byte
	{
		Auto,
		None,
		AesXts,
		AesCtr,
		AesCtrEx,
		AesCtrSkipLayerHash,
		AesCtrExSkipLayerHash
	}

	public enum HashType : byte
	{
		Auto,
		None,
		HierarchicalSha256Hash,
		HierarchicalIntegrityHash,
		AutoSha3,
		HierarchicalSha3256Hash,
		HierarchicalIntegritySha3Hash
	}

	public enum MetaDataHashType : byte
	{
		None,
		HierarchicalIntegrity,
		HierarchicalIntegritySha3
	}

	public struct Region
	{
		public long Offset;

		public long Size;
	}

	[StructLayout(2, Size = 248)]
	public struct HashData
	{
		public struct HierarchicalSha256Data
		{
			public Hash MasterHash;

			public int BlockSize;

			public int LayerCount;

			public Array5<Region> LayerRegions;

			public readonly Result Verify()
			{
				if (_003CNcaHeader_003EF86E6EEF10B9C9228B0C3E1524E740422D9BCB96D3F360DFB6FEA227BDA9B7979__Anonymous.IsZero(in MasterHash))
				{
					return ResultFs.InvalidNcaFsHeader.Log();
				}
				if (BlockSize <= 0 || !BitUtil.IsPowerOfTwo<int>(BlockSize))
				{
					return ResultFs.InvalidNcaFsHeader.Log();
				}
				if (LayerCount != 2)
				{
					return ResultFs.InvalidNcaFsHeader.Log();
				}
				long num = 0L;
				for (int i = 0; i < LayerCount; i++)
				{
					if (num > ((Region)_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array5<Region>, Region>(in LayerRegions, 5)[i]).Offset)
					{
						return ResultFs.InvalidNcaFsHeader.Log();
					}
					if (((Region)_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array5<Region>, Region>(in LayerRegions, 5)[i]).Size <= 0)
					{
						return ResultFs.InvalidNcaFsHeader.Log();
					}
					num = ((Region)_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array5<Region>, Region>(in LayerRegions, 5)[i]).Offset + ((Region)_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array5<Region>, Region>(in LayerRegions, 5)[i]).Size;
				}
				for (int j = LayerCount; j < 5; j++)
				{
					if (!_003CNcaHeader_003EF86E6EEF10B9C9228B0C3E1524E740422D9BCB96D3F360DFB6FEA227BDA9B7979__Anonymous.IsZero<Region>(_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array5<Region>, Region>(in LayerRegions, 5)[j]))
					{
						return ResultFs.InvalidNcaFsHeader.Log();
					}
				}
				return Result.Success;
			}
		}

		public struct IntegrityMetaInfo
		{
			public struct InfoLevelHash
			{
				public struct HierarchicalIntegrityVerificationLevelInformation
				{
					public Int64 Offset;

					public Int64 Size;

					public int OrderBlock;

					public Array4<byte> Reserved;
				}

				public struct SignatureSalt
				{
					public Array32<byte> Value;
				}

				public int MaxLayers;

				public Array6<HierarchicalIntegrityVerificationLevelInformation> Layers;

				public SignatureSalt Salt;
			}

			public const int HashSize = 32;

			public uint Magic;

			public uint Version;

			public uint MasterHashSize;

			public InfoLevelHash LevelHashInfo;

			public Hash MasterHash;

			public readonly Result Verify()
			{
				if (Magic != 1128683081)
				{
					return ResultFs.InvalidNcaFsHeader.Log();
				}
				if (Version != 131072)
				{
					return ResultFs.InvalidNcaFsHeader.Log();
				}
				if (MasterHashSize != 32)
				{
					return ResultFs.InvalidNcaFsHeader.Log();
				}
				if (!_003CNcaHeader_003EF86E6EEF10B9C9228B0C3E1524E740422D9BCB96D3F360DFB6FEA227BDA9B7979__Anonymous.IsIncluded<int>(LevelHashInfo.MaxLayers, 2, 7))
				{
					return ResultFs.InvalidNcaFsHeader.Log();
				}
				long num = 0L;
				global::System.ReadOnlySpan<InfoLevelHash.HierarchicalIntegrityVerificationLevelInformation> readOnlySpan;
				for (int i = 0; i < LevelHashInfo.MaxLayers - 1; i++)
				{
					readOnlySpan = _003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array6<InfoLevelHash.HierarchicalIntegrityVerificationLevelInformation>, InfoLevelHash.HierarchicalIntegrityVerificationLevelInformation>(in LevelHashInfo.Layers, 6);
					ref InfoLevelHash.HierarchicalIntegrityVerificationLevelInformation reference = readOnlySpan[i];
					if (reference.OrderBlock <= 0)
					{
						return ResultFs.InvalidNcaFsHeader.Log();
					}
					if (num > (long)reference.Offset || !Alignment.IsAligned<long>(reference.Offset.Get(), (ulong)(1 << reference.OrderBlock)))
					{
						return ResultFs.InvalidNcaFsHeader.Log();
					}
					if ((long)reference.Size <= 0)
					{
						return ResultFs.InvalidNcaFsHeader.Log();
					}
					if (!_003CNcaHeader_003EF86E6EEF10B9C9228B0C3E1524E740422D9BCB96D3F360DFB6FEA227BDA9B7979__Anonymous.IsZero<byte>(_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array4<byte>, byte>(in reference.Reserved, 4)))
					{
						return ResultFs.InvalidNcaFsHeader.Log();
					}
					num = (long)reference.Offset + (long)reference.Size;
				}
				for (int j = LevelHashInfo.MaxLayers - 1; j < 6; j++)
				{
					readOnlySpan = _003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array6<InfoLevelHash.HierarchicalIntegrityVerificationLevelInformation>, InfoLevelHash.HierarchicalIntegrityVerificationLevelInformation>(in LevelHashInfo.Layers, 6);
					if (!_003CNcaHeader_003EF86E6EEF10B9C9228B0C3E1524E740422D9BCB96D3F360DFB6FEA227BDA9B7979__Anonymous.IsZero<InfoLevelHash.HierarchicalIntegrityVerificationLevelInformation>(readOnlySpan[j]))
					{
						return ResultFs.InvalidNcaFsHeader.Log();
					}
				}
				return Result.Success;
			}
		}

		[FieldOffset(0)]
		public HierarchicalSha256Data HierarchicalSha256;

		[FieldOffset(0)]
		public IntegrityMetaInfo IntegrityMeta;
	}

	public ushort Version;

	public FsType FsTypeValue;

	public HashType HashTypeValue;

	public EncryptionType EncryptionTypeValue;

	public MetaDataHashType MetaDataHashTypeValue;

	public Array2<byte> Reserved;

	public HashData HashDataValue;

	public NcaPatchInfo PatchInfo;

	public NcaAesCtrUpperIv AesCtrUpperIv;

	public NcaSparseInfo SparseInfo;

	public NcaCompressionInfo CompressionInfo;

	public NcaMetaDataHashDataInfo MetaDataHashDataInfo;

	public Array48<byte> Padding;

	public Result Verify()
	{
		if (Version != 2)
		{
			return ResultFs.InvalidNcaFsHeader.Log();
		}
		if (!_003CNcaHeader_003EF86E6EEF10B9C9228B0C3E1524E740422D9BCB96D3F360DFB6FEA227BDA9B7979__Anonymous.IsIncluded<int>((int)FsTypeValue, 0, 1))
		{
			return ResultFs.InvalidNcaFsHeader.Log();
		}
		if (!_003CNcaHeader_003EF86E6EEF10B9C9228B0C3E1524E740422D9BCB96D3F360DFB6FEA227BDA9B7979__Anonymous.IsIncluded<int>((int)HashTypeValue, 1, 6) || HashTypeValue == HashType.AutoSha3)
		{
			return ResultFs.InvalidNcaFsHeader.Log();
		}
		if (!_003CNcaHeader_003EF86E6EEF10B9C9228B0C3E1524E740422D9BCB96D3F360DFB6FEA227BDA9B7979__Anonymous.IsIncluded<int>((int)EncryptionTypeValue, 1, 6))
		{
			return ResultFs.InvalidNcaFsHeader.Log();
		}
		if (!_003CNcaHeader_003EF86E6EEF10B9C9228B0C3E1524E740422D9BCB96D3F360DFB6FEA227BDA9B7979__Anonymous.IsIncluded<int>((int)MetaDataHashTypeValue, 0, 2))
		{
			return ResultFs.InvalidNcaFsHeader.Log();
		}
		if (!_003CNcaHeader_003EF86E6EEF10B9C9228B0C3E1524E740422D9BCB96D3F360DFB6FEA227BDA9B7979__Anonymous.IsZero(in Reserved))
		{
			return ResultFs.InvalidNcaFsHeader.Log();
		}
		switch (HashTypeValue)
		{
		case HashType.HierarchicalSha256Hash:
		case HashType.HierarchicalSha3256Hash:
		{
			Result result = HashDataValue.HierarchicalSha256.Verify();
			if (result.IsFailure())
			{
				return result.Miss();
			}
			if (!_003CNcaHeader_003EF86E6EEF10B9C9228B0C3E1524E740422D9BCB96D3F360DFB6FEA227BDA9B7979__Anonymous.IsZero(in HashDataValue, global::System.Runtime.CompilerServices.Unsafe.SizeOf<HashData.HierarchicalSha256Data>()))
			{
				return ResultFs.InvalidNcaFsHeader.Log();
			}
			break;
		}
		case HashType.HierarchicalIntegrityHash:
		case HashType.HierarchicalIntegritySha3Hash:
		{
			Result result2 = HashDataValue.IntegrityMeta.Verify();
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			if (!_003CNcaHeader_003EF86E6EEF10B9C9228B0C3E1524E740422D9BCB96D3F360DFB6FEA227BDA9B7979__Anonymous.IsZero(in HashDataValue, global::System.Runtime.CompilerServices.Unsafe.SizeOf<HashData.IntegrityMetaInfo>()))
			{
				return ResultFs.InvalidNcaFsHeader.Log();
			}
			break;
		}
		default:
			if (!_003CNcaHeader_003EF86E6EEF10B9C9228B0C3E1524E740422D9BCB96D3F360DFB6FEA227BDA9B7979__Anonymous.IsZero(in HashDataValue))
			{
				return ResultFs.InvalidNcaFsHeader.Log();
			}
			break;
		}
		if (EncryptionTypeValue == EncryptionType.AesCtrEx || EncryptionTypeValue == EncryptionType.AesCtrExSkipLayerHash)
		{
			if (PatchInfo.IndirectOffset < 0)
			{
				return ResultFs.InvalidNcaFsHeader.Log();
			}
			if (PatchInfo.IndirectSize <= 0)
			{
				return ResultFs.InvalidNcaFsHeader.Log();
			}
			if (_003CNcaHeader_003EF86E6EEF10B9C9228B0C3E1524E740422D9BCB96D3F360DFB6FEA227BDA9B7979__Anonymous.IsZero(in PatchInfo.IndirectHeader))
			{
				return ResultFs.InvalidNcaFsHeader.Log();
			}
			if (PatchInfo.AesCtrExOffset < 0)
			{
				return ResultFs.InvalidNcaFsHeader.Log();
			}
			if (MetaDataHashTypeValue == MetaDataHashType.None)
			{
				if (PatchInfo.AesCtrExSize <= 0)
				{
					return ResultFs.InvalidNcaFsHeader.Log();
				}
			}
			else if (PatchInfo.IndirectOffset == 0L)
			{
				if (PatchInfo.AesCtrExSize != 0L)
				{
					return ResultFs.InvalidNcaFsHeader.Log();
				}
			}
			else if (PatchInfo.AesCtrExSize <= 0)
			{
				return ResultFs.InvalidNcaFsHeader.Log();
			}
			if (_003CNcaHeader_003EF86E6EEF10B9C9228B0C3E1524E740422D9BCB96D3F360DFB6FEA227BDA9B7979__Anonymous.IsZero(in PatchInfo.AesCtrExHeader))
			{
				return ResultFs.InvalidNcaFsHeader.Log();
			}
		}
		else if (EncryptionTypeValue != EncryptionType.None && !_003CNcaHeader_003EF86E6EEF10B9C9228B0C3E1524E740422D9BCB96D3F360DFB6FEA227BDA9B7979__Anonymous.IsZero(in PatchInfo))
		{
			return ResultFs.InvalidNcaFsHeader.Log();
		}
		if (EncryptionTypeValue != EncryptionType.AesCtr && EncryptionTypeValue != EncryptionType.AesCtrEx && EncryptionTypeValue != EncryptionType.AesCtrSkipLayerHash && EncryptionTypeValue != EncryptionType.AesCtrExSkipLayerHash && !_003CNcaHeader_003EF86E6EEF10B9C9228B0C3E1524E740422D9BCB96D3F360DFB6FEA227BDA9B7979__Anonymous.IsZero(in AesCtrUpperIv))
		{
			return ResultFs.InvalidNcaFsHeader.Log();
		}
		if (SparseInfo.Generation != 0)
		{
			if (SparseInfo.MetaOffset < 0)
			{
				return ResultFs.InvalidNcaFsHeader.Log();
			}
			if (SparseInfo.MetaSize < 0)
			{
				return ResultFs.InvalidNcaFsHeader.Log();
			}
			if (SparseInfo.PhysicalOffset < 0)
			{
				return ResultFs.InvalidNcaFsHeader.Log();
			}
			if (!_003CNcaHeader_003EF86E6EEF10B9C9228B0C3E1524E740422D9BCB96D3F360DFB6FEA227BDA9B7979__Anonymous.IsZero(in SparseInfo.Reserved))
			{
				return ResultFs.InvalidNcaFsHeader.Log();
			}
			BucketTree.Header header = SpanHelpers.AsStruct<BucketTree.Header>(_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array16<byte>, byte>(ref SparseInfo.MetaHeader, 16));
			Result result3 = header.Verify();
			if (result3.IsFailure())
			{
				return result3.Miss();
			}
		}
		else if (!_003CNcaHeader_003EF86E6EEF10B9C9228B0C3E1524E740422D9BCB96D3F360DFB6FEA227BDA9B7979__Anonymous.IsZero(in SparseInfo))
		{
			return ResultFs.InvalidNcaFsHeader.Log();
		}
		if (MetaDataHashTypeValue != 0)
		{
			if (MetaDataHashDataInfo.Offset <= 0)
			{
				return ResultFs.InvalidNcaFsHeader.Log();
			}
			if (MetaDataHashDataInfo.Size <= 0)
			{
				return ResultFs.InvalidNcaFsHeader.Log();
			}
		}
		else if (!_003CNcaHeader_003EF86E6EEF10B9C9228B0C3E1524E740422D9BCB96D3F360DFB6FEA227BDA9B7979__Anonymous.IsZero(in MetaDataHashDataInfo))
		{
			return ResultFs.InvalidNcaFsHeader.Log();
		}
		if (!_003CNcaHeader_003EF86E6EEF10B9C9228B0C3E1524E740422D9BCB96D3F360DFB6FEA227BDA9B7979__Anonymous.IsZero(in Padding))
		{
			return ResultFs.InvalidNcaFsHeader.Log();
		}
		return Result.Success;
	}

	public readonly Result GetHashTargetOffset(out long outOffset)
	{
		UnsafeHelpers.SkipParamInit<long>(out outOffset);
		HashType hashTypeValue = HashTypeValue;
		if ((hashTypeValue == HashType.HierarchicalIntegrityHash || hashTypeValue == HashType.HierarchicalIntegritySha3Hash) ? true : false)
		{
			ref readonly HashData.IntegrityMetaInfo.InfoLevelHash levelHashInfo = ref HashDataValue.IntegrityMeta.LevelHashInfo;
			outOffset = ((HashData.IntegrityMetaInfo.InfoLevelHash.HierarchicalIntegrityVerificationLevelInformation)_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array6<HashData.IntegrityMetaInfo.InfoLevelHash.HierarchicalIntegrityVerificationLevelInformation>, HashData.IntegrityMetaInfo.InfoLevelHash.HierarchicalIntegrityVerificationLevelInformation>(in levelHashInfo.Layers, 6)[levelHashInfo.MaxLayers - 2]).Offset;
		}
		else
		{
			hashTypeValue = HashTypeValue;
			if ((hashTypeValue != HashType.HierarchicalSha256Hash && hashTypeValue != HashType.HierarchicalSha3256Hash) || 1 == 0)
			{
				return ResultFs.InvalidNcaFsHeader.Log();
			}
			ref readonly HashData.HierarchicalSha256Data hierarchicalSha = ref HashDataValue.HierarchicalSha256;
			outOffset = ((Region)_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array5<Region>, Region>(in hierarchicalSha.LayerRegions, 5)[hierarchicalSha.LayerCount - 1]).Offset;
		}
		return Result.Success;
	}

	public readonly bool IsSkipLayerHashEncryption()
	{
		EncryptionType encryptionTypeValue = EncryptionTypeValue;
		if (encryptionTypeValue - 5 <= EncryptionType.None)
		{
			return true;
		}
		return false;
	}
}
