using System.Buffers;
using System.CodeDom.Compiler;
using System.Runtime.CompilerServices;

namespace System.Text.RegularExpressions.Generated;

[GeneratedCode("System.Text.RegularExpressions.Generator", "10.0.15.504")]
internal static class _003CRegexGenerator_g_003EF4895CDD9878244F24B455FFD24966542AC3DB803DC2A403609C28EA7F61269AA__Utilities
{
	internal static readonly TimeSpan s_defaultTimeout = ((AppContext.GetData("REGEX_DEFAULT_MATCH_TIMEOUT") is TimeSpan timeSpan) ? timeSpan : Regex.InfiniteMatchTimeout);

	internal static readonly bool s_hasTimeout = s_defaultTimeout != Regex.InfiniteMatchTimeout;

	internal static readonly SearchValues<char> s_asciiLettersAndDigitsAndDashDotKelvinSign = SearchValues.Create("-.0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyzK".AsSpan());

	internal static readonly SearchValues<char> s_ascii_FFFFFFFFFFFF00FCFFFFBFFFFFFFBFFF = SearchValues.Create("\0\u0001\u0002\u0003\u0004\u0005\u0006\a\b\t\n\v\f\r\u000e\u000f\u0010\u0011\u0012\u0013\u0014\u0015\u0016\u0017\u0018\u0019\u001a\u001b\u001c\u001d\u001e\u001f !\"#$%&'()*+,-./:;<=>?@ABCDEFGHIJKLMNOPQRSTUWXYZ[\\]^_`abcdefghijklmnopqrstuwxyz{|}~\u007f".AsSpan());

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	internal static int IndexOfNonAsciiOrAny_DB57749F1D73D2835A75D65CCA5074930EEA0CF83CE9047276D2F45B2E957DAE(this ReadOnlySpan<char> span)
	{
		int num = span.IndexOfAnyExcept(s_ascii_FFFFFFFFFFFF00FCFFFFBFFFFFFFBFFF);
		if ((uint)num < (uint)span.Length)
		{
			if (char.IsAscii(span[num]))
			{
				return num;
			}
			do
			{
				char c;
				if (((c = span[num]) < '\u0080') ? ((byte)("\0\0\0Ͽ\0@\0@"[(int)c >> 4] & (1 << (c & 0xF))) != 0) : RegexRunner.CharInClass(c, "\0\u0004\u0001VWvw\t"))
				{
					return num;
				}
				num++;
			}
			while ((uint)num < (uint)span.Length);
		}
		return -1;
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	internal static void StackPop(int[] stack, ref int pos, out int arg0, out int arg1)
	{
		checked
		{
			arg0 = stack[--pos];
			arg1 = stack[--pos];
		}
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	internal static void StackPush(ref int[] stack, ref int pos, int arg0, int arg1)
	{
		int[] array = stack;
		int num = pos;
		checked
		{
			if ((uint)(num + 1) < (uint)array.Length)
			{
				array[num] = arg0;
				array[num + 1] = arg1;
				pos += 2;
			}
			else
			{
				WithResize(ref stack, ref pos, arg0, arg1);
			}
		}
		[MethodImpl(MethodImplOptions.NoInlining)]
		static void WithResize(ref int[] reference, ref int reference2, int arg2, int arg3)
		{
			Array.Resize(ref reference, checked((reference2 + 1) * 2));
			StackPush(ref reference, ref reference2, arg2, arg3);
		}
	}

	[MethodImpl(MethodImplOptions.AggressiveInlining)]
	internal static void StackPush(ref int[] stack, ref int pos, int arg0, int arg1, int arg2)
	{
		int[] array = stack;
		int num = pos;
		checked
		{
			if ((uint)(num + 2) < (uint)array.Length)
			{
				array[num] = arg0;
				array[num + 1] = arg1;
				array[num + 2] = arg2;
				pos += 3;
			}
			else
			{
				WithResize(ref stack, ref pos, arg0, arg1, arg2);
			}
		}
		[MethodImpl(MethodImplOptions.NoInlining)]
		static void WithResize(ref int[] reference, ref int reference2, int arg3, int arg4, int arg5)
		{
			Array.Resize(ref reference, checked((reference2 + 2) * 2));
			StackPush(ref reference, ref reference2, arg3, arg4, arg5);
		}
	}
}
