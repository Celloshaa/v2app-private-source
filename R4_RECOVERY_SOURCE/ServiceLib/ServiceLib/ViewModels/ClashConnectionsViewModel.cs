using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using ReactiveUI;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Concurrency;
using ReactiveUI.Primitives.Disposables;
using ReactiveUI.SourceGenerators;
using ServiceLib.Base;
using ServiceLib.Common;
using ServiceLib.Enums;
using ServiceLib.Manager;
using ServiceLib.Models.Dto;

namespace ServiceLib.ViewModels;

public class ClashConnectionsViewModel : MyReactiveObject
{
	[CompilerGenerated]
	private ClashConnectionModel _003CSelectedSource_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CHostFilter_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CAutoRefresh_003Ek__BackingField;

	public BulkObservableCollection<ClashConnectionModel> ConnectionItems { get; } = new BulkObservableCollection<ClashConnectionModel>();

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public ClashConnectionModel SelectedSource
	{
		get
		{
			return _003CSelectedSource_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CSelectedSource_003Ek__BackingField, value, "SelectedSource");
		}
	}

	public ReactiveCommand<RxVoid, RxVoid> ConnectionCloseCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> ConnectionCloseAllCmd { get; }

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string HostFilter
	{
		get
		{
			return _003CHostFilter_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CHostFilter_003Ek__BackingField, value, "HostFilter");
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

	public ClashConnectionsViewModel()
	{
		MyReactiveObject._config = AppManager.Instance.Config;
		AutoRefresh = MyReactiveObject._config.ClashUIItem.ConnectionsAutoRefresh;
		IObservable<bool> canExecute = this.WhenAnyValue((ClashConnectionsViewModel x) => x.SelectedSource, (ClashConnectionModel selectedSource) => selectedSource != null && selectedSource.Id?.IsNotEmpty() == true);
		this.WhenAnyValue((ClashConnectionsViewModel x) => x.AutoRefresh).Subscribe(delegate
		{
			MyReactiveObject._config.ClashUIItem.ConnectionsAutoRefresh = AutoRefresh;
		});
		ConnectionCloseCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await ClashConnectionClose(all: false);
		}, canExecute);
		ConnectionCloseAllCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await ClashConnectionClose(all: true);
		});
		this.WhenActivated(delegate(MultipleDisposable disposables)
		{
			CancellationDisposable cancellationDisposable = new CancellationDisposable();
			cancellationDisposable.DisposeWith(disposables);
			CancellationToken token = cancellationDisposable.Token;
			Task.Run(() => GetClashConnectionsTask(token));
		});
	}

	private async Task GetClashConnections()
	{
		ClashConnections ret = await ClashApiManager.Instance.GetConnections();
		if (!(ret == null))
		{
			RxSchedulers.MainThreadScheduler.Schedule((Action)delegate
			{
				RefreshConnections(ret?.connections);
			});
		}
	}

	public async Task RefreshConnections(List<ConnectionItem>? connections)
	{
		DateTime now = DateTime.Now;
		List<ClashConnectionModel> list = new List<ClashConnectionModel>();
		foreach (ConnectionItem item2 in connections ?? new List<ConnectionItem>())
		{
			if (!(item2.metadata == null))
			{
				string text = (item2.metadata.host.IsNullOrEmpty() ? item2.metadata.destinationIP : item2.metadata.host);
				StringBuilder stringBuilder = new StringBuilder();
				stringBuilder.Append(text);
				StringBuilder stringBuilder2 = stringBuilder;
				StringBuilder stringBuilder3 = stringBuilder2;
				StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(1, 1, stringBuilder2);
				handler.AppendLiteral(":");
				handler.AppendFormatted(item2.metadata.destinationPort);
				stringBuilder3.Append(ref handler);
				if (!string.IsNullOrEmpty(item2.metadata.sniffHost) && text != null && !text.Equals(item2.metadata.sniffHost, StringComparison.OrdinalIgnoreCase))
				{
					stringBuilder2 = stringBuilder;
					StringBuilder stringBuilder4 = stringBuilder2;
					handler = new StringBuilder.AppendInterpolatedStringHandler(3, 1, stringBuilder2);
					handler.AppendLiteral(" (");
					handler.AppendFormatted(item2.metadata.sniffHost);
					handler.AppendLiteral(")");
					stringBuilder4.Append(ref handler);
				}
				string text2 = stringBuilder.ToString();
				if (!HostFilter.IsNotEmpty() || text2.Contains(HostFilter))
				{
					ClashConnectionModel item = new ClashConnectionModel
					{
						Id = item2.id,
						Network = item2.metadata.network,
						Type = item2.metadata.type,
						Host = text2,
						Time = (((now - item2.start).TotalSeconds < 0.0) ? 1.0 : (now - item2.start).TotalSeconds),
						Elapsed = (now - item2.start).ToString("hh\\:mm\\:ss"),
						Chain = item2.rule + " , " + string.Join("->", item2.chains ?? new List<string>()),
						ProcessPath = item2.metadata.processPath
					};
					list.Add(item);
				}
			}
		}
		ConnectionItems.ReplaceRange(list);
		await Task.CompletedTask;
	}

	public async Task ClashConnectionClose(bool all)
	{
		string id = string.Empty;
		if (!all)
		{
			ClashConnectionModel selectedSource = SelectedSource;
			if (string.IsNullOrEmpty(selectedSource?.Id))
			{
				return;
			}
			id = selectedSource.Id;
		}
		await ClashApiManager.Instance.CloseConnection(id);
		await GetClashConnections();
	}

	public async Task GetClashConnectionsTask(CancellationToken token = default(CancellationToken))
	{
		_ = 1;
		try
		{
			int numOfExecuted = 1;
			using PeriodicTimer timer = new PeriodicTimer(TimeSpan.FromSeconds(1L));
			while (await timer.WaitForNextTickAsync(token).ConfigureAwait(continueOnCapturedContext: false))
			{
				numOfExecuted = checked(numOfExecuted + 1);
				if (AutoRefresh && AppManager.Instance.ShowInTaskbar && AppManager.Instance.IsRunningCore(ECoreType.sing_box) && MyReactiveObject._config.ClashUIItem.ConnectionsRefreshInterval > 0 && numOfExecuted % MyReactiveObject._config.ClashUIItem.ConnectionsRefreshInterval == 0)
				{
					await GetClashConnections();
				}
			}
		}
		catch (OperationCanceledException)
		{
		}
		catch (Exception ex2)
		{
			Logging.SaveLog("GetClashConnectionsTask", ex2);
		}
	}
}
