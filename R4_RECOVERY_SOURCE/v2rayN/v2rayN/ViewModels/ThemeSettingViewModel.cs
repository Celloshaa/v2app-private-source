using System;
using System.CodeDom.Compiler;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using MaterialDesignColors;
using MaterialDesignColors.ColorManipulation;
using MaterialDesignThemes.Wpf;
using Microsoft.Win32;
using ReactiveUI;
using ReactiveUI.Primitives;
using ReactiveUI.Primitives.Extensions;
using ReactiveUI.SourceGenerators;
using ServiceLib.Base;
using ServiceLib.Common;
using ServiceLib.Handler;
using ServiceLib.Manager;
using ServiceLib.Models.Configs;
using ServiceLib.Resx;
using v2rayN.Common;

namespace v2rayN.ViewModels;

public class ThemeSettingViewModel : MyReactiveObject
{
	private readonly PaletteHelper _paletteHelper = new PaletteHelper();

	[CompilerGenerated]
	private Swatch _003CSelectedSwatch_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CCurrentTheme_003Ek__BackingField;

	[CompilerGenerated]
	private int _003CCurrentFontSize_003Ek__BackingField;

	[CompilerGenerated]
	private string _003CCurrentLanguage_003Ek__BackingField;

	public BulkObservableCollection<Swatch> Swatches { get; } = new BulkObservableCollection<Swatch>();

	[ReactiveUI.SourceGenerators.Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public Swatch SelectedSwatch
	{
		get
		{
			return _003CSelectedSwatch_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CSelectedSwatch_003Ek__BackingField, value, "SelectedSwatch");
		}
	}

	[ReactiveUI.SourceGenerators.Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string CurrentTheme
	{
		get
		{
			return _003CCurrentTheme_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CCurrentTheme_003Ek__BackingField, value, "CurrentTheme");
		}
	}

