using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.FsSrv.Impl;
using LibHac.FsSystem;

namespace LibHac.FsSrv;

internal class _003CSaveDataFileSystemService_003EF8D60E4D1C37386219B36363BEE2B337AF64DB69C780C636289B2928C31E2263F__SaveDataOpenCountAdapter : IEntryOpenCountSemaphoreManager, global::System.IDisposable
{
	private SharedRef<SaveDataFileSystemService> _saveService;

	public _003CSaveDataFileSystemService_003EF8D60E4D1C37386219B36363BEE2B337AF64DB69C780C636289B2928C31E2263F__SaveDataOpenCountAdapter([In][RequiresLocation] ref SharedRef<SaveDataFileSystemService> saveService)
	{
		_saveService = SharedRef<SaveDataFileSystemService>.CreateCopy(ref saveService);
	}

	public void Dispose()
	{
		_saveService.Destroy();
	}

	public Result TryAcquireEntryOpenCountSemaphore(ref UniqueRef<IUniqueLock> outSemaphore)
	{
		return _saveService.Get.TryAcquireSaveDataEntryOpenCountSemaphore(ref outSemaphore).Ret();
	}
}
