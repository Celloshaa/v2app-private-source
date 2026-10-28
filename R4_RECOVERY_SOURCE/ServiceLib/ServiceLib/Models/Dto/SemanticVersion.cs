using System;
using System.Linq;
using System.Text;

namespace ServiceLib.Models.Dto;

public class SemanticVersion : IEquatable<SemanticVersion>, IComparable
{
	private readonly string? build;

	private readonly int major;

	private readonly int minor;

	private readonly int patch;

	private readonly string? prerelease;

	private readonly string raw;

	public SemanticVersion(int major, int minor, int patch)
	{
		this.major = major;
		this.minor = minor;
		this.patch = patch;
		raw = $"{major}.{minor}.{patch}";
	}

	public SemanticVersion(string? version)
	{
		try
		{
			if (string.IsNullOrEmpty(version))
			{
				major = 0;
				minor = 0;
				patch = 0;
				raw = $"{major}.{minor}.{patch}";
				return;
			}
			raw = version;
			ReadOnlySpan<char> readOnlySpan = (version.StartsWith("v", StringComparison.OrdinalIgnoreCase) ? version.AsSpan(1) : version.AsSpan());
			int num = readOnlySpan.IndexOf('+');
			ReadOnlySpan<char> obj;
			if (num < 0)
			{
				obj = default(ReadOnlySpan<char>);
			}
			else
			{
				int num2 = checked(num + 1);
				obj = readOnlySpan.Slice(num2, readOnlySpan.Length - num2);
			}
			ReadOnlySpan<char> readOnlySpan2 = obj;
			ReadOnlySpan<char> readOnlySpan3 = ((num >= 0) ? readOnlySpan.Slice(0, num) : readOnlySpan);
			int num3 = readOnlySpan3.IndexOf('-');
			ReadOnlySpan<char> readOnlySpan4 = ((num3 >= 0) ? readOnlySpan3.Slice(0, num3) : readOnlySpan3);
			ReadOnlySpan<char> obj2;
			if (num3 < 0)
			{
				obj2 = default(ReadOnlySpan<char>);
			}
			else
			{
				int num2 = checked(num3 + 1);
				obj2 = readOnlySpan3.Slice(num2, readOnlySpan3.Length - num2);
			}
			ReadOnlySpan<char> readOnlySpan5 = obj2;
			build = ((readOnlySpan2.Length > 0) ? readOnlySpan2.ToString() : null);
			prerelease = ((readOnlySpan5.Length > 0) ? readOnlySpan5.ToString() : null);
			string[] array = readOnlySpan4.ToString().Split('.');
			switch (array.Length)
			{
			case 2:
				major = int.Parse(array.First());
				minor = int.Parse(array.Last());
				patch = 0;
				break;
			case 3:
			case 4:
				major = int.Parse(array[0]);
				minor = int.Parse(array[1]);
				patch = int.Parse(array[2]);
				break;
			default:
				throw new ArgumentException("Invalid version string");
			}
		}
		catch
		{
			major = 0;
			minor = 0;
			patch = 0;
			raw = $"{major}.{minor}.{patch}";
		}
	}

	public bool Equals(SemanticVersion? other)
	{
		if (other == null)
		{
			return false;
		}
		if (this == other)
		{
			return true;
		}
		if (major == other.major && minor == other.minor && patch == other.patch)
		{
			return prerelease == other.prerelease;
		}
		return false;
	}

	public static bool TryParse(string? version, out SemanticVersion? result)
	{
		try
		{
			result = new SemanticVersion(version);
			return true;
		}
		catch
		{
			result = null;
			return false;
		}
	}

	public override bool Equals(object? obj)
	{
		if (obj is SemanticVersion other)
		{
			return Equals(other);
		}
		return false;
	}

	public override int GetHashCode()
	{
		return HashCode.Combine(major, minor, patch, prerelease);
	}

	public override string ToString()
	{
		return raw;
	}

