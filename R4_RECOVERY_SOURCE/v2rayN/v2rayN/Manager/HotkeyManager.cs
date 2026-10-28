using System;
using System.CodeDom.Compiler;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using ServiceLib.Enums;
using ServiceLib.Manager;
using ServiceLib.Models.Configs;
using ServiceLib.Resx;

namespace v2rayN.Manager;

public sealed class HotkeyManager
{
	[Flags]
	private enum KeyModifiers
	{
		None = 0,
		Alt = 1,
		Ctrl = 2,
		Shift = 4,
		Win = 8,
		NoRepeat = 0x4000
	}

	private static readonly Lazy<HotkeyManager> _instance = new Lazy<HotkeyManager>(() => new HotkeyManager());

	public static HotkeyManager Instance = _instance.Value;

	private const int WmHotkey = 786;

	private readonly Dictionary<int, List<EGlobalHotkey>> _hotkeyTriggerDic = new Dictionary<int, List<EGlobalHotkey>>();

	public bool IsPause { get; set; }

	public event Action<bool, string>? UpdateViewEvent;

	public event Action<EGlobalHotkey>? HotkeyTriggerEvent;

	public HotkeyManager()
	{
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Expected O, but got Unknown
		ComponentDispatcher.ThreadPreprocessMessage += new ThreadMessageEventHandler(OnThreadPreProcessMessage);
		Init();
	}

	private void Init()
	{
		_hotkeyTriggerDic.Clear();
		foreach (KeyEventItem globalHotkey in AppManager.Instance.Config.GlobalHotkeys)
		{
			if (globalHotkey.KeyCode.HasValue && globalHotkey.KeyCode.Value != 0)
			{
				int num = KeyInterop.VirtualKeyFromKey((Key)globalHotkey.KeyCode.Value);
				KeyModifiers keyModifiers = KeyModifiers.None;
				if (globalHotkey.Control)
				{
					keyModifiers |= KeyModifiers.Ctrl;
				}
				if (globalHotkey.Shift)
				{
					keyModifiers |= KeyModifiers.Shift;
				}
				if (globalHotkey.Alt)
				{
					keyModifiers |= KeyModifiers.Alt;
				}
				num = (num << 16) | (int)keyModifiers;
				if (!_hotkeyTriggerDic.ContainsKey(num))
				{
					_hotkeyTriggerDic.Add(num, new List<EGlobalHotkey> { globalHotkey.EGlobalHotkey });
				}
				else if (!_hotkeyTriggerDic[num].Contains(globalHotkey.EGlobalHotkey))
				{
					_hotkeyTriggerDic[num].Add(globalHotkey.EGlobalHotkey);
				}
			}
		}
	}

	public void Load()
	{
		foreach (int _hotkeyCode in _hotkeyTriggerDic.Keys)
		{
			(int fsModifiers, int vKey, string hotkeyStr, List<string> Names) hotkeyInfo = GetHotkeyInfo(_hotkeyCode);
			bool isSuccess = false;
			string empty = string.Empty;
			Application current = Application.Current;
			if (current != null)
			{
				((DispatcherObject)current).Dispatcher.Invoke((Action)delegate
				{
					isSuccess = RegisterHotKey(IntPtr.Zero, _hotkeyCode, hotkeyInfo.fsModifiers, hotkeyInfo.vKey);
				});
			}
			foreach (string item in hotkeyInfo.Names)
			{
				if (isSuccess)
				{
					empty = string.Format(ResUI.RegisterGlobalHotkeySuccessfully, item + "(" + hotkeyInfo.hotkeyStr + ")");
				}
				else
				{
					string message = new Win32Exception(Marshal.GetLastWin32Error()).Message;
					empty = string.Format(ResUI.RegisterGlobalHotkeyFailed, item + "(" + hotkeyInfo.hotkeyStr + ")", message);
				}
				this.UpdateViewEvent?.Invoke(arg1: false, empty);
			}
		}
	}

	public void ReLoad()
	{
		foreach (int hotkey in _hotkeyTriggerDic.Keys)
		{
			Application current = Application.Current;
			if (current != null)
			{
				((DispatcherObject)current).Dispatcher.Invoke((Action)delegate
				{
					UnregisterHotKey(IntPtr.Zero, hotkey);
				});
			}
		}
		Init();
		Load();
	}

