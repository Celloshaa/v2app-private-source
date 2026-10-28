using System;
using System.Windows.Media;
using ServiceLib.Common;
using ServiceLib.Manager;

namespace v2rayN.Converters;

public class MaterialDesignFonts
{
	public static FontFamily MyFont { get; }

	static MaterialDesignFonts()
	{
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Expected O, but got Unknown
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_006d: Expected O, but got Unknown
		try
		{
			string currentFontFamily = AppManager.Instance.Config.UiItem.CurrentFontFamily;
			if (currentFontFamily.IsNotEmpty())
			{
				string fontsPath = Utils.GetFontsPath();
				MyFont = new FontFamily(new Uri("file:///" + fontsPath + "\\"), "./#" + currentFontFamily);
			}
		}
		catch
		{
		}
		if (MyFont == null)
		{
			MyFont = new FontFamily("Microsoft YaHei");
		}
	}
}
