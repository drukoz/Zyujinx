using System;
using LibHac.Common;
using LibHac.Fs;

namespace LibHac.FsSrv.Impl;

internal class _003CSaveDataTransferVersion2_003EF9D9D423B2493AF15E8A8DFB0484367109409F10C2165E148107E3FE58E5ECE67__KeySeedChunkDecryptorFactory : IChunkDecryptorFactory, global::System.IDisposable
{
	private class Decryptor : AesGcmSink.IDecryptor, global::System.IDisposable
	{
		private SaveDataTransferCryptoConfiguration _cryptoConfig;

		private KeySeedPackageV0.Content _keySeedPackage;

		private SharedRef<SaveDataTransferCryptoConfiguration.IDecryptor> _decryptor;

		private SaveDataTransferCryptoConfiguration.Attributes _attribute;

		private AesMac _mac;

		public Decryptor(SaveDataTransferCryptoConfiguration cryptoConfig, in KeySeedPackageV0.Content keySeedPackage, SaveDataTransferCryptoConfiguration.Attributes attribute, in AesMac mac)
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public void Dispose()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public Result Initialize(in AesGcmStreamHeader header)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public Result Update(global::System.Span<byte> destination, global::System.ReadOnlySpan<byte> source)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public Result Verify()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		Result AesGcmSink.IDecryptor.Initialize(in AesGcmStreamHeader header)
		{
			return Initialize(in header);
		}
	}

	private SaveDataTransferCryptoConfiguration _cryptoConfig;

	private KeySeedPackageV0.Content _keySeedPackage;

	private SaveDataTransferCryptoConfiguration.Attributes _attribute;

	public _003CSaveDataTransferVersion2_003EF9D9D423B2493AF15E8A8DFB0484367109409F10C2165E148107E3FE58E5ECE67__KeySeedChunkDecryptorFactory(SaveDataTransferCryptoConfiguration cryptoConfig, in KeySeedPackageV0.Content keySeedPackage, SaveDataTransferCryptoConfiguration.Attributes attribute)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public void Dispose()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result Create(ref SharedRef<AesGcmSink.IDecryptor> outDecryptor, in AesMac mac)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	Result IChunkDecryptorFactory.Create(ref SharedRef<AesGcmSink.IDecryptor> outDecryptor, in AesMac mac)
	{
		return Create(ref outDecryptor, in mac);
	}
}
