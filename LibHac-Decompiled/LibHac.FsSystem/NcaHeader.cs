using System;
using LibHac.Common.FixedArrays;
using LibHac.Fs;

namespace LibHac.FsSystem;

/// <summary>
/// The structure used as the header for an NCA file.
/// </summary>
/// <remarks>Based on nnSdk 14.3.0 (FS 14.1.0)</remarks>
public struct NcaHeader
{
	public enum ContentType : byte
	{
		Program,
		Meta,
		Control,
		Manual,
		Data,
		PublicData
	}

	public enum DistributionType : byte
	{
		Download,
		GameCard
	}

	public enum EncryptionType : byte
	{
		Auto,
		None
	}

	public enum DecryptionKey : byte
	{
		AesXts = 0,
		AesXts1 = 0,
		AesXts2 = 1,
		AesCtr = 2,
		AesCtrEx = 3,
		AesCtrHw = 4,
		Count = 5
	}

	public struct FsInfo
	{
		public uint StartSector;

		public uint EndSector;

		public uint HashSectors;

		public uint Reserved;
	}

	public static readonly uint Magic0 = 809583438u;

	public static readonly uint Magic1 = 826360654u;

	public static readonly uint Magic2 = 843137870u;

	public static readonly uint Magic3 = 859915086u;

	public static readonly uint CurrentMagic = Magic3;

	public static readonly int Size = 1024;

	public static readonly int FsCountMax = 4;

	public static readonly int HeaderSignCount = 2;

	public static readonly int HeaderSignSize = 256;

	public static readonly int EncryptedKeyAreaSize = 256;

	public static readonly int SectorSize = 512;

	public static readonly int SectorShift = 9;

	public static readonly int RightsIdSize = 16;

	public static readonly int XtsBlockSize = 512;

	public static readonly int CtrBlockSize = 16;

	public Array256<byte> Signature1;

	public Array256<byte> Signature2;

	public uint Magic;

	public DistributionType DistributionTypeValue;

	public ContentType ContentTypeValue;

	public byte KeyGeneration1;

	public byte KeyAreaEncryptionKeyIndex;

	public ulong ContentSize;

	public ulong ProgramId;

	public uint ContentIndex;

	public uint SdkAddonVersion;

	public byte KeyGeneration2;

	public byte Header1SignatureKeyGeneration;

	public Array2<byte> Reserved222;

	public Array3<uint> Reserved224;

	public Array16<byte> RightsId;

	public Array4<FsInfo> FsInfos;

	public Array4<Hash> FsHeaderHashes;

	public Array256<byte> EncryptedKeys;

	public static ulong SectorToByte(uint sectorIndex)
	{
		return (ulong)sectorIndex << SectorShift;
	}

	public static uint ByteToSector(ulong byteIndex)
	{
		return (uint)(byteIndex >> SectorShift);
	}

	public readonly byte GetProperKeyGeneration()
	{
		return Math.Max(KeyGeneration1, KeyGeneration2);
	}

	public readonly Result Verify()
	{
		if ((Magic & 0xFFFFFF) != 4277070 || (Magic & 0xFF000000u) > 855638016)
		{
			return ResultFs.InvalidNcaHeader.Log();
		}
		if (!_003CNcaHeader_003EF86E6EEF10B9C9228B0C3E1524E740422D9BCB96D3F360DFB6FEA227BDA9B7979__Anonymous.IsIncluded<int>((int)DistributionTypeValue, 0, 1))
		{
			return ResultFs.InvalidNcaHeader.Log();
		}
		if (!_003CNcaHeader_003EF86E6EEF10B9C9228B0C3E1524E740422D9BCB96D3F360DFB6FEA227BDA9B7979__Anonymous.IsIncluded<int>((int)ContentTypeValue, 0, 5))
		{
			return ResultFs.InvalidNcaHeader.Log();
		}
		if (KeyAreaEncryptionKeyIndex >= 3 && KeyAreaEncryptionKeyIndex != 255)
		{
			return ResultFs.InvalidNcaHeader.Log();
		}
		if (ProgramId == 0L)
		{
			return ResultFs.InvalidNcaHeader.Log();
		}
		if (SdkAddonVersion == 0)
		{
			return ResultFs.InvalidNcaHeader.Log();
		}
		if (!_003CNcaHeader_003EF86E6EEF10B9C9228B0C3E1524E740422D9BCB96D3F360DFB6FEA227BDA9B7979__Anonymous.IsZero(in Reserved222))
		{
			return ResultFs.InvalidNcaHeader.Log();
		}
		if (!_003CNcaHeader_003EF86E6EEF10B9C9228B0C3E1524E740422D9BCB96D3F360DFB6FEA227BDA9B7979__Anonymous.IsZero(in Reserved224))
		{
			return ResultFs.InvalidNcaHeader.Log();
		}
		long num = 9223372036854775807L;
		for (int i = 0; i < FsCountMax; i++)
		{
			if (((FsInfo)_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array4<FsInfo>, FsInfo>(in FsInfos, 4)[i]).StartSector != 0 || ((FsInfo)_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array4<FsInfo>, FsInfo>(in FsInfos, 4)[i]).EndSector != 0)
			{
				if (num == 9223372036854775807L)
				{
					num = ((FsInfo)_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array4<FsInfo>, FsInfo>(in FsInfos, 4)[i]).EndSector;
				}
				if (num < ((FsInfo)_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array4<FsInfo>, FsInfo>(in FsInfos, 4)[i]).EndSector || ((FsInfo)_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array4<FsInfo>, FsInfo>(in FsInfos, 4)[i]).StartSector >= ((FsInfo)_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array4<FsInfo>, FsInfo>(in FsInfos, 4)[i]).EndSector)
				{
					return ResultFs.InvalidNcaHeader.Log();
				}
				num = ((FsInfo)_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array4<FsInfo>, FsInfo>(in FsInfos, 4)[i]).StartSector;
				if (((FsInfo)_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array4<FsInfo>, FsInfo>(in FsInfos, 4)[i]).HashSectors != ByteToSector(512uL))
				{
					return ResultFs.InvalidNcaHeader.Log();
				}
			}
			else if (((FsInfo)_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array4<FsInfo>, FsInfo>(in FsInfos, 4)[i]).HashSectors != 0)
			{
				return ResultFs.InvalidNcaHeader.Log();
			}
			if (((FsInfo)_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array4<FsInfo>, FsInfo>(in FsInfos, 4)[i]).Reserved != 0)
			{
				return ResultFs.InvalidNcaHeader.Log();
			}
		}
		global::System.ReadOnlySpan<byte> readOnlySpan = _003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array256<byte>, byte>(in EncryptedKeys, 256);
		if (!_003CNcaHeader_003EF86E6EEF10B9C9228B0C3E1524E740422D9BCB96D3F360DFB6FEA227BDA9B7979__Anonymous.IsZero<byte>(readOnlySpan.Slice(80, readOnlySpan.Length - 80)))
		{
			return ResultFs.InvalidNcaHeader.Log();
		}
		if (!_003CNcaHeader_003EF86E6EEF10B9C9228B0C3E1524E740422D9BCB96D3F360DFB6FEA227BDA9B7979__Anonymous.IsZero<byte>(_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array256<byte>, byte>(in EncryptedKeys, 256).Slice(80, 176)))
		{
			return ResultFs.InvalidNcaHeader.Log();
		}
		return Result.Success;
	}
}
