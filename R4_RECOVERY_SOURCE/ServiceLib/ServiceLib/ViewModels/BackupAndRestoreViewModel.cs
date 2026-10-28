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
using ReactiveUI.SourceGenerators;
using ServiceLib.Base;
using ServiceLib.Common;
using ServiceLib.Handler;
using ServiceLib.Helper;
using ServiceLib.Manager;
using ServiceLib.Models.Configs;
using ServiceLib.Resx;

namespace ServiceLib.ViewModels;

public class BackupAndRestoreViewModel : MyReactiveObject
{
	private readonly string _guiConfigs = "guiConfigs";

	[CompilerGenerated]
	private string _003COperationMsg_003Ek__BackingField = string.Empty;

	[CompilerGenerated]
	private WebDavItem _003CSelectedSource_003Ek__BackingField;

	private static string BackupFileName => $"backup_{DateTime.Now:yyyyMMddHHmmss}.zip";

	public ReactiveCommand<RxVoid, RxVoid> RemoteBackupCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> RemoteRestoreCmd { get; }

	public ReactiveCommand<RxVoid, RxVoid> WebDavCheckCmd { get; }

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public WebDavItem SelectedSource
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

	[Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string OperationMsg
	{
		get
		{
			return _003COperationMsg_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003COperationMsg_003Ek__BackingField, value, "OperationMsg");
		}
	}

	public BackupAndRestoreViewModel()
	{
		MyReactiveObject._config = AppManager.Instance.Config;
		WebDavCheckCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await WebDavCheck();
		});
		RemoteBackupCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await RemoteBackup();
		});
		RemoteRestoreCmd = ReactiveCommand.CreateFromTask((Func<Task>)async delegate
		{
			await RemoteRestore();
		});
		SelectedSource = JsonUtils.DeepCopy(MyReactiveObject._config.WebDavItem);
	}

	private void DisplayOperationMsg(string msg = "")
	{
		OperationMsg = msg;
	}

	private async Task WebDavCheck()
	{
		DisplayOperationMsg();
		MyReactiveObject._config.WebDavItem = SelectedSource;
		await ConfigHandler.SaveConfig(MyReactiveObject._config);
		if (await WebDavManager.Instance.CheckConnection())
		{
			DisplayOperationMsg(ResUI.OperationSuccess);
		}
		else
		{
			DisplayOperationMsg(WebDavManager.Instance.GetLastError());
		}
	}

	private async Task RemoteBackup()
	{
		DisplayOperationMsg();
		string fileName = Utils.GetBackupPath(BackupFileName);
		if (await CreateZipFileFromDirectory(fileName) && await WebDavManager.Instance.PutFile(fileName))
		{
			DisplayOperationMsg(ResUI.OperationSuccess);
		}
		else
		{
			DisplayOperationMsg(WebDavManager.Instance.GetLastError());
		}
	}

	private async Task RemoteRestore()
	{
		DisplayOperationMsg();
		string fileName = Utils.GetTempPath(Utils.GetGuid());
		if (await WebDavManager.Instance.GetRawFile(fileName))
		{
			await LocalRestore(fileName);
		}
		else
		{
			DisplayOperationMsg(WebDavManager.Instance.GetLastError());
		}
	}

	public async Task<bool> LocalBackup(string fileName)
	{
		DisplayOperationMsg();
		bool num = await CreateZipFileFromDirectory(fileName);
		if (num)
		{
			DisplayOperationMsg(ResUI.OperationSuccess);
		}
		else
		{
			DisplayOperationMsg(WebDavManager.Instance.GetLastError());
		}
		return num;
	}

	public async Task LocalRestore(string fileName)
	{
		DisplayOperationMsg();
		if (fileName.IsNullOrEmpty() || !File.Exists(fileName))
		{
			return;
		}
		List<string> filesFromZip = FileUtils.GetFilesFromZip(fileName);
		if (filesFromZip == null || !filesFromZip.Any((string t) => t.Contains(_guiConfigs)))
		{
			DisplayOperationMsg(ResUI.LocalRestoreInvalidZipTips);
			return;
		}
		string backupPath = Utils.GetBackupPath(BackupFileName);
		if (await CreateZipFileFromDirectory(backupPath))
		{
			await AppManager.Instance.AppExitAsync(needShutdown: false);
			await SQLiteHelper.Instance.DisposeDbConnectionAsync();
			string configPath = Utils.GetConfigPath();
			FileUtils.ZipExtractToFile(fileName, configPath, "");
			string upgradeFileName;
			if (Utils.IsWindows())
			{
				ProcUtils.RebootAsAdmin(blAdmin: false);
			}
			else if (Utils.UpgradeAppExists(out upgradeFileName))
			{
				ProcUtils.ProcessStart(upgradeFileName, "rebootas", Utils.StartupPath());
			}
			AppManager.Instance.Shutdown(byUser: true);
		}
		else
		{
			DisplayOperationMsg(WebDavManager.Instance.GetLastError());
		}
	}

	private async Task<bool> CreateZipFileFromDirectory(string fileName)
	{
		if (fileName.IsNullOrEmpty())
		{
			return false;
		}
		string configPath = Utils.GetConfigPath();
		string tempPath = Utils.GetTempPath($"v2rayN_{DateTime.Now:yyyyMMddHHmmss}");
		string destinationDir = Path.Combine(tempPath, _guiConfigs);
		FileUtils.CopyDirectory(configPath, destinationDir, recursive: false, overwrite: true, "");
		bool result = FileUtils.CreateFromDirectory(tempPath, fileName);
		Directory.Delete(tempPath, recursive: true);
		return await Task.FromResult(result);
	}
}
