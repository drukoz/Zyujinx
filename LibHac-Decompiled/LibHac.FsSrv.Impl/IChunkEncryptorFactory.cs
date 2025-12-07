using System;
using LibHac.Common;

namespace LibHac.FsSrv.Impl;

public interface IChunkEncryptorFactory : global::System.IDisposable
{
	Result Create(ref SharedRef<AesGcmSource.IEncryptor> outEncryptor);
}
