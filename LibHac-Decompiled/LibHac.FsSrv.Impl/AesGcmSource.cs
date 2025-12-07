using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;

namespace LibHac.FsSrv.Impl;

public class AesGcmSource : ISource, global::System.IDisposable
{
	public interface IEncryptor : global::System.IDisposable
	{
		Result Initialize(ref AesGcmStreamHeader header, in AesIv iv);

		Result Update(global::System.Span<byte> destination, global::System.ReadOnlySpan<byte> source);

		Result GetMac(out AesMac outMac);
	}

	private long _restHeaderSize;

	private AesGcmStreamHeader _header;

	private SharedRef<ISource> _baseSource;

	private IEncryptor _encryptor;

	private AesIv _aesIv;

	private bool _isDataFinished;

	private long _restMacSize;

	private AesMac _aesMac;

	public AesGcmSource([In][RequiresLocation] ref SharedRef<ISource> source, [In][RequiresLocation] ref SharedRef<IEncryptor> encryptor, in AesIv iv)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public void Dispose()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result Initialize()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result Pull(out ulong outBytesRead, global::System.Span<byte> destination)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result GetRestRawDataSize(out long outSize)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public bool IsEnd()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result GetMac(out AesMac outMac)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}
}
