using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.FsSrv.Sf;
using LibHac.Sf;
using LibHac.Time;

namespace LibHac.Fs.Impl;

/// <summary>
/// An adapter for interacting with an <see cref="T:LibHac.FsSrv.Sf.ISaveDataDivisionExporter" />
/// IPC service object via the non-IPC <see cref="T:LibHac.Fs.ISaveDataDivisionExporter" /> interface.
/// </summary>
/// <remarks>Based on nnSdk 14.3.0</remarks>
public class SaveDataExporterVersion2 : ISaveDataDivisionExporter, global::System.IDisposable
{
	private SharedRef<LibHac.FsSrv.Sf.ISaveDataDivisionExporter> _baseInterface;

	private FileSystemClient _fsClient;

	public SaveDataExporterVersion2(FileSystemClient fs, [In][RequiresLocation] ref SharedRef<LibHac.FsSrv.Sf.ISaveDataDivisionExporter> baseInterface)
	{
		_baseInterface = SharedRef<LibHac.FsSrv.Sf.ISaveDataDivisionExporter>.CreateCopy(ref baseInterface);
		_fsClient = fs;
	}

	public void Dispose()
	{
		_baseInterface.Destroy();
	}

	public Result SetDivisionCount(int divisionCount)
	{
		Result result = _baseInterface.Get.SetDivisionCount(divisionCount);
		_fsClient.Impl.AbortIfNeeded(result, "SetDivisionCount");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public Result OpenSaveDataDiffChunkIterator(ref UniqueRef<ISaveDataChunkIterator> outIterator)
	{
		SharedRef<LibHac.FsSrv.Sf.ISaveDataChunkIterator> baseInterface = default(SharedRef<LibHac.FsSrv.Sf.ISaveDataChunkIterator>);
		try
		{
			Result result = _baseInterface.Get.OpenSaveDataDiffChunkIterator(ref baseInterface.Ref);
			_fsClient.Impl.AbortIfNeeded(result, "OpenSaveDataDiffChunkIterator");
			if (result.IsFailure())
			{
				return result.Miss();
			}
			outIterator.Reset(new SaveDataChunkIterator(_fsClient, ref baseInterface));
			return Result.Success;
		}
		finally
		{
			((global::System.IDisposable)baseInterface).Dispose();
		}
	}

	public Result OpenSaveDataChunkExporter(ref UniqueRef<ISaveDataChunkExporter> outExporter, ushort chunkId)
	{
		SharedRef<LibHac.FsSrv.Sf.ISaveDataChunkExporter> baseInterface = default(SharedRef<LibHac.FsSrv.Sf.ISaveDataChunkExporter>);
		try
		{
			Result result = _baseInterface.Get.OpenSaveDataChunkExporter(ref baseInterface.Ref, chunkId);
			_fsClient.Impl.AbortIfNeeded(result, "OpenSaveDataChunkExporter");
			if (result.IsFailure())
			{
				return result.Miss();
			}
			outExporter.Reset(new SaveDataChunkExporter(_fsClient, ref baseInterface));
			return Result.Success;
		}
		finally
		{
			((global::System.IDisposable)baseInterface).Dispose();
		}
	}

	public Result GetKeySeed(out KeySeed outKeySeed)
	{
		UnsafeHelpers.SkipParamInit<KeySeed>(out outKeySeed);
		KeySeed outKeySeed2;
		Result keySeed = _baseInterface.Get.GetKeySeed(out outKeySeed2);
		_fsClient.Impl.AbortIfNeeded(keySeed, "GetKeySeed");
		if (keySeed.IsFailure())
		{
			return keySeed.Miss();
		}
		outKeySeed = outKeySeed2;
		return Result.Success;
	}

	public Result GetInitialDataMac(out InitialDataMac outInitialDataMac)
	{
		UnsafeHelpers.SkipParamInit<InitialDataMac>(out outInitialDataMac);
		InitialDataMac outInitialDataMac2;
		Result initialDataMac = _baseInterface.Get.GetInitialDataMac(out outInitialDataMac2);
		_fsClient.Impl.AbortIfNeeded(initialDataMac, "GetInitialDataMac");
		if (initialDataMac.IsFailure())
		{
			return initialDataMac.Miss();
		}
		outInitialDataMac = outInitialDataMac2;
		return Result.Success;
	}

	public Result GetInitialDataMacKeyGeneration(out int outKeyGeneration)
	{
		UnsafeHelpers.SkipParamInit<int>(out outKeyGeneration);
		int outKeyGeneration2;
		Result initialDataMacKeyGeneration = _baseInterface.Get.GetInitialDataMacKeyGeneration(out outKeyGeneration2);
		_fsClient.Impl.AbortIfNeeded(initialDataMacKeyGeneration, "GetInitialDataMacKeyGeneration");
		if (initialDataMacKeyGeneration.IsFailure())
		{
			return initialDataMacKeyGeneration.Miss();
		}
		outKeyGeneration = outKeyGeneration2;
		return Result.Success;
	}

	public Result FinalizeExport()
	{
		Result result = _baseInterface.Get.FinalizeExport();
		_fsClient.Impl.AbortIfNeeded(result, "FinalizeExport");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public Result CancelExport()
	{
		Result result = _baseInterface.Get.CancelExport();
		_fsClient.Impl.AbortIfNeeded(result, "CancelExport");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public Result SuspendExport(out ISaveDataDivisionExporter.ExportContext outContext)
	{
		UnsafeHelpers.SkipParamInit<ISaveDataDivisionExporter.ExportContext>(out outContext);
		Result result = _baseInterface.Get.SuspendExport(OutBuffer.FromStruct(ref outContext));
		_fsClient.Impl.AbortIfNeeded(result, "SuspendExport");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public Result GetImportInitialDataAad(out InitialDataAad outInitialDataAad)
	{
		UnsafeHelpers.SkipParamInit<InitialDataAad>(out outInitialDataAad);
		InitialDataAad outInitialDataAad2;
		Result importInitialDataAad = _baseInterface.Get.GetImportInitialDataAad(out outInitialDataAad2);
		_fsClient.Impl.AbortIfNeeded(importInitialDataAad, "GetImportInitialDataAad");
		if (importInitialDataAad.IsFailure())
		{
			return importInitialDataAad.Miss();
		}
		outInitialDataAad = outInitialDataAad2;
		return Result.Success;
	}

	public Result SetExportInitialDataAad(in InitialDataAad initialDataAad)
	{
		Result result = _baseInterface.Get.SetExportInitialDataAad(in initialDataAad);
		_fsClient.Impl.AbortIfNeeded(result, "SetExportInitialDataAad");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public Result GetSaveDataCommitId(out long outCommitId)
	{
		UnsafeHelpers.SkipParamInit<long>(out outCommitId);
		SaveDataExtraData value = default(SaveDataExtraData);
		global::System.Runtime.CompilerServices.Unsafe.SkipInit<SaveDataExtraData>(ref value);
		Result result = _baseInterface.Get.ReadSaveDataExtraData(OutBuffer.FromStruct(ref value));
		_fsClient.Impl.AbortIfNeeded(result, "GetSaveDataCommitId");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		outCommitId = value.CommitId;
		return Result.Success;
	}

	public Result GetSaveDataTimeStamp(out PosixTime outTimeStamp)
	{
		UnsafeHelpers.SkipParamInit<PosixTime>(out outTimeStamp);
		SaveDataExtraData value = default(SaveDataExtraData);
		global::System.Runtime.CompilerServices.Unsafe.SkipInit<SaveDataExtraData>(ref value);
		Result result = _baseInterface.Get.ReadSaveDataExtraData(OutBuffer.FromStruct(ref value));
		_fsClient.Impl.AbortIfNeeded(result, "GetSaveDataTimeStamp");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		outTimeStamp = new PosixTime(value.TimeStamp);
		return Result.Success;
	}

	public Result GetReportInfo(out ExportReportInfo outReportInfo)
	{
		Result reportInfo = _baseInterface.Get.GetReportInfo(out outReportInfo);
		_fsClient.Impl.AbortIfNeeded(reportInfo, "GetReportInfo");
		if (reportInfo.IsFailure())
		{
			return reportInfo.Miss();
		}
		return Result.Success;
	}

	Result ISaveDataDivisionExporter.SetExportInitialDataAad(in InitialDataAad initialDataAad)
	{
		return SetExportInitialDataAad(in initialDataAad);
	}
}
