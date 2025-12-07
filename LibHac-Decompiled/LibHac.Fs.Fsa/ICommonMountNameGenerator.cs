using System;

namespace LibHac.Fs.Fsa;

public interface ICommonMountNameGenerator : global::System.IDisposable
{
	Result GenerateCommonMountName(global::System.Span<byte> nameBuffer);
}
