using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Common.FixedArrays;
using LibHac.Crypto;
using LibHac.Fs;
using LibHac.Spl;

namespace LibHac.FsSystem;

/// <summary>
/// Handles reading information from an NCA's header.
/// </summary>
/// <remarks>Based on nnSdk 17.5.0 (FS 17.0.0)</remarks>
public class NcaReader : global::System.IDisposable
{
	private RuntimeNcaHeader _header;

	private SharedRef<IStorage> _bodyStorage;

	private SharedRef<IStorage> _headerStorage;

	private SharedRef<IAesCtrDecryptor> _aesCtrDecryptor;

	private GetDecompressorFunction _getDecompressorFunc;

	private IHash256GeneratorFactorySelector _hashGeneratorFactorySelector;

	public NcaReader(in RuntimeNcaHeader runtimeNcaHeader, [In][RequiresLocation] ref SharedRef<IStorage> notVerifiedHeaderStorage, [In][RequiresLocation] ref SharedRef<IStorage> bodyStorage, [In][RequiresLocation] ref SharedRef<IAesCtrDecryptor> aesCtrDecryptor, in NcaCompressionConfiguration compressionConfig, IHash256GeneratorFactorySelector hashGeneratorFactorySelector)
	{
		_header = runtimeNcaHeader;
		_headerStorage = SharedRef<IStorage>.CreateCopy(ref notVerifiedHeaderStorage);
		_bodyStorage = SharedRef<IStorage>.CreateCopy(ref bodyStorage);
		_aesCtrDecryptor = SharedRef<IAesCtrDecryptor>.CreateCopy(ref aesCtrDecryptor);
		_getDecompressorFunc = compressionConfig.GetDecompressorFunc;
		_hashGeneratorFactorySelector = hashGeneratorFactorySelector;
	}

	public void Dispose()
	{
		_bodyStorage.Destroy();
		_headerStorage.Destroy();
		_aesCtrDecryptor.Destroy();
	}

	public Result ReadHeader(out NcaFsHeader outHeader, int index)
	{
		UnsafeHelpers.SkipParamInit<NcaFsHeader>(out outHeader);
		long offset = _header.FsHeadersOffset + (long)global::System.Runtime.CompilerServices.Unsafe.SizeOf<NcaFsHeader>() * (long)index;
		return _headerStorage.Get.Read(offset, SpanHelpers.AsByteSpan(ref outHeader)).Ret();
	}

	public Result GetHeaderSign2(global::System.Span<byte> outBuffer)
	{
		return _headerStorage.Get.Read(_header.Header2SignInfo.Size, outBuffer.Slice(0, (int)_header.Header2SignInfo.Size)).Ret();
	}

	public void GetHeaderSign2TargetHash(global::System.Span<byte> outBuffer)
	{
		_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array32<byte>, byte>(ref _header.Header2SignInfo.Hash.Value, 32).CopyTo(outBuffer);
	}

	public SharedRef<IStorage> GetSharedBodyStorage()
	{
		return SharedRef<IStorage>.CreateCopy(ref _bodyStorage);
	}

	public NcaHeader.DistributionType GetDistributionType()
	{
		return _header.DistributionType;
	}

	public NcaHeader.ContentType GetContentType()
	{
		return _header.ContentType;
	}

	public byte GetKeyGeneration()
	{
		return _header.KeyGeneration;
	}

	public ulong GetProgramId()
	{
		return _header.ProgramId;
	}

	public void GetRightsId(global::System.Span<byte> outBuffer)
	{
		_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array16<byte>, byte>(ref _header.RightsId, 16).CopyTo(outBuffer);
	}

	public bool HasFsInfo(int index)
	{
		if (_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array4<RuntimeNcaHeader.FsInfo>, RuntimeNcaHeader.FsInfo>(ref _header.FsInfos, 4)[index].StartSector == 0)
		{
			return _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array4<RuntimeNcaHeader.FsInfo>, RuntimeNcaHeader.FsInfo>(ref _header.FsInfos, 4)[index].EndSector != 0;
		}
		return true;
	}

