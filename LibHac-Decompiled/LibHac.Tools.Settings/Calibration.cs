using System;
using System.IO;
using System.Text;
using LibHac.Common;

namespace LibHac.Tools.Settings;

public class Calibration
{
	public const string ExpectedMagic = "CAL0";

	public string Magic;

	public int Version;

	public int CalibDataSize;

	public short Model;

	public short Revision;

	public byte[] CalibDataSha256;

	public string ConfigId1;

	public byte[] Reserved;

	public int WlanCountryCodesNum;

	public int WlanCountryCodesLastIdx;

	public string[] WlanCountryCodes;

	public byte[] WlanMacAddr;

	public byte[] BdAddr;

	public byte[] AccelerometerOffset;

	public byte[] AccelerometerScale;

	public byte[] GyroscopeOffset;

	public byte[] GyroscopeScale;

	public string SerialNumber;

	public byte[] DeviceKeyEccP256;

	public byte[] DeviceCertEccP256;

	public byte[] DeviceKeyEccB233;

	public byte[] DeviceCertEccB233;

	public byte[] EticketKeyEccP256;

	public byte[] EticketCertEccP256;

	public byte[] EticketKeyEccB233;

	public byte[] EticketCertEccB233;

	public byte[] SslKey;

	public int SslCertSize;

	public byte[] SslCert;

	public byte[] SslCertSha256;

	public byte[] RandomNumber;

	public byte[] RandomNumberSha256;

	public byte[] GamecardKey;

	public byte[] GamecardCert;

	public byte[] GamecardCertSha256;

	public byte[] EticketKeyRsa;

	public byte[] EticketCertRsa;

	public string BatteryLot;

	public byte[] SpeakerCalibValue;

	public int RegionCode;

	public byte[] AmiiboKey;

	public byte[] AmiiboCertEcqv;

	public byte[] AmiiboCertEcdsa;

	public byte[] AmiiboKeyEcqvBls;

	public byte[] AmiiboCertEcqvBls;

	public byte[] AmiiboRootCertEcqvBls;

	public int ProductModel;

	public byte[] ColorVariation;

	public byte[] LcdBacklightBrightnessMapping;

	public byte[] DeviceExtKeyEccB233;

	public byte[] EticketExtKeyEccP256;

	public byte[] EticketExtKeyEccB233;

	public byte[] EticketExtKeyRsa;

	public byte[] SslExtKey;

	public byte[] GamecardExtKey;

	public int LcdVendorId;

	public byte[] ExtendedRsa2048DeviceKey;

	public byte[] Rsa2048DeviceCertificate;

	public byte[] UsbTypeCPowerSourceCircuitVersion;

	public int HomeMenuSchemeSubColor;

	public int HomeMenuSchemeBezelColor;

	public int HomeMenuSchemeMainColor1;

	public int HomeMenuSchemeMainColor2;

	public int HomeMenuSchemeMainColor3;

	public byte[] AnalogStickModuleTypeL;

	public byte[] AnalogStickModelParameterL;

	public byte[] AnalogStickFactoryCalibrationL;

	public byte[] AnalogStickModuleTypeR;

	public byte[] AnalogStickModelParameterR;

	public byte[] AnalogStickFactoryCalibrationR;

	public byte[] ConsoleSixAxisSensorModuleType;

	public byte[] ConsoleSixAxisSensorHorizontalOffset;

	public byte[] BatteryVersion;

	public int HomeMenuSchemeModel;

	public byte[] ConsoleSixAxisSensorMountType;

