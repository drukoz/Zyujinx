using System;
using LibHac.Common;
using LibHac.Crypto;
using LibHac.Fs;

namespace LibHac.FsSrv.Impl;

internal class _003CSaveDataTransferManagerForSaveDataRepair_003EF5D23D1B351F9E63C13236D98CD23B0530578674203C60D666089F9CB7EFD0C04__ExternalKeyChunkDecryptorFactory : IChunkDecryptorFactory, global::System.IDisposable
{
	private class Decryptor : AesGcmSink.IDecryptor, global::System.IDisposable
	{
		private LibHac.Fs.AesKey _key;

		private Aes128GcmDecryptor _decryptor;

		public Decryptor(in LibHac.Fs.AesKey key)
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

	private LibHac.Fs.AesKey _key;

	public _003CSaveDataTransferManagerForSaveDataRepair_003EF5D23D1B351F9E63C13236D98CD23B0530578674203C60D666089F9CB7EFD0C04__ExternalKeyChunkDecryptorFactory(in LibHac.Fs.AesKey key)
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
