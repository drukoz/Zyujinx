using System.IO;
using LibHac.Common;
using LibHac.Fs;

namespace LibHac.Tools.FsSystem;

public class IvfcHeader
{
	public string Magic;

	public int Version;

	public int MasterHashSize;

	public int NumLevels;

	public IvfcLevelHeader[] LevelHeaders = new IvfcLevelHeader[6];

	public byte[] SaltSource;

	public byte[] MasterHash;

	public IvfcHeader()
	{
	}

	public IvfcHeader(BinaryReader reader)
	{
		Magic = reader.ReadAscii(4);
		Stream baseStream = reader.BaseStream;
		baseStream.Position += 2;
		Version = reader.ReadInt16();
		MasterHashSize = reader.ReadInt32();
		NumLevels = reader.ReadInt32();
		for (int i = 0; i < LevelHeaders.Length; i++)
		{
			LevelHeaders[i] = new IvfcLevelHeader(reader);
		}
		SaltSource = reader.ReadBytes(32);
		if (reader.BaseStream.Position + 32 < reader.BaseStream.Length)
		{
			MasterHash = reader.ReadBytes(32);
		}
	}

	public IvfcHeader(IStorage storage)
		: this(new BinaryReader(storage.AsStream()))
	{
	}//IL_0007: Unknown result type (might be due to invalid IL or missing references)
	//IL_0011: Expected O, but got Unknown

}
