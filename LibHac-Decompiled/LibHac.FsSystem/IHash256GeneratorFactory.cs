using System;
using LibHac.Common;

namespace LibHac.FsSystem;

/// <summary>
/// Creates <see cref="T:LibHac.FsSystem.IHash256Generator" /> objects and can generate a hash for a single, in-memory block of data.
/// </summary>
/// <remarks>Based on nnSdk 14.3.0 (FS 14.1.0)</remarks>
public abstract class IHash256GeneratorFactory : global::System.IDisposable
{
	public virtual void Dispose()
	{
	}

	public Result Create(ref UniqueRef<IHash256Generator> outGenerator)
	{
		return DoCreate(ref outGenerator);
	}

	public Result GenerateHash(global::System.Span<byte> hashBuffer, global::System.ReadOnlySpan<byte> data)
	{
		return DoGenerateHash(hashBuffer, data).Ret();
	}

	protected abstract Result DoCreate(ref UniqueRef<IHash256Generator> outGenerator);

	protected abstract Result DoGenerateHash(global::System.Span<byte> hashBuffer, global::System.ReadOnlySpan<byte> data);
}
