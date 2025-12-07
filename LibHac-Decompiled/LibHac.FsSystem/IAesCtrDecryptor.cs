using System;
using LibHac.Fs;
using LibHac.Spl;

namespace LibHac.FsSystem;

public interface IAesCtrDecryptor : global::System.IDisposable
{
	Result Decrypt(global::System.Span<byte> destination, global::System.ReadOnlySpan<byte> iv, global::System.ReadOnlySpan<byte> source);

	void PrioritizeSw();

	void SetExternalKeySource(in AccessKey keySource);

	AesCtrKeyTypeFlag GetKeyTypeFlag();
}
