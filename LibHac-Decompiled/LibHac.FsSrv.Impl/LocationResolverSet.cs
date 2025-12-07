using System;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using LibHac.Common;
using LibHac.Common.FixedArrays;
using LibHac.Fs;
using LibHac.Lr;
using LibHac.Ncm;
using LibHac.Os;
using LibHac.Util;

namespace LibHac.FsSrv.Impl;

/// <summary>
/// Manages resolving the location of NCAs via the <c>lr</c> service.
/// </summary>
/// <remarks>Based on nnSdk 17.5.0 (FS 17.0.0)</remarks>
public class LocationResolverSet : global::System.IDisposable
{
	private Array5<Optional<LocationResolver>> _resolvers;

	private Optional<AddOnContentLocationResolver> _aocResolver;

	private SdkMutexType _mutex;

	private FileSystemServer _fsServer;

	private HorizonClient Hos => _fsServer.Hos;

	public LocationResolverSet(FileSystemServer fsServer)
	{
		_mutex = new SdkMutexType();
		_fsServer = fsServer;
	}

	public void Dispose()
	{
		for (int i = 0; i < _resolvers.Length; i++)
		{
			if (_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array5<Optional<LocationResolver>>, Optional<LocationResolver>>(ref _resolvers, 5)[i].HasValue)
			{
				_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array5<Optional<LocationResolver>>, Optional<LocationResolver>>(ref _resolvers, 5)[i].Value.Dispose();
				_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array5<Optional<LocationResolver>>, Optional<LocationResolver>>(ref _resolvers, 5)[i].Clear();
			}
		}
		if (_aocResolver.HasValue)
		{
			_aocResolver.Value.Dispose();
			_aocResolver.Clear();
		}
	}

	private static Result SetUpFsPath(ref LibHac.Fs.Path outPath, [In][RequiresLocation] ref LibHac.Lr.Path lrPath)
	{
		PathFlags flags = default(PathFlags);
		flags.AllowMountName();
		if (Utility.IsHostFsMountName(_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array768<byte>, byte>(in lrPath.Value, 768)))
		{
			flags.AllowWindowsPath();
		}
		Result result = outPath.InitializeWithReplaceUnc(_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array768<byte>, byte>(in lrPath.Value, 768));
		if (result.IsFailure())
		{
			return result.Miss();
		}
		result = outPath.Normalize(flags);
		if (result.IsFailure())
		{
			return result.Miss();
		}
		return Result.Success;
	}

