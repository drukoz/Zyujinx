using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace LibHac.Diag;

public delegate AssertionFailureOperation AssertionFailureHandler([In][RequiresLocation] ref AssertionInfo assertionInfo);