	[ReactiveUI.SourceGenerators.Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public int CurrentFontSize
	{
		get
		{
			return _003CCurrentFontSize_003Ek__BackingField;
		}
		set
		{
			this.RaiseAndSetIfChanged(ref _003CCurrentFontSize_003Ek__BackingField, value, "CurrentFontSize");
		}
	}

	[ReactiveUI.SourceGenerators.Reactive(new string[] { })]
	[GeneratedCode("ReactiveUI.SourceGenerators.ReactiveGenerator", "3.0.0.0")]
	[ExcludeFromCodeCoverage]
	public string CurrentLanguage
	{
		get
		{
			return _003CCurrentLanguage_003Ek__BackingField;
		}
		[MemberNotNull("field")]
		set
		{
			this.RaiseAndSetIfChanged(ref _003CCurrentLanguage_003Ek__BackingField, value, "CurrentLanguage");
		}
	}

	public ThemeSettingViewModel()
	{
		MyReactiveObject._config = AppManager.Instance.Config;
		RegisterSystemColorSet(MyReactiveObject._config, ModifyTheme);
		BindingUI();
		RestoreUI();
	}

	private void RestoreUI()
	{
		//IL_0074: Unknown result type (might be due to invalid IL or missing references)
		//IL_008f: Unknown result type (might be due to invalid IL or missing references)
		ModifyTheme();
		ModifyFontSize();
		if (!MyReactiveObject._config.UiItem.ColorPrimaryName.IsNullOrEmpty())
		{
			Swatch swatch = new SwatchesProvider().Swatches.FirstOrDefault((Swatch t) => t.Name == MyReactiveObject._config.UiItem.ColorPrimaryName);
			if ((swatch?.ExemplarHue?.Color).HasValue)
			{
				ChangePrimaryColor(swatch.ExemplarHue.Color);
			}
		}
	}

	private void BindingUI()
	{
		Swatches.AddRange(new SwatchesProvider().Swatches);
		if (!MyReactiveObject._config.UiItem.ColorPrimaryName.IsNullOrEmpty())
		{
			SelectedSwatch = Swatches.FirstOrDefault((Swatch t) => t.Name == MyReactiveObject._config.UiItem.ColorPrimaryName);
		}
		CurrentTheme = MyReactiveObject._config.UiItem.CurrentTheme;
		CurrentFontSize = MyReactiveObject._config.UiItem.CurrentFontSize;
		CurrentLanguage = MyReactiveObject._config.UiItem.CurrentLanguage;
		(from y in this.WhenAnyValue((ThemeSettingViewModel x) => x.CurrentTheme)
			where y != null && !y.IsNullOrEmpty()
			select y).SubscribeAsync(async delegate
		{
			if (MyReactiveObject._config.UiItem.CurrentTheme != CurrentTheme)
			{
				MyReactiveObject._config.UiItem.CurrentTheme = CurrentTheme;
				ModifyTheme();
				await ConfigHandler.SaveConfig(MyReactiveObject._config);
			}
		});
		(from y in this.WhenAnyValue((ThemeSettingViewModel x) => x.SelectedSwatch)
			where y != null && !y.Name.IsNullOrEmpty()
			select y).SubscribeAsync(async delegate
		{
			if (SelectedSwatch != null && !SelectedSwatch.Name.IsNullOrEmpty() && SelectedSwatch.ExemplarHue != null)
			{
				Hue exemplarHue = SelectedSwatch.ExemplarHue;
				int num;
				if (exemplarHue == null)
				{
					num = 1;
				}
				else
				{
					_ = exemplarHue.Color;
					num = 0;
				}
				if (num == 0 && MyReactiveObject._config.UiItem.ColorPrimaryName != SelectedSwatch?.Name)
				{
					MyReactiveObject._config.UiItem.ColorPrimaryName = SelectedSwatch?.Name;
					ChangePrimaryColor(SelectedSwatch.ExemplarHue.Color);
					await ConfigHandler.SaveConfig(MyReactiveObject._config);
				}
			}
		});
		(from y in this.WhenAnyValue((ThemeSettingViewModel x) => x.CurrentFontSize)
			where y > 0
			select y).SubscribeAsync(async delegate
		{
			if (MyReactiveObject._config.UiItem.CurrentFontSize != CurrentFontSize)
			{
				MyReactiveObject._config.UiItem.CurrentFontSize = CurrentFontSize;
				ModifyFontSize();
				await ConfigHandler.SaveConfig(MyReactiveObject._config);
			}
		});
		(from y in this.WhenAnyValue((ThemeSettingViewModel x) => x.CurrentLanguage)
			where y != null && !y.IsNullOrEmpty()
			select y).SubscribeAsync(async delegate
		{
			if (CurrentLanguage.IsNotEmpty() && MyReactiveObject._config.UiItem.CurrentLanguage != CurrentLanguage)
			{
				MyReactiveObject._config.UiItem.CurrentLanguage = CurrentLanguage;
				Thread.CurrentThread.CurrentUICulture = new CultureInfo(CurrentLanguage);
				await ConfigHandler.SaveConfig(MyReactiveObject._config);
				NoticeManager.Instance.Enqueue(ResUI.NeedRebootTips);
			}
		});
	}

	public void ModifyTheme()
	{
		string currentTheme = CurrentTheme;
		BaseTheme baseTheme = ((currentTheme == "Dark") ? BaseTheme.Dark : ((currentTheme == "Light") ? BaseTheme.Light : BaseTheme.Inherit));
		BaseTheme baseTheme2 = baseTheme;
		Theme theme = _paletteHelper.GetTheme();
		theme.SetBaseTheme(baseTheme2);
		_paletteHelper.SetTheme(theme);
		WindowsUtils.SetDarkBorder(Application.Current.MainWindow, CurrentTheme);
	}

	private void ModifyFontSize()
	{
		double num = CurrentFontSize;
		if (!(num < 8.0))
		{
			Application.Current.Resources[(object)"StdFontSize"] = num;
			Application.Current.Resources[(object)"StdFontSize1"] = num + 1.0;
			Application.Current.Resources[(object)"StdFontSize-1"] = num - 1.0;
		}
	}

	public void ChangePrimaryColor(Color color)
	{
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		Theme theme = _paletteHelper.GetTheme();
		theme.PrimaryLight = new ColorPair(color.Lighten());
		theme.PrimaryMid = new ColorPair(color);
		theme.PrimaryDark = new ColorPair(color.Darken());
		_paletteHelper.SetTheme(theme);
	}

	public static void RegisterSystemColorSet(Config config, Action updateFunc)
	{
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Expected O, but got Unknown
		SystemEvents.UserPreferenceChanged += (UserPreferenceChangedEventHandler)delegate(object s, UserPreferenceChangedEventArgs e)
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_0007: Invalid comparison between Unknown and I4
			//IL_000a: Unknown result type (might be due to invalid IL or missing references)
			//IL_0010: Invalid comparison between Unknown and I4
			if (((int)e.Category == 2 || (int)e.Category == 4) && config.UiItem.CurrentTheme == "FollowSystem")
			{
				updateFunc?.Invoke();
			}
		};
	}
}
