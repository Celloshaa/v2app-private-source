using System.CodeDom.Compiler;
using System.Collections;
using System.Runtime.CompilerServices;

namespace System.Text.RegularExpressions.Generated;

[GeneratedCode("System.Text.RegularExpressions.Generator", "10.0.15.504")]
internal sealed class _003CRegexGenerator_g_003EF4895CDD9878244F24B455FFD24966542AC3DB803DC2A403609C28EA7F61269AA__SemVerRegex_0 : Regex
{
	private sealed class RunnerFactory : RegexRunnerFactory
	{
		private sealed class Runner : RegexRunner
		{
			protected override void Scan(ReadOnlySpan<char> inputSpan)
			{
				while (TryFindNextPossibleStartingPosition(inputSpan) && !TryMatchAtCurrentPosition(inputSpan) && runtextpos != inputSpan.Length)
				{
					runtextpos++;
					if (_003CRegexGenerator_g_003EF4895CDD9878244F24B455FFD24966542AC3DB803DC2A403609C28EA7F61269AA__Utilities.s_hasTimeout)
					{
						CheckTimeout();
					}
				}
			}

			private bool TryFindNextPossibleStartingPosition(ReadOnlySpan<char> inputSpan)
			{
				int num = runtextpos;
				if (num <= inputSpan.Length - 5)
				{
					int num2 = inputSpan.Slice(num).IndexOfNonAsciiOrAny_DB57749F1D73D2835A75D65CCA5074930EEA0CF83CE9047276D2F45B2E957DAE();
					if (num2 >= 0)
					{
						runtextpos = num + num2;
						return true;
					}
				}
				runtextpos = inputSpan.Length;
				return false;
			}

