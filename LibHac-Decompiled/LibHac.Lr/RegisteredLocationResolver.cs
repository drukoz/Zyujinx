using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Ncm;

namespace LibHac.Lr;

public class RegisteredLocationResolver : global::System.IDisposable
{
	private SharedRef<IRegisteredLocationResolver> _interface;

	public RegisteredLocationResolver([In][RequiresLocation] ref SharedRef<IRegisteredLocationResolver> baseInterface)
	{
		_interface = SharedRef<IRegisteredLocationResolver>.CreateCopy(ref baseInterface);
	}

	public void Dispose()
	{
		_interface.Destroy();
	}

	public Result ResolveProgramPath(out Path path, ProgramId id)
	{
		return _interface.Get.ResolveProgramPath(out path, id);
	}

	public Result RegisterProgramPath([In][RequiresLocation] ref Path path, ProgramId id, ProgramId ownerId)
	{
		return _interface.Get.RegisterProgramPath(ref path, id, ownerId);
	}

	public Result UnregisterProgramPath(ProgramId id)
	{
		return _interface.Get.UnregisterProgramPath(id);
	}

	public Result RedirectProgramPath([In][RequiresLocation] ref Path path, ProgramId id, ProgramId ownerId)
	{
		return _interface.Get.RedirectProgramPath(ref path, id, ownerId);
	}

	public Result ResolveHtmlDocumentPath(out Path path, ProgramId id)
	{
		return _interface.Get.ResolveHtmlDocumentPath(out path, id);
	}

	public Result RegisterHtmlDocumentPath([In][RequiresLocation] ref Path path, ProgramId id, ProgramId ownerId)
	{
		return _interface.Get.RegisterHtmlDocumentPath(ref path, id, ownerId);
	}

	public Result UnregisterHtmlDocumentPath(ProgramId id)
	{
		return _interface.Get.UnregisterHtmlDocumentPath(id);
	}

	public Result RedirectHtmlDocumentPath([In][RequiresLocation] ref Path path, ProgramId id)
	{
		return _interface.Get.RedirectHtmlDocumentPath(ref path, id);
	}

	public Result Refresh()
	{
		return _interface.Get.Refresh();
	}

	public Result RefreshExcluding(global::System.ReadOnlySpan<ProgramId> ids)
	{
		return _interface.Get.RefreshExcluding(ids);
	}
}
