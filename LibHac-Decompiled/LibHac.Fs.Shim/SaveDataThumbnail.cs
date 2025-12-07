using System;
using LibHac.Common;
using LibHac.Fs.Fsa;

namespace LibHac.Fs.Shim;

public static class SaveDataThumbnail
{
	public static Result ReadSaveDataThumbnailFile(this FileSystemClientImpl fs, ulong applicationId, UserId userId, global::System.Span<byte> headerBuffer, global::System.Span<byte> imageDataBuffer)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static Result ReadSaveDataThumbnailFile(this FileSystemClient fs, ulong applicationId, UserId userId, global::System.Span<byte> headerBuffer, global::System.Span<byte> imageDataBuffer)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static Result ReadSaveDataThumbnailFileHeader(this FileSystemClientImpl fs, ulong applicationId, UserId userId, global::System.Span<byte> headerBuffer)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static Result OpenSaveDataThumbnailFile(this FileSystemClient fs, ref UniqueRef<IFile> outFile, ulong applicationId, UserId userId)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static Result OpenSaveDataThumbnailFile(this FileSystemClient fs, ref UniqueRef<IFile> outFile, SaveDataType saveType, ulong applicationId, UserId userId)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static Result ReadSaveDataThumbnailFileHeader(this FileSystemClient fs, ulong applicationId, UserId userId, global::System.Span<byte> headerBuffer)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static Result WriteSaveDataThumbnailFile(this FileSystemClientImpl fs, ulong applicationId, UserId userId, global::System.ReadOnlySpan<byte> headerBuffer, global::System.ReadOnlySpan<byte> imageDataBuffer)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static Result WriteSaveDataThumbnailFile(this FileSystemClient fs, ulong applicationId, UserId userId, global::System.ReadOnlySpan<byte> headerBuffer, global::System.ReadOnlySpan<byte> imageDataBuffer)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static Result WriteSaveDataThumbnailFileHeader(this FileSystemClientImpl fs, ulong applicationId, UserId userId, global::System.ReadOnlySpan<byte> headerBuffer)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static Result WriteSaveDataThumbnailFileHeader(this FileSystemClient fs, ulong applicationId, UserId userId, global::System.ReadOnlySpan<byte> headerBuffer)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static Result CorruptSaveDataThumbnailFileForDebug(this FileSystemClientImpl fs, ulong applicationId, UserId userId)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}

	public static Result CorruptSaveDataThumbnailFileForDebug(this FileSystemClient fs, ulong applicationId, UserId userId)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}
}
