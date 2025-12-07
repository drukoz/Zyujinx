using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Diag;
using LibHac.Fs.Fsa;
using LibHac.Fs.Impl;
using LibHac.FsSrv.Sf;
using LibHac.Ncm;
using LibHac.Os;
using LibHac.Sf;
using LibHac.Time;

namespace LibHac.Fs.Shim;

/// <summary>
/// Contains functions for creating, deleting, and otherwise managing save data.
/// </summary>
/// <remarks>Based on nnSdk 14.3.0</remarks>
[SkipLocalsInit]
public static class SaveDataManagement
{
	private class CacheStorageListCache : global::System.IDisposable
	{
		public readonly struct CacheEntry
		{
			private readonly int _index;

			public CacheEntry(int index)
			{
				_index = index;
			}

			public int GetCacheStorageIndex()
			{
				return _index;
			}
		}

		private int _position;

		private List<CacheEntry> _entryList;

		public CacheStorageListCache()
		{
			_position = 0;
			_entryList = new List<CacheEntry>();
		}

		public void Dispose()
		{
		}

		public Result PushBack(in CacheEntry entry)
		{
			_entryList.Add(entry);
			return Result.Success;
		}

		public ref readonly CacheEntry PopFront()
		{
			if (_position >= _entryList.Count)
			{
				return ref global::System.Runtime.CompilerServices.Unsafe.NullRef<CacheEntry>();
			}
			return ref CollectionsMarshal.AsSpan<CacheEntry>(_entryList)[_position++];
		}

		public static CacheStorageListCache GetCacheStorageListCache(CacheStorageListHandle handle)
		{
			return (CacheStorageListCache)handle.Cache;
		}
	}

	private const int SaveDataBlockSize = 16384;

