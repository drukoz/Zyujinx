using System;
using LibHac.Common;
using LibHac.Diag;
using LibHac.Fs.Fsa;
using LibHac.Fs.Impl;
using LibHac.FsSrv.Sf;
using LibHac.Ncm;
using LibHac.Os;

namespace LibHac.Fs.Shim;

public static class DeviceSaveData
{
	private class DeviceSaveDataAttributeGetter : ISaveDataAttributeGetter, global::System.IDisposable
	{
		private ProgramId _programId;

		public DeviceSaveDataAttributeGetter(ProgramId programId)
		{
			_programId = programId;
		}

		public void Dispose()
		{
		}

		public Result GetSaveDataAttribute(out SaveDataAttribute attribute)
		{
			Result result = SaveDataAttribute.Make(out attribute, _programId, SaveDataType.Device, LibHac.Fs.SaveData.InvalidUserId, LibHac.Fs.SaveData.InvalidSystemSaveDataId);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			return Result.Success;
		}
	}

	private const SaveDataSpaceId DeviceSaveDataSpaceId = SaveDataSpaceId.User;

	private static Result MountDeviceSaveDataImpl(this FileSystemClientImpl fs, U8Span mountName, in SaveDataAttribute attribute)
	{
		Result result = fs.CheckMountName(mountName);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		using SharedRef<IFileSystemProxy> sharedRef = fs.GetFileSystemProxyServiceObject();
		SharedRef<LibHac.FsSrv.Sf.IFileSystem> baseFileSystem = default(SharedRef<LibHac.FsSrv.Sf.IFileSystem>);
		try
		{
			result = sharedRef.Get.OpenSaveDataFileSystem(ref baseFileSystem.Ref, SaveDataSpaceId.User, in attribute);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			FileSystemServiceObjectAdapter fileSystemServiceObjectAdapter = new FileSystemServiceObjectAdapter(ref baseFileSystem);
			using UniqueRef<LibHac.Fs.Fsa.IFileSystem> uniqueRef = new UniqueRef<LibHac.Fs.Fsa.IFileSystem>(fileSystemServiceObjectAdapter);
			if (!uniqueRef.HasValue)
			{
				return ResultFs.AllocationMemoryFailedInDeviceSaveDataA.Log();
			}
			using UniqueRef<ISaveDataAttributeGetter> uniqueRef3 = new UniqueRef<ISaveDataAttributeGetter>(new DeviceSaveDataAttributeGetter(attribute.ProgramId));
			using UniqueRef<ICommonMountNameGenerator> uniqueRef2 = default(UniqueRef<ICommonMountNameGenerator>);
			result = fs.Fs.Register(mountName, fileSystemServiceObjectAdapter, ref uniqueRef.Ref, ref uniqueRef2.Ref, ref uniqueRef3.Ref, useDataCache: false, null, usePathCache: true);
			if (result.IsFailure())
			{
				return result.Miss();
			}
			return Result.Success;
		}
		finally
		{
			((global::System.IDisposable)baseFileSystem).Dispose();
		}
	}

	public static Result MountDeviceSaveData(this FileSystemClient fs, U8Span mountName)
	{
		global::System.Span<byte> buffer = stackalloc byte[48];
		Result result = SaveDataAttribute.Make(out var attribute, LibHac.Fs.SaveData.InvalidProgramId, SaveDataType.Device, LibHac.Fs.SaveData.InvalidUserId, LibHac.Fs.SaveData.InvalidSystemSaveDataId);
		fs.Impl.AbortIfNeeded(result, "MountDeviceSaveData");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.Application))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = fs.Impl.MountDeviceSaveDataImpl(mountName, in attribute);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogName).Append(mountName).Append(AccessLogStrings.LogQuote);
			fs.Impl.OutputAccessLog(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "MountDeviceSaveData");
		}
		else
		{
			result = fs.Impl.MountDeviceSaveDataImpl(mountName, in attribute);
		}
		fs.Impl.AbortIfNeeded(result, "MountDeviceSaveData");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.Application))
		{
			fs.Impl.EnableFileSystemAccessorAccessLog(mountName);
		}
		return Result.Success;
	}

	public static Result MountDeviceSaveData(this FileSystemClient fs, U8Span mountName, LibHac.Ncm.ApplicationId applicationId)
	{
		global::System.Span<byte> buffer = stackalloc byte[80];
		Result result = SaveDataAttribute.Make(out var attribute, applicationId, SaveDataType.Device, LibHac.Fs.SaveData.InvalidUserId, LibHac.Fs.SaveData.InvalidSystemSaveDataId);
		fs.Impl.AbortIfNeeded(result, "MountDeviceSaveData");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.Application))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = fs.Impl.MountDeviceSaveDataImpl(mountName, in attribute);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogName).Append(mountName).Append(AccessLogStrings.LogQuote)
				.Append(AccessLogStrings.LogApplicationId)
				.AppendFormat(applicationId.Value, 'X', 255);
			fs.Impl.OutputAccessLog(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "MountDeviceSaveData");
		}
		else
		{
			result = fs.Impl.MountDeviceSaveDataImpl(mountName, in attribute);
		}
		fs.Impl.AbortIfNeeded(result, "MountDeviceSaveData");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		if (fs.Impl.IsEnabledAccessLog(AccessLogTarget.Application))
		{
			fs.Impl.EnableFileSystemAccessorAccessLog(mountName);
		}
		return Result.Success;
	}

	public static Result MountDeviceSaveData(this FileSystemClient fs, U8Span mountName, ApplicationId applicationId)
	{
		return fs.MountDeviceSaveData(mountName, new LibHac.Ncm.ApplicationId(applicationId.Value));
	}

	public static bool IsDeviceSaveDataExisting(this FileSystemClient fs, ApplicationId applicationId)
	{
		global::System.Span<byte> buffer = stackalloc byte[48];
		LibHac.Ncm.ApplicationId applicationId2 = new LibHac.Ncm.ApplicationId(applicationId.Value);
		Result result;
		bool exists;
		if (fs.Impl.IsEnabledAccessLog() && fs.Impl.IsEnabledHandleAccessLog(null))
		{
			Tick systemTick = fs.Hos.Os.GetSystemTick();
			result = fs.Impl.IsSaveDataExisting(out exists, applicationId2, SaveDataType.Device, LibHac.Fs.SaveData.InvalidUserId);
			Tick systemTick2 = fs.Hos.Os.GetSystemTick();
			U8StringBuilder sb = new U8StringBuilder(buffer, autoExpand: true);
			_ = ref sb.Append(AccessLogStrings.LogApplicationId).AppendFormat(applicationId.Value, 'X', 255);
			fs.Impl.OutputAccessLog(result, systemTick, systemTick2, null, new U8Span(global::System.Span<byte>.op_Implicit(sb.Buffer)), "IsDeviceSaveDataExisting");
		}
		else
		{
			result = fs.Impl.IsSaveDataExisting(out exists, applicationId2, SaveDataType.Device, LibHac.Fs.SaveData.InvalidUserId);
		}
		fs.Impl.LogResultErrorMessage(result, "IsDeviceSaveDataExisting");
		Abort.DoAbortUnless(result.IsSuccess());
		return exists;
	}
}