			private bool TryMatchAtCurrentPosition(ReadOnlySpan<char> inputSpan)
			{
				int num = runtextpos;
				int start = num;
				int num2 = 0;
				int num3 = 0;
				int num4 = 0;
				int num5 = 0;
				int arg = 0;
				int arg2 = 0;
				int num6 = 0;
				int num7 = 0;
				int pos = 0;
				int num8 = 0;
				ReadOnlySpan<char> span = inputSpan.Slice(num);
				if (!span.IsEmpty && (span[0] | 0x20) == 118)
				{
					span = span.Slice(1);
					num++;
				}
				num2 = num;
				int i;
				for (i = 0; (uint)i < (uint)span.Length && char.IsDigit(span[i]); i++)
				{
				}
				if (i == 0)
				{
					UncaptureUntil(0);
					return false;
				}
				span = span.Slice(i);
				num += i;
				if (span.IsEmpty || span[0] != '.')
				{
					UncaptureUntil(0);
					return false;
				}
				num++;
				span = inputSpan.Slice(num);
				int j;
				for (j = 0; (uint)j < (uint)span.Length && char.IsDigit(span[j]); j++)
				{
				}
				if (j == 0)
				{
					UncaptureUntil(0);
					return false;
				}
				span = span.Slice(j);
				num += j;
				if (span.IsEmpty || span[0] != '.')
				{
					UncaptureUntil(0);
					return false;
				}
				num++;
				span = inputSpan.Slice(num);
				num4 = num;
				int k;
				for (k = 0; (uint)k < (uint)span.Length && char.IsDigit(span[k]); k++)
				{
				}
				if (k == 0)
				{
					UncaptureUntil(0);
					return false;
				}
				span = span.Slice(k);
				num += k;
				num5 = num;
				num4++;
				while (true)
				{
					num3 = Crawlpos();
					num6 = 0;
					while (true)
					{
						_003CRegexGenerator_g_003EF4895CDD9878244F24B455FFD24966542AC3DB803DC2A403609C28EA7F61269AA__Utilities.StackPush(ref runstack, ref pos, Crawlpos(), num);
						num6++;
						if (!span.IsEmpty && span[0] == '-')
						{
							num++;
							span = inputSpan.Slice(num);
							arg = num;
							int num9 = span.IndexOfAnyExcept(_003CRegexGenerator_g_003EF4895CDD9878244F24B455FFD24966542AC3DB803DC2A403609C28EA7F61269AA__Utilities.s_asciiLettersAndDigitsAndDashDotKelvinSign);
							if (num9 < 0)
							{
								num9 = span.Length;
							}
							if (num9 != 0)
							{
								span = span.Slice(num9);
								num += num9;
								arg2 = num;
								arg++;
								goto IL_029a;
							}
						}
						goto IL_02ba;
						IL_02ba:
						if (--num6 < 0)
						{
							break;
						}
						num = runstack[--pos];
						UncaptureUntil(runstack[--pos]);
						span = inputSpan.Slice(num);
						goto IL_030f;
						IL_030f:
						num8 = pos;
						num7 = 0;
						while (true)
						{
							_003CRegexGenerator_g_003EF4895CDD9878244F24B455FFD24966542AC3DB803DC2A403609C28EA7F61269AA__Utilities.StackPush(ref runstack, ref pos, Crawlpos(), num);
							num7++;
							if (!span.IsEmpty && span[0] == '+')
							{
								int num10 = span.Slice(1).IndexOfAnyExcept(_003CRegexGenerator_g_003EF4895CDD9878244F24B455FFD24966542AC3DB803DC2A403609C28EA7F61269AA__Utilities.s_asciiLettersAndDigitsAndDashDotKelvinSign);
								if (num10 < 0)
								{
									num10 = span.Length - 1;
								}
								if (num10 != 0)
								{
									span = span.Slice(num10);
									num += num10;
									num++;
									span = inputSpan.Slice(num);
									if (num7 == 0)
									{
										continue;
									}
									goto IL_03cc;
								}
							}
							if (--num7 < 0)
							{
								break;
							}
							num = runstack[--pos];
							UncaptureUntil(runstack[--pos]);
							span = inputSpan.Slice(num);
							goto IL_03cc;
							IL_03cc:
							pos = num8;
							Capture(1, num2, num);
							runtextpos = num;
							Capture(0, start, num);
							return true;
						}
						if (_003CRegexGenerator_g_003EF4895CDD9878244F24B455FFD24966542AC3DB803DC2A403609C28EA7F61269AA__Utilities.s_hasTimeout)
						{
							CheckTimeout();
						}
						if (num6 != 0)
						{
							UncaptureUntil(runstack[--pos]);
							_003CRegexGenerator_g_003EF4895CDD9878244F24B455FFD24966542AC3DB803DC2A403609C28EA7F61269AA__Utilities.StackPop(runstack, ref pos, out arg2, out arg);
							if (_003CRegexGenerator_g_003EF4895CDD9878244F24B455FFD24966542AC3DB803DC2A403609C28EA7F61269AA__Utilities.s_hasTimeout)
							{
								CheckTimeout();
							}
							if (arg < arg2)
							{
								num = --arg2;
								span = inputSpan.Slice(num);
								goto IL_029a;
							}
							goto IL_02ba;
						}
						break;
						IL_029a:
						_003CRegexGenerator_g_003EF4895CDD9878244F24B455FFD24966542AC3DB803DC2A403609C28EA7F61269AA__Utilities.StackPush(ref runstack, ref pos, arg, arg2, Crawlpos());
						if (num6 == 0)
						{
							continue;
						}
						goto IL_030f;
					}
					UncaptureUntil(num3);
					if (_003CRegexGenerator_g_003EF4895CDD9878244F24B455FFD24966542AC3DB803DC2A403609C28EA7F61269AA__Utilities.s_hasTimeout)
					{
						CheckTimeout();
					}
					if (num4 >= num5)
					{
						break;
					}
					num = --num5;
					span = inputSpan.Slice(num);
				}
				UncaptureUntil(0);
				return false;
				[MethodImpl(MethodImplOptions.AggressiveInlining)]
				void UncaptureUntil(int capturePosition)
				{
					while (Crawlpos() > capturePosition)
					{
						Uncapture();
					}
				}
			}
		}

		protected override RegexRunner CreateInstance()
		{
			return new Runner();
		}
	}

	internal static readonly _003CRegexGenerator_g_003EF4895CDD9878244F24B455FFD24966542AC3DB803DC2A403609C28EA7F61269AA__SemVerRegex_0 Instance = new _003CRegexGenerator_g_003EF4895CDD9878244F24B455FFD24966542AC3DB803DC2A403609C28EA7F61269AA__SemVerRegex_0();

	private _003CRegexGenerator_g_003EF4895CDD9878244F24B455FFD24966542AC3DB803DC2A403609C28EA7F61269AA__SemVerRegex_0()
	{
		pattern = "v?(?<version>\\d+\\.\\d+\\.\\d+(?:-[0-9a-zA-Z.-]+)?(?:\\+[0-9a-zA-Z.-]+)?)";
		roptions = RegexOptions.IgnoreCase;
		Regex.ValidateMatchTimeout(_003CRegexGenerator_g_003EF4895CDD9878244F24B455FFD24966542AC3DB803DC2A403609C28EA7F61269AA__Utilities.s_defaultTimeout);
		internalMatchTimeout = _003CRegexGenerator_g_003EF4895CDD9878244F24B455FFD24966542AC3DB803DC2A403609C28EA7F61269AA__Utilities.s_defaultTimeout;
		factory = new RunnerFactory();
		base.CapNames = new Hashtable
		{
			{ "0", 0 },
			{ "version", 1 }
		};
		capslist = new string[2] { "0", "version" };
		capsize = 2;
	}
}
