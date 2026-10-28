using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Markup;
using ReactiveUI;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Disposables;
using ServiceLib.Enums;
using ServiceLib.Manager;
using ServiceLib.Models.Configs;
using ServiceLib.ViewModels;
using v2rayN.Base;
using v2rayN.Common;
using v2rayN.Manager;

namespace v2rayN.Views;

public class GlobalHotkeySettingWindow : WindowBase<GlobalHotkeySettingViewModel>, IComponentConnector
{
	private readonly List<object> _textBoxKeyEventItem = new List<object>();

	internal Button btnReset;

	internal Button btnSave;

	internal Button btnCancel;

	internal Grid gridText;

	internal TextBox txtGlobalHotkey0;

	internal TextBox txtGlobalHotkey1;

	internal TextBox txtGlobalHotkey2;

	internal TextBox txtGlobalHotkey3;

	internal TextBox txtGlobalHotkey4;

	private bool _contentLoaded;

	public GlobalHotkeySettingWindow()
	{
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Expected O, but got Unknown
		InitializeComponent();
		((ButtonBase)btnReset).Click += new RoutedEventHandler(btnReset_Click);
		HotkeyManager.Instance.IsPause = true;
		((Window)this).Closing += delegate
		{
			HotkeyManager.Instance.IsPause = false;
		};
		this.WhenActivated<GlobalHotkeySettingWindow>((Action<MultipleDisposable>)delegate(MultipleDisposable disposables)
		{
			this.BindCommand(base.ViewModel, (GlobalHotkeySettingViewModel vm) => vm.SaveCmd, (GlobalHotkeySettingWindow v) => v.btnSave).DisposeWith(disposables);
			BindingData();
		});
		WindowsUtils.SetDarkBorder((Window)(object)this, AppManager.Instance.Config.UiItem.CurrentTheme);
		Init();
	}

	private void Init()
	{
		//IL_0082: Unknown result type (might be due to invalid IL or missing references)
		//IL_008c: Expected O, but got Unknown
		_textBoxKeyEventItem.Add(txtGlobalHotkey0);
		_textBoxKeyEventItem.Add(txtGlobalHotkey1);
		_textBoxKeyEventItem.Add(txtGlobalHotkey2);
		_textBoxKeyEventItem.Add(txtGlobalHotkey3);
		_textBoxKeyEventItem.Add(txtGlobalHotkey4);
		for (int i = 0; i < _textBoxKeyEventItem.Count; i = checked(i + 1))
		{
			object obj = _textBoxKeyEventItem[i];
			TextBox val = (TextBox)((obj is TextBox) ? obj : null);
			if (val != null)
			{
				((FrameworkElement)val).Tag = (EGlobalHotkey)i;
				((UIElement)val).PreviewKeyDown += new KeyEventHandler(TxtGlobalHotkey_PreviewKeyDown);
			}
		}
	}

	private void TxtGlobalHotkey_PreviewKeyDown(object? sender, KeyEventArgs e)
	{
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_0050: Invalid comparison between Unknown and I4
		//IL_0078: Unknown result type (might be due to invalid IL or missing references)
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		//IL_0086: Unknown result type (might be due to invalid IL or missing references)
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		//IL_0099: Unknown result type (might be due to invalid IL or missing references)
		//IL_009f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a1: Invalid comparison between Unknown and I4
		//IL_00a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00af: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b1: Invalid comparison between Unknown and I4
		//IL_00b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c1: Invalid comparison between Unknown and I4
		((RoutedEventArgs)e).Handled = true;
		TextBox val = (TextBox)((sender is TextBox) ? sender : null);
		if (val != null && base.ViewModel != null)
		{
			KeyEventItem keyEventItem = base.ViewModel.GetKeyEventItem((EGlobalHotkey)((FrameworkElement)val).Tag);
			Key[] array = new Key[8];
			RuntimeHelpers.InitializeArray(array, (RuntimeFieldHandle)/*OpCode not supported: LdMemberToken*/);
			Key[] array2 = (Key[])(object)array;
			keyEventItem.KeyCode = (((int)e.Key != 156) ? ((!MemoryExtensions.Contains<Key>(array2, e.Key, null)) ? ((int)e.Key) : 0) : ((!MemoryExtensions.Contains<Key>(array2, e.SystemKey, null)) ? ((int)e.SystemKey) : 0));
			keyEventItem.Alt = (Keyboard.Modifiers & 1) == 1;
			keyEventItem.Control = (Keyboard.Modifiers & 2) == 2;
			keyEventItem.Shift = (Keyboard.Modifiers & 4) == 4;
			val.Text = KeyEventItemToString(keyEventItem);
		}
	}

