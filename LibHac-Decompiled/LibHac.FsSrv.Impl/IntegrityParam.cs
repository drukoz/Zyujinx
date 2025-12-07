using LibHac.Fs;
using LibHac.FsSystem;

namespace LibHac.FsSrv.Impl;

public struct IntegrityParam
{
	public HashAlgorithmType HashAlgorithmType;

	public bool IsIntegritySeedEnabled;

	public HashSalt IntegritySeed;
}
