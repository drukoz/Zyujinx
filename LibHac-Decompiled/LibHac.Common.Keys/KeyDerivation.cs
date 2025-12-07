using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common.FixedArrays;
using LibHac.Crypto;

namespace LibHac.Common.Keys;

internal static class KeyDerivation
{
	private enum HoviSeedType
	{
		Encryption,
		Signature,
		Kek,
		IvEncryption
	}

	private const int HoviSeedSize = 16;

	private static global::System.ReadOnlySpan<byte> MasterKeyVectorsDev => (global::System.ReadOnlySpan<byte>)new byte[288]
	{
		70, 34, 180, 81, 154, 126, 167, 127, 98, 161,
		31, 143, 197, 58, 219, 254, 57, 51, 249, 49,
		186, 228, 167, 33, 44, 221, 183, 216, 180, 78,
		55, 35, 151, 41, 176, 50, 67, 20, 140, 166,
		133, 233, 90, 148, 153, 57, 172, 93, 44, 202,
		156, 49, 30, 7, 176, 2, 151, 10, 216, 3,
		162, 118, 63, 163, 155, 132, 118, 20, 114, 148,
		82, 203, 84, 146, 155, 196, 140, 91, 15, 186,
		120, 213, 241, 32, 61, 22, 233, 48, 50, 39,
		52, 111, 207, 224, 39, 220, 111, 210, 132, 29,
		5, 236, 64, 148, 95, 24, 179, 129, 9, 152,
		141, 78, 55, 175, 171, 53, 121, 9, 217, 72,
		41, 210, 219, 165, 165, 245, 48, 25, 236, 225,
		70, 137, 55, 253, 210, 21, 140, 63, 36, 130,
		239, 73, 104, 4, 67, 61, 197, 59, 239, 145,
		2, 33, 97, 84, 99, 138, 53, 231, 202, 238,
		108, 46, 205, 179, 52, 97, 119, 245, 249, 177,
		221, 97, 152, 25, 62, 212, 33, 136, 107, 16,
		158, 131, 214, 82, 171, 8, 219, 109, 57, 255,
		28, 156, 138, 206, 196, 127, 190, 8, 97, 136,
		211, 115, 100, 81, 226, 182, 83, 21, 8, 224,
		244, 190, 170, 110, 90, 195, 166, 188, 254, 185,
		226, 163, 36, 18, 214, 128, 152, 192, 250, 199,
		19, 203, 147, 210, 11, 130, 76, 161, 123, 141,
		120, 102, 25, 189, 134, 231, 193, 9, 155, 111,
		146, 178, 88, 125, 207, 38, 57, 30, 126, 248,
		126, 115, 234, 111, 175, 0, 58, 180, 170, 184,
		183, 89, 12, 117, 57, 21, 83, 234, 129, 17,
		163, 224, 220, 61, 14, 118, 198, 184
	};

