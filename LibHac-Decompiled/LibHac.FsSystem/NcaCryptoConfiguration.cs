using System.Runtime.InteropServices;

namespace LibHac.FsSystem;

/// <summary>
/// Contains the configuration used for decrypting NCAs.
/// </summary>
/// <remarks>Based on nnSdk 14.3.0 (FS 14.1.0)</remarks>
[StructLayout(0, Size = 1)]
public struct NcaCryptoConfiguration
{
	public const int Rsa2048KeyModulusSize = 256;

	public const int Rsa2048KeyPublicExponentSize = 3;

	public const int Rsa2048KeyPrivateExponentSize = 256;

	public const int Aes128KeySize = 16;

	public const int Header1SignatureKeyGenerationMax = 1;

	public const int KeyAreaEncryptionKeyIndexCount = 3;

	public const int HeaderEncryptionKeyCount = 2;

	public const byte KeyAreaEncryptionKeyIndexZeroKey = 255;

	public const int KeyGenerationMax = 32;

	public const int KeyAreaEncryptionKeyCount = 96;
}
