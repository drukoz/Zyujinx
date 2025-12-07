using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Diag.Impl;

namespace LibHac.Diag;

public static class LogObserverFuncs
{
	public static void InitializeLogObserverHolder(this DiagClient diag, ref LogObserverHolder holder, LogObserver observer, object arguments)
	{
		holder.Observer = observer;
		holder.IsRegistered = false;
		holder.Arguments = arguments;
	}

	public static void RegisterLogObserver(this DiagClient diag, LogObserverHolder observerHolder)
	{
		diag.Impl.GetLogObserverManager().RegisterObserver(observerHolder);
	}

	public static void UnregisterLogObserver(this DiagClient diag, LogObserverHolder observerHolder)
	{
		diag.Impl.GetLogObserverManager().UnregisterObserver(observerHolder);
	}

	private static void TentativeDefaultLogObserver([In][RequiresLocation] ref LogMetaData metaData, [In][RequiresLocation] ref LogBody body, object arguments)
	{
	}

	private static LogObserverManager GetLogObserverManager(this DiagClientImpl diag)
	{
		ref LogObserverGlobals logObserver = ref diag.Globals.LogObserver;
		using InitializationGuard initializationGuard = new InitializationGuard(ref logObserver.ManagerGuard, diag.Globals.InitMutex);
		if (!initializationGuard.IsInitialized)
		{
			logObserver.Manager = new LogObserverManager(diag.Hos);
			logObserver.DefaultLogObserverHolder = new LogObserverHolder();
			diag.Diag.InitializeLogObserverHolder(ref logObserver.DefaultLogObserverHolder, TentativeDefaultLogObserver, null);
			logObserver.Manager.RegisterObserver(logObserver.DefaultLogObserverHolder);
		}
		return logObserver.Manager;
	}

	internal static void CallAllLogObserver(this DiagClientImpl diag, [In][RequiresLocation] ref LogMetaData metaData, [In][RequiresLocation] ref LogBody body)
	{
		LogObserverContext logObserverContext = default(LogObserverContext);
		logObserverContext.MetaData = metaData;
		logObserverContext.Body = body;
		LogObserverContext item2 = logObserverContext;
		diag.GetLogObserverManager().InvokeAllObserver(ref item2, InvokeFunction);
		[CompilerGenerated]
		static void InvokeFunction(ref LogObserverHolder holder, [In][RequiresLocation] ref LogObserverContext item)
		{
			holder.Observer(ref item.MetaData, ref item.Body, holder.Arguments);
		}
	}

	internal static void ReplaceDefaultLogObserver(this DiagClientImpl diag, LogObserver observer)
	{
		ref LogObserverGlobals logObserver = ref diag.Globals.LogObserver;
		diag.Diag.UnregisterLogObserver(logObserver.DefaultLogObserverHolder);
		diag.Diag.InitializeLogObserverHolder(ref logObserver.DefaultLogObserverHolder, observer, null);
		diag.Diag.RegisterLogObserver(logObserver.DefaultLogObserverHolder);
	}

	internal static void ResetDefaultLogObserver(this DiagClientImpl diag)
	{
		ref LogObserverGlobals logObserver = ref diag.Globals.LogObserver;
		diag.Diag.UnregisterLogObserver(logObserver.DefaultLogObserverHolder);
		diag.Diag.InitializeLogObserverHolder(ref logObserver.DefaultLogObserverHolder, TentativeDefaultLogObserver, null);
		diag.Diag.RegisterLogObserver(logObserver.DefaultLogObserverHolder);
	}
}