	private Result GetLocationResolver(out LocationResolver resolver, StorageId storageId)
	{
		UnsafeHelpers.SkipParamInit<LocationResolver>(out resolver);
		_fsServer.InitializeLocationResolverSet();
		int resolverIndexFromStorageId = GetResolverIndexFromStorageId(storageId);
		if (resolverIndexFromStorageId == -1)
		{
			return ResultLr.ApplicationNotFound.Log();
		}
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			if (!_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array5<Optional<LocationResolver>>, Optional<LocationResolver>>(ref _resolvers, 5)[resolverIndexFromStorageId].HasValue)
			{
				_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array5<Optional<LocationResolver>>, Optional<LocationResolver>>(ref _resolvers, 5)[resolverIndexFromStorageId].Set((LocationResolver)null);
				if (Hos.Lr.OpenLocationResolver(out _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array5<Optional<LocationResolver>>, Optional<LocationResolver>>(ref _resolvers, 5)[resolverIndexFromStorageId].Value, storageId).IsFailure())
				{
					_003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array5<Optional<LocationResolver>>, Optional<LocationResolver>>(ref _resolvers, 5)[resolverIndexFromStorageId].Clear();
					return ResultLr.ApplicationNotFound.Log();
				}
			}
			resolver = _003CPrivateImplementationDetails_003E.InlineArrayAsSpan<Array5<Optional<LocationResolver>>, Optional<LocationResolver>>(ref _resolvers, 5)[resolverIndexFromStorageId].Value;
			return Result.Success;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	private Result GetRegisteredLocationResolver(out RegisteredLocationResolver resolver)
	{
		_fsServer.InitializeLocationResolverSet();
		return Hos.Lr.OpenRegisteredLocationResolver(out resolver).Ret();
	}

	private Result GetAddOnContentLocationResolver(out AddOnContentLocationResolver resolver)
	{
		UnsafeHelpers.SkipParamInit<AddOnContentLocationResolver>(out resolver);
		_fsServer.InitializeLocationResolverSet();
		ScopedLock<SdkMutexType> scopedLock = ScopedLock.Lock(ref _mutex);
		try
		{
			if (!_aocResolver.HasValue)
			{
				AddOnContentLocationResolver outResolver;
				Result result = Hos.Lr.OpenAddOnContentLocationResolver(out outResolver);
				if (result.IsFailure())
				{
					return result.Miss();
				}
				_aocResolver.Set(in outResolver);
			}
			resolver = _aocResolver.Value;
			return Result.Success;
		}
		finally
		{
			scopedLock.Dispose();
		}
	}

	public Result ResolveApplicationControlPath(ref LibHac.Fs.Path outPath, out ContentAttributes outContentAttributes, LibHac.Ncm.ApplicationId applicationId, StorageId storageId)
	{
		UnsafeHelpers.SkipParamInit<ContentAttributes>(out outContentAttributes);
		Result locationResolver = GetLocationResolver(out var resolver, storageId);
		if (locationResolver.IsFailure())
		{
			return locationResolver.Miss();
		}
		locationResolver = resolver.ResolveApplicationControlPath(out var path, applicationId);
		if (locationResolver.IsFailure())
		{
			return locationResolver.Miss();
		}
		outContentAttributes = ContentAttributes.None;
		return SetUpFsPath(ref outPath, ref path).Ret();
	}

	public Result ResolveApplicationHtmlDocumentPath(out bool outIsDirectory, ref LibHac.Fs.Path outPath, out ContentAttributes outContentAttributes, ulong applicationId, StorageId storageId)
	{
		UnsafeHelpers.SkipParamInit<bool, ContentAttributes>(out outIsDirectory, out outContentAttributes);
		Result locationResolver = GetLocationResolver(out var resolver, storageId);
		if (locationResolver.IsFailure())
		{
			return locationResolver.Miss();
		}
		locationResolver = resolver.ResolveApplicationHtmlDocumentPath(out var path, new ProgramId(applicationId));
		if (locationResolver.IsFailure())
		{
			return locationResolver.Miss();
		}
		outContentAttributes = ContentAttributes.None;
		outIsDirectory = PathUtility.IsDirectoryPath(_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array768<byte>, byte>(in path.Value, 768));
		return SetUpFsPath(ref outPath, ref path).Ret();
	}

	public Result ResolveProgramPath(out bool outIsDirectory, ref LibHac.Fs.Path outPath, out ContentAttributes outContentAttributes, ulong programId, StorageId storageId)
	{
		UnsafeHelpers.SkipParamInit<bool, ContentAttributes>(out outIsDirectory, out outContentAttributes);
		Result locationResolver = GetLocationResolver(out var resolver, storageId);
		if (locationResolver.IsFailure())
		{
			return locationResolver.Miss();
		}
		locationResolver = resolver.ResolveProgramPath(out var path, new ProgramId(programId));
		if (locationResolver.IsFailure())
		{
			return locationResolver.Miss();
		}
		outContentAttributes = ContentAttributes.None;
		outIsDirectory = PathUtility.IsDirectoryPath(_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array768<byte>, byte>(in path.Value, 768));
		return SetUpFsPath(ref outPath, ref path).Ret();
	}

	public Result ResolveRomPath(out bool outIsDirectory, ref LibHac.Fs.Path outPath, out ContentAttributes outContentAttributes, ulong programId, StorageId storageId)
	{
		UnsafeHelpers.SkipParamInit<bool, ContentAttributes>(out outIsDirectory, out outContentAttributes);
		Result locationResolver = GetLocationResolver(out var resolver, storageId);
		if (locationResolver.IsFailure())
		{
			return locationResolver.Miss();
		}
		locationResolver = resolver.ResolveProgramPathForDebug(out var path, new ProgramId(programId));
		if (locationResolver.IsFailure())
		{
			return locationResolver.Miss();
		}
		outContentAttributes = ContentAttributes.None;
		outIsDirectory = PathUtility.IsDirectoryPath(_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<Array768<byte>, byte>(in path.Value, 768));
		return SetUpFsPath(ref outPath, ref path).Ret();
	}

	public Result ResolveAddOnContentPath(ref LibHac.Fs.Path outPath, out ContentAttributes outContentAttributes, ref LibHac.Fs.Path outPatchPath, out ContentAttributes outPatchContentAttributes, DataId dataId)
	{
		UnsafeHelpers.SkipParamInit<ContentAttributes, ContentAttributes>(out outContentAttributes, out outPatchContentAttributes);
		Result addOnContentLocationResolver = GetAddOnContentLocationResolver(out var resolver);
		if (addOnContentLocationResolver.IsFailure())
		{
			return addOnContentLocationResolver.Miss();
		}
		addOnContentLocationResolver = resolver.GetRegisteredAddOnContentPaths(out var outPath2, out var outPatchPath2, dataId);
		if (addOnContentLocationResolver.IsFailure())
		{
			return addOnContentLocationResolver.Miss();
		}
		outContentAttributes = ContentAttributes.None;
		if (_003CPrivateImplementationDetails_003E.InlineArrayFirstElementRef<Array768<byte>, byte>(ref outPatchPath2.Value) != 0)
		{
			addOnContentLocationResolver = SetUpFsPath(ref outPath, ref outPatchPath2);
			if (addOnContentLocationResolver.IsFailure())
			{
				return addOnContentLocationResolver.Miss();
			}
			addOnContentLocationResolver = SetUpFsPath(ref outPatchPath, ref outPath2);
			if (addOnContentLocationResolver.IsFailure())
			{
				return addOnContentLocationResolver.Miss();
			}
			outPatchContentAttributes = ContentAttributes.None;
		}
		else
		{
			addOnContentLocationResolver = SetUpFsPath(ref outPath, ref outPath2);
			if (addOnContentLocationResolver.IsFailure())
			{
				return addOnContentLocationResolver.Miss();
			}
		}
		return Result.Success;
	}

	public Result ResolveDataPath(ref LibHac.Fs.Path outPath, out ContentAttributes outContentAttributes, DataId dataId, StorageId storageId)
	{
		UnsafeHelpers.SkipParamInit<ContentAttributes>(out outContentAttributes);
		if (storageId == StorageId.None)
		{
			return ResultFs.InvalidAlignment.Log();
		}
		Result locationResolver = GetLocationResolver(out var resolver, storageId);
		if (locationResolver.IsFailure())
		{
			return locationResolver.Miss();
		}
		locationResolver = resolver.ResolveDataPath(out var path, dataId);
		if (locationResolver.IsFailure())
		{
			return locationResolver.Miss();
		}
		outContentAttributes = ContentAttributes.None;
		return SetUpFsPath(ref outPath, ref path).Ret();
	}

	public Result ResolveRegisteredProgramPath(ref LibHac.Fs.Path outPath, out ContentAttributes outContentAttributes, ulong id)
	{
		UnsafeHelpers.SkipParamInit<ContentAttributes>(out outContentAttributes);
		RegisteredLocationResolver resolver = null;
		try
		{
			Result registeredLocationResolver = GetRegisteredLocationResolver(out resolver);
			if (registeredLocationResolver.IsFailure())
			{
				return registeredLocationResolver.Miss();
			}
			registeredLocationResolver = resolver.ResolveProgramPath(out var path, new ProgramId(id));
			if (registeredLocationResolver.IsFailure())
			{
				return registeredLocationResolver.Miss();
			}
			outContentAttributes = ContentAttributes.None;
			return SetUpFsPath(ref outPath, ref path).Ret();
		}
		finally
		{
			resolver?.Dispose();
		}
	}

	public Result ResolveRegisteredHtmlDocumentPath(ref LibHac.Fs.Path outPath, out ContentAttributes outContentAttributes, ulong id)
	{
		UnsafeHelpers.SkipParamInit<ContentAttributes>(out outContentAttributes);
		RegisteredLocationResolver resolver = null;
		try
		{
			Result registeredLocationResolver = GetRegisteredLocationResolver(out resolver);
			if (registeredLocationResolver.IsFailure())
			{
				return registeredLocationResolver.Miss();
			}
			registeredLocationResolver = resolver.ResolveHtmlDocumentPath(out var path, new ProgramId(id));
			if (registeredLocationResolver.IsFailure())
			{
				return registeredLocationResolver.Miss();
			}
			outContentAttributes = ContentAttributes.None;
			return SetUpFsPath(ref outPath, ref path).Ret();
		}
		finally
		{
			resolver?.Dispose();
		}
	}

	private static bool IsValidStorageId(StorageId id)
	{
		if (id != StorageId.Host && id != StorageId.GameCard && id != StorageId.BuiltInSystem && id != StorageId.BuiltInUser)
		{
			return id == StorageId.SdCard;
		}
		return true;
	}

	private static int GetResolverIndexFromStorageId(StorageId id)
	{
		return id switch
		{
			StorageId.BuiltInSystem => 0, 
			StorageId.BuiltInUser => 1, 
			StorageId.Host => 2, 
			StorageId.SdCard => 3, 
			StorageId.GameCard => 4, 
			_ => -1, 
		};
	}
}
