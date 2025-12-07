using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fat;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.Os;

namespace LibHac.FsSrv.FsCreator;

/// <summary>
/// Handles creating FAT file systems.
/// </summary>
/// <remarks>Based on nnSdk 14.3.0 (FS 14.1.0)</remarks>
public class FatFileSystemCreator : IFatFileSystemCreator
{
	private MemoryResource _allocator;

	private FatError _fatFsError;

	private SdkMutexType _fatErrorMutex;

	private FatReport _bisSystemReport;

	private FatReport _bisUserReport;

	private FatReport _sdCardReport;

	private SdkMutexType _fatReportMutex;

	public FatFileSystemCreator(MemoryResource allocator)
	{
		_fatErrorMutex = new SdkMutexType();
		_fatReportMutex = new SdkMutexType();
		_allocator = allocator;
	}

	public Result Create(ref SharedRef<IFileSystem> outFileSystem, [In][RequiresLocation] ref SharedRef<IStorage> baseStorage, FatAttribute attribute, int driveId, Result invalidFatFormatResult, Result usableSpaceNotEnoughResult)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result Format([In][RequiresLocation] ref SharedRef<IStorage> partitionStorage, FatAttribute attribute, FatFormatParam formatParam, int driveId, Result invalidFatFormatResult, Result usableSpaceNotEnoughResult)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public void GetAndClearFatFsError(out FatError outFatError)
	{
		ScopedLock<SdkMutexType> scopedLock = new ScopedLock<SdkMutexType>(ref _fatErrorMutex);
		try
		{
			outFatError = _fatFsError;
			_fatFsError = default(FatError);
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public void GetAndClearFatReportInfo(out FatReportInfo1 outBisSystemFatReportInfo1, out FatReportInfo1 outBisUserFatReportInfo1, out FatReportInfo1 outSdCardFatReportInfo1)
	{
		ScopedLock<SdkMutexType> scopedLock = new ScopedLock<SdkMutexType>(ref _fatReportMutex);
		try
		{
			outBisSystemFatReportInfo1.FilePeakOpenCount = _bisSystemReport.FilePeakOpenCount;
			outBisSystemFatReportInfo1.DirectoryPeakOpenCount = _bisSystemReport.DirectoryPeakOpenCount;
			outBisUserFatReportInfo1.FilePeakOpenCount = _bisUserReport.FilePeakOpenCount;
			outBisUserFatReportInfo1.DirectoryPeakOpenCount = _bisUserReport.DirectoryPeakOpenCount;
			outSdCardFatReportInfo1.FilePeakOpenCount = _sdCardReport.FilePeakOpenCount;
			outSdCardFatReportInfo1.DirectoryPeakOpenCount = _sdCardReport.DirectoryPeakOpenCount;
			_bisSystemReport.FilePeakOpenCount = _bisSystemReport.FileCurrentOpenCount;
			_bisSystemReport.DirectoryPeakOpenCount = _bisSystemReport.DirectoryCurrentOpenCount;
			_bisUserReport.FilePeakOpenCount = _bisUserReport.FileCurrentOpenCount;
			_bisUserReport.DirectoryPeakOpenCount = _bisUserReport.DirectoryCurrentOpenCount;
			_sdCardReport.FilePeakOpenCount = _sdCardReport.FileCurrentOpenCount;
			_sdCardReport.DirectoryPeakOpenCount = _sdCardReport.DirectoryCurrentOpenCount;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	Result IFatFileSystemCreator.Create(ref SharedRef<IFileSystem> outFileSystem, [In][RequiresLocation] ref SharedRef<IStorage> baseStorage, FatAttribute attribute, int driveId, Result invalidFatFormatResult, Result usableSpaceNotEnoughResult)
	{
		return Create(ref outFileSystem, ref baseStorage, attribute, driveId, invalidFatFormatResult, usableSpaceNotEnoughResult);
	}

	Result IFatFileSystemCreator.Format([In][RequiresLocation] ref SharedRef<IStorage> partitionStorage, FatAttribute attribute, FatFormatParam formatParam, int driveId, Result invalidFatFormatResult, Result usableSpaceNotEnoughResult)
	{
		return Format(ref partitionStorage, attribute, formatParam, driveId, invalidFatFormatResult, usableSpaceNotEnoughResult);
	}
}
