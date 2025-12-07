using System;
using LibHac.Common;
using LibHac.Crypto;
using LibHac.Fs;

namespace LibHac.FsSrv.Impl;

internal class _003CSaveDataTransferManagerForSaveDataRepair_003EF5D23D1B351F9E63C13236D98CD23B0530578674203C60D666089F9CB7EFD0C04__ExternalKeyChunkEncryptorFactory : IChunkEncryptorFactory, global::System.IDisposable
{
	private class Encryptor : AesGcmSource.IEncryptor, global::System.IDisposable
	{
		private Aes128GcmEncryptor _encryptor;

		private LibHac.Fs.AesKey _key;

		public Encryptor(in LibHac.Fs.AesKey key)
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public void Dispose()
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			throw new NotImplementedException();
		}

		public Result Initialize(ref AesGcmStreamHeader header, in LibHac.Fs.AesIv iv)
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

		Result AesGcmSource.IEncryptor.Initialize(ref AesGcmStreamHeader header, in LibHac.Fs.AesIv iv)
		{
			return Initialize(ref header, in iv);
		}
	}

	private LibHac.Fs.AesKey _key;

	public _003CSaveDataTransferManagerForSaveDataRepair_003EF5D23D1B351F9E63C13236D98CD23B0530578674203C60D666089F9CB7EFD0C04__ExternalKeyChunkEncryptorFactory(in LibHac.Fs.AesKey key)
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
