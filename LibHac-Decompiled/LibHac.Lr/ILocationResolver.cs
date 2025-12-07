using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Ncm;
using LibHac.Sf;

namespace LibHac.Lr;

public interface ILocationResolver : global::System.IDisposable
{
	Result ResolveProgramPath(out Path path, ProgramId id);

	Result RedirectProgramPath([In][RequiresLocation] ref Path path, ProgramId id);

	Result ResolveApplicationControlPath(out Path path, ProgramId id);

	Result ResolveApplicationHtmlDocumentPath(out Path path, ProgramId id);

	Result ResolveDataPath(out Path path, DataId id);

	Result RedirectApplicationControlPath([In][RequiresLocation] ref Path path, ProgramId id, ProgramId ownerId);

	Result RedirectApplicationHtmlDocumentPath([In][RequiresLocation] ref Path path, ProgramId id, ProgramId ownerId);

	Result ResolveApplicationLegalInformationPath(out Path path, ProgramId id);

	Result RedirectApplicationLegalInformationPath([In][RequiresLocation] ref Path path, ProgramId id, ProgramId ownerId);

	Result Refresh();

	Result RedirectApplicationProgramPath([In][RequiresLocation] ref Path path, ProgramId id, ProgramId ownerId);

	Result ClearApplicationRedirection(InArray<ProgramId> excludingIds);

	Result EraseProgramRedirection(ProgramId id);

	Result EraseApplicationControlRedirection(ProgramId id);

	Result EraseApplicationHtmlDocumentRedirection(ProgramId id);

	Result EraseApplicationLegalInformationRedirection(ProgramId id);

	Result ResolveProgramPathForDebug(out Path path, ProgramId id);

	Result RedirectProgramPathForDebug([In][RequiresLocation] ref Path path, ProgramId id);

	Result RedirectApplicationProgramPathForDebug([In][RequiresLocation] ref Path path, ProgramId id, ProgramId ownerId);

	Result EraseProgramRedirectionForDebug(ProgramId id);
}