	private static global::System.ReadOnlySpan<byte> MasterKeyVectorsProd => (global::System.ReadOnlySpan<byte>)new byte[288]
	{
		12, 240, 89, 172, 133, 246, 38, 101, 225, 233,
		25, 85, 230, 242, 103, 61, 41, 76, 4, 200,
		235, 16, 237, 157, 81, 100, 151, 251, 243, 77,
		80, 221, 222, 207, 235, 235, 16, 174, 116, 216,
		173, 124, 244, 158, 98, 224, 232, 114, 10, 13,
		223, 52, 34, 6, 108, 164, 230, 177, 236, 113,
		133, 202, 78, 7, 110, 125, 45, 195, 15, 89,
		200, 250, 135, 168, 46, 213, 137, 94, 243, 233,
		235, 245, 111, 131, 97, 158, 248, 250, 224, 135,
		215, 161, 78, 37, 54, 238, 30, 30, 34, 192,
		90, 51, 60, 185, 11, 169, 3, 4, 186, 219,
		7, 87, 164, 212, 82, 111, 209, 228, 54, 170,
		159, 203, 97, 39, 28, 103, 101, 31, 234, 96,
		179, 234, 206, 143, 36, 70, 125, 51, 156, 209,
		188, 36, 152, 41, 77, 217, 152, 66, 69, 13,
		177, 60, 82, 12, 154, 68, 187, 173, 175, 128,
		184, 150, 158, 74, 0, 13, 214, 40, 179, 209,
		219, 104, 95, 251, 225, 42, 193, 141, 22, 187,
		42, 228, 29, 212, 194, 193, 182, 64, 148, 53,
		99, 152, 163, 36, 101, 117, 234, 204, 110, 141,
		251, 90, 22, 80, 116, 210, 21, 6, 131, 103,
		175, 1, 207, 147, 161, 171, 128, 69, 247, 63,
		114, 253, 59, 56, 177, 129, 166, 13, 114, 199,
		238, 21, 33, 243, 192, 181, 107, 97, 109, 231,
		175, 17, 76, 103, 23, 122, 82, 67, 247, 112,
		47, 199, 239, 129, 114, 22, 37, 18, 139, 203,
		181, 70, 161, 248, 224, 82, 21, 183, 11, 87,
		0, 189, 88, 21, 210, 246, 138, 232, 25, 171,
		251, 45, 82, 157, 231, 85, 243, 147
	};

	public static void DeriveAllKeys(KeySet keySet, IProgressReport logger = null)
	{
		DeriveKeyBlobKeys(keySet);
		DecryptKeyBlobs(keySet, logger);
		ReadKeyBlobs(keySet);
		DeriveTsecKeys(keySet);
		Derive620MasterKeks(keySet);
		DeriveMarikoMasterKeks(keySet);
		DeriveMasterKeys(keySet);
		PopulateOldMasterKeys(keySet);
		DerivePerConsoleKeys(keySet);
		DerivePerGenerationKeys(keySet);
		DeriveNcaHeaderKey(keySet);
		DeriveSdCardKeys(keySet);
	}

	private static void DeriveKeyBlobKeys(KeySet s)
	{
		if (s.SecureBootKey.IsZeros() || s.TsecKey.IsZeros())
		{
			return;
		}
		bool flag = !s.MasterKeySource.IsZeros();
		AesKey value = default(AesKey);
		for (int i = 0; i < 6; i++)
		{
			if (!s.KeyBlobKeySources[i].IsZeros())
			{
				Aes.DecryptEcb128(s.KeyBlobKeySources[i], value, s.TsecKey);
				Aes.DecryptEcb128(value, s.KeyBlobKeys[i], s.SecureBootKey);
				if (flag)
				{
					Aes.DecryptEcb128(s.KeyBlobMacKeySource, s.KeyBlobMacKeys[i], s.KeyBlobKeys[i]);
				}
			}
		}
	}

	private static void DecryptKeyBlobs(KeySet s, IProgressReport logger = null)
	{
		if (s.CurrentMode == KeySet.Mode.Dev)
		{
			return;
		}
		AesCmac value = default(AesCmac);
		for (int i = 0; i < 6; i++)
		{
			if (!s.KeyBlobKeys[i].IsZeros() && !s.KeyBlobMacKeys[i].IsZeros() && !s.EncryptedKeyBlobs[i].IsZeros())
			{
				Aes.CalculateCmac(value, global::System.Span<byte>.op_Implicit(s.EncryptedKeyBlobs[i].Bytes.Slice(16, 160)), s.KeyBlobMacKeys[i]);
				if (!Utilities.SpansEqual<byte>((global::System.Span<byte>)value, (global::System.Span<byte>)s.EncryptedKeyBlobs[i].Cmac))
				{
					logger?.LogMessage($"Warning: Keyblob MAC {i:x2} is invalid. Are SBK/TSEC key correct?");
				}
				Aes.DecryptCtr128(global::System.Span<byte>.op_Implicit(s.EncryptedKeyBlobs[i].Bytes.Slice(32)), s.KeyBlobs[i].Bytes, s.KeyBlobKeys[i], s.EncryptedKeyBlobs[i].Counter);
			}
		}
	}

