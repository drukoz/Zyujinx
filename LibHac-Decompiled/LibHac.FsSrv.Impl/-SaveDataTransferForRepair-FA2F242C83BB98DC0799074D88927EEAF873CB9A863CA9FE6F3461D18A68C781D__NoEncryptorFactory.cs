using System;
using LibHac.Common;
using LibHac.Fs;

namespace LibHac.FsSrv.Impl;

internal class _003CSaveDataTransferForRepair_003EFA2F242C83BB98DC0799074D88927EEAF873CB9A863CA9FE6F3461D18A68C781D__NoEncryptorFactory : IChunkEncryptorFactory, global::System.IDisposable
{
	private class Encryptor : AesGcmSource.IEncryptor, global::System.IDisposable
	{
		public Encryptor()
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

	public _003CSaveDataTransferForRepair_003EFA2F242C83BB98DC0799074D88927EEAF873CB9A863CA9FE6F3461D18A68C781D__NoEncryptorFactory()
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
