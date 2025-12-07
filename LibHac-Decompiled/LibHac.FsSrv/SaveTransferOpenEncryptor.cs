using System;
using LibHac.Common;

namespace LibHac.FsSrv;

public delegate Result SaveTransferOpenEncryptor(ref SharedRef<SaveDataTransferCryptoConfiguration.IEncryptor> outEncryptor, SaveDataTransferCryptoConfiguration.Attributes attribute, SaveDataTransferCryptoConfiguration.KeyIndex keyIndex, global::System.ReadOnlySpan<byte> keySource, int keyGeneration, global::System.ReadOnlySpan<byte> iv);