	private static void ReadKeyBlobs(KeySet s)
	{
		for (int i = 0; i < 6; i++)
		{
			if (!s.KeyBlobs[i].IsZeros())
			{
				global::System.Span<AesKey> span = s.MasterKeks;
				span[i] = s.KeyBlobs[i].MasterKek;
				span = s.Package1Keys;
				span[i] = s.KeyBlobs[i].Package1Key;
			}
		}
	}

	private static void DeriveTsecKeys(KeySet s)
	{
		AesKey value = s.TsecSecrets[38];
		bool flag = !value.IsZeros();
		bool isProd2 = s.CurrentMode == KeySet.Mode.Prod;
		for (int i = 0; i < 8; i++)
		{
			if (!s.TsecAuthSignatures[i].IsZeros())
			{
				if (flag)
				{
					DeriveTsecKeyFromSecret(i, HoviSeedType.Encryption, isProd2, value, s.Package1Keks[i]);
					DeriveTsecKeyFromSecret(i, HoviSeedType.Signature, isProd2, value, s.Package1MacKeks[i]);
					DeriveTsecKeyFromSecret(i, HoviSeedType.Kek, isProd2, value, s.TsecRootKeks[i]);
				}
				if (!s.Package1Keks[i].IsZeros())
				{
					Aes.EncryptEcb128(s.TsecAuthSignatures[i], s.Package1Keys[6 + i], s.Package1Keks[i]);
				}
				if (!s.Package1MacKeks[i].IsZeros())
				{
					Aes.EncryptEcb128(s.TsecAuthSignatures[i], s.Package1MacKeys[6 + i], s.Package1MacKeks[i]);
				}
				if (!s.TsecRootKeks[i].IsZeros())
				{
					Aes.EncryptEcb128(s.TsecAuthSignatures[i], s.TsecRootKeys[i], s.TsecRootKeks[i]);
				}
			}
		}
		[CompilerGenerated]
		static void DeriveTsecKeyFromSecret(int keyVersion, HoviSeedType type, bool isProd, global::System.ReadOnlySpan<byte> secret, global::System.Span<byte> output)
		{
			global::System.Span<byte> span = stackalloc byte[16];
			GenerateHoviSeed(span, type, isProd);
			if (keyVersion <= 1)
			{
				Aes.EncryptEcb128(global::System.Span<byte>.op_Implicit(span), output, secret);
			}
			else
			{
				Aes.DecryptEcb128(global::System.Span<byte>.op_Implicit(span), output, secret);
			}
		}
	}

	private static void GenerateHoviSeed(global::System.Span<byte> outSeed, HoviSeedType type, bool isProd)
	{
		global::System.Span<uint> span = MemoryMarshal.Cast<byte, uint>(outSeed);
		span[0] = 1230393160u;
		switch (type)
		{
		case HoviSeedType.Encryption:
			span[1] = 1129203039u;
			break;
		case HoviSeedType.Signature:
			span[1] = 1195987807u;
			break;
		case HoviSeedType.Kek:
			span[1] = 1262832479u;
			break;
		case HoviSeedType.IvEncryption:
			span[1] = 1129203039u;
			break;
		}
		span[2] = 1497713503u;
		if (type == HoviSeedType.IvEncryption)
		{
			span[3] = 827738463u;
		}
		else if (isProd)
		{
			span[3] = 1146245215u;
		}
		else
		{
			span[3] = 1447380063u;
		}
	}

