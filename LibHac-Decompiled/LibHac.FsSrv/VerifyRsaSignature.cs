using System;

namespace LibHac.FsSrv;

public delegate bool VerifyRsaSignature(global::System.ReadOnlySpan<byte> signature, global::System.ReadOnlySpan<byte> modulus, global::System.ReadOnlySpan<byte> exponent, global::System.ReadOnlySpan<byte> data);
