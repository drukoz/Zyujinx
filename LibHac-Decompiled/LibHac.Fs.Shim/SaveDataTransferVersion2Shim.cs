using System;
using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.FsSrv.Sf;
using LibHac.Ncm;
using LibHac.Sf;
using LibHac.Util;

namespace LibHac.Fs.Shim;

/// <summary>
/// Contains functions used when doing save data cloud backup.
/// </summary>
/// <remarks>Based on nnSdk 14.3.0</remarks>
public static class SaveDataTransferVersion2Shim
{
	public static Result OpenSaveDataTransferProhibiterForCloudBackUp(this FileSystemClientImpl fs, ref UniqueRef<SaveDataTransferProhibiterForCloudBackUp> outProhibiter, LibHac.Ncm.ApplicationId applicationId)
	{
		using (fs.GetFileSystemProxyServiceObject())
		{
			SharedRef<ISaveDataTransferProhibiter> prohibiter = default(SharedRef<ISaveDataTransferProhibiter>);
			try
			{
				outProhibiter.Reset(new SaveDataTransferProhibiterForCloudBackUp(ref prohibiter));
				return Result.Success;
			}
			finally
			{
				((global::System.IDisposable)prohibiter).Dispose();
			}
		}
	}

	public static Result OpenSaveDataTransferProhibiterForCloudBackUp(this FileSystemClient fs, ref UniqueRef<SaveDataTransferProhibiterForCloudBackUp> outProhibiter, LibHac.Ncm.ApplicationId applicationId)
	{
		Result result = fs.Impl.OpenSaveDataTransferProhibiterForCloudBackUp(ref outProhibiter, applicationId);
		fs.Impl.LogResultErrorMessage(result, "OpenSaveDataTransferProhibiterForCloudBackUp");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public unsafe static Result OpenSaveDataTransferProhibiterForCloudBackUp(this FileSystemClient fs, global::System.Span<UniqueRef<SaveDataTransferProhibiterForCloudBackUp>> outProhibiters, global::System.ReadOnlySpan<LibHac.Ncm.ApplicationId> applicationIds)
	{
		for (int i = 0; i < applicationIds.Length; i++)
		{
			Result result = fs.Impl.OpenSaveDataTransferProhibiterForCloudBackUp(ref outProhibiters[i], *(LibHac.Ncm.ApplicationId*)applicationIds[i]);
			fs.Impl.LogResultErrorMessage(result, "OpenSaveDataTransferProhibiterForCloudBackUp");
			if (result.IsFailure())
			{
				return result.Miss();
			}
		}
		return Result.Success;
	}

	public static Result GetCountOfApplicationAccessibleSaveDataOwnerId(this FileSystemClient fs, out int outCount, LibHac.Ncm.ApplicationId applicationId, int programIndex)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		ulong value = 0uL;
		ProgramId programId = new ProgramId(applicationId.Value + (uint)programIndex);
		Result result = sharedRef.Get.ListAccessibleSaveDataOwnerId(out outCount, OutBuffer.FromStruct<ulong>(ref value), programId, 0, 0);
		fs.Impl.LogResultErrorMessage(result, "GetCountOfApplicationAccessibleSaveDataOwnerId");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public static Result GetOccupiedWorkSpaceSizeForCloudBackUp(this FileSystemClient fs, out long outSize)
	{
		UnsafeHelpers.SkipParamInit<long>(out outSize);
		using UniqueRef<SaveDataIterator> uniqueRef = default(UniqueRef<SaveDataIterator>);
		Result result = SaveDataFilter.Make(out var filter, default(Optional<ulong>), default(Optional<SaveDataType>), default(Optional<UserId>), default(Optional<ulong>), default(Optional<ushort>), SaveDataRank.Secondary);
		fs.Impl.LogResultErrorMessage(result, "GetOccupiedWorkSpaceSizeForCloudBackUp");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = fs.Impl.OpenSaveDataIterator(ref uniqueRef.Ref, SaveDataSpaceId.User, in filter);
		fs.Impl.LogResultErrorMessage(result, "GetOccupiedWorkSpaceSizeForCloudBackUp");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		long num = 0L;
		SaveDataInfo reference = default(SaveDataInfo);
		while (true)
		{
			global::System.Runtime.CompilerServices.Unsafe.SkipInit<SaveDataInfo>(ref reference);
			result = fs.Impl.ReadSaveDataIteratorSaveDataInfo(out var readCount, SpanHelpers.AsSpan(ref reference), uniqueRef.Get);
			fs.Impl.LogResultErrorMessage(result, "GetOccupiedWorkSpaceSizeForCloudBackUp");
			if (result.IsFailure())
			{
				return result.Miss();
			}
			if (readCount == 0L)
			{
				break;
			}
			if (reference.Rank == SaveDataRank.Secondary)
			{
				num += reference.Size;
			}
		}
		outSize = num;
		return Result.Success;
	}
}
