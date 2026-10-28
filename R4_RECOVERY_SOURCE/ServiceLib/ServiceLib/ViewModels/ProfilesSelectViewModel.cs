using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using ReactiveUI;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Extensions;
using ReactiveUI.Primitives.Signals;
using ReactiveUI.SourceGenerators;
using ServiceLib.Base;
using ServiceLib.Common;
using ServiceLib.Enums;
using ServiceLib.Manager;
using ServiceLib.Models.Dto;
using ServiceLib.Models.Entities;
using ServiceLib.Resx;

namespace ServiceLib.ViewModels;

public class ProfilesSelectViewModel : MyReactiveObject, ICloseable
{
	private string _serverFilter = string.Empty;

	private readonly Dictionary<string, bool> _dicHeaderSort = new Dictionary<string, bool>();

	private string _subIndexId = string.Empty;

	[CompilerGenerated]
	private ProfileItemModel _003CSelectedProfile_003Ek__BackingField;

	[CompilerGenerated]
	private SubItem _003CSelectedSub_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CServerFilter_003Ek__BackingField;

	[CompilerGenerated]
	private List<EConfigType> _003CFilterConfigTypes_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CFilterExclude_003Ek__BackingField;

	[CompilerGenerated]
	private bool _003CMultiSelect_003Ek__BackingField;

	public Interaction<RxVoid, RxVoid> ProfilesFocusInteraction { get; } = new Interaction<RxVoid, RxVoid>();

	public ReactiveCommand<RxVoid, RxVoid> SaveCmd { get; }

	public BulkObservableCollection<ProfileItemModel> ProfileItems { get; } = new BulkObservableCollection<ProfileItemModel>();