	private void BindingData()
	{
		foreach (object item2 in _textBoxKeyEventItem)
		{
			TextBox val = (TextBox)((item2 is TextBox) ? item2 : null);
			if (val != null)
			{
				KeyEventItem item = base.ViewModel?.GetKeyEventItem((EGlobalHotkey)((FrameworkElement)val).Tag);
				val.Text = KeyEventItemToString(item);
			}
		}
	}

	private void btnReset_Click(object sender, RoutedEventArgs e)
	{
		base.ViewModel?.ResetKeyEventItem();
		BindingData();
	}

	private string KeyEventItemToString(KeyEventItem? item)
	{
		if (item == null)
		{
			return string.Empty;
		}
		StringBuilder stringBuilder = new StringBuilder();
		if (item.Control)
		{
			StringBuilder stringBuilder2 = stringBuilder;
			StringBuilder stringBuilder3 = stringBuilder2;
			StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(3, 1, stringBuilder2);
			handler.AppendFormatted<ModifierKeys>((ModifierKeys)2);
			handler.AppendLiteral(" + ");
			stringBuilder3.Append(ref handler);
		}
		if (item.Shift)
		{
			StringBuilder stringBuilder2 = stringBuilder;
			StringBuilder stringBuilder4 = stringBuilder2;
			StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(3, 1, stringBuilder2);
			handler.AppendFormatted<ModifierKeys>((ModifierKeys)4);
			handler.AppendLiteral(" + ");
			stringBuilder4.Append(ref handler);
		}
		if (item.Alt)
		{
			StringBuilder stringBuilder2 = stringBuilder;
			StringBuilder stringBuilder5 = stringBuilder2;
			StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(3, 1, stringBuilder2);
			handler.AppendFormatted<ModifierKeys>((ModifierKeys)1);
			handler.AppendLiteral(" + ");
			stringBuilder5.Append(ref handler);
		}
		if (item.KeyCode.HasValue && item.KeyCode.Value != 0)
		{
			StringBuilder stringBuilder2 = stringBuilder;
			StringBuilder stringBuilder6 = stringBuilder2;
			StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(0, 1, stringBuilder2);
			handler.AppendFormatted<Key>((Key)item.KeyCode.Value);
			stringBuilder6.Append(ref handler);
		}
		return stringBuilder.ToString();
	}

	[DebuggerNonUserCode]
	[GeneratedCode("PresentationBuildTasks", "10.0.13.0")]
	public void InitializeComponent()
	{
		if (!_contentLoaded)
		{
			_contentLoaded = true;
			Uri uri = new Uri("/v2rayN;component/views/globalhotkeysettingwindow.xaml", UriKind.Relative);
			Application.LoadComponent((object)this, uri);
		}
	}

	[DebuggerNonUserCode]
	[GeneratedCode("PresentationBuildTasks", "10.0.13.0")]
	internal Delegate _CreateDelegate(Type delegateType, string handler)
	{
		return Delegate.CreateDelegate(delegateType, this, handler);
	}

	[DebuggerNonUserCode]
	[GeneratedCode("PresentationBuildTasks", "10.0.13.0")]
	[EditorBrowsable(EditorBrowsableState.Never)]
	void IComponentConnector.Connect(int connectionId, object target)
	{
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Expected O, but got Unknown
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Expected O, but got Unknown
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Expected O, but got Unknown
		//IL_0057: Unknown result type (might be due to invalid IL or missing references)
		//IL_0061: Expected O, but got Unknown
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
		//IL_006e: Expected O, but got Unknown
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		//IL_007b: Expected O, but got Unknown
		//IL_007e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0088: Expected O, but got Unknown
		//IL_008b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0095: Expected O, but got Unknown
		//IL_0098: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a2: Expected O, but got Unknown
		switch (connectionId)
		{
		case 1:
			btnReset = (Button)target;
			break;
		case 2:
			btnSave = (Button)target;
			break;
		case 3:
			btnCancel = (Button)target;
			break;
		case 4:
			gridText = (Grid)target;
			break;
		case 5:
			txtGlobalHotkey0 = (TextBox)target;
			break;
		case 6:
			txtGlobalHotkey1 = (TextBox)target;
			break;
		case 7:
			txtGlobalHotkey2 = (TextBox)target;
			break;
		case 8:
			txtGlobalHotkey3 = (TextBox)target;
			break;
		case 9:
			txtGlobalHotkey4 = (TextBox)target;
			break;
		default:
			_contentLoaded = true;
			break;
		}
	}
}
