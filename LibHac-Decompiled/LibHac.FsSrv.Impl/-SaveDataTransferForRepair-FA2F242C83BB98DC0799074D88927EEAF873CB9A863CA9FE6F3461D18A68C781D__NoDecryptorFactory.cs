using System;
using LibHac.Common;
using LibHac.Fs;

namespace LibHac.FsSrv.Impl;

internal class _003CSaveDataTransferForRepair_003EFA2F242C83BB98DC0799074D88927EEAF873CB9A863CA9FE6F3461D18A68C781D__NoDecryptorFactory : IChunkDecryptorFactory, global::System.IDisposable
{
	private class Decryptor : AesGcmSink.IDecryptor, global::System.IDisposable
	{
		public Decryptor()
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

	public _003CSaveDataTransferForRepair_003EFA2F242C83BB98DC0799074D88927EEAF873CB9A863CA9FE6F3461D18A68C781D__NoDecryptorFactory()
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
