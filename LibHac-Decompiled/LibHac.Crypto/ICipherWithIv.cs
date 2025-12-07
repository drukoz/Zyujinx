using LibHac.Common;

namespace LibHac.Crypto;

public interface ICipherWithIv : ICipher
{
	ref Buffer16 Iv { get; }
}
