using System;
using LibHac.Common;
using LibHac.Common.FixedArrays;
using LibHac.Crypto;

namespace LibHac.Boot;

public struct Package2Header
{
	internal const int Package2SizeMax = 8372224;

	internal const int PayloadAlignment = 4;

	internal const int PayloadCount = 3;

	internal const int SignatureSize = 256;

	public Array256<byte> Signature;

	public Package2Meta Meta;

	private static global::System.ReadOnlySpan<byte> RsaPublicKeyExponent => (global::System.ReadOnlySpan<byte>)new byte[4] { 0, 1, 0, 1 };

	public readonly Result VerifySignature(global::System.ReadOnlySpan<byte> modulus, global::System.ReadOnlySpan<byte> data)
	{
		if (!Rsa.VerifyRsa2048PssSha256(_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array256<byte>, byte>(in Signature, 256), modulus, RsaPublicKeyExponent, data))
		{
			return ResultLibHac.InvalidPackage2HeaderSignature.Log();
		}
		return Result.Success;
	}
}
