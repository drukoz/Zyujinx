using LibHac.Common.FixedArrays;
using LibHac.Fs;
using LibHac.Fs.Impl;

namespace LibHac.FsSrv.Impl;

public struct KeySeedPackageV0
{
	public struct Content
	{
		public Array16<byte> Unknown;

		public KeySeed TransferKeySeed;

		public InitialDataMac TransferInitialDataMac;

		public LibHac.Fs.SaveDataTransferManagerVersion2.Challenge Challenge;

		public Array64<byte> Reserved;
	}

	public uint Version;

	public Array4<byte> Reserved4;

	public byte KeyGeneration;

	public Array7<byte> Reserved9;

	public AesIv Iv;

	public AesMac Mac;

	public Array80<byte> Reserved30;

	public Array256<byte> Signature;

	public Content PackageContent;
}
