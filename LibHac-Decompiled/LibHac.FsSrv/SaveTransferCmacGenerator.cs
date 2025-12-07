using System;

namespace LibHac.FsSrv;

public delegate Result SaveTransferCmacGenerator(global::System.Span<byte> outMacBuffer, global::System.ReadOnlySpan<byte> data, SaveDataTransferCryptoConfiguration.Attributes attribute, SaveDataTransferCryptoConfiguration.KeyIndex index, int keyGeneration);
