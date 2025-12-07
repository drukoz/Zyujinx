using System;
using LibHac.Common;
using LibHac.FsSrv.Impl;
using LibHac.FsSrv.Sf;
using LibHac.Svc;

namespace LibHac.FsSrv;

public class AccessFailureManagementServiceImpl
{
	public struct Configuration
	{
		public FileSystemServer FsServer;
	}

	private Configuration _config;

	private AccessFailureDetectionEventManager _eventManager;

	internal HorizonClient HorizonClient => _config.FsServer.Hos;

	public AccessFailureManagementServiceImpl(in Configuration configuration)
	{
		_config = configuration;
		_eventManager = new AccessFailureDetectionEventManager();
	}

	internal Result GetProgramInfo(out ProgramInfo programInfo, ulong processId)
	{
		return new ProgramRegistryImpl(_config.FsServer).GetProgramInfo(out programInfo, processId);
	}

	public Result CreateNotifier(ref UniqueRef<IEventNotifier> notifier, ulong processId, bool notifyOnDeepRetry)
	{
		return _eventManager.CreateNotifier(ref notifier, processId, notifyOnDeepRetry);
	}

	public void ResetAccessFailureDetection(ulong processId)
	{
		_eventManager.ResetAccessFailureDetection(processId);
	}

	public void DisableAccessFailureDetection(ulong processId)
	{
		_eventManager.DisableAccessFailureDetection(processId);
	}

	public void NotifyAccessFailureDetection(ulong processId)
	{
		_eventManager.NotifyAccessFailureDetection(processId);
	}

	public bool IsAccessFailureDetectionNotified(ulong processId)
	{
		return _eventManager.IsAccessFailureDetectionNotified(processId);
	}

	public Handle GetEvent()
	{
		return _eventManager.GetEvent();
	}

	public Result HandleResolubleAccessFailure(out bool wasDeferred, Result nonDeferredResult, ulong processId)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		throw new NotImplementedException();
	}
}