	public void GetFsHeaderHash(out Hash outHash, int index)
	{
		outHash = _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array4<RuntimeNcaHeader.FsInfo>, RuntimeNcaHeader.FsInfo>(ref _header.FsInfos, 4)[index].Hash;
	}

	public void GetFsInfo(out NcaHeader.FsInfo outFsInfo, int index)
	{
		outFsInfo = new NcaHeader.FsInfo
		{
			StartSector = _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array4<RuntimeNcaHeader.FsInfo>, RuntimeNcaHeader.FsInfo>(ref _header.FsInfos, 4)[index].StartSector,
			EndSector = _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array4<RuntimeNcaHeader.FsInfo>, RuntimeNcaHeader.FsInfo>(ref _header.FsInfos, 4)[index].EndSector,
			HashSectors = _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array4<RuntimeNcaHeader.FsInfo>, RuntimeNcaHeader.FsInfo>(ref _header.FsInfos, 4)[index].HashSectors,
			Reserved = 0u
		};
	}

	public ulong GetFsOffset(int index)
	{
		return NcaHeader.SectorToByte(_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array4<RuntimeNcaHeader.FsInfo>, RuntimeNcaHeader.FsInfo>(ref _header.FsInfos, 4)[index].StartSector);
	}

	public ulong GetFsEndOffset(int index)
	{
		return NcaHeader.SectorToByte(_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array4<RuntimeNcaHeader.FsInfo>, RuntimeNcaHeader.FsInfo>(ref _header.FsInfos, 4)[index].EndSector);
	}

	public ulong GetFsSize(int index)
	{
		return NcaHeader.SectorToByte(_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array4<RuntimeNcaHeader.FsInfo>, RuntimeNcaHeader.FsInfo>(ref _header.FsInfos, 4)[index].EndSector - _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array4<RuntimeNcaHeader.FsInfo>, RuntimeNcaHeader.FsInfo>(ref _header.FsInfos, 4)[index].StartSector);
	}

	public void PrioritizeSwAes()
	{
		if (_aesCtrDecryptor.HasValue)
		{
			_aesCtrDecryptor.Get.PrioritizeSw();
		}
	}

	public void SetExternalDecryptionKey(in AccessKey keySource)
	{
		if (_aesCtrDecryptor.HasValue)
		{
			_aesCtrDecryptor.Get.SetExternalKeySource(in keySource);
		}
	}

	public RuntimeNcaHeader GetHeader()
	{
		return _header;
	}

	public SharedRef<IAesCtrDecryptor> GetDecryptor()
	{
		return SharedRef<IAesCtrDecryptor>.CreateCopy(ref _aesCtrDecryptor);
	}

	public GetDecompressorFunction GetDecompressor()
	{
		return _getDecompressorFunc;
	}

	public IHash256GeneratorFactorySelector GetHashGeneratorFactorySelector()
	{
		return _hashGeneratorFactorySelector;
	}

	public Result Verify()
	{
		for (int i = 0; i < NcaHeader.FsCountMax; i++)
		{
			NcaFsHeaderReader ncaFsHeaderReader = new NcaFsHeaderReader();
			if (HasFsInfo(i))
			{
				Result result = ncaFsHeaderReader.Initialize(this, i);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				result = ncaFsHeaderReader.Verify(_header.ContentType);
				if (result.IsFailure())
				{
					return result.Miss();
				}
			}
			else
			{
				NcaFsHeader outHeader;
				Result result2 = ReadHeader(out outHeader, i);
				if (result2.IsFailure())
				{
					return result2.Miss();
				}
				NcaFsHeader reference = default(NcaFsHeader);
				if (!CryptoUtil.IsSameBytes(SpanHelpers.AsReadOnlyByteSpan(ref outHeader), SpanHelpers.AsReadOnlyByteSpan(ref reference), global::System.Runtime.CompilerServices.Unsafe.SizeOf<NcaFsHeader>()))
				{
					return ResultFs.InvalidNcaFsHeader.Log();
				}
			}
		}
		return Result.Success;
	}
}
