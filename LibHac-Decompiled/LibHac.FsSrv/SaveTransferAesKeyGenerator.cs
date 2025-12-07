using System;

namespace LibHac.FsSrv;

public delegate Result SaveTransferAesKeyGenerator(global::System.Span<byte> outKeyBuffer, SaveDataTransferCryptoConfiguration.KeyIndex index, global::System.ReadOnlySpan<byte> keySource, int keyGeneration);
