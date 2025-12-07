using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Common.FixedArrays;
using LibHac.Crypto;
using LibHac.Diag;
using LibHac.Fs;
using LibHac.Gc.Impl;
using LibHac.Gc.Writer;

namespace LibHac.Gc;

public sealed class GameCardEmulated : IGcApi
{
	public readonly struct GameCardWriter : IGcWriterApi
	{
		private readonly GameCardEmulated _card;

		public GameCardWriter(GameCardEmulated card)
		{
			_card = card;
		}

		public void ChangeMode(AsicMode mode)
		{
			Abort.DoAbortUnless(_card._initialized, "Error: Gc lib is not initialized\n");
		}

		public Result ActivateForWriter()
		{
			Abort.DoAbortUnless(_card._initialized, "Error: Gc lib is not initialized\n");
			_card._writeMode = true;
			_card._activated = true;
			return Result.Success;
		}

		public Result EraseAndWriteParameter(MemorySize size, uint romAreaStartPageIndex)
		{
			return ResultFs.NotImplemented.Log();
		}

		public Result Write(global::System.ReadOnlySpan<byte> source, uint pageIndex, uint pageCount)
		{
			return ResultFs.NotImplemented.Log();
		}

		public Result GetCardAvailableRawSize(out long outSize)
		{
			outSize = 0L;
			return Result.Success;
		}

		public void SetVerifyEnableFlag(bool isEnabled)
		{
		}

		public void SetUserAsicFirmwareBuffer(global::System.ReadOnlySpan<byte> firmwareBuffer)
		{
		}

		public Result GetRmaInformation(out RmaInformation outRmaInformation)
		{
			outRmaInformation = default(RmaInformation);
			return Result.Success;
		}

		public Result WriteDevCardParam(in DevCardParameter devCardParam)
		{
			return Result.Success;
		}

		public Result ReadDevCardParam(out DevCardParameter outDevCardParam)
		{
			outDevCardParam = default(DevCardParameter);
			return Result.Success;
		}

		public Result ForceErase()
		{
			return Result.Success;
		}

		Result IGcWriterApi.WriteDevCardParam(in DevCardParameter devCardParam)
		{
			return WriteDevCardParam(in devCardParam);
		}
	}

	private const string LibNotInitializedMessage = "Error: Gc lib is not initialized\n";

	private SharedRef<IStorage> _cardStorage;

	private bool _attached;

	private bool _activated;

	private bool _isSecureMode;

	private bool _initialized;

	private bool _writeMode;

	private bool _hasKeyArea;

	private CardHeader _cardHeader;

	private T1CardCertificate _certificate;

	private Array32<byte> _imageHash;

	private static global::System.ReadOnlySpan<byte> CardHeaderKey => (global::System.ReadOnlySpan<byte>)new byte[16]
	{
		1, 197, 143, 231, 0, 45, 19, 90, 178, 154,
		63, 105, 51, 149, 116, 177
	};

	public GameCardWriter Writer => new GameCardWriter(this);

	IGcWriterApi IGcApi.Writer => Writer;

	private Result CheckCardReady()
	{
		if (!_attached)
		{
			return ResultFs.GameCardCardNotInserted.Log();
		}
		if (!_activated)
		{
			return ResultFs.GameCardCardNotActivated.Log();
		}
		return Result.Success;
	}

	private void DecryptCardHeader(ref CardHeader header)
	{
		global::System.Span<byte> span = stackalloc byte[16];
		for (int i = 0; i < 16; i++)
		{
			span[i] = _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array16<byte>, byte>(ref header.Iv, 16)[15 - i];
		}
		Aes.DecryptCbc128(SpanHelpers.AsReadOnlyByteSpan(ref header.EncryptedData), SpanHelpers.AsByteSpan(ref header.EncryptedData), CardHeaderKey, global::System.Span<byte>.op_Implicit(span));
	}

	private long GetCardSize(MemoryCapacity memoryCapacity)
	{
		return memoryCapacity switch
		{
			MemoryCapacity.Capacity1GB => 998244352L, 
			MemoryCapacity.Capacity2GB => 1996488704L, 
			MemoryCapacity.Capacity4GB => 3992977408L, 
			MemoryCapacity.Capacity8GB => 7985954816L, 
			MemoryCapacity.Capacity16GB => 15971909632L, 
			MemoryCapacity.Capacity32GB => 31943819264L, 
			_ => 0L, 
		};
	}

