using System;

namespace LibHac.FsSystem;

/// <summary>
/// Creates <see cref="T:LibHac.FsSystem.IHash256GeneratorFactory" /> objects.
/// </summary>
/// <remarks>Based on nnSdk 14.3.0 (FS 14.1.0)</remarks>
public abstract class IHash256GeneratorFactorySelector : global::System.IDisposable
{
	public virtual void Dispose()
	{
	}

	public IHash256GeneratorFactory GetFactory(HashAlgorithmType type)
	{
		return DoGetFactory(type);
	}

	protected abstract IHash256GeneratorFactory DoGetFactory(HashAlgorithmType type);
}
