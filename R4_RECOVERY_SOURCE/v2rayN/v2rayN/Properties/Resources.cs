using System.CodeDom.Compiler;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.Resources;
using System.Runtime.CompilerServices;

namespace v2rayN.Properties;

[GeneratedCode("System.Resources.Tools.StronglyTypedResourceBuilder", "17.0.0.0")]
[DebuggerNonUserCode]
[CompilerGenerated]
internal class Resources
{
	private static ResourceManager resourceMan;

	private static CultureInfo resourceCulture;

	[EditorBrowsable(EditorBrowsableState.Advanced)]
	internal static ResourceManager ResourceManager
	{
		get
		{
			if (resourceMan == null)
			{
				resourceMan = new ResourceManager("v2rayN.Properties.Resources", typeof(Resources).Assembly);
			}
			return resourceMan;
		}
	}

	[EditorBrowsable(EditorBrowsableState.Advanced)]
	internal static CultureInfo Culture
	{
		get
		{
			return resourceCulture;
		}
		set
		{
			resourceCulture = value;
		}
	}

	internal static Bitmap about => (Bitmap)ResourceManager.GetObject("about", resourceCulture);

	internal static Bitmap active => (Bitmap)ResourceManager.GetObject("active", resourceCulture);

	internal static Bitmap checkupdate => (Bitmap)ResourceManager.GetObject("checkupdate", resourceCulture);

	internal static Bitmap help => (Bitmap)ResourceManager.GetObject("help", resourceCulture);

	internal static Bitmap minimize => (Bitmap)ResourceManager.GetObject("minimize", resourceCulture);

	internal static Bitmap notify => (Bitmap)ResourceManager.GetObject("notify", resourceCulture);

	internal static Icon NotifyIcon1 => (Icon)ResourceManager.GetObject("NotifyIcon1", resourceCulture);

	internal static Icon NotifyIcon2 => (Icon)ResourceManager.GetObject("NotifyIcon2", resourceCulture);

	internal static Icon NotifyIcon3 => (Icon)ResourceManager.GetObject("NotifyIcon3", resourceCulture);

	internal static Icon NotifyIcon4 => (Icon)ResourceManager.GetObject("NotifyIcon4", resourceCulture);

	internal static Bitmap option => (Bitmap)ResourceManager.GetObject("option", resourceCulture);

	internal static Bitmap promotion => (Bitmap)ResourceManager.GetObject("promotion", resourceCulture);

	internal static Bitmap restart => (Bitmap)ResourceManager.GetObject("restart", resourceCulture);

	internal static Bitmap server => (Bitmap)ResourceManager.GetObject("server", resourceCulture);

	internal static Bitmap share => (Bitmap)ResourceManager.GetObject("share", resourceCulture);

	internal static Bitmap speedtest => (Bitmap)ResourceManager.GetObject("speedtest", resourceCulture);

	internal static Bitmap sub => (Bitmap)ResourceManager.GetObject("sub", resourceCulture);

	internal Resources()
	{
	}
}