	private static void Derive620MasterKeks(KeySet s)
	{
		for (int i = 6; i < 32; i++)
		{
			int num = Math.Min(i, 8) - 6;
			if (!s.TsecRootKeys[num].IsZeros() && !s.MasterKekSources[i].IsZeros())
			{
				Aes.DecryptEcb128(s.MasterKekSources[i], s.MasterKeks[i], s.TsecRootKeys[num]);
			}
		}
	}

	private static void DeriveMarikoMasterKeks(KeySet s)
	{
		if (s.MarikoKek.IsZeros())
		{
			return;
		}
		for (int i = 0; i < 32; i++)
		{
			if (!s.MarikoMasterKekSources[i].IsZeros())
			{
				Aes.DecryptEcb128(s.MarikoMasterKekSources[i], s.MasterKeks[i], s.MarikoKek);
			}
		}
	}

	private static void DeriveMasterKeys(KeySet s)
	{
		if (s.MasterKeySource.IsZeros())
		{
			return;
		}
		for (int i = 0; i < 32; i++)
		{
			if (!s.MasterKeks[i].IsZeros())
			{
				Aes.DecryptEcb128(s.MasterKeySource, s.MasterKeys[i], s.MasterKeks[i]);
			}
		}
	}

	private static void PopulateOldMasterKeys(KeySet s)
	{
		global::System.ReadOnlySpan<AesKey> readOnlySpan = MasterKeyVectors(s);
		int num = -1;
		for (int num2 = readOnlySpan.Length - 1; num2 >= 0; num2--)
		{
			if (!s.MasterKeys[num2].IsZeros())
			{
				num = num2;
				break;
			}
		}
		if (num != -1 && TestKeyGeneration(s, num))
		{
			for (int num3 = num; num3 > 0; num3--)
			{
				Aes.DecryptEcb128((global::System.ReadOnlySpan<byte>)readOnlySpan[num3], s.MasterKeys[num3 - 1], s.MasterKeys[num3]);
			}
		}
	}

	/// <summary>
	/// Check if the master key of the specified generation is correct.
	/// </summary>
	/// <param name="s">The <see cref="T:LibHac.Common.Keys.KeySet" /> to test.</param>
	/// <param name="generation">The generation to test.</param>
	/// <returns><see langword="true" /> if the key is correct.</returns>
	private static bool TestKeyGeneration(KeySet s, int generation)
	{
		global::System.ReadOnlySpan<AesKey> readOnlySpan = MasterKeyVectors(s);
		AesKey value = s.MasterKeys[generation];
		for (int num = generation; num > 0; num--)
		{
			Aes.DecryptEcb128((global::System.ReadOnlySpan<byte>)readOnlySpan[num], value, value);
		}
		Aes.DecryptEcb128((global::System.ReadOnlySpan<byte>)readOnlySpan[0], value, value);
		return value.IsZeros();
	}

	private static global::System.ReadOnlySpan<AesKey> MasterKeyVectors(KeySet s)
	{
		return MemoryMarshal.Cast<byte, AesKey>((s.CurrentMode == KeySet.Mode.Dev) ? MasterKeyVectorsDev : MasterKeyVectorsProd);
	}

