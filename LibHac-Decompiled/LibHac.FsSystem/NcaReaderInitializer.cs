using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;

namespace LibHac.FsSystem;

public delegate Result NcaReaderInitializer(ref SharedRef<NcaReader> outReader, [In][RequiresLocation] ref SharedRef<IStorage> baseStorage, in NcaCompressionConfiguration compressionConfig, IHash256GeneratorFactorySelector hashGeneratorFactorySelector, ContentAttributes contentAttributes);
