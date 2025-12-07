using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Ncm;
using LibHac.Sf;

namespace LibHac.FsSrv.Sf;

public interface IFileSystemProxyForLoader : global::System.IDisposable
{
	Result OpenCodeFileSystem(ref SharedRef<IFileSystem> outFileSystem, OutBuffer outVerificationData, [In][RequiresLocation] ref FspPath path, ContentAttributes attributes, ProgramId programId);

	Result IsArchivedProgram(out bool isArchived, ulong processId);

	Result SetCurrentProcess(ulong processId);
}
