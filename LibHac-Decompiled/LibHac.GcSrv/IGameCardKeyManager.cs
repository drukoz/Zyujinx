using System;

namespace LibHac.GcSrv;

/// <summary>
/// Sets the certificate and key used for communicating with the game card ASIC.
/// </summary>
/// <remarks>Based on nnSdk 16.2.0 (FS 16.0.0)</remarks>
public interface IGameCardKeyManager : global::System.IDisposable
{
	void PresetInternalKeys(global::System.ReadOnlySpan<byte> gameCardKey, global::System.ReadOnlySpan<byte> gameCardCertificate);
}
