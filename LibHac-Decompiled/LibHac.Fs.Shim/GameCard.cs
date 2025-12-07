using System;
using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Diag;
using LibHac.Fs.Fsa;
using LibHac.Fs.Impl;
using LibHac.FsSrv.Sf;
using LibHac.Gc;
using LibHac.Os;
using LibHac.Sf;
using LibHac.Util;

namespace LibHac.Fs.Shim;

/// <summary>
/// Contains functions used for mounting and interacting with the game card.
/// </summary>
/// <remarks>Based on nnSdk 14.3.0</remarks>
[SkipLocalsInit]
public static class GameCard
{
	private class GameCardCommonMountNameGenerator : ICommonMountNameGenerator, global::System.IDisposable
	{
		private readonly uint _handle;

		private readonly GameCardPartition _partitionId;

		public GameCardCommonMountNameGenerator(uint handle, GameCardPartition partitionId)
		{
			_handle = handle;
			_partitionId = partitionId;
		}

		public void Dispose()
		{
		}

		public Result GenerateCommonMountName(global::System.Span<byte> nameBuffer)
		{
			int num = global::System.Runtime.CompilerServices.Unsafe.SizeOf<uint>() * 2;
			StringUtils.GetLength(CommonMountNames.GameCardFileSystemMountName, 15);
			StringUtils.GetLength(GetGameCardMountNameSuffix(_partitionId), 15);
			U8StringBuilder sb = new U8StringBuilder(nameBuffer);
			_ = ref sb.Append(CommonMountNames.GameCardFileSystemMountName).Append(GetGameCardMountNameSuffix(_partitionId)).AppendFormat(_handle, 'x', (byte)num)
				.Append(58);
			return Result.Success;
		}
	}

	private static global::System.ReadOnlySpan<byte> GetGameCardMountNameSuffix(GameCardPartition partition)
	{
		switch (partition)
		{
		case GameCardPartition.Update:
			return CommonMountNames.GameCardFileSystemMountNameSuffixUpdate;
		case GameCardPartition.Normal:
			return CommonMountNames.GameCardFileSystemMountNameSuffixNormal;
		case GameCardPartition.Secure:
			return CommonMountNames.GameCardFileSystemMountNameSuffixSecure;
		default:
			Abort.UnexpectedDefault("GetGameCardMountNameSuffix");
			return default(global::System.ReadOnlySpan<byte>);
		}
	}

	public static Result GetGameCardHandle(this FileSystemClient fs, out uint outHandle)
	{
		UnsafeHelpers.SkipParamInit<uint>(out outHandle);
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		using SharedRef<IDeviceOperator> sharedRef2 = default(SharedRef<IDeviceOperator>);
		Result result = sharedRef.Get.OpenDeviceOperator(ref sharedRef2.Ref);
		fs.Impl.AbortIfNeeded(result, "GetGameCardHandle");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = sharedRef2.Get.GetGameCardHandle(out var outHandle2);
		fs.Impl.AbortIfNeeded(result, "GetGameCardHandle");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		outHandle = outHandle2;
		return Result.Success;
	}

