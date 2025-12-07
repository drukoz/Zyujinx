using System;
using LibHac.Bcat;
using LibHac.Common.Keys;
using LibHac.Fs.Fsa;
using LibHac.FsSrv;
using LibHac.FsSystem;

namespace LibHac;

public static class HorizonFactory
{
	public static Horizon CreateWithDefaultFsConfig(HorizonConfiguration config, IFileSystem rootFileSystem, KeySet keySet)
	{
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Expected O, but got Unknown
		Horizon horizon = new Horizon(config);
		HorizonClient horizonClient = horizon.CreatePrivilegedHorizonClient();
		FileSystemServer fileSystemServer = new FileSystemServer(horizonClient);
		Random random = new Random();
		RandomDataGenerator randomGenerator = delegate(global::System.Span<byte> buffer)
		{
			random.NextBytes(buffer);
		};
		DefaultFsServerObjects defaultEmulatedCreators = DefaultFsServerObjects.GetDefaultEmulatedCreators(rootFileSystem, keySet, fileSystemServer, randomGenerator);
		FileSystemServerConfig config2 = new FileSystemServerConfig
		{
			ExternalKeySet = keySet.ExternalKeySet,
			FsCreators = defaultEmulatedCreators.FsCreators,
			StorageDeviceManagerFactory = defaultEmulatedCreators.StorageDeviceManagerFactory,
			RandomGenerator = randomGenerator
		};
		FileSystemServerInitializer.InitializeWithConfig(horizonClient, fileSystemServer, config2);
		new BcatServer(horizon.CreateHorizonClient());
		return horizon;
	}
}
