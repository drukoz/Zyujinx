using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Ncm;
using LibHac.Sf;

namespace LibHac.Lr;

public class AddOnContentLocationResolver : global::System.IDisposable
{
	private SharedRef<IAddOnContentLocationResolver> _interface;

	public AddOnContentLocationResolver([In][RequiresLocation] ref SharedRef<IAddOnContentLocationResolver> baseInterface)
	{
		_interface = SharedRef<IAddOnContentLocationResolver>.CreateCopy(ref baseInterface);
	}

	public void Dispose()
	{
		_interface.Destroy();
	}

	public Result ResolveAddOnContentPath(out Path path, DataId id)
	{
		return _interface.Get.ResolveAddOnContentPath(out path, id);
	}

	public Result RegisterAddOnContentStorage(DataId id, LibHac.Ncm.ApplicationId applicationId, StorageId storageId)
	{
		return _interface.Get.RegisterAddOnContentStorage(id, applicationId, storageId);
	}

	public Result UnregisterAllAddOnContentPath()
	{
		return _interface.Get.UnregisterAllAddOnContentPath();
	}

	public Result RefreshApplicationAddOnContent(InArray<LibHac.Ncm.ApplicationId> ids)
	{
		return _interface.Get.RefreshApplicationAddOnContent(ids);
	}

	public Result UnregisterApplicationAddOnContent(LibHac.Ncm.ApplicationId id)
	{
		return _interface.Get.UnregisterApplicationAddOnContent(id);
	}

	public Result GetRegisteredAddOnContentPaths(out Path outPath, out Path outPatchPath, DataId id)
	{
		return _interface.Get.GetRegisteredAddOnContentPaths(out outPath, out outPatchPath, id);
	}

	public Result RegisterAddOnContentPath(DataId id, ApplicationId applicationId, in Path path)
	{
		return _interface.Get.RegisterAddOnContentPath(id, applicationId, in path);
	}

	public Result RegisterAddOnContentPaths(DataId id, ApplicationId applicationId, in Path path, in Path patchPath)
	{
		return _interface.Get.RegisterAddOnContentPaths(id, applicationId, in path, in patchPath);
	}
}
