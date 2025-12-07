using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Ncm;
using LibHac.Sf;

namespace LibHac.Lr;

public class LocationResolver : global::System.IDisposable
{
	private SharedRef<ILocationResolver> _interface;

	public LocationResolver([In][RequiresLocation] ref SharedRef<ILocationResolver> baseInterface)
	{
		_interface = SharedRef<ILocationResolver>.CreateCopy(ref baseInterface);
	}

	public void Dispose()
	{
		_interface.Destroy();
	}

	public Result ResolveProgramPath(out Path path, ProgramId id)
	{
		return _interface.Get.ResolveProgramPath(out path, id);
	}

	public Result RedirectProgramPath([In][RequiresLocation] ref Path path, ProgramId id)
	{
		return _interface.Get.RedirectProgramPath(ref path, id);
	}

	public Result ResolveApplicationControlPath(out Path path, ProgramId id)
	{
		return _interface.Get.ResolveApplicationControlPath(out path, id);
	}

	public Result ResolveApplicationHtmlDocumentPath(out Path path, ProgramId id)
	{
		return _interface.Get.ResolveApplicationHtmlDocumentPath(out path, id);
	}

	public Result ResolveDataPath(out Path path, DataId id)
	{
		return _interface.Get.ResolveDataPath(out path, id);
	}

	public Result RedirectApplicationControlPath([In][RequiresLocation] ref Path path, ProgramId id, ProgramId ownerId)
	{
		return _interface.Get.RedirectApplicationControlPath(ref path, id, ownerId);
	}

	public Result RedirectApplicationHtmlDocumentPath([In][RequiresLocation] ref Path path, ProgramId id, ProgramId ownerId)
	{
		return _interface.Get.RedirectApplicationHtmlDocumentPath(ref path, id, ownerId);
	}

	public Result ResolveApplicationLegalInformationPath(out Path path, ProgramId id)
	{
		return _interface.Get.ResolveApplicationLegalInformationPath(out path, id);
	}

	public Result RedirectApplicationLegalInformationPath([In][RequiresLocation] ref Path path, ProgramId id, ProgramId ownerId)
	{
		return _interface.Get.RedirectApplicationLegalInformationPath(ref path, id, ownerId);
	}

	public Result Refresh()
	{
		return _interface.Get.Refresh();
	}

	public Result RedirectApplicationProgramPath([In][RequiresLocation] ref Path path, ProgramId id, ProgramId ownerId)
	{
		return _interface.Get.RedirectApplicationProgramPath(ref path, id, ownerId);
	}

	public Result ClearApplicationRedirection(InArray<ProgramId> excludingIds)
	{
		return _interface.Get.ClearApplicationRedirection(excludingIds);
	}

	public Result EraseProgramRedirection(ProgramId id)
	{
		return _interface.Get.EraseProgramRedirection(id);
	}

	public Result EraseApplicationControlRedirection(ProgramId id)
	{
		return _interface.Get.EraseApplicationControlRedirection(id);
	}

	public Result EraseApplicationHtmlDocumentRedirection(ProgramId id)
	{
		return _interface.Get.EraseApplicationHtmlDocumentRedirection(id);
	}

	public Result EraseApplicationLegalInformationRedirection(ProgramId id)
	{
		return _interface.Get.EraseApplicationLegalInformationRedirection(id);
	}

	public Result ResolveProgramPathForDebug(out Path path, ProgramId id)
	{
		return _interface.Get.ResolveProgramPathForDebug(out path, id);
	}

	public Result RedirectProgramPathForDebug([In][RequiresLocation] ref Path path, ProgramId id)
	{
		return _interface.Get.RedirectProgramPathForDebug(ref path, id);
	}

	public Result RedirectApplicationProgramPathForDebug([In][RequiresLocation] ref Path path, ProgramId id, ProgramId ownerId)
	{
		return _interface.Get.RedirectApplicationProgramPathForDebug(ref path, id, ownerId);
	}

	public Result EraseProgramRedirectionForDebug(ProgramId id)
	{
		return _interface.Get.EraseProgramRedirectionForDebug(id);
	}
}
