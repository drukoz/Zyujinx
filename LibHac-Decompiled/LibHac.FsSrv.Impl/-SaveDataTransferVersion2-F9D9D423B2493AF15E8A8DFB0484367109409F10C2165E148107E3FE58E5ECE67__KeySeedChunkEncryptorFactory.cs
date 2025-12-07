using System;
using LibHac.Common;
using LibHac.Fs;

namespace LibHac.FsSrv.Impl;

internal class _003CSaveDataTransferVersion2_003EF9D9D423B2493AF15E8A8DFB0484367109409F10C2165E148107E3FE58E5ECE67__KeySeedChunkEncryptorFactory : IChunkEncryptorFactory, global::System.IDisposable
{
	private class Encryptor : AesGcmSource.IEncryptor, global::System.IDisposable
	{
		private SaveDataTransferCryptoConfiguration _cryptoConfig;

		private KeySeedPackageV0.Content _keySeedPackage;

		private SaveDataTransferCryptoConfiguration.Attributes _attribute;

		private SharedRef<SaveDataTransferCryptoConfiguration.IEncryptor> _encryptor;

		public Encryptor(SaveDataTransferCryptoConfiguration cryptoConfig, in KeySeedPackageV0.Content keySeedPackage, SaveDataTransferCryptoConfiguration.Attributes attribute)
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public void Dispose()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public Result Initialize(ref AesGcmStreamHeader header, in AesIv iv)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public Result Update(global::System.Span<byte> destination, global::System.ReadOnlySpan<byte> source)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public Result GetMac(out AesMac outMac)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		Result AesGcmSource.IEncryptor.Initialize(ref AesGcmStreamHeader header, in AesIv iv)
		{
			return Initialize(ref header, in iv);
		}
	}

	private SaveDataTransferCryptoConfiguration _cryptoConfig;

	private KeySeedPackageV0.Content _keySeedPackage;

	private SaveDataTransferCryptoConfiguration.Attributes _attribute;

	public _003CSaveDataTransferVersion2_003EF9D9D423B2493AF15E8A8DFB0484367109409F10C2165E148107E3FE58E5ECE67__KeySeedChunkEncryptorFactory(SaveDataTransferCryptoConfiguration cryptoConfig, in KeySeedPackageV0.Content keySeedPackage, SaveDataTransferCryptoConfiguration.Attributes attribute)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public void Dispose()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result Create(ref SharedRef<AesGcmSource.IEncryptor> outEncryptor)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}
}