	public void InsertGameCard([In][RequiresLocation] ref SharedRef<IStorage> storage)
	{
		_attached = false;
		_activated = false;
		_cardStorage.SetByCopy(ref storage);
		_hasKeyArea = HasKeyArea(_cardStorage.Get);
		if (storage.HasValue)
		{
			Abort.DoAbortUnlessSuccess(ReadBaseStorage(256L, SpanHelpers.AsByteSpan(ref _cardHeader)));
			Abort.DoAbortUnlessSuccess(ReadBaseStorage(28672L, SpanHelpers.AsByteSpan(ref _certificate)));
			Sha256.GenerateSha256Hash(SpanHelpers.AsReadOnlyByteSpan(ref _cardHeader), _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array32<byte>, byte>(ref _imageHash, 32));
			DecryptCardHeader(ref _cardHeader);
			_attached = true;
		}
	}

	public void RemoveGameCard()
	{
		_cardStorage.Destroy();
		_attached = false;
		_activated = false;
	}

	private static bool HasKeyArea(IStorage baseStorage)
	{
		if (baseStorage == null)
		{
			return false;
		}
		if (baseStorage.GetSize(out var size).IsFailure())
		{
			return false;
		}
		if (size >= 4356)
		{
			uint reference = 0u;
			if (baseStorage.Read(4352L, SpanHelpers.AsByteSpan<uint>(ref reference)).IsFailure())
			{
				return false;
			}
			if (reference == CardHeader.HeaderMagic)
			{
				return true;
			}
		}
		return false;
	}

	private Result ReadBaseStorage(long offset, global::System.Span<byte> destination)
	{
		long offset2 = (_hasKeyArea ? (4096 + offset) : offset);
		return _cardStorage.Get.Read(offset2, destination).Ret();
	}

	public void PresetInternalKeys(global::System.ReadOnlySpan<byte> gameCardKey, global::System.ReadOnlySpan<byte> gameCardCertificate)
	{
	}

	public void Initialize(global::System.Memory<byte> workBuffer, ulong deviceBufferAddress)
	{
		_initialized = true;
	}

	public void FinalizeGc()
	{
		_initialized = false;
	}

	public void PowerOffGameCard()
	{
	}

	public void RegisterDeviceVirtualAddress(global::System.Memory<byte> buffer, ulong deviceBufferAddress)
	{
	}

	public void UnregisterDeviceVirtualAddress(global::System.Memory<byte> buffer, ulong deviceBufferAddress)
	{
	}

	public Result GetInitializationResult()
	{
		Abort.DoAbortUnless(_initialized, "Error: Gc lib is not initialized\n");
		return Result.Success;
	}

	public Result Activate()
	{
		Abort.DoAbortUnless(_initialized, "Error: Gc lib is not initialized\n");
		_activated = true;
		_writeMode = false;
		return Result.Success;
	}

	public void Deactivate()
	{
		Abort.DoAbortUnless(_initialized, "Error: Gc lib is not initialized\n");
		_activated = false;
		_isSecureMode = false;
	}

	public Result SetCardToSecureMode()
	{
		Abort.DoAbortUnless(_initialized, "Error: Gc lib is not initialized\n");
		Result result = CheckCardReady();
		if (result.IsFailure())
		{
			return result.Miss();
		}
		_isSecureMode = true;
		return Result.Success;
	}

