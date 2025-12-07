using System;
using System.Buffers.Binary;
using LibHac.Common;
using LibHac.Crypto;
using LibHac.Fs;

namespace LibHac.Tools.FsSystem.NcaUtils;

public static class NcaExtensions
{
	public static IStorage OpenStorage(this Nca nca, int index, IntegrityCheckLevel integrityCheckLevel, bool openRaw)
	{
		if (openRaw)
		{
			return nca.OpenRawStorage(index);
		}
		return nca.OpenStorage(index, integrityCheckLevel);
	}

	public static IStorage OpenStorage(this Nca nca, NcaSectionType type, IntegrityCheckLevel integrityCheckLevel, bool openRaw)
	{
		if (openRaw)
		{
			return nca.OpenRawStorage(type);
		}
		return nca.OpenStorage(type, integrityCheckLevel);
	}

	public static void ExportSection(this Nca nca, int index, string filename, bool raw = false, IntegrityCheckLevel integrityCheckLevel = IntegrityCheckLevel.None, IProgressReport logger = null)
	{
		nca.OpenStorage(index, integrityCheckLevel, raw).WriteAllBytes(filename, logger);
	}

	public static void ExportSection(this Nca nca, NcaSectionType type, string filename, bool raw = false, IntegrityCheckLevel integrityCheckLevel = IntegrityCheckLevel.None, IProgressReport logger = null)
	{
		nca.OpenStorage(type, integrityCheckLevel, raw).WriteAllBytes(filename, logger);
	}

	public static void ExtractSection(this Nca nca, int index, string outputDir, IntegrityCheckLevel integrityCheckLevel = IntegrityCheckLevel.None, IProgressReport logger = null)
	{
		nca.OpenFileSystem(index, integrityCheckLevel).Extract(outputDir, logger);
	}

	public static void ExtractSection(this Nca nca, NcaSectionType type, string outputDir, IntegrityCheckLevel integrityCheckLevel = IntegrityCheckLevel.None, IProgressReport logger = null)
	{
		nca.OpenFileSystem(type, integrityCheckLevel).Extract(outputDir, logger);
	}

	public static Validity ValidateSectionMasterHash(this Nca nca, int index)
	{
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		if (!nca.SectionExists(index))
		{
			throw new ArgumentException(string.Format(Messages.NcaSectionMissing, (object)index), "index");
		}
		if (!nca.CanOpenSection(index))
		{
			return Validity.MissingKey;
		}
		NcaFsHeader fsHeader = nca.GetFsHeader(index);
		if (fsHeader.IsPatchSection())
		{
			if (fsHeader.EncryptionType != NcaEncryptionType.AesCtrEx)
			{
				return Validity.Unchecked;
			}
			if (ValidateCtrExDecryption(nca, index) != Validity.Invalid)
			{
				return Validity.Unchecked;
			}
			return Validity.Invalid;
		}
		byte[] a;
		long num;
		long num2;
		switch (fsHeader.HashType)
		{
		case NcaHashType.Ivfc:
		{
			NcaFsIntegrityInfoIvfc integrityInfoIvfc = fsHeader.GetIntegrityInfoIvfc();
			a = integrityInfoIvfc.MasterHash.ToArray();
			num = integrityInfoIvfc.GetLevelOffset(0);
			num2 = 1L << integrityInfoIvfc.GetLevelBlockSize(0);
			break;
		}
		case NcaHashType.Sha256:
		{
			NcaFsIntegrityInfoSha256 integrityInfoSha = fsHeader.GetIntegrityInfoSha256();
			a = integrityInfoSha.MasterHash.ToArray();
			num = integrityInfoSha.GetLevelOffset(0);
			num2 = integrityInfoSha.GetLevelSize(0);
			break;
		}
		default:
			return Validity.Unchecked;
		}
		IStorage storage = nca.OpenRawStorage(index);
		if (nca.Header.IsNca0() && fsHeader.HashType == NcaHashType.Ivfc)
		{
			num += 512;
		}
		byte[] array = new byte[num2];
		storage.Read(num, global::System.Span<byte>.op_Implicit(array)).ThrowIfFailure();
		byte[] array2 = new byte[32];
		Sha256.GenerateSha256Hash(global::System.ReadOnlySpan<byte>.op_Implicit(array), global::System.Span<byte>.op_Implicit(array2));
		if (Utilities.ArraysEqual(a, array2))
		{
			return Validity.Valid;
		}
		return Validity.Invalid;
	}

	private static Validity ValidateCtrExDecryption(Nca nca, int index)
	{
		NcaFsPatchInfo patchInfo = nca.GetFsHeader(index).GetPatchInfo();
		IStorage storage = nca.OpenRawStorage(index);
		global::System.Span<byte> span = stackalloc byte[8];
		storage.Read(patchInfo.EncryptionTreeOffset + 8, span).ThrowIfFailure();
		long num = BinaryPrimitives.ReadInt64LittleEndian(global::System.Span<byte>.op_Implicit(span));
		if (patchInfo.EncryptionTreeOffset != num)
		{
			return Validity.Invalid;
		}
		return Validity.Valid;
	}

	public static Validity VerifyNca(this Nca nca, IProgressReport logger = null, bool quiet = false)
	{
		for (int i = 0; i < 3; i++)
		{
			if (nca.CanOpenSection(i) && nca.VerifySection(i, logger, quiet) == Validity.Invalid)
			{
				return Validity.Invalid;
			}
		}
		return Validity.Valid;
	}

	public static Validity VerifySection(this Nca nca, int index, IProgressReport logger = null, bool quiet = false)
	{
		NcaHashType hashType = nca.GetFsHeader(index).HashType;
		if (hashType != NcaHashType.Sha256 && hashType != NcaHashType.Ivfc)
		{
			return Validity.Unchecked;
		}
		if (!(nca.OpenStorage(index, IntegrityCheckLevel.IgnoreOnInvalid, leaveCompressed: true) is HierarchicalIntegrityVerificationStorage hierarchicalIntegrityVerificationStorage))
		{
			return Validity.Unchecked;
		}
		if (!quiet)
		{
			logger?.LogMessage($"Verifying section {index}...");
		}
		return hierarchicalIntegrityVerificationStorage.Validate(returnOnError: true, logger);
	}

	public static Validity VerifyNca(this Nca nca, Nca patchNca, IProgressReport logger = null, bool quiet = false)
	{
		for (int i = 0; i < 3; i++)
		{
			if (patchNca.CanOpenSection(i) && nca.VerifySection(patchNca, i, logger, quiet) == Validity.Invalid)
			{
				return Validity.Invalid;
			}
		}
		return Validity.Valid;
	}

	public static Validity VerifySection(this Nca nca, Nca patchNca, int index, IProgressReport logger = null, bool quiet = false)
	{
		NcaHashType hashType = nca.GetFsHeader(index).HashType;
		if (hashType != NcaHashType.Sha256 && hashType != NcaHashType.Ivfc)
		{
			return Validity.Unchecked;
		}
		if (!(nca.OpenStorageWithPatch(patchNca, index, IntegrityCheckLevel.IgnoreOnInvalid, leaveCompressed: true) is HierarchicalIntegrityVerificationStorage hierarchicalIntegrityVerificationStorage))
		{
			return Validity.Unchecked;
		}
		if (!quiet)
		{
			logger?.LogMessage($"Verifying section {index}...");
		}
		return hierarchicalIntegrityVerificationStorage.Validate(returnOnError: true, logger);
	}
}
