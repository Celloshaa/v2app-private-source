using System;
using System.CodeDom.Compiler;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Markup;
using ReactiveUI;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using ServiceLib.ViewModels;
using v2rayN.Common;

namespace v2rayN.Views;

public class BackupAndRestoreView : ReactiveUserControl<BackupAndRestoreViewModel>, IComponentConnector
{
	internal TextBlock txtMsg;

	internal Button menuLocalBackup;

	internal Button menuLocalRestore;

	internal TextBox txtWebDavUrl;

	internal TextBox txtWebDavUserName;

	internal TextBox txtWebDavPassword;

	internal TextBox txtWebDavDirName;

	internal Button menuWebDavCheck;

	internal Button menuRemoteBackup;

	internal Button menuRemoteRestore;

	private bool _contentLoaded;

	public BackupAndRestoreView()
	{
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Expected O, but got Unknown
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Expected O, but got Unknown
		InitializeComponent();
		((ButtonBase)menuLocalBackup).Click += new RoutedEventHandler(MenuLocalBackup_Click);
		((ButtonBase)menuLocalRestore).Click += new RoutedEventHandler(MenuLocalRestore_Click);
		this.WhenActivated<BackupAndRestoreView>((Action<MultipleDisposable>)delegate(MultipleDisposable disposables)
		{
			this.Bind(base.ViewModel, (BackupAndRestoreViewModel vm) => vm.OperationMsg, (BackupAndRestoreView v) => v.txtMsg.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (BackupAndRestoreViewModel vm) => vm.SelectedSource.Url, (BackupAndRestoreView v) => v.txtWebDavUrl.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (BackupAndRestoreViewModel vm) => vm.SelectedSource.UserName, (BackupAndRestoreView v) => v.txtWebDavUserName.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (BackupAndRestoreViewModel vm) => vm.SelectedSource.Password, (BackupAndRestoreView v) => v.txtWebDavPassword.Text).DisposeWith(disposables);
			this.Bind(base.ViewModel, (BackupAndRestoreViewModel vm) => vm.SelectedSource.DirName, (BackupAndRestoreView v) => v.txtWebDavDirName.Text).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (BackupAndRestoreViewModel vm) => vm.WebDavCheckCmd, (BackupAndRestoreView v) => v.menuWebDavCheck).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (BackupAndRestoreViewModel vm) => vm.RemoteBackupCmd, (BackupAndRestoreView v) => v.menuRemoteBackup).DisposeWith(disposables);
			this.BindCommand(base.ViewModel, (BackupAndRestoreViewModel vm) => vm.RemoteRestoreCmd, (BackupAndRestoreView v) => v.menuRemoteRestore).DisposeWith(disposables);
		});
	}

	private void MenuLocalBackup_Click(object sender, RoutedEventArgs e)
	{
		if (UI.SaveFileDialog(out string fileName, "Zip|*.zip") == true)
		{
			base.ViewModel?.LocalBackup(fileName);
		}
	}

	private void MenuLocalRestore_Click(object sender, RoutedEventArgs e)
	{
		if (UI.OpenFileDialog(out string fileName, "Zip|*.zip|All|*.*") == true)
		{
			base.ViewModel?.LocalRestore(fileName);
		}
	}

	[DebuggerNonUserCode]
	[GeneratedCode("PresentationBuildTasks", "10.0.13.0")]
	public void InitializeComponent()
	{
		if (!_contentLoaded)
		{
			_contentLoaded = true;
			Uri uri = new Uri("/v2rayN;component/views/backupandrestoreview.xaml", UriKind.Relative);
			Application.LoadComponent((object)this, uri);
		}
	}

	[DebuggerNonUserCode]
	[GeneratedCode("PresentationBuildTasks", "10.0.13.0")]
	[EditorBrowsable(EditorBrowsableState.Never)]
	void IComponentConnector.Connect(int connectionId, object target)
	{
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Expected O, but got Unknown
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Expected O, but got Unknown
		//IL_0051: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Expected O, but got Unknown
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0068: Expected O, but got Unknown
		//IL_006b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0075: Expected O, but got Unknown
		//IL_0078: Unknown result type (might be due to invalid IL or missing references)
		//IL_0082: Expected O, but got Unknown
		//IL_0085: Unknown result type (might be due to invalid IL or missing references)
		//IL_008f: Expected O, but got Unknown
		//IL_0092: Unknown result type (might be due to invalid IL or missing references)
		//IL_009c: Expected O, but got Unknown
		//IL_009f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a9: Expected O, but got Unknown
		//IL_00ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b6: Expected O, but got Unknown
		switch (connectionId)
		{
		case 1:
			txtMsg = (TextBlock)target;
			break;
		case 2:
			menuLocalBackup = (Button)target;
			break;
		case 3:
			menuLocalRestore = (Button)target;
			break;
		case 4:
			txtWebDavUrl = (TextBox)target;
			break;
		case 5:
			txtWebDavUserName = (TextBox)target;
			break;
		case 6:
			txtWebDavPassword = (TextBox)target;
			break;
		case 7:
			txtWebDavDirName = (TextBox)target;
			break;
		case 8:
			menuWebDavCheck = (Button)target;
			break;
		case 9:
			menuRemoteBackup = (Button)target;
			break;
		case 10:
			menuRemoteRestore = (Button)target;
			break;
		default:
			_contentLoaded = true;
			break;
		}
	}
}
