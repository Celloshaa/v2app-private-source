using System;
using System.CodeDom.Compiler;
using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Text;
using ReactiveUI;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using ReactiveUI.Primitives.Signals;
using ReactiveUI.SourceGenerators;
using ServiceLib.Base;
using ServiceLib.Common;
using ServiceLib.Events;
using ServiceLib.Manager;

namespace ServiceLib.ViewModels;

public class MsgViewModel : MyReactiveObject
{
	private readonly ConcurrentQueue<string> _queueMsg = new ConcurrentQueue<string>();

	private volatile bool _lastMsgFilterNotAvailable;

	[CompilerGenerated]
	private string _003CMsgFilter_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CAutoRefresh_003Ek__BackingField;

	public Interaction<string, RxVoid> ShowMsgInteraction { get; } = new Interaction<string, RxVoid>();

	public int NumMaxMsg => 500;

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string MsgFilter
	{
		get
		{
			return _003CMsgFilter_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CMsgFilter_003Ek__BackingField, value, "MsgFilter");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool AutoRefresh
	{
		get
		{
			return _003CAutoRefresh_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CAutoRefresh_003Ek__BackingField, value, "AutoRefresh");
		}
	}

	public MsgViewModel()
	{
		MyReactiveObject._config = AppManager.Instance.Config;
		MsgFilter = MyReactiveObject._config.MsgUIItem.MainMsgFilter ?? string.Empty;
		AutoRefresh = MyReactiveObject._config.MsgUIItem.AutoRefresh ?? true;
		this.WhenAnyValue((MsgViewModel x) => x.MsgFilter).Subscribe(delegate
		{
			DoMsgFilter();
		});
		this.WhenAnyValue((MsgViewModel x) => x.AutoRefresh).Subscribe(delegate
		{
			MyReactiveObject._config.MsgUIItem.AutoRefresh = AutoRefresh;
		});
		AppEvents.SendMsgViewRequested.AsObservable().Subscribe(EnqueueQueueMsg);
		this.WhenActivated(delegate(MultipleDisposable disposables)
		{
			(from _ in Signal.Every(TimeSpan.FromSeconds(1L))
				where AutoRefresh && AppManager.Instance.ShowInTaskbar
				select _).ObserveOn(RxSchedulers.MainThreadScheduler).Subscribe(delegate
			{
				FlushQueueToView();
			}).DisposeWith(disposables);
		});
	}

	private void FlushQueueToView()
	{
		if (AutoRefresh && !_queueMsg.IsEmpty && AppManager.Instance.ShowInTaskbar)
		{
			StringBuilder stringBuilder = new StringBuilder();
			string result;
			while (_queueMsg.TryDequeue(out result))
			{
				stringBuilder.Append(result);
			}
			if (stringBuilder.Length > 0)
			{
				ShowMsgInteraction.HandleSafe(stringBuilder.ToString(), default(RxVoid), "FlushQueueToView", "/root/vpn-compat-zapret-lab/.workspace/upstreams/v2rayN/.workspace/forks/v2rayN/v2rayN/ServiceLib/ViewModels/MsgViewModel.cs", 64).Subscribe();
			}
		}
	}

	private void EnqueueQueueMsg(string msg)
	{
		if (string.IsNullOrEmpty(msg))
		{
			return;
		}
		if (MsgFilter.IsNotEmpty() && !_lastMsgFilterNotAvailable)
		{
			try
			{
				if (!Utils.IsRegexMatch(msg, MsgFilter))
				{
					return;
				}
			}
			catch (Exception ex)
			{
				EnqueueWithLimit(ex.Message);
				_lastMsgFilterNotAvailable = true;
			}
		}
		string item = (msg.EndsWith(Environment.NewLine) ? msg : (msg + Environment.NewLine));
		EnqueueWithLimit(item);
	}

	private void EnqueueWithLimit(string item)
	{
		_queueMsg.Enqueue(item);
		while (_queueMsg.Count > NumMaxMsg)
		{
			_queueMsg.TryDequeue(out string _);
		}
	}

	private void DoMsgFilter()
	{
		MyReactiveObject._config.MsgUIItem.MainMsgFilter = MsgFilter;
		_lastMsgFilterNotAvailable = false;
	}
}
