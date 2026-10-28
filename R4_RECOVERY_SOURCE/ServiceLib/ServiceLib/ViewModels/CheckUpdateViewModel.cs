using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using ReactiveUI;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Concurrency;
using ReactiveUI.SourceGenerators;
using ServiceLib.Base;
using ServiceLib.Common;
using ServiceLib.Enums;
using ServiceLib.Events;
using ServiceLib.Handler;
using ServiceLib.Manager;
using ServiceLib.Models.Dto;
using ServiceLib.Resx;
using ServiceLib.Services;

namespace ServiceLib.ViewModels;

public class CheckUpdateViewModel : MyReactiveObject
{
	private const string _geo = "GeoFiles";

	private readonly ECoreType _v2rayN = ECoreType.v2rayN;

	private List<CheckUpdateModel> _lstUpdated = new List<CheckUpdateModel>();

	private static readonly string _tag = "CheckUpdateViewModel";

	[CompilerGenerated]
	private bool _003CEnableUpdateViaProxy_003Ek__BackingField;

	public EventChannel<RxVoid> ReloadRequested { get; } = new EventChannel<RxVoid>();

	public BulkObservableCollection<CheckUpdateModel> CheckUpdateModels { get; } = new BulkObservableCollection<CheckUpdateModel>();

	public ReactiveCommand<RxVoid, RxVoid> CheckUpdateCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> CheckOnlyCmd { get; }

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public bool EnableUpdateViaProxy
	{
		get
		{
			return _003CEnableUpdateViaProxy_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CEnableUpdateViaProxy_003Ek__BackingField, value, "EnableUpdateViaProxy");
		}
	}

	public CheckUpdateViewModel()
	{
		MyReactiveObject._config = AppManager.Instance.Config;
		CheckUpdateCmd = ReactiveCommand.CreateFromTask(CheckUpdate);
		CheckUpdateCmd.ThrownExceptions.Subscribe(delegate(Exception ex)
		{
			Logging.SaveLog(_tag, ex);
			UpdateView(_v2rayN, ex.Message);
		});
		CheckOnlyCmd = ReactiveCommand.CreateFromTask(CheckOnly);
		CheckOnlyCmd.ThrownExceptions.Subscribe(delegate(Exception ex)
		{
			Logging.SaveLog(_tag, ex);
			UpdateView(_v2rayN, ex.Message);
		});
		EnableUpdateViaProxy = MyReactiveObject._config.CheckUpdateItem.UpdateViaProxy;
		this.WhenAnyValue((CheckUpdateViewModel x) => x.EnableUpdateViaProxy).Subscribe(delegate
		{
			OnUpdateViaProxyChanged();
		});
		AppEvents.HasUpdateNotified.AsObservable().ObserveOn(RxSchedulers.MainThreadScheduler).Subscribe(delegate(bool bl)
		{
			RefreshCheckUpdateItems(bl);
		});
		RefreshCheckUpdateItems(hasUpdate: true);
	}

	private void RefreshCheckUpdateItems(bool hasUpdate)
	{
		if (hasUpdate)
		{
			List<CheckUpdateModel> list = (from t in CoreInfoManager.Instance.GetCheckUpdateCoreTypes()
				select GetCheckUpdateModel(t)).ToList();
			list.Add(GetGeoFileCheckUpdateModel());
			CheckUpdateModels.ReplaceRange(list);
		}
	}

	private CheckUpdateModel GetCheckUpdateModel(ECoreType coreType)
	{
		if (coreType == _v2rayN && Utils.IsPackagedInstall())
		{
			return new CheckUpdateModel
			{
				IsSelected = false,
				IsCheckPreRelease = false,
				ShowCheckPreRelease = false,
				CoreType = coreType,
				IsGeoFile = false,
				Remarks = ResUI.menuCheckUpdate + " (" + ResUI.MsgNotSupport + ")"
			};
		}
		AppManager.Instance.LastCheckUpdateResults.TryGetValue(coreType, out string value);
		return new CheckUpdateModel
		{
			IsSelected = (MyReactiveObject._config.CheckUpdateItem.SelectedCoreTypes?.Contains(coreType.ToString()) ?? true),
			IsCheckPreRelease = (MyReactiveObject._config.CheckUpdateItem.CheckPreReleaseCoreTypes?.Contains(coreType.ToString()) ?? false),
			ShowCheckPreRelease = CoreInfoManager.Instance.GetCheckPreRelease(coreType, preRelease: true),
			CoreType = coreType,
			IsGeoFile = false,
			Remarks = (value ?? ResUI.menuCheckUpdate)
		};
	}

	private CheckUpdateModel GetGeoFileCheckUpdateModel()
	{
		return new CheckUpdateModel
		{
			IsSelected = (MyReactiveObject._config.CheckUpdateItem.SelectedCoreTypes?.Contains("GeoFiles") ?? true),
			IsCheckPreRelease = false,
			ShowCheckPreRelease = false,
			CoreType = null,
			IsGeoFile = true,
			Remarks = ResUI.menuCheckUpdate
		};
	}

	private async Task OnUpdateViaProxyChanged()
	{
		if (MyReactiveObject._config.CheckUpdateItem.UpdateViaProxy != EnableUpdateViaProxy)
		{
			MyReactiveObject._config.CheckUpdateItem.UpdateViaProxy = EnableUpdateViaProxy;
			await SaveSelectedCoreTypes();
		}
	}

	private async Task SaveSelectedCoreTypes()
	{
		MyReactiveObject._config.CheckUpdateItem.SelectedCoreTypes = (from t in CheckUpdateModels
			where t.IsSelected == true
			select t.CoreTypeForStorage).ToList();
		MyReactiveObject._config.CheckUpdateItem.CheckPreReleaseCoreTypes = (from t in CheckUpdateModels
			where t.IsCheckPreRelease
			select t.CoreTypeForStorage).ToList();
		await ConfigHandler.SaveConfig(MyReactiveObject._config);
	}

	private async Task CheckOnly()
	{
		await Task.Run((Func<Task?>)CheckOnlyTask);
	}

	private async Task CheckUpdate()
	{
		await Task.Run((Func<Task?>)CheckUpdateTask);
	}

	private async Task CheckOnlyTask()
	{
		await SaveSelectedCoreTypes();
		checked
		{
			for (int k = CheckUpdateModels.Count - 1; k >= 0; k--)
			{
				CheckUpdateModel item = CheckUpdateModels[k];
				if (item.IsSelected == true)
				{
					await UpdateView(item.CoreType, "...");
					if (item.IsGeoFile || !item.CoreType.HasValue)
					{
						await UpdateView(item.CoreType, ResUI.menuCheckOnly + " (" + ResUI.MsgNotSupport + ")");
					}
					else if (!item.CoreType.HasValue)
					{
						await UpdateView(item.CoreType, ResUI.MsgNotSupport);
					}
					else
					{
						UpdateResult updateResult = await new UpdateService(MyReactiveObject._config, async delegate
						{
							await Task.CompletedTask;
						}).CheckHasUpdateOnly(item.CoreType.Value, item.IsCheckPreRelease, EnableUpdateViaProxy);
						if (!updateResult.Success || updateResult.Version == null)
						{
							await UpdateView(item.CoreType, updateResult.Msg);
						}
						else
						{
							await UpdateView(item.CoreType, string.Format(ResUI.MsgCheckUpdateHasNewVersion, item.CoreType, updateResult.Version));
						}
					}
				}
			}
		}
	}

	private async Task CheckUpdateTask()
	{
		_lstUpdated.Clear();
		_lstUpdated = (from x in CheckUpdateModels
			where x.IsSelected == true
			select new CheckUpdateModel
			{
				CoreType = x.CoreType,
				IsGeoFile = x.IsGeoFile
			}).ToList();
		await SaveSelectedCoreTypes();
		checked
		{
			for (int k = CheckUpdateModels.Count - 1; k >= 0; k--)
			{
				CheckUpdateModel item = CheckUpdateModels[k];
				if (item.IsSelected == true)
				{
					await UpdateView(item.CoreType, "...");
					if (item.IsGeoFile)
					{
						await CheckUpdateGeo();
					}
					else if (item.CoreType == _v2rayN)
					{
						if (Utils.IsPackagedInstall())
						{
							await UpdateView(_v2rayN, ResUI.MsgNotSupport);
						}
						else
						{
							await CheckUpdateN(item.IsCheckPreRelease);
						}
					}
					else if (item.CoreType.HasValue)
					{
						await CheckUpdateCore(item, item.IsCheckPreRelease);
					}
				}
			}
			await UpdateFinished();
		}
	}

	private void UpdatedPlusPlus(ECoreType? coreType, string fileName)
	{
		CheckUpdateModel checkUpdateModel = _lstUpdated.FirstOrDefault((CheckUpdateModel x) => x.CoreType == coreType);
		if (checkUpdateModel != null)
		{
			checkUpdateModel.IsFinished = true;
			if (!fileName.IsNullOrEmpty())
			{
				checkUpdateModel.FileName = fileName;
			}
		}
	}

	private async Task CheckUpdateGeo()
	{
		await new UpdateService(MyReactiveObject._config, _updateUI).UpdateGeoFileAll(EnableUpdateViaProxy).ContinueWith(delegate
		{
			UpdatedPlusPlus(null, "");
		});
		async Task _updateUI(bool success, string msg)
		{
			await UpdateView(null, msg);
			if (success)
			{
				UpdatedPlusPlus(null, "");
			}
		}
	}

	private async Task CheckUpdateN(bool preRelease)
	{
		await new UpdateService(MyReactiveObject._config, _updateUI).CheckUpdateGuiN(preRelease, EnableUpdateViaProxy).ContinueWith(delegate
		{
			UpdatedPlusPlus(_v2rayN, "");
		});
		async Task _updateUI(bool success, string msg)
		{
			await UpdateView(_v2rayN, msg);
			if (success)
			{
				await UpdateView(_v2rayN, ResUI.OperationSuccess);
				UpdatedPlusPlus(_v2rayN, msg);
			}
		}
	}

	private async Task CheckUpdateCore(CheckUpdateModel model, bool preRelease)
	{
		if (model.CoreType.HasValue)
		{
			await new UpdateService(MyReactiveObject._config, _updateUI).CheckUpdateCore(model.CoreType.Value, preRelease, EnableUpdateViaProxy).ContinueWith(delegate
			{
				UpdatedPlusPlus(model.CoreType, "");
			});
		}
		async Task _updateUI(bool success, string msg)
		{
			await UpdateView(model.CoreType, msg);
			if (success)
			{
				await UpdateView(model.CoreType, ResUI.MsgUpdateV2rayCoreSuccessfullyMore);
				UpdatedPlusPlus(model.CoreType, msg);
			}
		}
	}

	private async Task UpdateFinished()
	{
		if (_lstUpdated.Count > 0 && _lstUpdated.Count((CheckUpdateModel x) => x.IsFinished == true) == _lstUpdated.Count)
		{
			await UpdateFinishedSub(blReload: false);
			await Task.Delay(2000);
			await UpgradeCore();
			if (_lstUpdated.Any((CheckUpdateModel x) => x.CoreType == _v2rayN && x.IsFinished == true))
			{
				await Task.Delay(1000);
				await UpgradeN();
			}
			await Task.Delay(1000);
			await UpdateFinishedSub(blReload: true);
		}
	}

	private async Task UpdateFinishedSub(bool blReload)
	{
		RxSchedulers.MainThreadScheduler.Schedule((Action)delegate
		{
			UpdateFinishedResult(blReload);
		});
		await Task.CompletedTask;
	}

	public async Task UpdateFinishedResult(bool blReload)
	{
		if (blReload)
		{
			ReloadRequested.Publish();
		}
		else
		{
			await CoreManager.Instance.CoreStop();
		}
	}

	private async Task UpgradeN()
	{
		try
		{
			string text = _lstUpdated.FirstOrDefault((CheckUpdateModel x) => x.CoreType == _v2rayN)?.FileName;
			if (text.IsNullOrEmpty())
			{
				return;
			}
			if (!Utils.UpgradeAppExists(out string upgradeFileName))
			{
				await UpdateView(_v2rayN, ResUI.UpgradeAppNotExistTip);
				NoticeManager.Instance.SendMessageAndEnqueue(ResUI.UpgradeAppNotExistTip);
				Logging.SaveLog("UpgradeApp does not exist");
				return;
			}
			if (ProcUtils.ProcessStart(upgradeFileName, text, Utils.StartupPath()) > 0)
			{
				await AppManager.Instance.AppExitAsync(needShutdown: true);
			}
		}
		catch (Exception ex)
		{
			await UpdateView(_v2rayN, ex.Message);
		}
	}

	private async Task UpgradeCore()
	{
		foreach (CheckUpdateModel item in _lstUpdated)
		{
			if (item.FileName.IsNullOrEmpty() || item.IsGeoFile)
			{
				continue;
			}
			string fileName = item.FileName;
			if (!File.Exists(fileName))
			{
				continue;
			}
			string coreTypeStr = item.CoreType?.ToString() ?? "";
			string toPath = Utils.GetBinPath("", coreTypeStr);
			if (fileName.Contains(".tar.gz"))
			{
				FileUtils.DecompressTarFile(fileName, toPath);
				DirectoryInfo directoryInfo = new DirectoryInfo(toPath);
				if (directoryInfo.Exists)
				{
					DirectoryInfo[] directories = directoryInfo.GetDirectories();
					foreach (DirectoryInfo obj in directories)
					{
						FileUtils.CopyDirectory(obj.FullName, toPath, recursive: false, overwrite: true);
						obj.Delete(recursive: true);
					}
				}
			}
			else if (fileName.Contains(".gz"))
			{
				FileUtils.DecompressFile(fileName, toPath, coreTypeStr);
			}
			else
			{
				FileUtils.ZipExtractToFile(fileName, toPath, "geo");
			}
			if (Utils.IsNonWindows())
			{
				List<string> list = (from u in new DirectoryInfo(toPath).GetFiles()
					select u.FullName).ToList();
				foreach (string item2 in list)
				{
					_ = item2;
					await Utils.SetLinuxChmod(Path.Combine(toPath, coreTypeStr.ToLower()));
				}
			}
			await UpdateView(item.CoreType, ResUI.MsgUpdateV2rayCoreSuccessfully);
			if (File.Exists(fileName))
			{
				File.Delete(fileName);
			}
		}
	}

	private async Task UpdateView(ECoreType? coreType, string msg)
	{
		CheckUpdateModel item = new CheckUpdateModel
		{
			CoreType = coreType,
			IsGeoFile = !coreType.HasValue,
			Remarks = msg
		};
		RxSchedulers.MainThreadScheduler.Schedule((Action)delegate
		{
			UpdateViewResult(item);
		});
		await Task.CompletedTask;
	}

	public async Task UpdateViewResult(CheckUpdateModel model)
	{
		CheckUpdateModel checkUpdateModel = CheckUpdateModels.FirstOrDefault((CheckUpdateModel t) => t.CoreType == model.CoreType && t.IsGeoFile == model.IsGeoFile);
		if (checkUpdateModel != null)
		{
			checkUpdateModel.Remarks = model.Remarks;
			await Task.CompletedTask;
		}
	}
}
