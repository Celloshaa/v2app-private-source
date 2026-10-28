using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ReactiveUI;
using ReactiveUI.Primitives;
using ServiceLib.Base;
using ServiceLib.Common;
using ServiceLib.Enums;
using ServiceLib.Handler;
using ServiceLib.Manager;
using ServiceLib.Models.Configs;
using ServiceLib.Resx;

namespace ServiceLib.ViewModels;

public class GlobalHotkeySettingViewModel : MyReactiveObject, ICloseable
{
	private readonly List<KeyEventItem> _globalHotkeys;

	public ReactiveCommand<RxVoid, RxVoid> SaveCmd { get; }

	public event EventHandler? RequestClose;

	public GlobalHotkeySettingViewModel()
	{
		MyReactiveObject._config = AppManager.Instance.Config;
		_globalHotkeys = JsonUtils.DeepCopy(MyReactiveObject._config.GlobalHotkeys);
		SaveCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await SaveSettingAsync();
		});
	}

	public KeyEventItem GetKeyEventItem(EGlobalHotkey eg)
	{
		KeyEventItem keyEventItem = _globalHotkeys.FirstOrDefault((KeyEventItem it) => it.EGlobalHotkey == eg);
		if (keyEventItem != null)
		{
			return keyEventItem;
		}
		keyEventItem = new KeyEventItem
		{
			EGlobalHotkey = eg,
			Control = false,
			Alt = false,
			Shift = false,
			KeyCode = null
		};
		_globalHotkeys.Add(keyEventItem);
		return keyEventItem;
	}

	public void ResetKeyEventItem()
	{
		_globalHotkeys.Clear();
	}

	private async Task SaveSettingAsync()
	{
		MyReactiveObject._config.GlobalHotkeys = _globalHotkeys;
		if (await ConfigHandler.SaveConfig(MyReactiveObject._config) == 0)
		{
			this.RequestClose?.Invoke(this, EventArgs.Empty);
		}
		else
		{
			NoticeManager.Instance.Enqueue(ResUI.OperationFailed);
		}
	}
}