	private static void DerivePerConsoleKeys(KeySet s)
	{
		AesKey value = default(AesKey);
		if (!s.PerConsoleKeySource.IsZeros() && !s.KeyBlobKeys[0].IsZeros())
		{
			Aes.DecryptEcb128(s.PerConsoleKeySource, s.DeviceKey, s.KeyBlobKeys[0]);
		}
		for (int i = 0; i < s.DeviceUniqueSaveMacKeySources.Length; i++)
		{
			if (!s.DeviceUniqueSaveMacKekSource.IsZeros() && !s.DeviceUniqueSaveMacKeySources[i].IsZeros() && !s.DeviceKey.IsZeros())
			{
				GenerateKek(s.DeviceKey, s.DeviceUniqueSaveMacKekSource, value, s.AesKekGenerationSource, global::System.ReadOnlySpan<byte>.op_Implicit((byte[])null));
				Aes.DecryptEcb128(s.DeviceUniqueSaveMacKeySources[i], s.DeviceUniqueSaveMacKeys[i], value);
			}
		}
		if (s.DeviceKey.IsZeros() || s.BisKekSource.IsZeros() || s.AesKekGenerationSource.IsZeros() || s.AesKeyGenerationSource.IsZeros() || s.RetailSpecificAesKeySource.IsZeros())
		{
			return;
		}
		global::System.Span<AesXtsKey> span = s.BisKeySources;
		if (span[3].IsZeros())
		{
			span = s.BisKeySources;
			if (!span[2].IsZeros())
			{
				span = s.BisKeySources;
				ref AesXtsKey reference = ref span[3];
				span = s.BisKeySources;
				reference = span[2];
			}
		}
		Aes.DecryptEcb128(s.RetailSpecificAesKeySource, value, s.DeviceKey);
		span = s.BisKeySources;
		if (!span[0].IsZeros())
		{
			span = s.BisKeySources;
			global::System.ReadOnlySpan<byte> input = span[0];
			span = s.BisKeys;
			Aes.DecryptEcb128(input, span[0], value);
		}
		GenerateKek(s.DeviceKey, s.BisKekSource, value, s.AesKekGenerationSource, s.AesKeyGenerationSource);
		for (int j = 1; j < 4; j++)
		{
			span = s.BisKeySources;
			if (!span[j].IsZeros())
			{
				span = s.BisKeySources;
				global::System.ReadOnlySpan<byte> input2 = span[j];
				span = s.BisKeys;
				Aes.DecryptEcb128(input2, span[j], value);
			}
		}
	}

	private static void DerivePerGenerationKeys(KeySet s)
	{
		bool flag = !s.KeyAreaKeyApplicationSource.IsZeros();
		bool flag2 = !s.KeyAreaKeyOceanSource.IsZeros();
		bool flag3 = !s.KeyAreaKeySystemSource.IsZeros();
		bool flag4 = !s.TitleKekSource.IsZeros();
		bool flag5 = !s.Package2KeySource.IsZeros();
		for (int i = 0; i < 32; i++)
		{
			if (!s.MasterKeys[i].IsZeros())
			{
				if (flag)
				{
					GenerateKek(s.MasterKeys[i], s.KeyAreaKeyApplicationSource, _003CPrivateImplementationDetails_003E.InlineArrayFirstElementRef<Array3<AesKey>, AesKey>(ref s.KeyAreaKeys[i]), s.AesKekGenerationSource, s.AesKeyGenerationSource);
				}
				if (flag2)
				{
					GenerateKek(s.MasterKeys[i], s.KeyAreaKeyOceanSource, _003CPrivateImplementationDetails_003E.InlineArrayElementRef<Array3<AesKey>, AesKey>(ref s.KeyAreaKeys[i], 1), s.AesKekGenerationSource, s.AesKeyGenerationSource);
				}
				if (flag3)
				{
					GenerateKek(s.MasterKeys[i], s.KeyAreaKeySystemSource, _003CPrivateImplementationDetails_003E.InlineArrayElementRef<Array3<AesKey>, AesKey>(ref s.KeyAreaKeys[i], 2), s.AesKekGenerationSource, s.AesKeyGenerationSource);
				}
				if (flag4)
				{
					Aes.DecryptEcb128(s.TitleKekSource, s.TitleKeks[i], s.MasterKeys[i]);
				}
				if (flag5)
				{
					Aes.DecryptEcb128(s.Package2KeySource, s.Package2Keys[i], s.MasterKeys[i]);
				}
			}
		}
	}

