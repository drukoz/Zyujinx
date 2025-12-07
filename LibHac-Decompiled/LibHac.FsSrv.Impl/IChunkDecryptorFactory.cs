using System;
using LibHac.Common;
using LibHac.Fs;

namespace LibHac.FsSrv.Impl;

public interface IChunkDecryptorFactory : global::System.IDisposable
{
	Result Create(ref SharedRef<AesGcmSink.IDecryptor> outDecryptor, in AesMac mac);
}
