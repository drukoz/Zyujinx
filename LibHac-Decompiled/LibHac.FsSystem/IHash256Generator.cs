using System;

namespace LibHac.FsSystem;

/// <summary>
/// Generates a hash for a stream of data. The data can be given to the <see cref="T:LibHac.FsSystem.IHash256Generator" />
/// as multiple, smaller sequential blocks of data.
/// </summary>
/// <remarks>Based on nnSdk 14.3.0 (FS 14.1.0)</remarks>
public abstract class IHash256Generator : global::System.IDisposable
{
	public static readonly long HashSize = 32L;

	public virtual void Dispose()
	{
	}

	public void Initialize()
	{
		DoInitialize();
	}

	public void Update(global::System.ReadOnlySpan<byte> data)
	{
		DoUpdate(data);
	}

	public void GetHash(global::System.Span<byte> hashBuffer)
	{
		DoGetHash(hashBuffer);
	}

	protected abstract void DoInitialize();

	protected abstract void DoUpdate(global::System.ReadOnlySpan<byte> data);

	protected abstract void DoGetHash(global::System.Span<byte> hashBuffer);
}
