using System.Runtime.InteropServices;

namespace LibHac.Os;

/// <summary>
/// Specifies that a constructed <see cref="T:LibHac.Os.UniqueLock`1" /> should not be automatically locked upon construction.<br />
/// Used only to differentiate between <see cref="T:LibHac.Os.UniqueLock`1" /> constructor signatures.
/// </summary>
[StructLayout(0, Size = 1)]
public struct DeferLock
{
}
