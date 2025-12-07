using System;
using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Common.Keys;
using LibHac.Fs;
using LibHac.Tools.Fs;

namespace LibHac.FsSrv;

public class EmulatedGameCard
{
	[field: CompilerGenerated]
	private IStorage CardImageStorage
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	private uint Handle
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	private XciHeader CardHeader
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	private Xci CardImage
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	private KeySet KeySet
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	public EmulatedGameCard()
	{
	}

	public EmulatedGameCard(KeySet keySet)
	{
		KeySet = keySet;
	}

	public uint GetGameCardHandle()
	{
		return Handle;
	}

	public bool IsGameCardHandleInvalid(uint handle)
	{
		return Handle != handle;
	}

	public bool IsGameCardInserted()
	{
		return CardImageStorage != null;
	}

	public void InsertGameCard(IStorage cardImageStorage)
	{
		RemoveGameCard();
		CardImage = new Xci(KeySet, cardImageStorage);
		CardHeader = CardImage.Header;
		CardImageStorage = CardImage.BaseStorage;
	}

	public void RemoveGameCard()
	{
		if (IsGameCardInserted())
		{
			CardImageStorage = null;
			Handle++;
		}
	}

	internal Result GetXci(out Xci xci, uint handle)
	{
		UnsafeHelpers.SkipParamInit<Xci>(out xci);
		if (IsGameCardHandleInvalid(handle))
		{
			return ResultFs.GameCardFsCheckHandleInReadFailure.Log();
		}
		if (!IsGameCardInserted())
		{
			return ResultFs.GameCardCardNotInserted.Log();
		}
		xci = CardImage;
		return Result.Success;
	}

	public Result Read(uint handle, long offset, global::System.Span<byte> destination)
	{
		if (IsGameCardHandleInvalid(handle))
		{
			return ResultFs.GameCardFsCheckHandleInReadFailure.Log();
		}
		if (!IsGameCardInserted())
		{
			return ResultFs.GameCardCardNotInserted.Log();
		}
		return CardImageStorage.Read(offset, destination);
	}

	public Result GetGameCardImageHash(global::System.Span<byte> outBuffer)
	{
		if (outBuffer.Length < 32)
		{
			return ResultFs.GameCardPreconditionViolation.Log();
		}
		if (!IsGameCardInserted())
		{
			return ResultFs.GameCardCardNotInserted.Log();
		}
		MemoryExtensions.CopyTo<byte>(CardHeader.ImageHash, outBuffer.Slice(0, 32));
		return Result.Success;
	}

	public Result GetGameCardDeviceId(global::System.Span<byte> outBuffer)
	{
		if (outBuffer.Length < 16)
		{
			return ResultFs.GameCardPreconditionViolation.Log();
		}
		if (!IsGameCardInserted())
		{
			return ResultFs.GameCardCardNotInserted.Log();
		}
		return CardImageStorage.Read(28944L, outBuffer.Slice(0, 16));
	}

	internal Result GetCardInfo(out GameCardInfo cardInfo, uint handle)
	{
		UnsafeHelpers.SkipParamInit<GameCardInfo>(out cardInfo);
		if (IsGameCardHandleInvalid(handle))
		{
			return ResultFs.GameCardFsCheckHandleInGetStatusFailure.Log();
		}
		if (!IsGameCardInserted())
		{
			return ResultFs.GameCardCardNotInserted.Log();
		}
		cardInfo = GetCardInfoImpl();
		return Result.Success;
	}

	private GameCardInfo GetCardInfoImpl()
	{
		GameCardInfo gameCardInfo = new GameCardInfo();
		MemoryExtensions.AsSpan<byte>(CardHeader.RootPartitionHeaderHash).CopyTo(global::System.Span<byte>.op_Implicit(gameCardInfo.RootPartitionHeaderHash));
		gameCardInfo.PackageId = CardHeader.PackageId;
		gameCardInfo.Size = GameCard.GetGameCardSizeBytes(CardHeader.GameCardSize);
		gameCardInfo.RootPartitionOffset = CardHeader.RootPartitionOffset;
		gameCardInfo.RootPartitionHeaderSize = CardHeader.RootPartitionHeaderSize;
		gameCardInfo.SecureAreaOffset = GameCard.CardPageToOffset(CardHeader.LimAreaPage);
		gameCardInfo.SecureAreaSize = gameCardInfo.Size - gameCardInfo.SecureAreaOffset;
		gameCardInfo.UpdateVersion = CardHeader.UppVersion;
		gameCardInfo.UpdateTitleId = CardHeader.UppId;
		gameCardInfo.Attribute = CardHeader.Flags;
		return gameCardInfo;
	}
}