	public Calibration(Stream stream)
	{
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Expected O, but got Unknown
		BinaryReader val = new BinaryReader(stream, Encoding.Default, true);
		try
		{
			stream.Position = 0L;
			Magic = val.ReadUtf8(4);
			stream.Position = 4L;
			Version = val.ReadInt32();
			stream.Position = 8L;
			CalibDataSize = val.ReadInt32();
			stream.Position = 12L;
			Model = val.ReadInt16();
			stream.Position = 14L;
			Revision = val.ReadInt16();
			stream.Position = 32L;
			CalibDataSha256 = val.ReadBytes(32);
			stream.Position = 64L;
			ConfigId1 = val.ReadUtf8Z(30);
			stream.Position = 96L;
			Reserved = val.ReadBytes(32);
			stream.Position = 128L;
			WlanCountryCodesNum = val.ReadInt32();
			WlanCountryCodesLastIdx = val.ReadInt32();
			WlanCountryCodes = new string[WlanCountryCodesNum];
			for (int i = 0; i < WlanCountryCodesNum; i++)
			{
				stream.Position = 136 + i * 4;
				WlanCountryCodes[i] = val.ReadUtf8Z();
			}
			stream.Position = 528L;
			WlanMacAddr = val.ReadBytes(6);
			stream.Position = 544L;
			BdAddr = val.ReadBytes(6);
			stream.Position = 560L;
			AccelerometerOffset = val.ReadBytes(6);
			stream.Position = 568L;
			AccelerometerScale = val.ReadBytes(6);
			stream.Position = 576L;
			GyroscopeOffset = val.ReadBytes(6);
			stream.Position = 584L;
			GyroscopeScale = val.ReadBytes(6);
			stream.Position = 592L;
			SerialNumber = val.ReadUtf8Z(24);
			stream.Position = 624L;
			DeviceKeyEccP256 = val.ReadBytes(48);
			stream.Position = 688L;
			DeviceCertEccP256 = val.ReadBytes(384);
			stream.Position = 1088L;
			DeviceKeyEccB233 = val.ReadBytes(48);
			stream.Position = 1152L;
			DeviceCertEccB233 = val.ReadBytes(384);
			stream.Position = 1552L;
			EticketKeyEccP256 = val.ReadBytes(48);
			stream.Position = 1616L;
			EticketCertEccP256 = val.ReadBytes(384);
			stream.Position = 2016L;
			EticketKeyEccB233 = val.ReadBytes(48);
			stream.Position = 2080L;
			EticketCertEccB233 = val.ReadBytes(384);
			stream.Position = 2480L;
			SslKey = val.ReadBytes(272);
			stream.Position = 2768L;
			SslCertSize = val.ReadInt32();
			stream.Position = 2784L;
			SslCert = val.ReadBytes(SslCertSize);
			stream.Position = 4832L;
			SslCertSha256 = val.ReadBytes(32);
			stream.Position = 4864L;
			RandomNumber = val.ReadBytes(4096);
			stream.Position = 8960L;
			RandomNumberSha256 = val.ReadBytes(32);
			stream.Position = 8992L;
			GamecardKey = val.ReadBytes(272);
			stream.Position = 9280L;
			GamecardCert = val.ReadBytes(1024);
			stream.Position = 10304L;
			GamecardCertSha256 = val.ReadBytes(32);
			stream.Position = 10336L;
			EticketKeyRsa = val.ReadBytes(544);
			stream.Position = 10896L;
			EticketCertRsa = val.ReadBytes(576);
			stream.Position = 11488L;
			BatteryLot = val.ReadUtf8Z(24);
			stream.Position = 11520L;
			SpeakerCalibValue = val.ReadBytes(2048);
			stream.Position = 13584L;
			RegionCode = val.ReadInt32();
			stream.Position = 13600L;
			AmiiboKey = val.ReadBytes(80);
			stream.Position = 13696L;
			AmiiboCertEcqv = val.ReadBytes(20);
			stream.Position = 13728L;
			AmiiboCertEcdsa = val.ReadBytes(112);
			stream.Position = 13856L;
			AmiiboKeyEcqvBls = val.ReadBytes(64);
			stream.Position = 13936L;
			AmiiboCertEcqvBls = val.ReadBytes(32);
			stream.Position = 13984L;
			AmiiboRootCertEcqvBls = val.ReadBytes(144);
			stream.Position = 14144L;
			ProductModel = val.ReadInt32();
			stream.Position = 14160L;
			ColorVariation = val.ReadBytes(6);
			stream.Position = 14176L;
			LcdBacklightBrightnessMapping = val.ReadBytes(12);
			stream.Position = 14192L;
			DeviceExtKeyEccB233 = val.ReadBytes(80);
			stream.Position = 14288L;
			EticketExtKeyEccP256 = val.ReadBytes(80);
			stream.Position = 14384L;
			EticketExtKeyEccB233 = val.ReadBytes(80);
			stream.Position = 14480L;
			EticketExtKeyRsa = val.ReadBytes(576);
			stream.Position = 15072L;
			SslExtKey = val.ReadBytes(304);
			stream.Position = 15392L;
			GamecardExtKey = val.ReadBytes(304);
			stream.Position = 15712L;
			LcdVendorId = val.ReadInt32();
			stream.Position = 15728L;
			ExtendedRsa2048DeviceKey = val.ReadBytes(576);
			stream.Position = 16320L;
			Rsa2048DeviceCertificate = val.ReadBytes(576);
			stream.Position = 16912L;
			UsbTypeCPowerSourceCircuitVersion = val.ReadBytes(1);
			stream.Position = 16928L;
			HomeMenuSchemeSubColor = val.ReadInt32();
			stream.Position = 16944L;
			HomeMenuSchemeBezelColor = val.ReadInt32();
			stream.Position = 16960L;
			HomeMenuSchemeMainColor1 = val.ReadInt32();
			stream.Position = 16976L;
			HomeMenuSchemeMainColor2 = val.ReadInt32();
			stream.Position = 16992L;
			HomeMenuSchemeMainColor3 = val.ReadInt32();
			stream.Position = 17008L;
			AnalogStickModuleTypeL = val.ReadBytes(1);
			stream.Position = 17024L;
			AnalogStickModelParameterL = val.ReadBytes(18);
			stream.Position = 17056L;
			AnalogStickFactoryCalibrationL = val.ReadBytes(9);
			stream.Position = 17072L;
			AnalogStickModuleTypeR = val.ReadBytes(1);
			stream.Position = 17088L;
			AnalogStickModelParameterR = val.ReadBytes(18);
			stream.Position = 17120L;
			AnalogStickFactoryCalibrationR = val.ReadBytes(9);
			stream.Position = 17136L;
			ConsoleSixAxisSensorModuleType = val.ReadBytes(1);
			stream.Position = 17152L;
			ConsoleSixAxisSensorHorizontalOffset = val.ReadBytes(6);
			stream.Position = 17168L;
			BatteryVersion = val.ReadBytes(1);
			stream.Position = 17200L;
			HomeMenuSchemeModel = val.ReadInt32();
			stream.Position = 17216L;
			ConsoleSixAxisSensorMountType = val.ReadBytes(1);
		}
		finally
		{
			((global::System.IDisposable)val)?.Dispose();
		}
	}
}
