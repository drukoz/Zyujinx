using System;
using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Common.FixedArrays;
using LibHac.Crypto;
using LibHac.Fs;

namespace LibHac.FsSystem;

/// <summary>
/// Handles reading information from the <see cref="T:LibHac.FsSystem.NcaFsHeader" /> of a file system inside an NCA file.
/// </summary>
/// <remarks>Based on nnSdk 17.5.0 (FS 17.0.0)</remarks>
public class NcaFsHeaderReader
{
	private NcaFsHeader _header;

	private int _fsIndex;

	public NcaFsHeaderReader()
	{
		_fsIndex = -1;
	}

	public bool IsInitialized()
	{
		return _fsIndex >= 0;
	}

	public Result Initialize(NcaReader reader, int index)
	{
		_fsIndex = -1;
		Result result = reader.ReadHeader(out _header, index);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		Hash hash = default(Hash);
		global::System.Runtime.CompilerServices.Unsafe.SkipInit<Hash>(ref hash);
		reader.GetHashGeneratorFactorySelector().GetFactory(HashAlgorithmType.Sha2).GenerateHash(_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array32<byte>, byte>(ref hash.Value, 32), SpanHelpers.AsReadOnlyByteSpan(ref _header));
		reader.GetFsHeaderHash(out var outHash, index);
		if (!CryptoUtil.IsSameBytes(_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array32<byte>, byte>(in outHash.Value, 32), _003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array32<byte>, byte>(in hash.Value, 32), global::System.Runtime.CompilerServices.Unsafe.SizeOf<Hash>()))
		{
			return ResultFs.NcaFsHeaderHashVerificationFailed.Log();
		}
		_fsIndex = index;
		return Result.Success;
	}

	public ref readonly NcaFsHeader.HashData GetHashData()
	{
		return ref _header.HashDataValue;
	}

	public ushort GetVersion()
	{
		return _header.Version;
	}

	public int GetFsIndex()
	{
		return _fsIndex;
	}

	public NcaFsHeader.FsType GetFsType()
	{
		return _header.FsTypeValue;
	}

	public NcaFsHeader.HashType GetHashType()
	{
		return _header.HashTypeValue;
	}

	public NcaFsHeader.EncryptionType GetEncryptionType()
	{
		return _header.EncryptionTypeValue;
	}

	public NcaFsHeader.MetaDataHashType GetPatchMetaHashType()
	{
		return _header.MetaDataHashTypeValue;
	}

	public NcaFsHeader.MetaDataHashType GetSparseMetaHashType()
	{
		return _header.MetaDataHashTypeValue;
	}

	public Result GetHashTargetOffset(out long outOffset)
	{
		Result hashTargetOffset = _header.GetHashTargetOffset(out outOffset);
		if (hashTargetOffset.IsFailure())
		{
			return hashTargetOffset.Miss();
		}
		return Result.Success;
	}

	public bool IsSkipLayerHashEncryption()
	{
		return _header.IsSkipLayerHashEncryption();
	}

	public ref readonly NcaPatchInfo GetPatchInfo()
	{
		return ref _header.PatchInfo;
	}

	public NcaAesCtrUpperIv GetAesCtrUpperIv()
	{
		return _header.AesCtrUpperIv;
	}

	public bool ExistsSparseLayer()
	{
		return _header.SparseInfo.Generation != 0;
	}

	public ref readonly NcaSparseInfo GetSparseInfo()
	{
		return ref _header.SparseInfo;
	}

	public bool ExistsCompressionLayer()
	{
		if (_header.CompressionInfo.TableOffset != 0L)
		{
			return _header.CompressionInfo.TableSize != 0;
		}
		return false;
	}

	public ref readonly NcaCompressionInfo GetCompressionInfo()
	{
		return ref _header.CompressionInfo;
	}

	public bool ExistsPatchMetaHashLayer()
	{
		if (_header.MetaDataHashDataInfo.Size != 0L)
		{
			return GetPatchInfo().HasIndirectTable();
		}
		return false;
	}

	public bool ExistsSparseMetaHashLayer()
	{
		if (_header.MetaDataHashDataInfo.Size != 0L)
		{
			return ExistsSparseLayer();
		}
		return false;
	}

	public ref readonly NcaMetaDataHashDataInfo GetPatchMetaDataHashDataInfo()
	{
		return ref _header.MetaDataHashDataInfo;
	}

	public ref readonly NcaMetaDataHashDataInfo GetSparseMetaDataHashDataInfo()
	{
		return ref _header.MetaDataHashDataInfo;
	}

	public void GetRawData(global::System.Span<byte> outBuffer)
	{
		SpanHelpers.AsReadOnlyByteSpan(ref _header).CopyTo(outBuffer);
	}

	public Result Verify(NcaHeader.ContentType contentType)
	{
		Result result = _header.Verify();
		if (result.IsFailure())
		{
			return result.Miss();
		}
		uint num = _header.AesCtrUpperIv.SecureValue & 0xFFFFFFu;
		if (GetEncryptionType() == NcaFsHeader.EncryptionType.None)
		{
			if (num != 0)
			{
				return ResultFs.InvalidNcaFsHeader.Log();
			}
			return Result.Success;
		}
		switch (contentType)
		{
		case NcaHeader.ContentType.Program:
			switch (_fsIndex)
			{
			case 0:
				if (num != 1)
				{
					return ResultFs.InvalidNcaFsHeader.Log();
				}
				break;
			case 1:
				if (num != 2)
				{
					return ResultFs.InvalidNcaFsHeader.Log();
				}
				break;
			default:
				if (num != 0)
				{
					return ResultFs.InvalidNcaFsHeader.Log();
				}
				break;
			}
			break;
		case NcaHeader.ContentType.Manual:
			if (num != 4 && num != 5)
			{
				return ResultFs.InvalidNcaFsHeader.Log();
			}
			break;
		default:
			if (num != 0)
			{
				return ResultFs.InvalidNcaFsHeader.Log();
			}
			break;
		}
		return Result.Success;
	}
}