	private static void DeriveNcaHeaderKey(KeySet s)
	{
		if (!s.HeaderKekSource.IsZeros() && !s.HeaderKeySource.IsZeros() && !s.MasterKeys[0].IsZeros())
		{
			AesKey value = default(AesKey);
			GenerateKek(s.MasterKeys[0], s.HeaderKekSource, value, s.AesKekGenerationSource, s.AesKeyGenerationSource);
			Aes.DecryptEcb128(s.HeaderKeySource, s.HeaderKey, value);
		}
	}

	public static void DeriveSdCardKeys(KeySet s)
	{
		AesKey value = default(AesKey);
		AesXtsKey value2 = default(AesXtsKey);
		GenerateKek(s.MasterKeys[0], s.SdCardKekSource, value, s.AesKekGenerationSource, s.AesKeyGenerationSource);
		global::System.Span<ulong> data;
		for (int i = 0; i < 3; i++)
		{
			for (int j = 0; j < 4; j++)
			{
				data = value2.Data64;
				ref ulong reference = ref data[j];
				data = s.SdCardKeySources[i].Data64;
				ulong num = data[j];
				data = s.SdCardEncryptionSeed.Data64;
				reference = num ^ data[j & 1];
			}
			data = value2.Data64;
			ref ulong reference2 = ref data[0];
			data = s.SdCardKeySources[i].Data64;
			ulong num2 = data[0];
			data = s.SdCardEncryptionSeed.Data64;
			reference2 = num2 ^ data[0];
			data = value2.Data64;
			ref ulong reference3 = ref data[1];
			data = s.SdCardKeySources[i].Data64;
			ulong num3 = data[1];
			data = s.SdCardEncryptionSeed.Data64;
			reference3 = num3 ^ data[1];
			data = value2.Data64;
			ref ulong reference4 = ref data[2];
			data = s.SdCardKeySources[i].Data64;
			ulong num4 = data[2];
			data = s.SdCardEncryptionSeed.Data64;
			reference4 = num4 ^ data[0];
			data = value2.Data64;
			ref ulong reference5 = ref data[3];
			data = s.SdCardKeySources[i].Data64;
			ulong num5 = data[3];
			data = s.SdCardEncryptionSeed.Data64;
			reference5 = num5 ^ data[1];
			Aes.DecryptEcb128(value2, s.SdCardEncryptionKeys[i], value);
		}
		if (!s.SeedUniqueSaveMacKekSource.IsZeros() && !s.SeedUniqueSaveMacKeySource.IsZeros())
		{
			AesKey value3 = default(AesKey);
			data = value3.Data64;
			ref ulong reference6 = ref data[0];
			data = s.SeedUniqueSaveMacKeySource.Data64;
			ulong num6 = data[0];
			data = s.SdCardEncryptionSeed.Data64;
			reference6 = num6 ^ data[0];
			data = value3.Data64;
			ref ulong reference7 = ref data[1];
			data = s.SeedUniqueSaveMacKeySource.Data64;
			ulong num7 = data[1];
			data = s.SdCardEncryptionSeed.Data64;
			reference7 = num7 ^ data[1];
			GenerateKek(s.MasterKeys[0], s.SeedUniqueSaveMacKekSource, value, s.AesKekGenerationSource, global::System.ReadOnlySpan<byte>.op_Implicit((byte[])null));
			Aes.DecryptEcb128(value3, s.SeedUniqueSaveMacKey, value);
		}
	}

	private static void GenerateKek(global::System.ReadOnlySpan<byte> key, global::System.ReadOnlySpan<byte> src, global::System.Span<byte> dest, global::System.ReadOnlySpan<byte> kekSeed, global::System.ReadOnlySpan<byte> keySeed)
	{
		AesKey value = default(AesKey);
		AesKey value2 = default(AesKey);
		Aes.DecryptEcb128(kekSeed, value, key);
		Aes.DecryptEcb128(src, value2, value);
		if (!keySeed.IsZeros())
		{
			Aes.DecryptEcb128(keySeed, dest, value2);
		}
		else
		{
			value2.Data.CopyTo(dest);
		}
	}
}