	public string ToStandardVersionString(string? prefix = null)
	{
		StringBuilder stringBuilder = new StringBuilder();
		if (!string.IsNullOrEmpty(prefix))
		{
			stringBuilder.Append(prefix);
		}
		StringBuilder stringBuilder2 = stringBuilder;
		StringBuilder stringBuilder3 = stringBuilder2;
		StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(2, 3, stringBuilder2);
		handler.AppendFormatted(major);
		handler.AppendLiteral(".");
		handler.AppendFormatted(minor);
		handler.AppendLiteral(".");
		handler.AppendFormatted(patch);
		stringBuilder3.Append(ref handler);
		if (!string.IsNullOrEmpty(prerelease))
		{
			stringBuilder2 = stringBuilder;
			StringBuilder stringBuilder4 = stringBuilder2;
			handler = new StringBuilder.AppendInterpolatedStringHandler(1, 1, stringBuilder2);
			handler.AppendLiteral("-");
			handler.AppendFormatted(prerelease);
			stringBuilder4.Append(ref handler);
		}
		if (!string.IsNullOrEmpty(build))
		{
			stringBuilder2 = stringBuilder;
			StringBuilder stringBuilder5 = stringBuilder2;
			handler = new StringBuilder.AppendInterpolatedStringHandler(1, 1, stringBuilder2);
			handler.AppendLiteral("+");
			handler.AppendFormatted(build);
			stringBuilder5.Append(ref handler);
		}
		return stringBuilder.ToString();
	}

	public static bool operator <(SemanticVersion left, SemanticVersion right)
	{
		return left.CompareTo(right) < 0;
	}

	public static bool operator >(SemanticVersion left, SemanticVersion right)
	{
		return left.CompareTo(right) > 0;
	}

	public static bool operator <=(SemanticVersion left, SemanticVersion right)
	{
		return left.CompareTo(right) <= 0;
	}

	public static bool operator >=(SemanticVersion left, SemanticVersion right)
	{
		return left.CompareTo(right) >= 0;
	}

	public int CompareTo(SemanticVersion other)
	{
		if (major != other.major)
		{
			return major.CompareTo(other.major);
		}
		if (minor != other.minor)
		{
			return minor.CompareTo(other.minor);
		}
		if (patch != other.patch)
		{
			return patch.CompareTo(other.patch);
		}
		return ComparePreRelease(prerelease, other.prerelease);
	}

	public int CompareTo(object? obj)
	{
		if (obj == null)
		{
			return 1;
		}
		if (obj is SemanticVersion other)
		{
			return CompareTo(other);
		}
		throw new ArgumentException("Object is not a SemanticVersion");
	}

	private static int ComparePreRelease(string? left, string? right)
	{
		if (string.IsNullOrEmpty(left) && string.IsNullOrEmpty(right))
		{
			return 0;
		}
		if (string.IsNullOrEmpty(left))
		{
			return 1;
		}
		if (string.IsNullOrEmpty(right))
		{
			return -1;
		}
		ReadOnlySpan<char> source = left.AsSpan();
		ReadOnlySpan<char> source2 = right.AsSpan();
		MemoryExtensions.SpanSplitEnumerator<char> enumerator = source.Split('.').GetEnumerator();
		try
		{
			MemoryExtensions.SpanSplitEnumerator<char> enumerator2 = source2.Split('.').GetEnumerator();
			try
			{
				int num;
				do
				{
					bool flag = enumerator.MoveNext();
					bool flag2 = enumerator2.MoveNext();
					if (!flag && !flag2)
					{
						return 0;
					}
					if (!flag)
					{
						return -1;
					}
					if (!flag2)
					{
						return 1;
					}
					Range current = enumerator.Current;
					ReadOnlySpan<char> left2 = source[current.Start..current.End];
					current = enumerator2.Current;
					ReadOnlySpan<char> right2 = source2[current.Start..current.End];
					num = CompareSegment(left2, right2);
				}
				while (num == 0);
				return num;
			}
			finally
			{
				((IDisposable)enumerator2/*cast due to .constrained prefix*/).Dispose();
			}
		}
		finally
		{
			((IDisposable)enumerator/*cast due to .constrained prefix*/).Dispose();
		}
	}

	private static int CompareSegment(ReadOnlySpan<char> left, ReadOnlySpan<char> right)
	{
		ulong result;
		bool num = ulong.TryParse(left, out result);
		ulong result2;
		bool flag = ulong.TryParse(right, out result2);
		if (num)
		{
			if (flag)
			{
				return result.CompareTo(result2);
			}
			return -1;
		}
		if (flag)
		{
			return 1;
		}
		return left.SequenceCompareTo(right);
	}
}