	public static Result MountGameCardPartition(this FileSystemClient fs, U8Span mountName, uint handle, GameCardPartition partitionId)
	{
		global::System.Span<byte> buffer = stackalloc byte[96];
		Result result;
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.System))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = Mount(fs, mountName, handle, partitionId);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			IdString idString = default(IdString);
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogName).Append(mountName).Append(AccessLogStrings.LogQuote)
				.Append(AccessLogStrings.LogGameCardHandle)
				.AppendFormat(handle, 'X', 255)
				.Append(AccessLogStrings.LogGameCardPartition)
				.Append(idString.ToString(partitionId));
			fs.Impl.OutputAccessLog(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "MountGameCardPartition");
		}
		else
		{
			result = Mount(fs, mountName, handle, partitionId);
		}
		fs.Impl.AbortIfNeeded(result, "MountGameCardPartition");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.System))
		{
			fs.Impl.EnableFileSystemAccessorAccessLog(mountName);
		}
		return Result.Success;
		[CompilerGenerated]
		static Result Mount(FileSystemClient fs, U8Span mountName, uint handle, GameCardPartition partitionId)
		{
			Result result2 = fs.Impl.CheckMountNameAcceptingReservedMountName(mountName);
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
			SharedRef<LibHac.FsSrv.Sf.IFileSystem> baseFileSystem = default(SharedRef<LibHac.FsSrv.Sf.IFileSystem>);
			try
			{
				result2 = sharedRef.Get.OpenGameCardFileSystem(ref baseFileSystem.Ref, handle, partitionId);
				if (!result2.IsFailure())
				{
					using UniqueRef<LibHac.Fs.Fsa.IFileSystem> uniqueRef = new UniqueRef<LibHac.Fs.Fsa.IFileSystem>(new FileSystemServiceObjectAdapter(ref baseFileSystem));
					if (uniqueRef.HasValue)
					{
						using UniqueRef<ICommonMountNameGenerator> uniqueRef2 = new UniqueRef<ICommonMountNameGenerator>(new GameCardCommonMountNameGenerator(handle, partitionId));
						if (!uniqueRef2.HasValue)
						{
							return ResultFs.AllocationMemoryFailedInGameCardD.Log();
						}
						return fs.Register(mountName, ref uniqueRef.Ref, ref uniqueRef2.Ref).Ret();
					}
					return ResultFs.AllocationMemoryFailedInGameCardC.Log();
				}
				return result2.Miss();
			}
			finally
			{
				((global::System.IDisposable)baseFileSystem).Dispose();
			}
		}
	}

	public static bool IsGameCardInserted(this FileSystemClient fs)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		using SharedRef<IDeviceOperator> sharedRef2 = default(SharedRef<IDeviceOperator>);
		Result result = sharedRef.Get.OpenDeviceOperator(ref sharedRef2.Ref);
		fs.Impl.LogResultErrorMessage(result, "IsGameCardInserted");
		Abort.DoAbortUnless(result.IsSuccess());
		result = sharedRef2.Get.IsGameCardInserted(out var outIsInserted);
		fs.Impl.LogResultErrorMessage(result, "IsGameCardInserted");
		Abort.DoAbortUnless(result.IsSuccess());
		return outIsInserted;
	}

	public static Result OpenGameCardPartition(this FileSystemClient fs, ref UniqueRef<IStorage> outStorage, uint handle, GameCardPartitionRaw partitionType)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		SharedRef<LibHac.FsSrv.Sf.IStorage> baseStorage = default(SharedRef<LibHac.FsSrv.Sf.IStorage>);
		try
		{
			Result result = sharedRef.Get.OpenGameCardStorage(ref baseStorage.Ref, handle, partitionType);
			fs.Impl.AbortIfNeeded(result, "OpenGameCardPartition");
			if (result.IsFailure())
			{
				return result.Miss();
			}
			using UniqueRef<IStorage> uniqueRef = new UniqueRef<IStorage>(new StorageServiceObjectAdapter(ref baseStorage));
			if (!uniqueRef.HasValue)
			{
				return ResultFs.AllocationMemoryFailedInGameCardB.Log();
			}
			outStorage.Set(ref uniqueRef.Ref);
			return Result.Success;
		}
		finally
		{
			((global::System.IDisposable)baseStorage).Dispose();
		}
	}

	public static Result EraseGameCard(this FileSystemClient fs, GameCardSize cardSize, ulong romAreaStartPageAddress)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		using SharedRef<IDeviceOperator> sharedRef2 = default(SharedRef<IDeviceOperator>);
		Result result = sharedRef.Get.OpenDeviceOperator(ref sharedRef2.Ref);
		fs.Impl.AbortIfNeeded(result, "EraseGameCard");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = sharedRef2.Get.EraseGameCard((uint)cardSize, romAreaStartPageAddress);
		fs.Impl.AbortIfNeeded(result, "EraseGameCard");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public static Result GetGameCardUpdatePartitionInfo(this FileSystemClient fs, out GameCardUpdatePartitionInfo outPartitionInfo, uint handle)
	{
		outPartitionInfo = default(GameCardUpdatePartitionInfo);
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		using SharedRef<IDeviceOperator> sharedRef2 = default(SharedRef<IDeviceOperator>);
		Result result = sharedRef.Get.OpenDeviceOperator(ref sharedRef2.Ref);
		fs.Impl.AbortIfNeeded(result, "GetGameCardUpdatePartitionInfo");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = sharedRef2.Get.GetGameCardUpdatePartitionInfo(out var outCupVersion, out var outCupId, handle);
		fs.Impl.AbortIfNeeded(result, "GetGameCardUpdatePartitionInfo");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		outPartitionInfo.CupVersion = outCupVersion;
		outPartitionInfo.CupId = outCupId;
		return Result.Success;
	}

	public static void FinalizeGameCardDriver(this FileSystemClient fs)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		using SharedRef<IDeviceOperator> sharedRef2 = default(SharedRef<IDeviceOperator>);
		Result result = sharedRef.Get.OpenDeviceOperator(ref sharedRef2.Ref);
		fs.Impl.LogResultErrorMessage(result, "FinalizeGameCardDriver");
		Abort.DoAbortUnless(result.IsSuccess());
		result = sharedRef2.Get.FinalizeGameCardDriver();
		fs.Impl.LogResultErrorMessage(result, "FinalizeGameCardDriver");
		Abort.DoAbortUnless(result.IsSuccess());
	}

	public static Result GetGameCardAttribute(this FileSystemClient fs, out GameCardAttribute outAttribute, uint handle)
	{
		UnsafeHelpers.SkipParamInit<GameCardAttribute>(out outAttribute);
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		using SharedRef<IDeviceOperator> sharedRef2 = default(SharedRef<IDeviceOperator>);
		Result result = sharedRef.Get.OpenDeviceOperator(ref sharedRef2.Ref);
		fs.Impl.AbortIfNeeded(result, "GetGameCardAttribute");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = sharedRef2.Get.GetGameCardAttribute(out var outAttribute2, handle);
		fs.Impl.AbortIfNeeded(result, "GetGameCardAttribute");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		outAttribute = (GameCardAttribute)outAttribute2;
		return Result.Success;
	}

	public static Result GetGameCardCompatibilityType(this FileSystemClient fs, out GameCardCompatibilityType outCompatibilityType, uint handle)
	{
		UnsafeHelpers.SkipParamInit<GameCardCompatibilityType>(out outCompatibilityType);
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		using SharedRef<IDeviceOperator> sharedRef2 = default(SharedRef<IDeviceOperator>);
		Result result = sharedRef.Get.OpenDeviceOperator(ref sharedRef2.Ref);
		fs.Impl.AbortIfNeeded(result, "GetGameCardCompatibilityType");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = sharedRef2.Get.GetGameCardCompatibilityType(out var outCompatibilityType2, handle);
		fs.Impl.AbortIfNeeded(result, "GetGameCardCompatibilityType");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		outCompatibilityType = (GameCardCompatibilityType)outCompatibilityType2;
		return Result.Success;
	}

	public static Result GetGameCardDeviceCertificate(this FileSystemClient fs, global::System.Span<byte> outBuffer, uint handle)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		using SharedRef<IDeviceOperator> sharedRef2 = default(SharedRef<IDeviceOperator>);
		Result result = sharedRef.Get.OpenDeviceOperator(ref sharedRef2.Ref);
		fs.Impl.AbortIfNeeded(result, "GetGameCardDeviceCertificate");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = sharedRef2.Get.GetGameCardDeviceCertificate(new OutBuffer(outBuffer), outBuffer.Length, handle);
		fs.Impl.AbortIfNeeded(result, "GetGameCardDeviceCertificate");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public static Result ChallengeCardExistence(this FileSystemClient fs, global::System.Span<byte> responseBuffer, global::System.ReadOnlySpan<byte> challengeSeedBuffer, global::System.ReadOnlySpan<byte> challengeValueBuffer, uint handle)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		using SharedRef<IDeviceOperator> sharedRef2 = default(SharedRef<IDeviceOperator>);
		Result result = sharedRef.Get.OpenDeviceOperator(ref sharedRef2.Ref);
		fs.Impl.AbortIfNeeded(result, "ChallengeCardExistence");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = sharedRef2.Get.ChallengeCardExistence(new OutBuffer(responseBuffer), new InBuffer(challengeSeedBuffer), new InBuffer(challengeValueBuffer), handle);
		fs.Impl.AbortIfNeeded(result, "ChallengeCardExistence");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public static Result GetGameCardAsicInfo(this FileSystemClient fs, out RmaInformation outRmaInfo, global::System.ReadOnlySpan<byte> asicFirmwareBuffer)
	{
		UnsafeHelpers.SkipParamInit<RmaInformation>(out outRmaInfo);
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		using SharedRef<IDeviceOperator> sharedRef2 = default(SharedRef<IDeviceOperator>);
		Result result = sharedRef.Get.OpenDeviceOperator(ref sharedRef2.Ref);
		fs.Impl.AbortIfNeeded(result, "GetGameCardAsicInfo");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		global::System.Runtime.CompilerServices.Unsafe.SkipInit(out RmaInformation value);
		global::System.Runtime.CompilerServices.Unsafe.SkipInit<RmaInformation>(ref value);
		result = sharedRef2.Get.GetGameCardAsicInfo(OutBuffer.FromStruct(ref value), global::System.Runtime.CompilerServices.Unsafe.SizeOf<RmaInformation>(), new InBuffer(asicFirmwareBuffer), asicFirmwareBuffer.Length);
		fs.Impl.AbortIfNeeded(result, "GetGameCardAsicInfo");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		outRmaInfo = value;
		return Result.Success;
	}

	public static Result GetGameCardIdSet(this FileSystemClient fs, out GameCardIdSet outGcIdSet)
	{
		UnsafeHelpers.SkipParamInit<GameCardIdSet>(out outGcIdSet);
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		using SharedRef<IDeviceOperator> sharedRef2 = default(SharedRef<IDeviceOperator>);
		Result result = sharedRef.Get.OpenDeviceOperator(ref sharedRef2.Ref);
		fs.Impl.AbortIfNeeded(result, "GetGameCardIdSet");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		global::System.Runtime.CompilerServices.Unsafe.SkipInit(out GameCardIdSet value);
		global::System.Runtime.CompilerServices.Unsafe.SkipInit<GameCardIdSet>(ref value);
		result = sharedRef2.Get.GetGameCardIdSet(OutBuffer.FromStruct(ref value), global::System.Runtime.CompilerServices.Unsafe.SizeOf<GameCardIdSet>());
		fs.Impl.AbortIfNeeded(result, "GetGameCardIdSet");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		outGcIdSet = value;
		return Result.Success;
	}

	public static Result GetGameCardCid(this FileSystemClient fs, global::System.Span<byte> outCidBuffer)
	{
		if (outCidBuffer.Length < global::System.Runtime.CompilerServices.Unsafe.SizeOf<GameCardIdSet>())
		{
			Result value = ResultFs.InvalidSize.Value;
			fs.Impl.AbortIfNeeded(value, "GetGameCardCid");
			return value.Log();
		}
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		using SharedRef<IDeviceOperator> sharedRef2 = default(SharedRef<IDeviceOperator>);
		Result value = sharedRef.Get.OpenDeviceOperator(ref sharedRef2.Ref);
		fs.Impl.AbortIfNeeded(value, "GetGameCardCid");
		if (value.IsFailure())
		{
			return value.Miss();
		}
		global::System.Runtime.CompilerServices.Unsafe.SkipInit(out GameCardIdSet value2);
		global::System.Runtime.CompilerServices.Unsafe.SkipInit<GameCardIdSet>(ref value2);
		value = sharedRef2.Get.GetGameCardIdSet(OutBuffer.FromStruct(ref value2), global::System.Runtime.CompilerServices.Unsafe.SizeOf<GameCardIdSet>());
		fs.Impl.AbortIfNeeded(value, "GetGameCardCid");
		if (value.IsFailure())
		{
			return value.Miss();
		}
		SpanHelpers.AsByteSpan(ref value2).CopyTo(outCidBuffer);
		return Result.Success;
	}

	public static Result WriteToGameCard(this FileSystemClient fs, long offset, global::System.Span<byte> buffer)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		using SharedRef<IDeviceOperator> sharedRef2 = default(SharedRef<IDeviceOperator>);
		Result result = sharedRef.Get.OpenDeviceOperator(ref sharedRef2.Ref);
		fs.Impl.AbortIfNeeded(result, "WriteToGameCard");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = sharedRef2.Get.WriteToGameCardDirectly(offset, new OutBuffer(buffer), buffer.Length);
		fs.Impl.AbortIfNeeded(result, "WriteToGameCard");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public static Result SetVerifyWriteEnableFlag(this FileSystemClient fs, bool isEnabled)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		using SharedRef<IDeviceOperator> sharedRef2 = default(SharedRef<IDeviceOperator>);
		Result result = sharedRef.Get.OpenDeviceOperator(ref sharedRef2.Ref);
		fs.Impl.AbortIfNeeded(result, "SetVerifyWriteEnableFlag");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = sharedRef2.Get.SetVerifyWriteEnableFlag(isEnabled);
		fs.Impl.AbortIfNeeded(result, "SetVerifyWriteEnableFlag");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public static Result GetGameCardImageHash(this FileSystemClient fs, global::System.Span<byte> outBuffer, uint handle)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		using SharedRef<IDeviceOperator> sharedRef2 = default(SharedRef<IDeviceOperator>);
		Result result = sharedRef.Get.OpenDeviceOperator(ref sharedRef2.Ref);
		fs.Impl.AbortIfNeeded(result, "GetGameCardImageHash");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = sharedRef2.Get.GetGameCardImageHash(new OutBuffer(outBuffer), outBuffer.Length, handle);
		fs.Impl.AbortIfNeeded(result, "GetGameCardImageHash");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public static Result GetGameCardDeviceIdForProdCard(this FileSystemClient fs, global::System.Span<byte> outIdBuffer, global::System.ReadOnlySpan<byte> devHeaderBuffer)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		using SharedRef<IDeviceOperator> sharedRef2 = default(SharedRef<IDeviceOperator>);
		Result result = sharedRef.Get.OpenDeviceOperator(ref sharedRef2.Ref);
		fs.Impl.AbortIfNeeded(result, "GetGameCardDeviceIdForProdCard");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = sharedRef2.Get.GetGameCardDeviceIdForProdCard(new OutBuffer(outIdBuffer), outIdBuffer.Length, new InBuffer(devHeaderBuffer), devHeaderBuffer.Length);
		fs.Impl.AbortIfNeeded(result, "GetGameCardDeviceIdForProdCard");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public static Result EraseAndWriteParamDirectly(this FileSystemClient fs, global::System.ReadOnlySpan<byte> devParamBuffer)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		using SharedRef<IDeviceOperator> sharedRef2 = default(SharedRef<IDeviceOperator>);
		Result result = sharedRef.Get.OpenDeviceOperator(ref sharedRef2.Ref);
		fs.Impl.AbortIfNeeded(result, "EraseAndWriteParamDirectly");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = sharedRef2.Get.EraseAndWriteParamDirectly(new InBuffer(devParamBuffer), devParamBuffer.Length);
		fs.Impl.AbortIfNeeded(result, "EraseAndWriteParamDirectly");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public static Result ReadParamDirectly(this FileSystemClient fs, global::System.Span<byte> outBuffer)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		using SharedRef<IDeviceOperator> sharedRef2 = default(SharedRef<IDeviceOperator>);
		Result result = sharedRef.Get.OpenDeviceOperator(ref sharedRef2.Ref);
		fs.Impl.AbortIfNeeded(result, "ReadParamDirectly");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = sharedRef2.Get.ReadParamDirectly(new OutBuffer(outBuffer), outBuffer.Length);
		fs.Impl.AbortIfNeeded(result, "ReadParamDirectly");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public static Result ForceEraseGameCard(this FileSystemClient fs)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		using SharedRef<IDeviceOperator> sharedRef2 = default(SharedRef<IDeviceOperator>);
		Result result = sharedRef.Get.OpenDeviceOperator(ref sharedRef2.Ref);
		fs.Impl.AbortIfNeeded(result, "ForceEraseGameCard");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = sharedRef2.Get.ForceEraseGameCard();
		fs.Impl.AbortIfNeeded(result, "ForceEraseGameCard");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public static Result GetGameCardErrorInfo(this FileSystemClient fs, out GameCardErrorInfo outErrorInfo)
	{
		UnsafeHelpers.SkipParamInit<GameCardErrorInfo>(out outErrorInfo);
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		using SharedRef<IDeviceOperator> sharedRef2 = default(SharedRef<IDeviceOperator>);
		Result result = sharedRef.Get.OpenDeviceOperator(ref sharedRef2.Ref);
		fs.Impl.AbortIfNeeded(result, "GetGameCardErrorInfo");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = sharedRef2.Get.GetGameCardErrorInfo(out var outErrorInfo2);
		fs.Impl.AbortIfNeeded(result, "GetGameCardErrorInfo");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		outErrorInfo = outErrorInfo2;
		return Result.Success;
	}

	public static Result GetGameCardErrorReportInfo(this FileSystemClient fs, out GameCardErrorReportInfo outErrorInfo)
	{
		UnsafeHelpers.SkipParamInit<GameCardErrorReportInfo>(out outErrorInfo);
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		using SharedRef<IDeviceOperator> sharedRef2 = default(SharedRef<IDeviceOperator>);
		Result result = sharedRef.Get.OpenDeviceOperator(ref sharedRef2.Ref);
		fs.Impl.AbortIfNeeded(result, "GetGameCardErrorReportInfo");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = sharedRef2.Get.GetGameCardErrorReportInfo(out var outErrorInfo2);
		fs.Impl.AbortIfNeeded(result, "GetGameCardErrorReportInfo");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		outErrorInfo = outErrorInfo2;
		return Result.Success;
	}

	public static Result CheckGameCardPartitionAvailability(this FileSystemClient fs, uint handle, GameCardPartition partitionId)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		using SharedRef<LibHac.FsSrv.Sf.IFileSystem> sharedRef2 = default(SharedRef<LibHac.FsSrv.Sf.IFileSystem>);
		Result result = sharedRef.Get.OpenGameCardFileSystem(ref sharedRef2.Ref, handle, partitionId);
		fs.Impl.AbortIfNeeded(result, "CheckGameCardPartitionAvailability");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public static Result GetGameCardDeviceId(this FileSystemClient fs, global::System.Span<byte> outBuffer)
	{
		if (outBuffer.Length < 16)
		{
			Result value = ResultFs.InvalidSize.Value;
			fs.Impl.AbortIfNeeded(value, "GetGameCardDeviceId");
			return value.Log();
		}
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		using SharedRef<IDeviceOperator> sharedRef2 = default(SharedRef<IDeviceOperator>);
		Result value = sharedRef.Get.OpenDeviceOperator(ref sharedRef2.Ref);
		fs.Impl.AbortIfNeeded(value, "GetGameCardDeviceId");
		if (value.IsFailure())
		{
			return value.Miss();
		}
		global::System.Span<byte> buffer = stackalloc byte[16];
		value = sharedRef2.Get.GetGameCardDeviceId(new OutBuffer(buffer), 16L);
		fs.Impl.AbortIfNeeded(value, "GetGameCardDeviceId");
		if (value.IsFailure())
		{
			return value.Miss();
		}
		buffer.CopyTo(outBuffer);
		return Result.Success;
	}

	private static Result SetGameCardSimulationEventImpl(FileSystemClient fs, SimulatingDeviceTargetOperation simulatedOperationType, SimulatingDeviceAccessFailureEventType simulatedFailureType, Result failureResult, bool autoClearEvent)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		using SharedRef<IDeviceOperator> sharedRef2 = default(SharedRef<IDeviceOperator>);
		Result result = sharedRef.Get.OpenDeviceOperator(ref sharedRef2.Ref);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = sharedRef2.Get.SetDeviceSimulationEvent(2u, (uint)simulatedOperationType, (uint)simulatedFailureType, failureResult.Value, autoClearEvent);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public static Result SimulateGameCardDetectionEvent(this FileSystemClient fs, SimulatingDeviceDetectionMode mode, bool signalEvent)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		Result result = sharedRef.Get.SimulateDeviceDetectionEvent(SdmmcPort.GcAsic, mode, signalEvent);
		fs.Impl.AbortIfNeeded(result, "SimulateGameCardDetectionEvent");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public static Result SetGameCardSimulationEvent(this FileSystemClient fs, SimulatingDeviceTargetOperation simulatedOperationType, SimulatingDeviceAccessFailureEventType simulatedFailureType)
	{
		Result result = SetGameCardSimulationEventImpl(fs, simulatedOperationType, simulatedFailureType, Result.Success, autoClearEvent: false);
		fs.Impl.AbortIfNeeded(result, "SetGameCardSimulationEvent");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public static Result SetGameCardSimulationEvent(this FileSystemClient fs, SimulatingDeviceTargetOperation simulatedOperationType, SimulatingDeviceAccessFailureEventType simulatedFailureType, bool autoClearEvent)
	{
		Result result = SetGameCardSimulationEventImpl(fs, simulatedOperationType, simulatedFailureType, Result.Success, autoClearEvent);
		fs.Impl.AbortIfNeeded(result, "SetGameCardSimulationEvent");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public static Result SetGameCardSimulationEvent(this FileSystemClient fs, SimulatingDeviceTargetOperation simulatedOperationType, Result failureResult, bool autoClearEvent)
	{
		Result result = SetGameCardSimulationEventImpl(fs, simulatedOperationType, SimulatingDeviceAccessFailureEventType.AccessFailure, failureResult, autoClearEvent);
		fs.Impl.AbortIfNeeded(result, "SetGameCardSimulationEvent");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public static Result ClearGameCardSimulationEvent(this FileSystemClient fs)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		using SharedRef<IDeviceOperator> sharedRef2 = default(SharedRef<IDeviceOperator>);
		Result result = sharedRef.Get.OpenDeviceOperator(ref sharedRef2.Ref);
		fs.Impl.AbortIfNeeded(result, "ClearGameCardSimulationEvent");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = sharedRef2.Get.ClearDeviceSimulationEvent(2u);
		fs.Impl.AbortIfNeeded(result, "ClearGameCardSimulationEvent");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}
}
