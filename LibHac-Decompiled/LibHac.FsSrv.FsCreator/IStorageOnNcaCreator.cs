using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.FsSystem;

namespace LibHac.FsSrv.FsCreator;

public interface IStorageOnNcaCreator
{
	Result Create(ref SharedRef<IStorage> outStorage, ref SharedRef<IAsynchronousAccessSplitter> outStorageAccessSplitter, ref NcaFsHeaderReader outHeaderReader, [In][RequiresLocation] ref SharedRef<NcaReader> ncaReader, int fsIndex);

	Result CreateWithPatch(ref SharedRef<IStorage> outStorage, ref SharedRef<IAsynchronousAccessSplitter> outStorageAccessSplitter, ref NcaFsHeaderReader outHeaderReader, [In][RequiresLocation] ref SharedRef<NcaReader> originalNcaReader, [In][RequiresLocation] ref SharedRef<NcaReader> currentNcaReader, int fsIndex);

	Result CreateNcaReader(ref SharedRef<NcaReader> outReader, [In][RequiresLocation] ref SharedRef<IStorage> baseStorage, ContentAttributes contentAttributes);
}