	public static Result ReadSaveDataFileSystemExtraData(this FileSystemClientImpl fs, out SaveDataExtraData extraData, ulong saveDataId)
	{
		UnsafeHelpers.SkipParamInit<SaveDataExtraData>(out extraData);
		using SharedRef<IFileSystemProxy> sharedRef = fs.GetFileSystemProxyServiceObject();
		Result result = sharedRef.Get.ReadSaveDataFileSystemExtraData(OutBuffer.FromStruct(ref extraData), saveDataId);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public static Result ReadSaveDataFileSystemExtraData(this FileSystemClientImpl fs, out SaveDataExtraData extraData, SaveDataSpaceId spaceId, ulong saveDataId)
	{
		UnsafeHelpers.SkipParamInit<SaveDataExtraData>(out extraData);
		using SharedRef<IFileSystemProxy> sharedRef = fs.GetFileSystemProxyServiceObject();
		Result result = sharedRef.Get.ReadSaveDataFileSystemExtraDataBySaveDataSpaceId(OutBuffer.FromStruct(ref extraData), spaceId, saveDataId);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public static Result ReadSaveDataFileSystemExtraData(this FileSystemClientImpl fs, out SaveDataExtraData extraData, SaveDataSpaceId spaceId, SaveDataAttribute attribute)
	{
		UnsafeHelpers.SkipParamInit<SaveDataExtraData>(out extraData);
		using SharedRef<IFileSystemProxy> sharedRef = fs.GetFileSystemProxyServiceObject();
		Result result = sharedRef.Get.ReadSaveDataFileSystemExtraDataBySaveDataAttribute(OutBuffer.FromStruct(ref extraData), spaceId, in attribute);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public static Result ReadSaveDataFileSystemExtraData(this FileSystemClientImpl fs, out SaveDataExtraData extraData, SaveDataSpaceId spaceId, SaveDataAttribute attribute, in SaveDataExtraData extraDataMask)
	{
		UnsafeHelpers.SkipParamInit<SaveDataExtraData>(out extraData);
		using SharedRef<IFileSystemProxy> sharedRef = fs.GetFileSystemProxyServiceObject();
		Result result = sharedRef.Get.ReadSaveDataFileSystemExtraDataWithMaskBySaveDataAttribute(OutBuffer.FromStruct(ref extraData), spaceId, in attribute, InBuffer.FromStruct(ref extraDataMask));
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	/// <summary>
	/// Writes the <see cref="F:LibHac.Fs.SaveDataExtraData.Flags" /> of the provided <see cref="T:LibHac.Fs.SaveDataExtraData" />
	/// to the save data in the specified <see cref="T:LibHac.Fs.SaveDataSpaceId" /> with the provided save data ID.
	/// </summary>
	/// <param name="fs">The <see cref="T:LibHac.Fs.FileSystemClient" /> to use.</param>
	/// <param name="spaceId">The <see cref="T:LibHac.Fs.SaveDataSpaceId" /> containing the save data to be written to.</param>
	/// <param name="saveDataId">The save data ID of the save data to be written to.</param>
	/// <param name="extraData">The <see cref="T:LibHac.Fs.SaveDataExtraData" /> containing the data to write.</param>
	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.TargetNotFound" />: The save data was not found.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.PermissionDenied" />: Insufficient permissions.</returns>
	public static Result WriteSaveDataFileSystemExtraData(this FileSystemClientImpl fs, SaveDataSpaceId spaceId, ulong saveDataId, in SaveDataExtraData extraData)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.GetFileSystemProxyServiceObject();
		Result result = sharedRef.Get.WriteSaveDataFileSystemExtraData(saveDataId, spaceId, InBuffer.FromStruct(ref extraData));
		fs.AbortIfNeeded(result, "WriteSaveDataFileSystemExtraData");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	/// <summary>
	/// Writes the provided <paramref name="extraData" /> to the save data in the specified
	/// <see cref="T:LibHac.Fs.SaveDataSpaceId" /> with the provided save data ID.
	/// </summary>
	/// <param name="fs">The <see cref="T:LibHac.Fs.FileSystemClient" /> to use.</param>
	/// <param name="spaceId">The <see cref="T:LibHac.Fs.SaveDataSpaceId" /> containing the save data to be written to.</param>
	/// <param name="saveDataId">The save data ID of the save data to be written to.</param>
	/// <param name="extraData">The <see cref="T:LibHac.Fs.SaveDataExtraData" /> to write to the save data.</param>
	/// <param name="extraDataMask">A mask specifying which bits of <paramref name="extraData" />
	/// to write to the save's extra data. 0 = don't write, 1 = write.</param>
	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.TargetNotFound" />: The save data was not found.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.PermissionDenied" />: Insufficient permissions.</returns>
	/// <remarks>
	/// Calling programs may have permission to write to all, some or none of the save data's extra data.
	/// If any bits are set in <paramref name="extraDataMask" /> that the caller does not have the permissions
	/// to write to, nothing will be written and <see cref="P:LibHac.Fs.ResultFs.PermissionDenied" /> will be returned.
	/// </remarks>
	public static Result WriteSaveDataFileSystemExtraData(this FileSystemClientImpl fs, SaveDataSpaceId spaceId, ulong saveDataId, in SaveDataExtraData extraData, in SaveDataExtraData extraDataMask)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.GetFileSystemProxyServiceObject();
		Result result = sharedRef.Get.WriteSaveDataFileSystemExtraDataWithMask(saveDataId, spaceId, InBuffer.FromStruct(ref extraData), InBuffer.FromStruct(ref extraDataMask));
		fs.AbortIfNeeded(result, "WriteSaveDataFileSystemExtraData");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	/// <summary>
	/// Writes the provided <paramref name="extraData" /> to the save data in the specified
	/// <see cref="T:LibHac.Fs.SaveDataSpaceId" /> that matches the provided <see cref="T:LibHac.Fs.SaveDataAttribute" /> key.
	/// The mask specifies which parts of the extra data will be written to the save data.
	/// </summary>
	/// <param name="fs">The <see cref="T:LibHac.Fs.FileSystemClient" /> to use.</param>
	/// <param name="spaceId">The <see cref="T:LibHac.Fs.SaveDataSpaceId" /> containing the save data to be written to.</param>
	/// <param name="attribute">The key for the save data.</param>
	/// <param name="extraData">The <see cref="T:LibHac.Fs.SaveDataExtraData" /> to write to the save data.</param>
	/// <param name="extraDataMask">A mask specifying which bits of <paramref name="extraData" />
	/// to write to the save's extra data. 0 = don't write, 1 = write.</param>
	/// <returns><see cref="P:LibHac.Result.Success" />: The operation was successful.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.TargetNotFound" />: The save data was not found.<br />
	/// <see cref="P:LibHac.Fs.ResultFs.PermissionDenied" />: Insufficient permissions.</returns>
	/// <remarks>
	/// If <see cref="F:LibHac.Fs.SaveDataAttribute.ProgramId" /> is set to <see cref="P:LibHac.Fs.SaveData.AutoResolveCallerProgramId" />,
	/// the program ID of <paramref name="attribute" /> will be resolved to the default save data program ID of the calling program.<br />
	/// Calling programs may have permission to write to all, some or none of the save data's extra data.
	/// If any bits are set in <paramref name="extraDataMask" /> that the caller does not have the permissions
	/// to write to, nothing will be written and <see cref="P:LibHac.Fs.ResultFs.PermissionDenied" /> will be returned.
	/// </remarks>
	public static Result WriteSaveDataFileSystemExtraData(this FileSystemClientImpl fs, SaveDataSpaceId spaceId, SaveDataAttribute attribute, in SaveDataExtraData extraData, in SaveDataExtraData extraDataMask)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.GetFileSystemProxyServiceObject();
		Result result = sharedRef.Get.WriteSaveDataFileSystemExtraDataWithMaskBySaveDataAttribute(in attribute, spaceId, InBuffer.FromStruct(ref extraData), InBuffer.FromStruct(ref extraDataMask));
		fs.AbortIfNeeded(result, "WriteSaveDataFileSystemExtraData");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public static Result FindSaveDataWithFilter(this FileSystemClientImpl fs, out SaveDataInfo saveInfo, SaveDataSpaceId spaceId, in SaveDataFilter filter)
	{
		UnsafeHelpers.SkipParamInit<SaveDataInfo>(out saveInfo);
		using SharedRef<IFileSystemProxy> sharedRef = fs.GetFileSystemProxyServiceObject();
		global::System.Runtime.CompilerServices.Unsafe.SkipInit(out SaveDataInfo value);
		global::System.Runtime.CompilerServices.Unsafe.SkipInit<SaveDataInfo>(ref value);
		OutBuffer saveDataInfoBuffer = OutBuffer.FromStruct(ref value);
		long count;
		Result result = sharedRef.Get.FindSaveDataWithFilter(out count, saveDataInfoBuffer, spaceId, in filter);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (count == 0L)
		{
			return ResultFs.TargetNotFound.Log();
		}
		saveInfo = value;
		return Result.Success;
	}

	public static Result CreateSaveData(this FileSystemClientImpl fs, LibHac.Ncm.ApplicationId applicationId, UserId userId, ulong ownerId, long size, long journalSize, SaveDataFlags flags)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.GetFileSystemProxyServiceObject();
		Result result = SaveDataAttribute.Make(out var attribute, applicationId, SaveDataType.Account, userId, LibHac.Fs.SaveData.InvalidSystemSaveDataId);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = SaveDataCreationInfo.Make(out var creationInfo, size, journalSize, ownerId, flags, SaveDataSpaceId.User);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		new SaveDataMetaPolicy(SaveDataType.Account).GenerateMetaInfo(out var metaInfo);
		result = sharedRef.Get.CreateSaveDataFileSystem(in attribute, in creationInfo, in metaInfo);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public static Result CreateBcatSaveData(this FileSystemClientImpl fs, LibHac.Ncm.ApplicationId applicationId, long size)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.GetFileSystemProxyServiceObject();
		Result result = SaveDataAttribute.Make(out var attribute, applicationId, SaveDataType.Bcat, LibHac.Fs.SaveData.InvalidUserId, LibHac.Fs.SaveData.InvalidSystemSaveDataId);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = SaveDataCreationInfo.Make(out var creationInfo, size, 2097152L, SystemProgramId.Bcat.Value, SaveDataFlags.None, SaveDataSpaceId.User);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		SaveDataMetaInfo saveDataMetaInfo = default(SaveDataMetaInfo);
		saveDataMetaInfo.Type = SaveDataMetaType.None;
		saveDataMetaInfo.Size = 0;
		SaveDataMetaInfo metaInfo = saveDataMetaInfo;
		result = sharedRef.Get.CreateSaveDataFileSystem(in attribute, in creationInfo, in metaInfo);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public static Result CreateDeviceSaveData(this FileSystemClientImpl fs, LibHac.Ncm.ApplicationId applicationId, ulong ownerId, long size, long journalSize, SaveDataFlags flags)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.GetFileSystemProxyServiceObject();
		Result result = SaveDataAttribute.Make(out var attribute, applicationId, SaveDataType.Device, LibHac.Fs.SaveData.InvalidUserId, LibHac.Fs.SaveData.InvalidSystemSaveDataId);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = SaveDataCreationInfo.Make(out var creationInfo, size, journalSize, ownerId, flags, SaveDataSpaceId.User);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		new SaveDataMetaPolicy(SaveDataType.Device).GenerateMetaInfo(out var metaInfo);
		result = sharedRef.Get.CreateSaveDataFileSystem(in attribute, in creationInfo, in metaInfo);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public static Result CreateCacheStorage(this FileSystemClientImpl fs, LibHac.Ncm.ApplicationId applicationId, SaveDataSpaceId spaceId, ulong ownerId, ushort index, long size, long journalSize, SaveDataFlags flags)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.GetFileSystemProxyServiceObject();
		Result result = SaveDataAttribute.Make(out var attribute, applicationId, SaveDataType.Cache, LibHac.Fs.SaveData.InvalidUserId, LibHac.Fs.SaveData.InvalidSystemSaveDataId, index);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = SaveDataCreationInfo.Make(out var creationInfo, size, journalSize, ownerId, flags, spaceId);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		SaveDataMetaInfo saveDataMetaInfo = default(SaveDataMetaInfo);
		saveDataMetaInfo.Type = SaveDataMetaType.None;
		saveDataMetaInfo.Size = 0;
		SaveDataMetaInfo metaInfo = saveDataMetaInfo;
		result = sharedRef.Get.CreateSaveDataFileSystem(in attribute, in creationInfo, in metaInfo);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public static Result CreateSaveData(this FileSystemClientImpl fs, in SaveDataAttribute attribute, in SaveDataCreationInfo creationInfo, in SaveDataMetaInfo metaInfo, in HashSalt hashSalt)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.GetFileSystemProxyServiceObject();
		return sharedRef.Get.CreateSaveDataFileSystemWithHashSalt(in attribute, in creationInfo, in metaInfo, in hashSalt);
	}

	public static Result DeleteSaveData(this FileSystemClientImpl fs, ulong saveDataId)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.GetFileSystemProxyServiceObject();
		return sharedRef.Get.DeleteSaveDataFileSystem(saveDataId);
	}

	public static Result DeleteSaveData(this FileSystemClientImpl fs, SaveDataSpaceId spaceId, ulong saveDataId)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.GetFileSystemProxyServiceObject();
		return sharedRef.Get.DeleteSaveDataFileSystemBySaveDataSpaceId(spaceId, saveDataId);
	}

	public static Result DeleteSaveData(this FileSystemClient fs, ulong saveDataId)
	{
		global::System.Span<byte> buffer = stackalloc byte[48];
		Result result;
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.System) && fs.Impl.IsEnabledHandleAccessLog(null))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = fs.Impl.DeleteSaveData(saveDataId);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogSaveDataId).AppendFormat(saveDataId, 'X', 255);
			fs.Impl.OutputAccessLog(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "DeleteSaveData");
		}
		else
		{
			result = fs.Impl.DeleteSaveData(saveDataId);
		}
		fs.Impl.AbortIfNeeded(result, "DeleteSaveData");
		return result;
	}

	public static Result DeleteSaveData(this FileSystemClient fs, SaveDataSpaceId spaceId, ulong saveDataId)
	{
		global::System.Span<byte> buffer = stackalloc byte[80];
		Result result;
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.System) && fs.Impl.IsEnabledHandleAccessLog(null))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = fs.Impl.DeleteSaveData(spaceId, saveDataId);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			IdString idString = default(IdString);
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogSaveDataSpaceId).Append(idString.ToString(spaceId)).Append(AccessLogStrings.LogSaveDataId)
				.AppendFormat(saveDataId, 'X', 255);
			fs.Impl.OutputAccessLog(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "DeleteSaveData");
		}
		else
		{
			result = fs.Impl.DeleteSaveData(spaceId, saveDataId);
		}
		fs.Impl.AbortIfNeeded(result, "DeleteSaveData");
		return result;
	}

	public static Result DeleteSystemSaveData(this FileSystemClient fs, SaveDataSpaceId spaceId, ulong saveDataId, UserId userId)
	{
		global::System.Span<byte> buffer = stackalloc byte[128];
		Result result;
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.System) && fs.Impl.IsEnabledHandleAccessLog(null))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = Delete(fs, spaceId, saveDataId, userId);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			IdString idString = default(IdString);
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogSaveDataSpaceId).Append(idString.ToString(spaceId)).Append(AccessLogStrings.LogSaveDataId)
				.AppendFormat(saveDataId, 'X', 255)
				.Append(AccessLogStrings.LogUserId)
				.AppendFormat(userId.Id.High, 'X', 16)
				.AppendFormat(userId.Id.Low, 'X', 16);
			fs.Impl.OutputAccessLog(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "DeleteSystemSaveData");
		}
		else
		{
			result = Delete(fs, spaceId, saveDataId, userId);
		}
		fs.Impl.AbortIfNeeded(result, "DeleteSystemSaveData");
		return result;
		[CompilerGenerated]
		static Result Delete(FileSystemClient fs, SaveDataSpaceId spaceId, ulong saveDataId, UserId userId)
		{
			using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
			SaveDataAttribute attribute;
			Result result2 = SaveDataAttribute.Make(out attribute, LibHac.Fs.SaveData.InvalidProgramId, SaveDataType.System, userId, saveDataId);
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			return sharedRef.Get.DeleteSaveDataFileSystemBySaveDataAttribute(spaceId, in attribute);
		}
	}

	public static Result DeleteDeviceSaveData(this FileSystemClient fs, ApplicationId applicationId)
	{
		global::System.Span<byte> buffer = stackalloc byte[48];
		Result result;
		if (fs.Impl.IsEnabledAccessLog() && fs.Impl.IsEnabledHandleAccessLog(null))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = Delete(fs, applicationId);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogApplicationId).AppendFormat(applicationId.Value, 'X', 255);
			fs.Impl.OutputAccessLog(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "DeleteDeviceSaveData");
		}
		else
		{
			result = Delete(fs, applicationId);
		}
		fs.Impl.AbortIfNeeded(result, "DeleteDeviceSaveData");
		return result;
		[CompilerGenerated]
		static Result Delete(FileSystemClient fs, ApplicationId applicationId)
		{
			using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
			SaveDataAttribute attribute;
			Result result2 = SaveDataAttribute.Make(out attribute, new ProgramId(applicationId.Value), SaveDataType.Device, LibHac.Fs.SaveData.InvalidUserId, LibHac.Fs.SaveData.InvalidSystemSaveDataId);
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			return sharedRef.Get.DeleteSaveDataFileSystemBySaveDataAttribute(SaveDataSpaceId.User, in attribute);
		}
	}

	public static Result RegisterSaveDataAtomicDeletion(this FileSystemClient fs, global::System.ReadOnlySpan<ulong> saveDataIdList)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		Result result = sharedRef.Get.RegisterSaveDataFileSystemAtomicDeletion(InBuffer.FromSpan<ulong>(saveDataIdList));
		fs.Impl.AbortIfNeeded(result, "RegisterSaveDataAtomicDeletion");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public static Result OpenSaveDataIterator(this FileSystemClientImpl fs, ref UniqueRef<SaveDataIterator> outIterator, SaveDataSpaceId spaceId)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.GetFileSystemProxyServiceObject();
		SharedRef<ISaveDataInfoReader> reader = default(SharedRef<ISaveDataInfoReader>);
		try
		{
			Result result = sharedRef.Get.OpenSaveDataInfoReaderBySaveDataSpaceId(ref reader.Ref, spaceId);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			using UniqueRef<SaveDataIterator> uniqueRef = new UniqueRef<SaveDataIterator>(new SaveDataIterator(fs.Fs, ref reader));
			if (!uniqueRef.HasValue)
			{
				return ResultFs.AllocationMemoryFailedInSaveDataManagementA.Log();
			}
			outIterator.Set(ref uniqueRef.Ref);
			return Result.Success;
		}
		finally
		{
			((global::System.IDisposable)reader).Dispose();
		}
	}

	public static Result OpenSaveDataIterator(this FileSystemClientImpl fs, ref UniqueRef<SaveDataIterator> outIterator, SaveDataSpaceId spaceId, in SaveDataFilter filter)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.GetFileSystemProxyServiceObject();
		SharedRef<ISaveDataInfoReader> reader = default(SharedRef<ISaveDataInfoReader>);
		try
		{
			Result result = sharedRef.Get.OpenSaveDataInfoReaderWithFilter(ref reader.Ref, spaceId, in filter);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			using UniqueRef<SaveDataIterator> uniqueRef = new UniqueRef<SaveDataIterator>(new SaveDataIterator(fs.Fs, ref reader));
			if (!uniqueRef.HasValue)
			{
				return ResultFs.AllocationMemoryFailedInSaveDataManagementA.Log();
			}
			outIterator.Set(ref uniqueRef.Ref);
			return Result.Success;
		}
		finally
		{
			((global::System.IDisposable)reader).Dispose();
		}
	}

	public static Result ReadSaveDataIteratorSaveDataInfo(this FileSystemClientImpl fs, out long readCount, global::System.Span<SaveDataInfo> buffer, SaveDataIterator iterator)
	{
		Result result = iterator.ReadSaveDataInfo(out readCount, buffer);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public static Result OpenSaveDataIterator(this FileSystemClient fs, ref UniqueRef<SaveDataIterator> outIterator, SaveDataSpaceId spaceId)
	{
		global::System.Span<byte> buffer = stackalloc byte[80];
		Result result;
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.System) && fs.Impl.IsEnabledHandleAccessLog(null))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = fs.Impl.OpenSaveDataIterator(ref outIterator, spaceId);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			IdString idString = default(IdString);
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogSaveDataSpaceId).Append(idString.ToString(spaceId));
			fs.Impl.OutputAccessLog(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "OpenSaveDataIterator");
		}
		else
		{
			result = fs.Impl.OpenSaveDataIterator(ref outIterator, spaceId);
		}
		fs.Impl.AbortIfNeeded(result, "OpenSaveDataIterator");
		return result;
	}

	public static Result OpenSaveDataIterator(this FileSystemClient fs, ref UniqueRef<SaveDataIterator> outIterator, SaveDataSpaceId spaceId, in SaveDataFilter filter)
	{
		global::System.Span<byte> buffer = stackalloc byte[80];
		Result result;
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.System) && fs.Impl.IsEnabledHandleAccessLog(null))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = fs.Impl.OpenSaveDataIterator(ref outIterator, spaceId, in filter);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			IdString idString = default(IdString);
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogSaveDataSpaceId).Append(idString.ToString(spaceId));
			fs.Impl.OutputAccessLog(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "OpenSaveDataIterator");
		}
		else
		{
			result = fs.Impl.OpenSaveDataIterator(ref outIterator, spaceId, in filter);
		}
		fs.Impl.AbortIfNeeded(result, "OpenSaveDataIterator");
		return result;
	}

	public static Result FindSaveDataWithFilter(this FileSystemClient fs, out SaveDataInfo info, SaveDataSpaceId spaceId, in SaveDataFilter filter)
	{
		global::System.Span<byte> buffer = stackalloc byte[80];
		Result result;
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.System) && fs.Impl.IsEnabledHandleAccessLog(null))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = fs.Impl.FindSaveDataWithFilter(out info, spaceId, in filter);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			IdString idString = default(IdString);
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogSaveDataSpaceId).Append(idString.ToString(spaceId));
			fs.Impl.OutputAccessLog(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "FindSaveDataWithFilter");
		}
		else
		{
			result = fs.Impl.FindSaveDataWithFilter(out info, spaceId, in filter);
		}
		fs.Impl.AbortIfNeeded(result, "FindSaveDataWithFilter");
		return result;
	}

	public static Result CreateSaveData(this FileSystemClient fs, LibHac.Ncm.ApplicationId applicationId, UserId userId, ulong ownerId, long size, long journalSize, SaveDataFlags flags)
	{
		global::System.Span<byte> buffer = stackalloc byte[256];
		Result result;
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.System) && fs.Impl.IsEnabledHandleAccessLog(null))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = fs.Impl.CreateSaveData(applicationId, userId, ownerId, size, journalSize, flags);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogApplicationId).AppendFormat(applicationId.Value, 'X', 255).Append(AccessLogStrings.LogUserId)
				.AppendFormat(userId.Id.High, 'X', 16)
				.AppendFormat(userId.Id.Low, 'X', 16)
				.Append(AccessLogStrings.LogSaveDataOwnerId)
				.AppendFormat(ownerId, 'X', 255)
				.Append(AccessLogStrings.LogSaveDataSize)
				.AppendFormat(size, 'd', 255)
				.Append(AccessLogStrings.LogSaveDataJournalSize)
				.AppendFormat(journalSize, 'd', 255)
				.Append(AccessLogStrings.LogSaveDataFlags)
				.AppendFormat((int)flags, 'X', 8);
			fs.Impl.OutputAccessLog(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "CreateSaveData");
		}
		else
		{
			result = fs.Impl.CreateSaveData(applicationId, userId, ownerId, size, journalSize, flags);
		}
		fs.Impl.AbortIfNeeded(result, "CreateSaveData");
		return result;
	}

	public static Result CreateSaveData(this FileSystemClient fs, LibHac.Ncm.ApplicationId applicationId, UserId userId, ulong ownerId, long size, long journalSize, in HashSalt hashSalt, SaveDataFlags flags)
	{
		global::System.Span<byte> buffer = stackalloc byte[256];
		Result result;
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.System) && fs.Impl.IsEnabledHandleAccessLog(null))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = CreateSave(fs, applicationId, userId, ownerId, size, journalSize, in hashSalt, flags);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogApplicationId).AppendFormat(applicationId.Value, 'X', 255).Append(AccessLogStrings.LogUserId)
				.AppendFormat(userId.Id.High, 'X', 16)
				.AppendFormat(userId.Id.Low, 'X', 16)
				.Append(AccessLogStrings.LogSaveDataOwnerId)
				.AppendFormat(ownerId, 'X', 255)
				.Append(AccessLogStrings.LogSaveDataSize)
				.AppendFormat(size, 'd', 255)
				.Append(AccessLogStrings.LogSaveDataJournalSize)
				.AppendFormat(journalSize, 'd', 255)
				.Append(AccessLogStrings.LogSaveDataFlags)
				.AppendFormat((int)flags, 'X', 8);
			fs.Impl.OutputAccessLog(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "CreateSaveData");
		}
		else
		{
			result = CreateSave(fs, applicationId, userId, ownerId, size, journalSize, in hashSalt, flags);
		}
		fs.Impl.AbortIfNeeded(result, "CreateSaveData");
		return result;
		[CompilerGenerated]
		static Result CreateSave(FileSystemClient fs, LibHac.Ncm.ApplicationId applicationId, UserId userId, ulong ownerId, long size, long journalSize, in HashSalt hashSalt, SaveDataFlags flags)
		{
			using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
			Result result2 = SaveDataAttribute.Make(out var attribute, applicationId, SaveDataType.Account, userId, LibHac.Fs.SaveData.InvalidSystemSaveDataId);
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			result2 = SaveDataCreationInfo.Make(out var creationInfo, size, journalSize, ownerId, flags, SaveDataSpaceId.User);
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			new SaveDataMetaPolicy(SaveDataType.Account).GenerateMetaInfo(out var metaInfo);
			return sharedRef.Get.CreateSaveDataFileSystemWithHashSalt(in attribute, in creationInfo, in metaInfo, in hashSalt);
		}
	}

	public static Result CreateBcatSaveData(this FileSystemClient fs, LibHac.Ncm.ApplicationId applicationId, long size)
	{
		global::System.Span<byte> buffer = stackalloc byte[80];
		Result result;
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.System) && fs.Impl.IsEnabledHandleAccessLog(null))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = fs.Impl.CreateBcatSaveData(applicationId, size);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogApplicationId).AppendFormat(applicationId.Value, 'X', 255).Append(AccessLogStrings.LogSaveDataSize)
				.AppendFormat(size, 'd', 255);
			fs.Impl.OutputAccessLog(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "CreateBcatSaveData");
		}
		else
		{
			result = fs.Impl.CreateBcatSaveData(applicationId, size);
		}
		fs.Impl.AbortIfNeeded(result, "CreateBcatSaveData");
		return result;
	}

	public static Result CreateDeviceSaveData(this FileSystemClient fs, LibHac.Ncm.ApplicationId applicationId, ulong ownerId, long size, long journalSize, SaveDataFlags flags)
	{
		global::System.Span<byte> buffer = stackalloc byte[256];
		Result result;
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.System) && fs.Impl.IsEnabledHandleAccessLog(null))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = fs.Impl.CreateDeviceSaveData(applicationId, ownerId, size, journalSize, flags);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogApplicationId).AppendFormat(applicationId.Value, 'X', 255).Append(AccessLogStrings.LogSaveDataOwnerId)
				.AppendFormat(ownerId, 'X', 255)
				.Append(AccessLogStrings.LogSaveDataSize)
				.AppendFormat(size, 'd', 255)
				.Append(AccessLogStrings.LogSaveDataJournalSize)
				.AppendFormat(journalSize, 'd', 255)
				.Append(AccessLogStrings.LogSaveDataFlags)
				.AppendFormat((int)flags, 'X', 8);
			fs.Impl.OutputAccessLog(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "CreateDeviceSaveData");
		}
		else
		{
			result = fs.Impl.CreateDeviceSaveData(applicationId, ownerId, size, journalSize, flags);
		}
		fs.Impl.AbortIfNeeded(result, "CreateDeviceSaveData");
		return result;
	}

	public static Result CreateTemporaryStorage(this FileSystemClientImpl fs, LibHac.Ncm.ApplicationId applicationId, ulong ownerId, long size, SaveDataFlags flags)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.GetFileSystemProxyServiceObject();
		Result result = SaveDataAttribute.Make(out var attribute, applicationId, SaveDataType.Temporary, LibHac.Fs.SaveData.InvalidUserId, LibHac.Fs.SaveData.InvalidSystemSaveDataId);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = SaveDataCreationInfo.Make(out var creationInfo, size, 0L, ownerId, flags, SaveDataSpaceId.Temporary);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		SaveDataMetaInfo saveDataMetaInfo = default(SaveDataMetaInfo);
		saveDataMetaInfo.Type = SaveDataMetaType.None;
		saveDataMetaInfo.Size = 0;
		SaveDataMetaInfo metaInfo = saveDataMetaInfo;
		return sharedRef.Get.CreateSaveDataFileSystem(in attribute, in creationInfo, in metaInfo);
	}

	public static Result CreateTemporaryStorage(this FileSystemClient fs, LibHac.Ncm.ApplicationId applicationId, ulong ownerId, long size, SaveDataFlags flags)
	{
		global::System.Span<byte> buffer = stackalloc byte[256];
		Result result;
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.System) && fs.Impl.IsEnabledHandleAccessLog(null))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = fs.Impl.CreateTemporaryStorage(applicationId, ownerId, size, flags);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogApplicationId).AppendFormat(applicationId.Value, 'X', 255).Append(AccessLogStrings.LogSaveDataOwnerId)
				.AppendFormat(ownerId, 'X', 255)
				.Append(AccessLogStrings.LogSaveDataSize)
				.AppendFormat(size, 'd', 255)
				.Append(AccessLogStrings.LogSaveDataFlags)
				.AppendFormat((int)flags, 'X', 8);
			fs.Impl.OutputAccessLog(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "CreateTemporaryStorage");
		}
		else
		{
			result = fs.Impl.CreateTemporaryStorage(applicationId, ownerId, size, flags);
		}
		fs.Impl.AbortIfNeeded(result, "CreateTemporaryStorage");
		return result;
	}

	public static Result CreateCacheStorage(this FileSystemClient fs, LibHac.Ncm.ApplicationId applicationId, SaveDataSpaceId spaceId, ulong ownerId, ushort index, long size, long journalSize, SaveDataFlags flags)
	{
		global::System.Span<byte> buffer = stackalloc byte[256];
		Result result;
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.System) && fs.Impl.IsEnabledHandleAccessLog(null))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = fs.Impl.CreateCacheStorage(applicationId, spaceId, ownerId, index, size, journalSize, flags);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			IdString idString = default(IdString);
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogApplicationId).AppendFormat(applicationId.Value, 'X', 255).Append(AccessLogStrings.LogSaveDataSpaceId)
				.Append(idString.ToString(spaceId))
				.Append(AccessLogStrings.LogSaveDataOwnerId)
				.AppendFormat(ownerId, 'X', 255)
				.Append(AccessLogStrings.LogSaveDataSize)
				.AppendFormat(size, 'd', 255)
				.Append(AccessLogStrings.LogSaveDataJournalSize)
				.AppendFormat(journalSize, 'd', 255)
				.Append(AccessLogStrings.LogSaveDataFlags)
				.AppendFormat((int)flags, 'X', 8);
			fs.Impl.OutputAccessLog(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "CreateCacheStorage");
		}
		else
		{
			result = fs.Impl.CreateCacheStorage(applicationId, spaceId, ownerId, index, size, journalSize, flags);
		}
		fs.Impl.AbortIfNeeded(result, "CreateCacheStorage");
		return result;
	}

	public static Result CreateCacheStorage(this FileSystemClient fs, LibHac.Ncm.ApplicationId applicationId, SaveDataSpaceId spaceId, ulong ownerId, long size, long journalSize, SaveDataFlags flags)
	{
		return fs.CreateCacheStorage(applicationId, spaceId, ownerId, 0, size, journalSize, flags);
	}

	public static Result CreateCacheStorage(this FileSystemClient fs, LibHac.Ncm.ApplicationId applicationId, ulong ownerId, long size, long journalSize, SaveDataFlags flags)
	{
		return fs.CreateCacheStorage(applicationId, SaveDataSpaceId.User, ownerId, size, journalSize, flags);
	}

	public static Result CreateSystemSaveData(this FileSystemClient fs, SaveDataSpaceId spaceId, ulong saveDataId, UserId userId, ulong ownerId, long size, long journalSize, SaveDataFlags flags)
	{
		global::System.Span<byte> buffer = stackalloc byte[256];
		Result result;
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.System) && fs.Impl.IsEnabledHandleAccessLog(null))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = CreateSave(fs, spaceId, saveDataId, userId, ownerId, size, journalSize, flags);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			IdString idString = default(IdString);
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogSaveDataSpaceId).Append(idString.ToString(spaceId)).Append(AccessLogStrings.LogSaveDataId)
				.AppendFormat(saveDataId, 'X', 255)
				.Append(AccessLogStrings.LogUserId)
				.AppendFormat(userId.Id.High, 'X', 16)
				.AppendFormat(userId.Id.Low, 'X', 16)
				.Append(AccessLogStrings.LogSaveDataOwnerId)
				.AppendFormat(ownerId, 'X', 255)
				.Append(AccessLogStrings.LogSaveDataSize)
				.AppendFormat(size, 'd', 255)
				.Append(AccessLogStrings.LogSaveDataJournalSize)
				.AppendFormat(journalSize, 'd', 255)
				.Append(AccessLogStrings.LogSaveDataFlags)
				.AppendFormat((int)flags, 'X', 8);
			fs.Impl.OutputAccessLog(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "CreateSystemSaveData");
		}
		else
		{
			result = CreateSave(fs, spaceId, saveDataId, userId, ownerId, size, journalSize, flags);
		}
		fs.Impl.AbortIfNeeded(result, "CreateSystemSaveData");
		return result;
		[CompilerGenerated]
		static Result CreateSave(FileSystemClient fs, SaveDataSpaceId spaceId, ulong saveDataId, UserId userId, ulong ownerId, long size, long journalSize, SaveDataFlags flags)
		{
			using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
			Result result2 = SaveDataAttribute.Make(out var attribute, LibHac.Fs.SaveData.InvalidProgramId, SaveDataType.System, userId, saveDataId);
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			result2 = SaveDataCreationInfo.Make(out var creationInfo, size, journalSize, ownerId, flags, spaceId);
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			return sharedRef.Get.CreateSaveDataFileSystemBySystemSaveDataId(in attribute, in creationInfo);
		}
	}

	public static Result CreateSystemSaveData(this FileSystemClient fs, ulong saveDataId, UserId userId, ulong ownerId, long size, long journalSize, SaveDataFlags flags)
	{
		return fs.CreateSystemSaveData(SaveDataSpaceId.System, saveDataId, userId, ownerId, size, journalSize, flags);
	}

	public static Result CreateSystemSaveData(this FileSystemClient fs, ulong saveDataId, UserId userId, long size, long journalSize, SaveDataFlags flags)
	{
		return fs.CreateSystemSaveData(saveDataId, userId, 0uL, size, journalSize, flags);
	}

	public static Result CreateSystemSaveData(this FileSystemClient fs, ulong saveDataId, ulong ownerId, long size, long journalSize, SaveDataFlags flags)
	{
		return fs.CreateSystemSaveData(saveDataId, LibHac.Fs.SaveData.InvalidUserId, ownerId, size, journalSize, flags);
	}

	public static Result CreateSystemSaveData(this FileSystemClient fs, ulong saveDataId, long size, long journalSize, SaveDataFlags flags)
	{
		return fs.CreateSystemSaveData(saveDataId, LibHac.Fs.SaveData.InvalidUserId, 0uL, size, journalSize, flags);
	}

	public static Result CreateSystemSaveData(this FileSystemClient fs, SaveDataSpaceId spaceId, ulong saveDataId, ulong ownerId, long size, long journalSize, SaveDataFlags flags)
	{
		return fs.CreateSystemSaveData(spaceId, saveDataId, LibHac.Fs.SaveData.InvalidUserId, ownerId, size, journalSize, flags);
	}

	public static Result CreateSystemSaveData(this FileSystemClientImpl fs, SaveDataSpaceId spaceId, ulong saveDataId, UserId userId, ulong ownerId, long size, long journalSize, SaveDataFlags flags, SaveDataFormatType formatType)
	{
		if (formatType == SaveDataFormatType.NoJournal && journalSize != 0L)
		{
			return ResultFs.InvalidArgument.Log();
		}
		using SharedRef<IFileSystemProxy> sharedRef = fs.GetFileSystemProxyServiceObject();
		Result result = SaveDataAttribute.Make(out var attribute, LibHac.Fs.SaveData.InvalidProgramId, SaveDataType.System, userId, saveDataId);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = SaveDataCreationInfo2.Make(out var creationInfo, in attribute, size, journalSize, 16384L, ownerId, flags, spaceId, formatType);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		creationInfo.MetaType = SaveDataMetaType.None;
		creationInfo.MetaSize = 0;
		return sharedRef.Get.CreateSaveDataFileSystemWithCreationInfo2(in creationInfo).Ret();
	}

	public static Result CreateSystemSaveData(this FileSystemClient fs, SaveDataSpaceId spaceId, ulong saveDataId, ulong ownerId, long size, long journalSize, SaveDataFlags flags, SaveDataFormatType formatType)
	{
		global::System.Span<byte> buffer = stackalloc byte[384];
		Result result;
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.System) && fs.Impl.IsEnabledHandleAccessLog(null))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = fs.Impl.CreateSystemSaveData(spaceId, saveDataId, LibHac.Fs.SaveData.InvalidUserId, ownerId, size, journalSize, flags, formatType);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			IdString idString = default(IdString);
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogSaveDataSpaceId).Append(idString.ToString(spaceId)).Append(AccessLogStrings.LogSaveDataId)
				.AppendFormat(saveDataId, 'X', 255)
				.Append(AccessLogStrings.LogUserId)
				.AppendFormat(LibHac.Fs.SaveData.InvalidUserId.Id.High, 'X', 16)
				.AppendFormat(LibHac.Fs.SaveData.InvalidUserId.Id.Low, 'X', 16)
				.Append(AccessLogStrings.LogSaveDataOwnerId)
				.AppendFormat(ownerId, 'X', 255)
				.Append(AccessLogStrings.LogSaveDataSize)
				.AppendFormat(size, 'd', 255)
				.Append(AccessLogStrings.LogSaveDataJournalSize)
				.AppendFormat(journalSize, 'd', 255)
				.Append(AccessLogStrings.LogSaveDataFlags)
				.AppendFormat((int)flags, 'X', 8)
				.Append(AccessLogStrings.LogSaveDataFormatType)
				.Append(idString.ToString(formatType));
			fs.Impl.OutputAccessLog(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "CreateSystemSaveData");
		}
		else
		{
			result = fs.Impl.CreateSystemSaveData(spaceId, saveDataId, LibHac.Fs.SaveData.InvalidUserId, ownerId, size, journalSize, flags, formatType);
		}
		fs.Impl.AbortIfNeeded(result, "CreateSystemSaveData");
		return result;
	}

	public static Result ExtendSaveData(this FileSystemClientImpl fs, SaveDataSpaceId spaceId, ulong saveDataId, long saveDataSize, long journalSize)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.GetFileSystemProxyServiceObject();
		return sharedRef.Get.ExtendSaveDataFileSystem(spaceId, saveDataId, saveDataSize, journalSize);
	}

	public static Result ExtendSaveData(this FileSystemClient fs, ulong saveDataId, long saveDataSize, long journalSize)
	{
		global::System.Span<byte> buffer = stackalloc byte[144];
		SaveDataSpaceId saveDataSpaceId = SaveDataSpaceId.System;
		Result result;
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.System) && fs.Impl.IsEnabledHandleAccessLog(null))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = fs.Impl.ExtendSaveData(saveDataSpaceId, saveDataId, saveDataSize, journalSize);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			IdString idString = default(IdString);
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogSaveDataSpaceId).Append(idString.ToString(saveDataSpaceId)).Append(AccessLogStrings.LogSaveDataId)
				.AppendFormat(saveDataId, 'X', 255)
				.Append(AccessLogStrings.LogSaveDataSize)
				.AppendFormat(saveDataSize, 'd', 255)
				.Append(AccessLogStrings.LogSaveDataJournalSize)
				.AppendFormat(journalSize, 'd', 255);
			fs.Impl.OutputAccessLog(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "ExtendSaveData");
		}
		else
		{
			result = fs.Impl.ExtendSaveData(saveDataSpaceId, saveDataId, saveDataSize, journalSize);
		}
		fs.Impl.AbortIfNeeded(result, "ExtendSaveData");
		return result;
	}

	public static Result ExtendSaveData(this FileSystemClient fs, SaveDataSpaceId spaceId, ulong saveDataId, long saveDataSize, long journalSize)
	{
		global::System.Span<byte> buffer = stackalloc byte[144];
		Result result;
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.System) && fs.Impl.IsEnabledHandleAccessLog(null))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = fs.Impl.ExtendSaveData(spaceId, saveDataId, saveDataSize, journalSize);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			IdString idString = default(IdString);
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogSaveDataSpaceId).Append(idString.ToString(spaceId)).Append(AccessLogStrings.LogSaveDataId)
				.AppendFormat(saveDataId, 'X', 255)
				.Append(AccessLogStrings.LogSaveDataSize)
				.AppendFormat(saveDataSize, 'd', 255)
				.Append(AccessLogStrings.LogSaveDataJournalSize)
				.AppendFormat(journalSize, 'd', 255);
			fs.Impl.OutputAccessLog(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "ExtendSaveData");
		}
		else
		{
			result = fs.Impl.ExtendSaveData(spaceId, saveDataId, saveDataSize, journalSize);
		}
		fs.Impl.AbortIfNeeded(result, "ExtendSaveData");
		return result;
	}

	public static Result QuerySaveDataTotalSize(this FileSystemClientImpl fs, out long totalSize, long saveDataSize, long saveDataJournalSize)
	{
		UnsafeHelpers.SkipParamInit<long>(out totalSize);
		using SharedRef<IFileSystemProxy> sharedRef = fs.GetFileSystemProxyServiceObject();
		long totalSize2;
		Result result = sharedRef.Get.QuerySaveDataTotalSize(out totalSize2, saveDataSize, saveDataJournalSize);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		totalSize = totalSize2;
		return Result.Success;
	}

	public static Result QuerySaveDataTotalSize(this FileSystemClient fs, out long totalSize, long saveDataSize, long saveDataJournalSize)
	{
		global::System.Span<byte> buffer = stackalloc byte[80];
		Result result;
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.System) && fs.Impl.IsEnabledHandleAccessLog(null))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = fs.Impl.QuerySaveDataTotalSize(out totalSize, saveDataSize, saveDataJournalSize);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogSaveDataSize).AppendFormat(saveDataSize, 'd', 255).Append(AccessLogStrings.LogSaveDataJournalSize)
				.AppendFormat(saveDataJournalSize, 'd', 255);
			fs.Impl.OutputAccessLog(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "QuerySaveDataTotalSize");
		}
		else
		{
			result = fs.Impl.QuerySaveDataTotalSize(out totalSize, saveDataSize, saveDataJournalSize);
		}
		fs.Impl.AbortIfNeeded(result, "QuerySaveDataTotalSize");
		return result;
	}

	public static Result GetSaveDataOwnerId(this FileSystemClient fs, out ulong ownerId, ulong saveDataId)
	{
		global::System.Span<byte> buffer = stackalloc byte[64];
		Result result;
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.System) && fs.Impl.IsEnabledHandleAccessLog(null))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = GetOwnerId(fs, out ownerId, saveDataId);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogSaveDataId).AppendFormat(saveDataId, 'X', 255);
			fs.Impl.OutputAccessLog(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "GetSaveDataOwnerId");
		}
		else
		{
			result = GetOwnerId(fs, out ownerId, saveDataId);
		}
		fs.Impl.AbortIfNeeded(result, "GetSaveDataOwnerId");
		return result;
		[CompilerGenerated]
		static Result GetOwnerId(FileSystemClient fs, out ulong ownerId, ulong saveDataId)
		{
			UnsafeHelpers.SkipParamInit<ulong>(out ownerId);
			SaveDataExtraData extraData;
			Result result2 = fs.Impl.ReadSaveDataFileSystemExtraData(out extraData, saveDataId);
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			ownerId = extraData.OwnerId;
			return Result.Success;
		}
	}

	public static Result GetSaveDataOwnerId(this FileSystemClient fs, out ulong ownerId, SaveDataSpaceId spaceId, ulong saveDataId)
	{
		global::System.Span<byte> buffer = stackalloc byte[80];
		Result result;
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.System) && fs.Impl.IsEnabledHandleAccessLog(null))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = GetOwnerId(fs, out ownerId, spaceId, saveDataId);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			IdString idString = default(IdString);
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogSaveDataSpaceId).Append(idString.ToString(spaceId)).Append(AccessLogStrings.LogSaveDataId)
				.AppendFormat(saveDataId, 'X', 255);
			fs.Impl.OutputAccessLog(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "GetSaveDataOwnerId");
		}
		else
		{
			result = GetOwnerId(fs, out ownerId, spaceId, saveDataId);
		}
		fs.Impl.AbortIfNeeded(result, "GetSaveDataOwnerId");
		return result;
		[CompilerGenerated]
		static Result GetOwnerId(FileSystemClient fs, out ulong ownerId, SaveDataSpaceId spaceId, ulong saveDataId)
		{
			UnsafeHelpers.SkipParamInit<ulong>(out ownerId);
			SaveDataExtraData extraData;
			Result result2 = fs.Impl.ReadSaveDataFileSystemExtraData(out extraData, spaceId, saveDataId);
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			ownerId = extraData.OwnerId;
			return Result.Success;
		}
	}

	public static Result GetSaveDataFlags(this FileSystemClient fs, out SaveDataFlags flags, ulong saveDataId)
	{
		global::System.Span<byte> buffer = stackalloc byte[64];
		Result result;
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.System) && fs.Impl.IsEnabledHandleAccessLog(null))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = GetFlags(fs, out flags, saveDataId);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogSaveDataId).AppendFormat(saveDataId, 'X', 255);
			fs.Impl.OutputAccessLog(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "GetSaveDataFlags");
		}
		else
		{
			result = GetFlags(fs, out flags, saveDataId);
		}
		fs.Impl.AbortIfNeeded(result, "GetSaveDataFlags");
		return result;
		[CompilerGenerated]
		static Result GetFlags(FileSystemClient fs, out SaveDataFlags flags, ulong saveDataId)
		{
			UnsafeHelpers.SkipParamInit<SaveDataFlags>(out flags);
			SaveDataExtraData extraData;
			Result result2 = fs.Impl.ReadSaveDataFileSystemExtraData(out extraData, saveDataId);
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			flags = extraData.Flags;
			return Result.Success;
		}
	}

	public static Result GetSaveDataFlags(this FileSystemClient fs, out SaveDataFlags flags, SaveDataSpaceId spaceId, ulong saveDataId)
	{
		global::System.Span<byte> buffer = stackalloc byte[80];
		Result result;
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.System) && fs.Impl.IsEnabledHandleAccessLog(null))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = GetFlags(fs, out flags, spaceId, saveDataId);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			IdString idString = default(IdString);
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogSaveDataSpaceId).Append(idString.ToString(spaceId)).Append(AccessLogStrings.LogSaveDataId)
				.AppendFormat(saveDataId, 'X', 255);
			fs.Impl.OutputAccessLog(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "GetSaveDataFlags");
		}
		else
		{
			result = GetFlags(fs, out flags, spaceId, saveDataId);
		}
		fs.Impl.AbortIfNeeded(result, "GetSaveDataFlags");
		return result;
		[CompilerGenerated]
		static Result GetFlags(FileSystemClient fs, out SaveDataFlags flags, SaveDataSpaceId spaceId, ulong saveDataId)
		{
			UnsafeHelpers.SkipParamInit<SaveDataFlags>(out flags);
			SaveDataExtraData extraData;
			Result result2 = fs.Impl.ReadSaveDataFileSystemExtraData(out extraData, spaceId, saveDataId);
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			flags = extraData.Flags;
			return Result.Success;
		}
	}

	public static Result GetSystemSaveDataFlags(this FileSystemClient fs, out SaveDataFlags flags, SaveDataSpaceId spaceId, ulong saveDataId, UserId userId)
	{
		global::System.Span<byte> buffer = stackalloc byte[128];
		Result result;
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.System) && fs.Impl.IsEnabledHandleAccessLog(null))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = GetFlags(fs, out flags, spaceId, saveDataId, userId);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			IdString idString = default(IdString);
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogSaveDataSpaceId).Append(idString.ToString(spaceId)).Append(AccessLogStrings.LogSaveDataId)
				.AppendFormat(saveDataId, 'X', 255)
				.Append(AccessLogStrings.LogUserId)
				.AppendFormat(userId.Id.High, 'X', 16)
				.AppendFormat(userId.Id.Low, 'X', 16);
			fs.Impl.OutputAccessLog(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "GetSystemSaveDataFlags");
		}
		else
		{
			result = GetFlags(fs, out flags, spaceId, saveDataId, userId);
		}
		fs.Impl.AbortIfNeeded(result, "GetSystemSaveDataFlags");
		return result;
		[CompilerGenerated]
		static Result GetFlags(FileSystemClient fs, out SaveDataFlags flags, SaveDataSpaceId spaceId, ulong saveDataId, UserId userId)
		{
			UnsafeHelpers.SkipParamInit<SaveDataFlags>(out flags);
			Result result2 = SaveDataAttribute.Make(out var attribute, LibHac.Fs.SaveData.InvalidProgramId, SaveDataType.System, userId, saveDataId);
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			result2 = fs.Impl.ReadSaveDataFileSystemExtraData(out var extraData, spaceId, attribute);
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			flags = extraData.Flags;
			return Result.Success;
		}
	}

	public static Result SetSaveDataFlags(this FileSystemClient fs, ulong saveDataId, SaveDataFlags flags)
	{
		return fs.SetSaveDataFlags(saveDataId, SaveDataSpaceId.System, flags);
	}

	public static Result SetSaveDataFlags(this FileSystemClient fs, ulong saveDataId, SaveDataSpaceId spaceId, SaveDataFlags flags)
	{
		global::System.Span<byte> buffer = stackalloc byte[112];
		Result result;
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.System) && fs.Impl.IsEnabledHandleAccessLog(null))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = SetFlags(fs, saveDataId, spaceId, flags);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			IdString idString = default(IdString);
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogSaveDataId).AppendFormat(saveDataId, 'X', 255).Append(AccessLogStrings.LogSaveDataSpaceId)
				.Append(idString.ToString(spaceId))
				.Append(AccessLogStrings.LogSaveDataFlags)
				.AppendFormat((int)flags, 'X', 8);
			fs.Impl.OutputAccessLog(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "SetSaveDataFlags");
		}
		else
		{
			result = SetFlags(fs, saveDataId, spaceId, flags);
		}
		fs.Impl.AbortIfNeeded(result, "SetSaveDataFlags");
		return result;
		[CompilerGenerated]
		static Result SetFlags(FileSystemClient fs, ulong saveDataId, SaveDataSpaceId spaceId, SaveDataFlags flags)
		{
			SaveDataExtraData extraData;
			Result result2 = fs.Impl.ReadSaveDataFileSystemExtraData(out extraData, spaceId, saveDataId);
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			extraData.Flags = flags;
			return fs.Impl.WriteSaveDataFileSystemExtraData(spaceId, saveDataId, in extraData);
		}
	}

	public static Result SetSystemSaveDataFlags(this FileSystemClient fs, SaveDataSpaceId spaceId, ulong saveDataId, UserId userId, SaveDataFlags flags)
	{
		global::System.Span<byte> buffer = stackalloc byte[160];
		Result result;
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.System) && fs.Impl.IsEnabledHandleAccessLog(null))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = SetFlags(fs, spaceId, saveDataId, userId, flags);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			IdString idString = default(IdString);
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogSaveDataId).AppendFormat(saveDataId, 'X', 255).Append(AccessLogStrings.LogUserId)
				.AppendFormat(userId.Id.High, 'X', 16)
				.AppendFormat(userId.Id.Low, 'X', 16)
				.Append(AccessLogStrings.LogSaveDataSpaceId)
				.Append(idString.ToString(spaceId))
				.Append(AccessLogStrings.LogSaveDataFlags)
				.AppendFormat((int)flags, 'X', 8);
			fs.Impl.OutputAccessLog(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "SetSystemSaveDataFlags");
		}
		else
		{
			result = SetFlags(fs, spaceId, saveDataId, userId, flags);
		}
		fs.Impl.AbortIfNeeded(result, "SetSystemSaveDataFlags");
		return result;
		[CompilerGenerated]
		static Result SetFlags(FileSystemClient fs, SaveDataSpaceId spaceId, ulong saveDataId, UserId userId, SaveDataFlags flags)
		{
			SaveDataExtraData extraDataMask = default(SaveDataExtraData);
			extraDataMask.Flags = (SaveDataFlags)(-1);
			SaveDataExtraData extraData = default(SaveDataExtraData);
			extraData.Flags = flags;
			SaveDataAttribute attribute;
			Result result2 = SaveDataAttribute.Make(out attribute, LibHac.Fs.SaveData.InvalidProgramId, SaveDataType.System, userId, saveDataId);
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			return fs.Impl.WriteSaveDataFileSystemExtraData(spaceId, attribute, in extraData, in extraDataMask);
		}
	}

	public static Result GetSaveDataTimeStamp(this FileSystemClient fs, out PosixTime timeStamp, ulong saveDataId)
	{
		global::System.Span<byte> buffer = stackalloc byte[48];
		Result result;
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.System) && fs.Impl.IsEnabledHandleAccessLog(null))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = GetTimeStamp(fs, out timeStamp, saveDataId);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogSaveDataId).AppendFormat(saveDataId, 'X', 255);
			fs.Impl.OutputAccessLog(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "GetSaveDataTimeStamp");
		}
		else
		{
			result = GetTimeStamp(fs, out timeStamp, saveDataId);
		}
		fs.Impl.AbortIfNeeded(result, "GetSaveDataTimeStamp");
		return result;
		[CompilerGenerated]
		static Result GetTimeStamp(FileSystemClient fs, out PosixTime timeStamp, ulong saveDataId)
		{
			UnsafeHelpers.SkipParamInit<PosixTime>(out timeStamp);
			SaveDataExtraData extraData;
			Result result2 = fs.Impl.ReadSaveDataFileSystemExtraData(out extraData, saveDataId);
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			timeStamp = new PosixTime(extraData.TimeStamp);
			return Result.Success;
		}
	}

	public static Result SetSaveDataTimeStamp(this FileSystemClient fs, SaveDataSpaceId spaceId, ulong saveDataId, PosixTime timeStamp)
	{
		global::System.Span<byte> buffer = stackalloc byte[128];
		Result result;
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.System) && fs.Impl.IsEnabledHandleAccessLog(null))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = SetTimeStamp(fs, spaceId, saveDataId, timeStamp);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			IdString idString = default(IdString);
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogSaveDataId).AppendFormat(saveDataId, 'X', 255).Append(AccessLogStrings.LogSaveDataSpaceId)
				.Append(idString.ToString(spaceId))
				.Append(AccessLogStrings.LogSaveDataTimeStamp)
				.AppendFormat(timeStamp.Value, 'd', 255);
			fs.Impl.OutputAccessLog(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "SetSaveDataTimeStamp");
		}
		else
		{
			result = SetTimeStamp(fs, spaceId, saveDataId, timeStamp);
		}
		fs.Impl.AbortIfNeeded(result, "SetSaveDataTimeStamp");
		return result;
		[CompilerGenerated]
		static Result SetTimeStamp(FileSystemClient fs, SaveDataSpaceId spaceId, ulong saveDataId, PosixTime timeStamp)
		{
			SaveDataExtraData extraDataMask = default(SaveDataExtraData);
			extraDataMask.TimeStamp = -1L;
			SaveDataExtraData extraData = default(SaveDataExtraData);
			extraData.TimeStamp = timeStamp.Value;
			return fs.Impl.WriteSaveDataFileSystemExtraData(spaceId, saveDataId, in extraData, in extraDataMask);
		}
	}

	public static Result GetSaveDataTimeStamp(this FileSystemClient fs, out PosixTime timeStamp, SaveDataSpaceId spaceId, ulong saveDataId)
	{
		global::System.Span<byte> buffer = stackalloc byte[80];
		Result result;
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.System) && fs.Impl.IsEnabledHandleAccessLog(null))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = GetTimeStamp(fs, out timeStamp, spaceId, saveDataId);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			IdString idString = default(IdString);
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogSaveDataSpaceId).Append(idString.ToString(spaceId)).Append(AccessLogStrings.LogSaveDataId)
				.AppendFormat(saveDataId, 'X', 255);
			fs.Impl.OutputAccessLog(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "GetSaveDataTimeStamp");
		}
		else
		{
			result = GetTimeStamp(fs, out timeStamp, spaceId, saveDataId);
		}
		fs.Impl.AbortIfNeeded(result, "GetSaveDataTimeStamp");
		return result;
		[CompilerGenerated]
		static Result GetTimeStamp(FileSystemClient fs, out PosixTime timeStamp, SaveDataSpaceId spaceId, ulong saveDataId)
		{
			UnsafeHelpers.SkipParamInit<PosixTime>(out timeStamp);
			SaveDataExtraData extraData;
			Result result2 = fs.Impl.ReadSaveDataFileSystemExtraData(out extraData, spaceId, saveDataId);
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			timeStamp = new PosixTime(extraData.TimeStamp);
			return Result.Success;
		}
	}

	public static Result GetSaveDataAvailableSize(this FileSystemClientImpl fs, out long availableSize, ulong saveDataId)
	{
		UnsafeHelpers.SkipParamInit<long>(out availableSize);
		SaveDataExtraData extraData;
		Result result = fs.ReadSaveDataFileSystemExtraData(out extraData, saveDataId);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		availableSize = extraData.DataSize;
		return Result.Success;
	}

	public static Result GetSaveDataAvailableSize(this FileSystemClientImpl fs, out long availableSize, SaveDataSpaceId spaceId, ulong saveDataId)
	{
		UnsafeHelpers.SkipParamInit<long>(out availableSize);
		SaveDataExtraData extraData;
		Result result = fs.ReadSaveDataFileSystemExtraData(out extraData, spaceId, saveDataId);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		availableSize = extraData.DataSize;
		return Result.Success;
	}

	public static Result GetSaveDataAvailableSize(this FileSystemClient fs, out long availableSize, ulong saveDataId)
	{
		global::System.Span<byte> buffer = stackalloc byte[64];
		Result saveDataAvailableSize;
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.System) && fs.Impl.IsEnabledHandleAccessLog(null))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			saveDataAvailableSize = fs.Impl.GetSaveDataAvailableSize(out availableSize, saveDataId);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogSaveDataId).AppendFormat(saveDataId, 'X', 255);
			fs.Impl.OutputAccessLog(saveDataAvailableSize, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "GetSaveDataAvailableSize");
		}
		else
		{
			saveDataAvailableSize = fs.Impl.GetSaveDataAvailableSize(out availableSize, saveDataId);
		}
		fs.Impl.AbortIfNeeded(saveDataAvailableSize, "GetSaveDataAvailableSize");
		return saveDataAvailableSize;
	}

	public static Result GetSaveDataAvailableSize(this FileSystemClient fs, out long availableSize, SaveDataSpaceId spaceId, ulong saveDataId)
	{
		global::System.Span<byte> buffer = stackalloc byte[80];
		Result saveDataAvailableSize;
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.System) && fs.Impl.IsEnabledHandleAccessLog(null))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			saveDataAvailableSize = fs.Impl.GetSaveDataAvailableSize(out availableSize, spaceId, saveDataId);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			IdString idString = default(IdString);
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogSaveDataSpaceId).Append(idString.ToString(spaceId)).Append(AccessLogStrings.LogSaveDataId)
				.AppendFormat(saveDataId, 'X', 255);
			fs.Impl.OutputAccessLog(saveDataAvailableSize, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "GetSaveDataAvailableSize");
		}
		else
		{
			saveDataAvailableSize = fs.Impl.GetSaveDataAvailableSize(out availableSize, spaceId, saveDataId);
		}
		fs.Impl.AbortIfNeeded(saveDataAvailableSize, "GetSaveDataAvailableSize");
		return saveDataAvailableSize;
	}

	public static Result GetSaveDataJournalSize(this FileSystemClientImpl fs, out long journalSize, ulong saveDataId)
	{
		UnsafeHelpers.SkipParamInit<long>(out journalSize);
		SaveDataExtraData extraData;
		Result result = fs.ReadSaveDataFileSystemExtraData(out extraData, saveDataId);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		journalSize = extraData.JournalSize;
		return Result.Success;
	}

	public static Result GetSaveDataJournalSize(this FileSystemClientImpl fs, out long journalSize, SaveDataSpaceId spaceId, ulong saveDataId)
	{
		UnsafeHelpers.SkipParamInit<long>(out journalSize);
		SaveDataExtraData extraData;
		Result result = fs.ReadSaveDataFileSystemExtraData(out extraData, spaceId, saveDataId);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		journalSize = extraData.JournalSize;
		return Result.Success;
	}

	public static Result GetSaveDataJournalSize(this FileSystemClient fs, out long journalSize, ulong saveDataId)
	{
		global::System.Span<byte> buffer = stackalloc byte[64];
		Result saveDataJournalSize;
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.System) && fs.Impl.IsEnabledHandleAccessLog(null))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			saveDataJournalSize = fs.Impl.GetSaveDataJournalSize(out journalSize, saveDataId);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogSaveDataId).AppendFormat(saveDataId, 'X', 255);
			fs.Impl.OutputAccessLog(saveDataJournalSize, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "GetSaveDataJournalSize");
		}
		else
		{
			saveDataJournalSize = fs.Impl.GetSaveDataJournalSize(out journalSize, saveDataId);
		}
		fs.Impl.AbortIfNeeded(saveDataJournalSize, "GetSaveDataJournalSize");
		return saveDataJournalSize;
	}

	public static Result GetSaveDataJournalSize(this FileSystemClient fs, out long journalSize, SaveDataSpaceId spaceId, ulong saveDataId)
	{
		global::System.Span<byte> buffer = stackalloc byte[80];
		Result saveDataJournalSize;
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.System) && fs.Impl.IsEnabledHandleAccessLog(null))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			saveDataJournalSize = fs.Impl.GetSaveDataJournalSize(out journalSize, spaceId, saveDataId);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			IdString idString = default(IdString);
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogSaveDataSpaceId).Append(idString.ToString(spaceId)).Append(AccessLogStrings.LogSaveDataId)
				.AppendFormat(saveDataId, 'X', 255);
			fs.Impl.OutputAccessLog(saveDataJournalSize, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "GetSaveDataJournalSize");
		}
		else
		{
			saveDataJournalSize = fs.Impl.GetSaveDataJournalSize(out journalSize, spaceId, saveDataId);
		}
		fs.Impl.AbortIfNeeded(saveDataJournalSize, "GetSaveDataJournalSize");
		return saveDataJournalSize;
	}

	public static Result GetSaveDataCommitId(this FileSystemClient fs, out long commitId, SaveDataSpaceId spaceId, ulong saveDataId)
	{
		global::System.Span<byte> buffer = stackalloc byte[80];
		Result result;
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.System) && fs.Impl.IsEnabledHandleAccessLog(null))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = GetCommitId(fs, out commitId, spaceId, saveDataId);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			IdString idString = default(IdString);
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogSaveDataSpaceId).Append(idString.ToString(spaceId)).Append(AccessLogStrings.LogSaveDataId)
				.AppendFormat(saveDataId, 'X', 255);
			fs.Impl.OutputAccessLog(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "GetSaveDataCommitId");
		}
		else
		{
			result = GetCommitId(fs, out commitId, spaceId, saveDataId);
		}
		fs.Impl.AbortIfNeeded(result, "GetSaveDataCommitId");
		return result;
		[CompilerGenerated]
		static Result GetCommitId(FileSystemClient fs, out long commitId, SaveDataSpaceId spaceId, ulong saveDataId)
		{
			UnsafeHelpers.SkipParamInit<long>(out commitId);
			using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
			return sharedRef.Get.GetSaveDataCommitId(out commitId, spaceId, saveDataId);
		}
	}

	public static Result SetSaveDataCommitId(this FileSystemClient fs, SaveDataSpaceId spaceId, ulong saveDataId, long commitId)
	{
		global::System.Span<byte> buffer = stackalloc byte[128];
		Result result;
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.System) && fs.Impl.IsEnabledHandleAccessLog(null))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = SetCommitId(fs, spaceId, saveDataId, commitId);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			IdString idString = default(IdString);
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogSaveDataId).AppendFormat(saveDataId, 'X', 255).Append(AccessLogStrings.LogSaveDataSpaceId)
				.Append(idString.ToString(spaceId))
				.Append(AccessLogStrings.LogSaveDataCommitId)
				.AppendFormat(commitId, 'X', 16);
			fs.Impl.OutputAccessLog(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "SetSaveDataCommitId");
		}
		else
		{
			result = SetCommitId(fs, spaceId, saveDataId, commitId);
		}
		fs.Impl.AbortIfNeeded(result, "SetSaveDataCommitId");
		return result;
		[CompilerGenerated]
		static Result SetCommitId(FileSystemClient fs, SaveDataSpaceId spaceId, ulong saveDataId, long commitId)
		{
			SaveDataExtraData extraDataMask = default(SaveDataExtraData);
			extraDataMask.CommitId = -1L;
			SaveDataExtraData extraData = default(SaveDataExtraData);
			extraData.CommitId = commitId;
			return fs.Impl.WriteSaveDataFileSystemExtraData(spaceId, saveDataId, in extraData, in extraDataMask);
		}
	}

	public static Result QuerySaveDataInternalStorageTotalSize(this FileSystemClientImpl fs, out long size, SaveDataSpaceId spaceId, ulong saveDataId)
	{
		UnsafeHelpers.SkipParamInit<long>(out size);
		using SharedRef<IFileSystemProxy> sharedRef = fs.GetFileSystemProxyServiceObject();
		return sharedRef.Get.QuerySaveDataInternalStorageTotalSize(out size, spaceId, saveDataId);
	}

	public static Result QuerySaveDataInternalStorageTotalSize(this FileSystemClient fs, out long size, SaveDataSpaceId spaceId, ulong saveDataId)
	{
		global::System.Span<byte> buffer = stackalloc byte[80];
		Result result;
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.System) && fs.Impl.IsEnabledHandleAccessLog(null))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = fs.Impl.QuerySaveDataInternalStorageTotalSize(out size, spaceId, saveDataId);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			IdString idString = default(IdString);
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogSaveDataSpaceId).Append(idString.ToString(spaceId)).Append(AccessLogStrings.LogSaveDataId)
				.AppendFormat(saveDataId, 'X', 255);
			fs.Impl.OutputAccessLog(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "QuerySaveDataInternalStorageTotalSize");
		}
		else
		{
			result = fs.Impl.QuerySaveDataInternalStorageTotalSize(out size, spaceId, saveDataId);
		}
		fs.Impl.AbortIfNeeded(result, "QuerySaveDataInternalStorageTotalSize");
		return result;
	}

	public static Result VerifySaveData(this FileSystemClient fs, out bool isValid, ulong saveDataId, global::System.Span<byte> workBuffer)
	{
		return fs.VerifySaveData(out isValid, SaveDataSpaceId.System, saveDataId, workBuffer);
	}

	public static Result VerifySaveData(this FileSystemClient fs, out bool isValid, SaveDataSpaceId spaceId, ulong saveDataId, global::System.Span<byte> workBuffer)
	{
		UnsafeHelpers.SkipParamInit<bool>(out isValid);
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		Result result = sharedRef.Get.VerifySaveDataFileSystemBySaveDataSpaceId(spaceId, saveDataId, new OutBuffer(workBuffer));
		if (ResultFs.DataCorrupted.Includes(result))
		{
			isValid = false;
			return Result.Success;
		}
		fs.Impl.AbortIfNeeded(result, "VerifySaveData");
		if (result.IsSuccess())
		{
			isValid = true;
			return Result.Success;
		}
		return result;
	}

	public static Result CorruptSaveDataForDebug(this FileSystemClient fs, ulong saveDataId)
	{
		return fs.CorruptSaveDataForDebug(SaveDataSpaceId.System, saveDataId);
	}

	public static Result CorruptSaveDataForDebug(this FileSystemClient fs, SaveDataSpaceId spaceId, ulong saveDataId)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		Result result = sharedRef.Get.CorruptSaveDataFileSystemBySaveDataSpaceId(spaceId, saveDataId);
		fs.Impl.AbortIfNeeded(result, "CorruptSaveDataForDebug");
		return result;
	}

	public static Result CorruptSaveDataForDebug(this FileSystemClient fs, SaveDataSpaceId spaceId, ulong saveDataId, long offset)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		Result result = sharedRef.Get.CorruptSaveDataFileSystemByOffset(spaceId, saveDataId, offset);
		fs.Impl.AbortIfNeeded(result, "CorruptSaveDataForDebug");
		return result;
	}

	public static void DisableAutoSaveDataCreation(this FileSystemClient fs)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		Result result = sharedRef.Get.DisableAutoSaveDataCreation();
		fs.Impl.LogResultErrorMessage(result, "DisableAutoSaveDataCreation");
		Abort.DoAbortUnless(result.IsSuccess());
	}

	public static Result DeleteCacheStorage(this FileSystemClient fs, int index)
	{
		global::System.Span<byte> buffer = stackalloc byte[32];
		Result result;
		if (fs.Impl.IsEnabledAccessLog() && fs.Impl.IsEnabledHandleAccessLog(null))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = Delete(fs, index);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogIndex).AppendFormat(index, 'd', 255);
			fs.Impl.OutputAccessLog(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "DeleteCacheStorage");
		}
		else
		{
			result = Delete(fs, index);
		}
		fs.Impl.AbortIfNeeded(result, "DeleteCacheStorage");
		return result;
		[CompilerGenerated]
		static Result Delete(FileSystemClient fs, int index)
		{
			if (index < 0)
			{
				return ResultFs.InvalidArgument.Log();
			}
			using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
			return sharedRef.Get.DeleteCacheStorage((ushort)index);
		}
	}

	public static Result GetCacheStorageSize(this FileSystemClient fs, out long saveSize, out long journalSize, int index)
	{
		global::System.Span<byte> buffer = stackalloc byte[96];
		Result result;
		if (fs.Impl.IsEnabledAccessLog() && fs.Impl.IsEnabledHandleAccessLog(null))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = GetSize(fs, out saveSize, out journalSize, index);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogIndex).AppendFormat(index, 'd', 255).Append(AccessLogStrings.LogSaveDataSize)
				.AppendFormat(AccessLogImpl.DereferenceOutValue<long>(ref saveSize, result), 'd', 255)
				.Append(AccessLogStrings.LogSaveDataJournalSize)
				.AppendFormat(AccessLogImpl.DereferenceOutValue<long>(ref journalSize, result), 'd', 255);
			fs.Impl.OutputAccessLog(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "GetCacheStorageSize");
		}
		else
		{
			result = GetSize(fs, out saveSize, out journalSize, index);
		}
		fs.Impl.AbortIfNeeded(result, "GetCacheStorageSize");
		return result;
		[CompilerGenerated]
		static Result GetSize(FileSystemClient fs, out long saveSize, out long journalSize, int index)
		{
			UnsafeHelpers.SkipParamInit<long, long>(out saveSize, out journalSize);
			if (index < 0)
			{
				return ResultFs.InvalidArgument.Log();
			}
			using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
			return sharedRef.Get.GetCacheStorageSize(out saveSize, out journalSize, (ushort)index);
		}
	}

	public static Result OpenCacheStorageList(this FileSystemClient fs, out CacheStorageListHandle handle)
	{
		UnsafeHelpers.SkipParamInit<CacheStorageListHandle>(out handle);
		global::System.Span<byte> buffer = stackalloc byte[64];
		Result result;
		CacheStorageListCache listCache2;
		if (fs.Impl.IsEnabledAccessLog() && fs.Impl.IsEnabledHandleAccessLog(null))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = Open(fs, out listCache2);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogCacheStorageListHandle).AppendFormat(((object)listCache2).GetHashCode(), 'x', 255);
			fs.Impl.OutputAccessLog(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "OpenCacheStorageList");
		}
		else
		{
			result = Open(fs, out listCache2);
		}
		fs.Impl.AbortIfNeeded(result, "OpenCacheStorageList");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		handle = new CacheStorageListHandle(listCache2);
		return Result.Success;
		[CompilerGenerated]
		static Result Open(FileSystemClient fs, out CacheStorageListCache listCache)
		{
			UnsafeHelpers.SkipParamInit<CacheStorageListCache>(out listCache);
			CacheStorageListCache tempListCache = null;
			Result result2 = Utility.DoContinuouslyUntilSaveDataListFetched(fs.Hos, delegate
			{
				tempListCache = new CacheStorageListCache();
				using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
				using SharedRef<ISaveDataInfoReader> sharedRef2 = default(SharedRef<ISaveDataInfoReader>);
				Result result3 = sharedRef.Get.OpenSaveDataInfoReaderOnlyCacheStorage(ref sharedRef2.Ref);
				if (result3.IsFailure())
				{
					return result3.Miss();
				}
				global::System.Runtime.CompilerServices.Unsafe.SkipInit(out SaveDataInfo reference);
				while (true)
				{
					global::System.Runtime.CompilerServices.Unsafe.SkipInit<SaveDataInfo>(ref reference);
					result3 = sharedRef2.Get.Read(out var readCount, new OutBuffer(SpanHelpers.AsByteSpan(ref reference)));
					if (result3.IsFailure())
					{
						return result3.Miss();
					}
					if (readCount == 0L)
					{
						break;
					}
					CacheStorageListCache.CacheEntry entry = new CacheStorageListCache.CacheEntry(reference.Index);
					result3 = tempListCache.PushBack(in entry);
					if (result3.IsFailure())
					{
						return result3.Miss();
					}
				}
				return Result.Success;
			});
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			listCache = tempListCache;
			return Result.Success;
		}
	}

	public static Result ReadCacheStorageList(this FileSystemClient fs, out int storageInfoReadCount, global::System.Span<CacheStorageInfo> storageInfoBuffer, CacheStorageListHandle handle)
	{
		UnsafeHelpers.SkipParamInit<int>(out storageInfoReadCount);
		global::System.Span<byte> buffer = stackalloc byte[112];
		Result result;
		if (fs.Impl.IsEnabledAccessLog() && fs.Impl.IsEnabledHandleAccessLog(null))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = Read(out storageInfoReadCount, storageInfoBuffer, handle);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogCacheStorageListHandle).AppendFormat(handle.Cache.GetHashCode(), 'x', 255).Append(AccessLogStrings.LogInfoBufferCount)
				.AppendFormat(storageInfoBuffer.Length, 'X', 255)
				.Append(AccessLogStrings.LogCacheStorageCount)
				.AppendFormat(AccessLogImpl.DereferenceOutValue<int>(ref storageInfoReadCount, result), 'd', 255);
			fs.Impl.OutputAccessLog(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "ReadCacheStorageList");
		}
		else
		{
			result = Read(out storageInfoReadCount, storageInfoBuffer, handle);
		}
		fs.Impl.AbortIfNeeded(result, "ReadCacheStorageList");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
		[CompilerGenerated]
		static Result Read(out int storageCount, global::System.Span<CacheStorageInfo> infoBuffer, CacheStorageListHandle handle)
		{
			int i = 0;
			CacheStorageListCache cacheStorageListCache = CacheStorageListCache.GetCacheStorageListCache(handle);
			for (; i < infoBuffer.Length; i++)
			{
				ref readonly CacheStorageListCache.CacheEntry reference = ref cacheStorageListCache.PopFront();
				if (global::System.Runtime.CompilerServices.Unsafe.IsNullRef<CacheStorageListCache.CacheEntry>(ref global::System.Runtime.CompilerServices.Unsafe.AsRef<CacheStorageListCache.CacheEntry>(ref reference)))
				{
					break;
				}
				infoBuffer[i] = default(CacheStorageInfo);
				infoBuffer[i].Index = reference.GetCacheStorageIndex();
			}
			storageCount = i;
			return Result.Success;
		}
	}

	public static void CloseCacheStorageList(this FileSystemClient fs, CacheStorageListHandle handle)
	{
		global::System.Span<byte> buffer = stackalloc byte[64];
		CacheStorageListCache.GetCacheStorageListCache(handle)?.Dispose();
		if (fs.Impl.IsEnabledAccessLog() && fs.Impl.IsEnabledHandleAccessLog(null))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogCacheStorageListHandle).AppendFormat(handle.Cache.GetHashCode(), 'x', 255);
			fs.Impl.OutputAccessLog(Result.Success, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "CloseCacheStorageList");
		}
	}

	public static Result UpdateSaveDataMacForDebug(this FileSystemClient fs, SaveDataSpaceId spaceId, ulong saveDataId)
	{
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		Result result = sharedRef.Get.UpdateSaveDataMacForDebug(spaceId, saveDataId);
		fs.Impl.AbortIfNeeded(result, "UpdateSaveDataMacForDebug");
		return result;
	}

	public static Result ListApplicationAccessibleSaveDataOwnerId(this FileSystemClient fs, out int readCount, global::System.Span<LibHac.Ncm.ApplicationId> idBuffer, LibHac.Ncm.ApplicationId applicationId, int programIndex, int startIndex)
	{
		if (idBuffer.IsEmpty)
		{
			readCount = 0;
			return Result.Success;
		}
		using SharedRef<IFileSystemProxy> sharedRef = fs.Impl.GetFileSystemProxyServiceObject();
		ProgramId programId = new ProgramId(applicationId.Value + (uint)programIndex);
		OutBuffer idBuffer2 = OutBuffer.FromSpan(idBuffer);
		Result result = sharedRef.Get.ListAccessibleSaveDataOwnerId(out readCount, idBuffer2, programId, startIndex, idBuffer.Length);
		fs.Impl.AbortIfNeeded(result, "ListApplicationAccessibleSaveDataOwnerId");
		return result;
	}

	public static Result GetSaveDataRestoreFlag(this FileSystemClient fs, out bool isRestoreFlagSet, U8Span mountName)
	{
		UnsafeHelpers.SkipParamInit<bool>(out isRestoreFlagSet);
		global::System.Span<byte> buffer = stackalloc byte[64];
		FileSystemAccessor fileSystem2;
		Result result;
		if (fs.Impl.IsEnabledAccessLog())
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = fs.Impl.Find(out fileSystem2, mountName);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogName).Append(mountName).Append(AccessLogStrings.LogQuote);
			fs.Impl.OutputAccessLogUnlessResultSuccess(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "GetSaveDataRestoreFlag");
		}
		else
		{
			result = fs.Impl.Find(out fileSystem2, mountName);
		}
		fs.Impl.AbortIfNeeded(result, "GetSaveDataRestoreFlag");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (fs.Impl.IsEnabledAccessLog() && fileSystem2.IsEnabledAccessLog())
		{
			Tick systemTick3 = fs.Hos.Os.GetSystemTick();
			result = GetRestoreFlagValue(fs, out isRestoreFlagSet, fileSystem2);
			Tick systemTick4 = fs.Hos.Os.GetSystemTick();
			global::System.ReadOnlySpan<byte> value = AccessLogImpl.ConvertFromBoolToAccessLogBooleanValue(AccessLogImpl.DereferenceOutValue<bool>(ref isRestoreFlagSet, result));
			U8StringBuilder sb2 = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb2.Append(AccessLogStrings.LogName).Append(mountName).Append(AccessLogStrings.LogQuote)
				.Append(AccessLogStrings.LogRestoreFlag)
				.Append(value);
			fs.Impl.OutputAccessLog(result, systemTick3, systemTick4, null, new U8Span(global::System.Span<byte>.op_Implicit(sb2.Buffer)), "GetSaveDataRestoreFlag");
		}
		else
		{
			result = GetRestoreFlagValue(fs, out isRestoreFlagSet, fileSystem2);
		}
		fs.Impl.AbortIfNeeded(result, "GetSaveDataRestoreFlag");
		return result;
		[CompilerGenerated]
		static Result GetRestoreFlagValue(FileSystemClient fs, out bool isRestoreFlagSet, FileSystemAccessor fileSystem)
		{
			global::System.Runtime.CompilerServices.Unsafe.SkipInit<bool>(ref isRestoreFlagSet);
			if (fileSystem == null)
			{
				return ResultFs.NullptrArgument.Log();
			}
			Result saveDataAttribute = fileSystem.GetSaveDataAttribute(out var attribute);
			if (saveDataAttribute.IsFailure())
			{
				return saveDataAttribute.Miss();
			}
			if (attribute.ProgramId == LibHac.Fs.SaveData.InvalidProgramId)
			{
				attribute.ProgramId = LibHac.Fs.SaveData.AutoResolveCallerProgramId;
			}
			SaveDataExtraData extraDataMask = default(SaveDataExtraData);
			extraDataMask.Flags = SaveDataFlags.Restore;
			saveDataAttribute = fs.Impl.ReadSaveDataFileSystemExtraData(out var extraData, SaveDataSpaceId.User, attribute, in extraDataMask);
			if (saveDataAttribute.IsFailure())
			{
				return saveDataAttribute.Miss();
			}
			isRestoreFlagSet = ((global::System.Enum)extraData.Flags).HasFlag((global::System.Enum)SaveDataFlags.Restore);
			return Result.Success;
		}
	}

	public static Result GetDeviceSaveDataSize(this FileSystemClient fs, out long saveSize, out long journalSize, ApplicationId applicationId)
	{
		global::System.Span<byte> buffer = stackalloc byte[112];
		Result result;
		if (fs.Impl.IsEnabledAccessLog() && fs.Impl.IsEnabledHandleAccessLog(null))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = GetSize(fs, out saveSize, out journalSize, applicationId);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogApplicationId).AppendFormat(applicationId.Value, 'X', 255).Append(AccessLogStrings.LogSaveDataSize)
				.AppendFormat(AccessLogImpl.DereferenceOutValue<long>(ref saveSize, result), 'd', 255)
				.Append(AccessLogStrings.LogSaveDataJournalSize)
				.AppendFormat(AccessLogImpl.DereferenceOutValue<long>(ref journalSize, result), 'd', 255);
			fs.Impl.OutputAccessLog(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "GetDeviceSaveDataSize");
		}
		else
		{
			result = GetSize(fs, out saveSize, out journalSize, applicationId);
		}
		fs.Impl.AbortIfNeeded(result, "GetDeviceSaveDataSize");
		return result;
		[CompilerGenerated]
		static Result GetSize(FileSystemClient fs, out long saveSize, out long journalSize, ApplicationId applicationId)
		{
			UnsafeHelpers.SkipParamInit<long, long>(out saveSize, out journalSize);
			SaveDataExtraData extraDataMask = default(SaveDataExtraData);
			extraDataMask.DataSize = -1L;
			extraDataMask.JournalSize = -1L;
			Result result2 = SaveDataAttribute.Make(out var attribute, new ProgramId(applicationId.Value), SaveDataType.Device, LibHac.Fs.SaveData.InvalidUserId, LibHac.Fs.SaveData.InvalidSystemSaveDataId);
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			result2 = fs.Impl.ReadSaveDataFileSystemExtraData(out var extraData, SaveDataSpaceId.User, attribute, in extraDataMask);
			if (result2.IsFailure())
			{
				return result2.Miss();
			}
			saveSize = extraData.DataSize;
			journalSize = extraData.JournalSize;
			return Result.Success;
		}
	}
}
