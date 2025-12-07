using System.Runtime.CompilerServices;
using LibHac.Common;
using LibHac.Fs;
using LibHac.Fs.Fsa;
using LibHac.Tools.FsSystem;
using LibHac.Tools.FsSystem.NcaUtils;

namespace LibHac.Tools.Fs;

public class SwitchFsNca
{
	[field: CompilerGenerated]
	public Nca Nca
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public Nca BaseNca
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public string NcaId
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public string Filename
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	public SwitchFsNca(Nca nca)
	{
		Nca = nca;
	}

	public IStorage OpenStorage(int index, IntegrityCheckLevel integrityCheckLevel)
	{
		if (BaseNca != null)
		{
			return BaseNca.OpenStorageWithPatch(Nca, index, integrityCheckLevel);
		}
		return Nca.OpenStorage(index, integrityCheckLevel);
	}

	public IFileSystem OpenFileSystem(int index, IntegrityCheckLevel integrityCheckLevel)
	{
		if (BaseNca != null)
		{
			return BaseNca.OpenFileSystemWithPatch(Nca, index, integrityCheckLevel);
		}
		return Nca.OpenFileSystem(index, integrityCheckLevel);
	}

	public IStorage OpenStorage(NcaSectionType type, IntegrityCheckLevel integrityCheckLevel)
	{
		return OpenStorage(Nca.GetSectionIndexFromType(type, Nca.Header.ContentType), integrityCheckLevel);
	}

	public IFileSystem OpenFileSystem(NcaSectionType type, IntegrityCheckLevel integrityCheckLevel)
	{
		return OpenFileSystem(Nca.GetSectionIndexFromType(type, Nca.Header.ContentType), integrityCheckLevel);
	}

	public Validity VerifyNca(IProgressReport logger = null, bool quiet = false)
	{
		if (BaseNca != null)
		{
			return BaseNca.VerifyNca(Nca, logger, quiet);
		}
		return Nca.VerifyNca(logger, quiet);
	}
}
