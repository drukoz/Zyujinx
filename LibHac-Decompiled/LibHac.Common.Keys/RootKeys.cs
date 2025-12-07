using LibHac.Boot;
using LibHac.Common.FixedArrays;
using LibHac.Crypto;

namespace LibHac.Common.Keys;

public struct RootKeys
{
	public AesKey MarikoKek;

	public AesKey MarikoBek;

	public Array12<AesKey> MarikoAesClassKeys;

	public Array32<KeyBlob> KeyBlobs;

	public Array8<AesKey> TsecRootKeks;

	public Array8<AesKey> Package1MacKeks;

	public Array8<AesKey> Package1Keks;

	public Array8<AesKey> TsecRootKeys;

	public Array16<AesKey> GcTitleKeyKeks;
}
