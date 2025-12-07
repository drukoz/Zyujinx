using System;
using System.Runtime.CompilerServices;
using LibHac.Common.FixedArrays;
using LibHac.Fs;
using LibHac.FsSystem;

namespace LibHac.FsSrv;

public class SaveDataTransferCryptoConfiguration
{
	public enum KeyIndex
	{
		SaveDataTransferToken,
		SaveDataTransfer,
		SaveDataTransferKeySeedPackage,
		CloudBackUpInitialData,
		CloudBackUpImportContext,
		CloudBackUpInitialDataMac,
		SaveDataRepairKeyPackage,
		SaveDataRepairInitialDataMacBeforeRepair,
		SaveDataRepairInitialDataMacAfterRepair
	}

	public enum Attributes
	{
		Default
	}

	public interface IEncryptor : global::System.IDisposable
	{
		Result Update(global::System.Span<byte> destination, global::System.ReadOnlySpan<byte> source);

		Result GetMac(out AesMac outMac);
	}

	public interface IDecryptor : global::System.IDisposable
	{
		Result Update(global::System.Span<byte> destination, global::System.ReadOnlySpan<byte> source);

		Result Verify(out bool outIsValid);
	}

	private Array256<byte> _tokenSigningKeyModulus;

	private Array256<byte> _keySeedPackageSigningKeyModulus;

	private Array256<byte> _kekEncryptionKeyModulus;

	private Array256<byte> _keyPackageSigningModulus;

	public global::System.Span<byte> TokenSigningKeyModulus => _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array256<byte>, byte>(ref _tokenSigningKeyModulus, 256);

	public global::System.Span<byte> KeySeedPackageSigningKeyModulus => _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array256<byte>, byte>(ref _keySeedPackageSigningKeyModulus, 256);

	public global::System.Span<byte> KekEncryptionKeyModulus => _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array256<byte>, byte>(ref _kekEncryptionKeyModulus, 256);

	public global::System.Span<byte> KeyPackageSigningModulus => _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array256<byte>, byte>(ref _keyPackageSigningModulus, 256);

	[field: CompilerGenerated]
	public RandomDataGenerator GenerateRandomData
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public SaveTransferCmacGenerator GenerateCmac
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public SaveTransferOpenDecryptor OpenDecryptor
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public SaveTransferOpenEncryptor OpenEncryptor
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public VerifyRsaSignature VerifySignature
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public Action ResetConfiguration
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}

	[field: CompilerGenerated]
	public SaveTransferAesKeyGenerator GenerateAesKey
	{
		[CompilerGenerated]
		get;
		[CompilerGenerated]
		set;
	}
}
