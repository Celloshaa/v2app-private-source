using ReactiveUI.Primitives;
using ServiceLib.Enums;
using ServiceLib.Models.Dto;

namespace ServiceLib.Events;

public static class AppEvents
{
	public static readonly EventChannel<RxVoid> AddServerViaClipboardRequested = new EventChannel<RxVoid>();

	public static readonly EventChannel<bool> HasUpdateNotified = new EventChannel<bool>();

	public static readonly EventChannel<ServerSpeedItem> DispatcherStatisticsRequested = new EventChannel<ServerSpeedItem>();

	public static readonly EventChannel<string> SendSnackMsgRequested = new EventChannel<string>();

	public static readonly EventChannel<string> SendMsgViewRequested = new EventChannel<string>();

	public static readonly EventChannel<RxVoid> AppExitRequested = new EventChannel<RxVoid>();

	public static readonly EventChannel<bool> ShutdownRequested = new EventChannel<bool>();

	public static readonly EventChannel<ESysProxyType> SysProxyChangeRequested = new EventChannel<ESysProxyType>();
}
