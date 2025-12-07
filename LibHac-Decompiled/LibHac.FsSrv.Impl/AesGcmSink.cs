using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.FsSystem;

namespace LibHac.FsSrv.Impl;

public class AesGcmSink : ISink, global::System.IDisposable
{
	public interface IDecryptor : global::System.IDisposable
	{
		Result Initialize(in AesGcmStreamHeader header);

		Result Update(global::System.Span<byte> destination, global::System.ReadOnlySpan<byte> source);

		Result Verify();
	}

	private long _restHeaderSize;

	private AesGcmStreamHeader _header;

	private SharedRef<ISink> _baseSink;

	private SharedRef<IDecryptor> _decryptor;

	private long _restSize;

	private AesMac _mac;

	private PooledBuffer _pooledBuffer;

	public AesGcmSink([In][RequiresLocation] ref SharedRef<ISink> sink, long size, [In][RequiresLocation] ref SharedRef<IDecryptor> decryptor, bool useLargeBuffer)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public void Dispose()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result Push(global::System.ReadOnlySpan<byte> data)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result FinalizeObject()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public Result GetMac(out AesMac outMac)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public bool IsEnd()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}
}