	public Result Read(global::System.Span<byte> destination, uint pageAddress, uint pageCount)
	{
		Abort.DoAbortUnless(_initialized, "Error: Gc lib is not initialized\n");
		Result result = CheckCardReady();
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (destination.Length == 0)
		{
			return Result.Success;
		}
		int limAreaPage = (int)_cardHeader.LimAreaPage;
		bool flag = pageAddress < limAreaPage;
		bool flag2 = pageAddress + pageCount - 1 >= limAreaPage;
		if (flag && flag2)
		{
			return ResultFs.GameCardInvalidAccessAcrossMode.Log();
		}
		if (flag2 && !_isSecureMode)
		{
			return ResultFs.GameCardInvalidSecureAccess.Log();
		}
		if (flag && _isSecureMode)
		{
			return ResultFs.GameCardInvalidNormalAccess.Log();
		}
		result = ReadBaseStorage(pageAddress * 512, destination);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public void PutToSleep()
	{
		Abort.DoAbortUnless(_initialized, "Error: Gc lib is not initialized\n");
	}

	public void Awaken()
	{
		Abort.DoAbortUnless(_initialized, "Error: Gc lib is not initialized\n");
	}

	public bool IsCardInserted()
	{
		Abort.DoAbortUnless(_initialized, "Error: Gc lib is not initialized\n");
		return _attached;
	}

	public bool IsCardActivationValid()
	{
		Abort.DoAbortUnless(_initialized, "Error: Gc lib is not initialized\n");
		return _activated;
	}

	public Result GetCardStatus(out GameCardStatus outStatus)
	{
		outStatus = default(GameCardStatus);
		Abort.DoAbortUnless(_initialized, "Error: Gc lib is not initialized\n");
		Result result = CheckCardReady();
		if (result.IsFailure())
		{
			return result.Miss();
		}
		long cardSize = GetCardSize((MemoryCapacity)_cardHeader.RomSize);
		GameCardStatus gameCardStatus = default(GameCardStatus);
		gameCardStatus.CupVersion = _cardHeader.EncryptedData.CupVersion;
		gameCardStatus.PackageId = _cardHeader.PackageId;
		gameCardStatus.CardSize = cardSize;
		gameCardStatus.PartitionFsHeaderHash = _cardHeader.PartitionFsHeaderHash;
		gameCardStatus.CupId = _cardHeader.EncryptedData.CupId;
		gameCardStatus.CompatibilityType = _cardHeader.EncryptedData.CompatibilityType;
		gameCardStatus.PartitionFsHeaderAddress = _cardHeader.PartitionFsHeaderAddress;
		gameCardStatus.PartitionFsHeaderSize = _cardHeader.PartitionFsHeaderSize;
		gameCardStatus.NormalAreaSize = _cardHeader.LimAreaPage * 512;
		gameCardStatus.SecureAreaSize = cardSize - gameCardStatus.NormalAreaSize;
		gameCardStatus.Flags = _cardHeader.Flags;
		outStatus = gameCardStatus;
		return Result.Success;
	}

	public Result GetCardDeviceId(global::System.Span<byte> destBuffer)
	{
		Abort.DoAbortUnless(_initialized, "Error: Gc lib is not initialized\n");
		if (!_isSecureMode)
		{
			return ResultFs.GameCardStateCardSecureModeRequired.Log();
		}
		Result result = CheckCardReady();
		if (result.IsFailure())
		{
			return result.Miss();
		}
		_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array16<byte>, byte>(ref _certificate.T1CardDeviceId, 16).CopyTo(destBuffer);
		return Result.Success;
	}

	public Result GetCardDeviceCertificate(global::System.Span<byte> destBuffer)
	{
		Abort.DoAbortUnless(_initialized, "Error: Gc lib is not initialized\n");
		if (!_isSecureMode)
		{
			return ResultFs.GameCardInvalidGetCardDeviceCertificate.Log();
		}
		Result result = CheckCardReady();
		if (result.IsFailure())
		{
			return result.Miss();
		}
		SpanHelpers.AsReadOnlyByteSpan(ref _certificate).Slice(0, 512).CopyTo(destBuffer);
		return Result.Success;
	}

	public Result ChallengeCardExistence(global::System.Span<byte> responseBuffer, global::System.ReadOnlySpan<byte> challengeSeedBuffer, global::System.ReadOnlySpan<byte> challengeValueBuffer)
	{
		Abort.DoAbortUnless(_initialized, "Error: Gc lib is not initialized\n");
		return CheckCardReady().Ret();
	}

	public Result GetCardImageHash(global::System.Span<byte> destBuffer)
	{
		Abort.DoAbortUnless(_initialized, "Error: Gc lib is not initialized\n");
		Result result = CheckCardReady();
		if (result.IsFailure())
		{
			return result.Miss();
		}
		_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array32<byte>, byte>(ref _imageHash, 32).CopyTo(destBuffer);
		return Result.Success;
	}

	public Result GetGameCardIdSet(out GameCardIdSet outGcIdSet)
	{
		Abort.DoAbortUnless(_initialized, "Error: Gc lib is not initialized\n");
		outGcIdSet = default(GameCardIdSet);
		return Result.Success;
	}

	public void RegisterDetectionEventCallback(Action<object> function, object args)
	{
	}

	public void UnregisterDetectionEventCallback()
	{
	}

	public Result GetCardHeader(global::System.Span<byte> destBuffer)
	{
		Abort.DoAbortUnless(_initialized, "Error: Gc lib is not initialized\n");
		return Result.Success;
	}

	public Result GetErrorInfo(out GameCardErrorReportInfo outErrorReportInfo)
	{
		Abort.DoAbortUnless(_initialized, "Error: Gc lib is not initialized\n");
		outErrorReportInfo = default(GameCardErrorReportInfo);
		return Result.Success;
	}

	public Result GetAsicCertificate(out GameCardAsicCertificateSet outCertificateSet)
	{
		Abort.DoAbortUnless(_initialized, "Error: Gc lib is not initialized\n");
		outCertificateSet = default(GameCardAsicCertificateSet);
		return Result.Success;
	}

	void IGcApi.InsertGameCard([In][RequiresLocation] ref SharedRef<IStorage> storage)
	{
		InsertGameCard(ref storage);
	}
}
