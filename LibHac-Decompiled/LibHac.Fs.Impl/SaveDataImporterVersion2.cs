using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.FsSrv.Sf;
using LibHac.Sf;
using LibHac.Time;

namespace LibHac.Fs.Impl;

/// <summary>
/// An adapter for interacting with an <see cref="T:LibHac.FsSrv.Sf.ISaveDataDivisionImporter" />
/// IPC service object via the non-IPC <see cref="T:LibHac.Fs.ISaveDataDivisionImporter" /> interface.
/// </summary>
/// <remarks>Based on nnSdk 14.3.0</remarks>
public class SaveDataImporterVersion2 : ISaveDataDivisionImporter, global::System.IDisposable
{
	private SharedRef<LibHac.FsSrv.Sf.ISaveDataDivisionImporter> _baseInterface;

	private FileSystemClient _fsClient;

	public SaveDataImporterVersion2(FileSystemClient fs, [In][RequiresLocation] ref SharedRef<LibHac.FsSrv.Sf.ISaveDataDivisionImporter> baseInterface)
	{
		_baseInterface = SharedRef<LibHac.FsSrv.Sf.ISaveDataDivisionImporter>.CreateCopy(ref baseInterface);
		_fsClient = fs;
	}

	public void Dispose()
	{
		_baseInterface.Destroy();
	}

	public Result InitializeImport(out long remaining, long sizeToProcess)
	{
		Result result = _baseInterface.Get.InitializeImport(out remaining, sizeToProcess);
		_fsClient.Impl.AbortIfNeeded(result, "InitializeImport");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public Result FinalizeImport()
	{
		Result result = _baseInterface.Get.FinalizeImport();
		_fsClient.Impl.AbortIfNeeded(result, "FinalizeImport");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public Result FinalizeImportWithoutSwap()
	{
		Result result = _baseInterface.Get.FinalizeImportWithoutSwap();
		_fsClient.Impl.AbortIfNeeded(result, "FinalizeImportWithoutSwap");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public Result CancelImport()
	{
		Result result = _baseInterface.Get.CancelImport();
		_fsClient.Impl.AbortIfNeeded(result, "CancelImport");
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	public Result GetImportContext(out ISaveDataDivisionImporter.ImportContext outContext)
	{
		UnsafeHelpers.SkipParamInit<ISaveDataDivisionImporter.ImportContext>(out outContext);
		Result importContext = _baseInterface.Get.GetImportContext(OutBuffer.FromStruct(ref outContext));
		_fsClient.Impl.AbortIfNeeded(importContext, "GetImportContext");
		if (importContext.IsFailure())
		{
			return importContext.Miss();
		}
		return Result.Success;
	}

	public Result SuspendImport()
	{
		Result result = _baseInterface.Get.SuspendImport();
		_fsClient.Impl.AbortIfNeeded(result, "SuspendImport");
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

	public Result OpenSaveDataChunkImporter(ref UniqueRef<ISaveDataChunkImporter> outImporter, ushort chunkId)
	{
		SharedRef<LibHac.FsSrv.Sf.ISaveDataChunkImporter> baseInterface = default(SharedRef<LibHac.FsSrv.Sf.ISaveDataChunkImporter>);
		try
		{
			Result result = _baseInterface.Get.OpenSaveDataChunkImporter(ref baseInterface.Ref, chunkId);
			_fsClient.Impl.AbortIfNeeded(result, "OpenSaveDataChunkImporter");
			if (result.IsFailure())
			{
				return result.Miss();
			}
			outImporter.Reset(new SaveDataChunkImporter(_fsClient, ref baseInterface));
			return Result.Success;
		}
		finally
		{
			((global::System.IDisposable)baseInterface).Dispose();
		}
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

	public Result GetReportInfo(out ImportReportInfo outReportInfo)
	{
		Result reportInfo = _baseInterface.Get.GetReportInfo(out outReportInfo);
		_fsClient.Impl.AbortIfNeeded(reportInfo, "GetReportInfo");
		if (reportInfo.IsFailure())
		{
			return reportInfo.Miss();
		}
		return Result.Success;
	}
}
