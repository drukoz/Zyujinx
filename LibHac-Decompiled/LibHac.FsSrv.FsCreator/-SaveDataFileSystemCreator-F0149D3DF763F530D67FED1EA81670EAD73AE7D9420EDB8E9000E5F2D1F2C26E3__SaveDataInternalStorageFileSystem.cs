using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.FsSystem;
using LibHac.FsSystem.Save;

namespace LibHac.FsSrv.FsCreator;

internal class _003CSaveDataFileSystemCreator_003EF0149D3DF763F530D67FED1EA81670EAD73AE7D9420EDB8E9000E5F2D1F2C26E3__SaveDataInternalStorageFileSystem : SaveDataInternalStorageFileSystem
{
	private SharedRef<SaveDataFileSystem> _saveDataFileSystem;

	public _003CSaveDataFileSystemCreator_003EF0149D3DF763F530D67FED1EA81670EAD73AE7D9420EDB8E9000E5F2D1F2C26E3__SaveDataInternalStorageFileSystem()
	{
		_saveDataFileSystem = default(SharedRef<SaveDataFileSystem>);
	}

	public override void Dispose()
	{
		_saveDataFileSystem.Destroy();
		base.Dispose();
	}

	public Result Initialize([In][RequiresLocation] ref SharedRef<SaveDataFileSystem> saveDataFileSystem, IMacGenerator normalMacGenerator, IMacGenerator temporaryMacGenerator, IHash256GeneratorFactorySelector hashGeneratorFactorySelector)
	{
		_saveDataFileSystem.SetByCopy(ref saveDataFileSystem);
		Result result = Initialize(_saveDataFileSystem.Get.GetInternalStorageFileSystem(), normalMacGenerator, temporaryMacGenerator, hashGeneratorFactorySelector);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}
}
