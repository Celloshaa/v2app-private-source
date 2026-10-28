using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using ServiceLib.Common;

namespace v2rayN.Converters;

public class DelayColorConverter : IValueConverter
{
	public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
	{
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Expected O, but got Unknown
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Expected O, but got Unknown
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Expected O, but got Unknown
		int num = value.ToString().ToInt();
		if (num > 0)
		{
			if (num <= 500)
			{
				return (object)new SolidColorBrush(Colors.Green);
			}
			return (object)new SolidColorBrush(Colors.IndianRed);
		}
		return (object)new SolidColorBrush(Colors.Red);
	}

	public object? ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
	{
		return null;
	}
}