	private unsafe (int fsModifiers, int vKey, string hotkeyStr, List<string> Names) GetHotkeyInfo(int hotkeyCode)
	{
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		int num = hotkeyCode & 0xFFFF;
		int num2 = (hotkeyCode >> 16) & 0xFFFF;
		StringBuilder stringBuilder = new StringBuilder();
		List<string> list = new List<string>();
		Key val = KeyInterop.KeyFromVirtualKey(num2);
		if ((num & 2) == 2)
		{
			StringBuilder stringBuilder2 = stringBuilder;
			StringBuilder stringBuilder3 = stringBuilder2;
			StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(1, 1, stringBuilder2);
			handler.AppendFormatted(KeyModifiers.Ctrl);
			handler.AppendLiteral("+");
			stringBuilder3.Append(ref handler);
		}
		if ((num & 1) == 1)
		{
			StringBuilder stringBuilder2 = stringBuilder;
			StringBuilder stringBuilder4 = stringBuilder2;
			StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(1, 1, stringBuilder2);
			handler.AppendFormatted(KeyModifiers.Alt);
			handler.AppendLiteral("+");
			stringBuilder4.Append(ref handler);
		}
		if ((num & 4) == 4)
		{
			StringBuilder stringBuilder2 = stringBuilder;
			StringBuilder stringBuilder5 = stringBuilder2;
			StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(1, 1, stringBuilder2);
			handler.AppendFormatted(KeyModifiers.Shift);
			handler.AppendLiteral("+");
			stringBuilder5.Append(ref handler);
		}
		stringBuilder.Append(((object)(*(Key*)(&val))/*cast due to .constrained prefix*/).ToString());
		foreach (EGlobalHotkey item in _hotkeyTriggerDic[hotkeyCode])
		{
			list.Add(item.ToString());
		}
		return (fsModifiers: num, vKey: num2, hotkeyStr: stringBuilder.ToString(), Names: list);
	}

	private void OnThreadPreProcessMessage(ref MSG msg, ref bool handled)
	{
		checked
		{
			if (((MSG)(ref msg)).message != 786 || !_hotkeyTriggerDic.ContainsKey((int)((MSG)(ref msg)).lParam))
			{
				return;
			}
			handled = true;
			int hotKeyCode = (int)((MSG)(ref msg)).lParam;
			if (IsPause)
			{
				Application current = Application.Current;
				if (current == null)
				{
					return;
				}
				((DispatcherObject)current).Dispatcher.Invoke((Action)delegate
				{
					//IL_0030: Unknown result type (might be due to invalid IL or missing references)
					//IL_0035: Unknown result type (might be due to invalid IL or missing references)
					//IL_003a: Unknown result type (might be due to invalid IL or missing references)
					//IL_0046: Expected O, but got Unknown
					IInputElement focusedElement = Keyboard.FocusedElement;
					UIElement val = (UIElement)(object)((focusedElement is UIElement) ? focusedElement : null);
					if (val != null)
					{
						KeyEventArgs e = new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual((Visual)(object)val), 0, KeyInterop.KeyFromVirtualKey(GetHotkeyInfo(hotKeyCode).vKey))
						{
							RoutedEvent = UIElement.KeyDownEvent
						};
						val.RaiseEvent((RoutedEventArgs)(object)e);
					}
				});
				return;
			}
			foreach (EGlobalHotkey item in _hotkeyTriggerDic[(int)((MSG)(ref msg)).lParam])
			{
				this.HotkeyTriggerEvent?.Invoke(item);
			}
		}
	}

	[LibraryImport("user32.dll", SetLastError = true)]
	[GeneratedCode("Microsoft.Interop.LibraryImportGenerator", "10.0.15.504")]
	[SkipLocalsInit]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static bool RegisterHotKey(nint hWnd, int id, int fsModifiers, int vlc)
	{
		Marshal.SetLastSystemError(0);
		int num = __PInvoke(hWnd, id, fsModifiers, vlc);
		int lastSystemError = Marshal.GetLastSystemError();
		bool result = num != 0;
		Marshal.SetLastPInvokeError(lastSystemError);
		return result;
		[DllImport("user32.dll", EntryPoint = "RegisterHotKey", ExactSpelling = true)]
		static extern int __PInvoke(nint __hWnd_native, int __id_native, int __fsModifiers_native, int __vlc_native);
	}

	[LibraryImport("user32.dll", SetLastError = true)]
	[GeneratedCode("Microsoft.Interop.LibraryImportGenerator", "10.0.15.504")]
	[SkipLocalsInit]
	[return: MarshalAs(UnmanagedType.Bool)]
	private static bool UnregisterHotKey(nint hWnd, int id)
	{
		Marshal.SetLastSystemError(0);
		int num = __PInvoke(hWnd, id);
		int lastSystemError = Marshal.GetLastSystemError();
		bool result = num != 0;
		Marshal.SetLastPInvokeError(lastSystemError);
		return result;
		[DllImport("user32.dll", EntryPoint = "UnregisterHotKey", ExactSpelling = true)]
		static extern int __PInvoke(nint __hWnd_native, int __id_native);
	}
}
