using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Ncm;

namespace LibHac.Lr;

public interface IRegisteredLocationResolver : global::System.IDisposable
{
	Result ResolveProgramPath(out Path path, ProgramId id);

	Result RegisterProgramPath([In][RequiresLocation] ref Path path, ProgramId id, ProgramId ownerId);

	Result UnregisterProgramPath(ProgramId id);

	Result RedirectProgramPath([In][RequiresLocation] ref Path path, ProgramId id, ProgramId ownerId);

	Result ResolveHtmlDocumentPath(out Path path, ProgramId id);

	Result RegisterHtmlDocumentPath([In][RequiresLocation] ref Path path, ProgramId id, ProgramId ownerId);

	Result UnregisterHtmlDocumentPath(ProgramId id);

	Result RedirectHtmlDocumentPath([In][RequiresLocation] ref Path path, ProgramId id);

	Result Refresh();

	Result RefreshExcluding(global::System.ReadOnlySpan<ProgramId> ids);
}