	public BulkObservableCollection<SubItem> SubItems { get; } = new BulkObservableCollection<SubItem>();

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public ProfileItemModel SelectedProfile
	{
		get
		{
			return _003CSelectedProfile_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CSelectedProfile_003Ek__BackingField, value, "SelectedProfile");
		}
	}

	public IList<ProfileItemModel> SelectedProfiles { get; set; }

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public SubItem SelectedSub
	{
		get
		{
			return _003CSelectedSub_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CSelectedSub_003Ek__BackingField, value, "SelectedSub");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string ServerFilter
	{
		get
		{
			return _003CServerFilter_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CServerFilter_003Ek__BackingField, value, "ServerFilter");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public List<EConfigType> FilterConfigTypes
	{
		get
		{
			return _003CFilterConfigTypes_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CFilterConfigTypes_003Ek__BackingField, value, "FilterConfigTypes");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool FilterExclude
	{
		get
		{
			return _003CFilterExclude_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CFilterExclude_003Ek__BackingField, value, "FilterExclude");
		}
	}

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool MultiSelect
	{
		get
		{
			return _003CMultiSelect_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CMultiSelect_003Ek__BackingField, value, "MultiSelect");
		}
	}

	public event EventHandler? RequestClose;

	public ProfilesSelectViewModel()
	{
		MyReactiveObject._config = AppManager.Instance.Config;
		_subIndexId = MyReactiveObject._config.SubIndexId ?? string.Empty;
		SaveCmd = ReactiveCommand.Create(delegate
		{
			SelectFinish();
		});
		(from y in this.WhenAnyValue((ProfilesSelectViewModel x) => x.SelectedSub)
			where y != null && !y.Remarks.IsNullOrEmpty() && _subIndexId != y.Id
			select y).SubscribeAsync(async delegate
		{
			await SubSelectedChangedAsync();
		});
		(from y in this.WhenAnyValue((ProfilesSelectViewModel x) => x.ServerFilter)
			where y != null && _serverFilter != y
			select y).SubscribeAsync(async delegate
		{
			await ServerFilterChanged();
		});
		this.WhenAnyValue((ProfilesSelectViewModel x) => x.FilterExclude).Skip(1).SubscribeAsync(async delegate
		{
			await RefreshServers();
		});
		this.WhenAnyValue((ProfilesSelectViewModel x) => x.FilterConfigTypes).Skip(1).SubscribeAsync(async delegate
		{
			await RefreshServers();
		});
		Init();
	}

	private async Task Init()
	{
		SelectedProfile = new ProfileItemModel();
		SelectedSub = new SubItem();
		try
		{
			FilterExclude = false;
			FilterConfigTypes = Enum.GetValues<EConfigType>().ToList();
		}
		catch
		{
			FilterConfigTypes = new List<EConfigType>();
		}
		await RefreshSubscriptions();
		await RefreshServers();
	}

	public bool CanOk()
	{
		if (SelectedProfile != null)
		{
			return !SelectedProfile.IndexId.IsNullOrEmpty();
		}
		return false;
	}

	public bool SelectFinish()
	{
		if (!CanOk())
		{
			return false;
		}
		this.RequestClose?.Invoke(this, EventArgs.Empty);
		return true;
	}

	private async Task SubSelectedChangedAsync()
	{
		_subIndexId = SelectedSub?.Id;
		await RefreshServers();
		await ProfilesFocusInteraction.HandleSafe(RxVoid.Default, default(RxVoid), "SubSelectedChangedAsync", "/root/vpn-compat-zapret-lab/.workspace/upstreams/v2rayN/.workspace/forks/v2rayN/v2rayN/ServiceLib/ViewModels/ProfilesSelectViewModel.cs", 135);
	}

	private async Task ServerFilterChanged()
	{
		_serverFilter = ServerFilter;
		if (_serverFilter.IsNullOrEmpty())
		{
			await RefreshServers();
		}
	}

	public async Task RefreshServers()
	{
		await Signal.FromAsync((Func<Task<RxVoid>>)async delegate
		{
			await RefreshServersBiz();
			return RxVoid.Default;
		}).SubscribeOn(RxSchedulers.MainThreadScheduler).ToTask();
	}

	private async Task RefreshServersBiz()
	{
		List<ProfileItemModel> list = await GetProfileItemsEx(_subIndexId, _serverFilter);
		ProfileItems.ReplaceRange(list);
		if (list.Count > 0)
		{
			ProfileItemModel profileItemModel = list.FirstOrDefault((ProfileItemModel t) => t.IndexId == MyReactiveObject._config.IndexId);
			SelectedProfile = profileItemModel ?? list.First();
		}
	}

	private async Task RefreshSubscriptions()
	{
		List<SubItem> list = await AppManager.Instance.SubItems();
		list.Insert(0, new SubItem
		{
			Remarks = ResUI.AllGroupServers
		});
		SubItems.ReplaceRange(list);
		SelectedSub = (MyReactiveObject._config.SubIndexId.IsNotEmpty() ? list.FirstOrDefault((SubItem t) => t.Id == MyReactiveObject._config.SubIndexId) : null) ?? list.FirstOrDefault();
	}

	private async Task<List<ProfileItemModel>?> GetProfileItemsEx(string subid, string filter)
	{
		List<ProfileItemModel> lstModel = (from t in (from t in await AppManager.Instance.ProfileModels(_subIndexId, filter)
				join t3 in await ProfileExManager.Instance.GetProfileExs() on t.IndexId equals t3.IndexId into t3b
				select new { t, t3b }).SelectMany(_003C_003Eh__TransparentIdentifier0 => _003C_003Eh__TransparentIdentifier0.t3b.DefaultIfEmpty(), (_003C_003Eh__TransparentIdentifier0, ProfileExItem t33) =>
			{
				ProfileItemModel obj = new ProfileItemModel
				{
					IndexId = _003C_003Eh__TransparentIdentifier0.t.IndexId,
					ConfigType = _003C_003Eh__TransparentIdentifier0.t.ConfigType,
					Remarks = _003C_003Eh__TransparentIdentifier0.t.Remarks,
					Address = _003C_003Eh__TransparentIdentifier0.t.Address,
					Port = _003C_003Eh__TransparentIdentifier0.t.Port,
					Network = _003C_003Eh__TransparentIdentifier0.t.Network,
					StreamSecurity = _003C_003Eh__TransparentIdentifier0.t.StreamSecurity,
					Subid = _003C_003Eh__TransparentIdentifier0.t.Subid,
					SubRemarks = _003C_003Eh__TransparentIdentifier0.t.SubRemarks,
					IsActive = (_003C_003Eh__TransparentIdentifier0.t.IndexId == MyReactiveObject._config.IndexId),
					Sort = (t33?.Sort ?? 0),
					Delay = (t33?.Delay ?? 0),
					Speed = (t33?.Speed ?? 0m)
				};
				obj.DelayVal = ((t33 == null || t33.Delay != 0) ? $"{t33?.Delay}" : string.Empty);
				obj.SpeedVal = ((t33 != null && t33.Speed > default(decimal)) ? $"{t33?.Speed}" : (t33?.Message ?? string.Empty));
				obj.IpInfo = t33?.IpInfo ?? string.Empty;
				return obj;
			})
			orderby t.Sort
			select t).ToList();
		List<EConfigType> filterConfigTypes = FilterConfigTypes;
		if (filterConfigTypes != null && filterConfigTypes.Count > 0)
		{
			lstModel = ((!FilterExclude) ? lstModel.Where((ProfileItemModel t) => FilterConfigTypes.Contains(t.ConfigType)).ToList() : lstModel.Where((ProfileItemModel t) => !FilterConfigTypes.Contains(t.ConfigType)).ToList());
		}
		return lstModel;
	}

	public async Task<ProfileItem?> GetProfileItem()
	{
		if (string.IsNullOrEmpty(SelectedProfile?.IndexId))
		{
			return null;
		}
		string indexId = SelectedProfile.IndexId;
		ProfileItem profileItem = await AppManager.Instance.GetProfileItem(indexId);
		if (profileItem == null)
		{
			NoticeManager.Instance.Enqueue(ResUI.PleaseSelectServer);
			return null;
		}
		return profileItem;
	}

	public async Task<List<ProfileItem>?> GetProfileItems()
	{
		if (SelectedProfiles == null || SelectedProfiles.Count == 0)
		{
			return null;
		}
		List<ProfileItem> list = await AppManager.Instance.GetProfileItemsOrderedByIndexIds(SelectedProfiles.Select((ProfileItemModel sp) => sp?.IndexId));
		if (list.Count == 0)
		{
			NoticeManager.Instance.Enqueue(ResUI.PleaseSelectServer);
			return null;
		}
		return list;
	}

	public void SortServer(string colName)
	{
		if (colName.IsNullOrEmpty())
		{
			return;
		}
		PropertyInfo prop = typeof(ProfileItemModel).GetProperty(colName);
		if (prop == null)
		{
			return;
		}
		_dicHeaderSort.TryAdd(colName, value: true);
		bool flag = _dicHeaderSort[colName];
		Comparer<object> comparer = Comparer<object>.Create(delegate(object? a, object? b)
		{
			if (a == b)
			{
				return 0;
			}
			if (a == null)
			{
				return -1;
			}
			if (b == null)
			{
				return 1;
			}
			return (a.GetType() == b.GetType() && a is IComparable comparable) ? comparable.CompareTo(b) : string.Compare(a.ToString(), b.ToString(), StringComparison.OrdinalIgnoreCase);
		});
		List<ProfileItemModel> collection = (flag ? ProfileItems.OrderBy<ProfileItemModel, object>(KeySelector, comparer) : ProfileItems.OrderByDescending<ProfileItemModel, object>(KeySelector, comparer)).ToList();
		ProfileItems.ReplaceRange(collection);
		_dicHeaderSort[colName] = !flag;
		object? KeySelector(ProfileItemModel x)
		{
			return prop.GetValue(x);
		}
	}

	public void SetConfigTypeFilter(IEnumerable<EConfigType> types, bool exclude = false)
	{
		FilterConfigTypes = types?.Distinct().ToList() ?? new List<EConfigType>();
		FilterExclude = exclude;
	}
}
