using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace LibHac.Diag;

public delegate void LogObserver([In][RequiresLocation] ref LogMetaData metaData, [In][RequiresLocation] ref LogBody body, object arguments);
