using System;
using LibHac.Common;

namespace LibHac.FsSrv;

public delegate Result SaveTransferOpenDecryptor(ref SharedRef<SaveDataTransferCryptoConfiguration.IDecryptor> outDecryptor, SaveDataTransferCryptoConfiguration.Attributes attribute, SaveDataTransferCryptoConfiguration.KeyIndex keyIndex, global::System.ReadOnlySpan<byte> keySource, int keyGeneration, global::System.ReadOnlySpan<byte> iv, global::System.ReadOnlySpan<byte> mac);
