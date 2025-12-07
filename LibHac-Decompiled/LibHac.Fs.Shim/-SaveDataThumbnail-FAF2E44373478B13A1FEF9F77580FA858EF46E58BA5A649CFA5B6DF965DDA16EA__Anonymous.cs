using System;
using LibHac.Common;
using LibHac.Fs.Fsa;

namespace LibHac.Fs.Shim;

internal static class _003CSaveDataThumbnail_003EFAF2E44373478B13A1FEF9F77580FA858EF46E58BA5A649CFA5B6DF965DDA16EA__Anonymous
{
	public static Result ReadMeta(global::System.Span<byte> outBuffer, IFile file)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static Result ReadAndCheckHash(global::System.Span<byte> outDataBuffer, IFile file, global::System.ReadOnlySpan<byte> expectedHash, ulong offset, ulong size)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static Result WriteAndCalcHash(global::System.Span<byte> outHashBuffer, IFile file, global::System.ReadOnlySpan<byte> data, ulong offset, ulong size)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static Result OpenSaveDataThumbnailFileImpl(ref UniqueRef<IFile> outFile, SaveDataType saveType, ulong programId, UserId userId)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static Result OpenSaveDataThumbnailFileImpl(ref UniqueRef<IFile> outFile, ulong programId, UserId userId)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}
}
