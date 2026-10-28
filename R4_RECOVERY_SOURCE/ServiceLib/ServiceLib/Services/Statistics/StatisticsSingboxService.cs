using System;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using ServiceLib.Common;
using ServiceLib.Enums;
using ServiceLib.Manager;
using ServiceLib.Models.Configs;
using ServiceLib.Models.Dto;

namespace ServiceLib.Services.Statistics;

public class StatisticsSingboxService
{
	private readonly Config _config;

	private CancellationTokenSource? _cts;

	private readonly Func<ServerSpeedItem, Task>? _updateFunc;

	private static readonly string _tag = "StatisticsSingboxService";

	private string Url => $"ws://{"127.0.0.1"}:{AppManager.Instance.StatePort2}/traffic";

	public StatisticsSingboxService(Config config, Func<ServerSpeedItem, Task> updateFunc)
	{
		_config = config;
		_updateFunc = updateFunc;
		Task.Run((Func<Task?>)Run);
	}

	public void Close()
	{
		try
		{
			_cts?.Cancel();
			_cts?.Dispose();
			_cts = null;
		}
		catch (Exception ex)
		{
			Logging.SaveLog(_tag, ex);
		}
	}

	private async Task Run()
	{
		Close();
		_cts = new CancellationTokenSource();
		CancellationToken token = _cts.Token;
		checked
		{
			while (!token.IsCancellationRequested)
			{
				try
				{
					if (!AppManager.Instance.IsRunningCore(ECoreType.sing_box))
					{
						await Task.Delay(1000, token).ConfigureAwait(continueOnCapturedContext: false);
						continue;
					}
					using ClientWebSocket ws = new ClientWebSocket();
					await ws.ConnectAsync(new Uri(Url), token).ConfigureAwait(continueOnCapturedContext: false);
					byte[] buffer = new byte[1024];
					while (ws.State == WebSocketState.Open && !token.IsCancellationRequested)
					{
						WebSocketReceiveResult webSocketReceiveResult = await ws.ReceiveAsync(new ArraySegment<byte>(buffer), token);
						if (webSocketReceiveResult.MessageType == WebSocketMessageType.Close)
						{
							break;
						}
						using MemoryStream ms = new MemoryStream();
						ms.Write(buffer, 0, webSocketReceiveResult.Count);
						while (!webSocketReceiveResult.EndOfMessage)
						{
							webSocketReceiveResult = await ws.ReceiveAsync(new ArraySegment<byte>(buffer), token).ConfigureAwait(continueOnCapturedContext: false);
							ms.Write(buffer, 0, webSocketReceiveResult.Count);
						}
						string text = Encoding.UTF8.GetString(ms.ToArray());
						if (text.IsNotEmpty())
						{
							ParseOutput(text, out var up, out var down);
							if (_updateFunc != null)
							{
								await _updateFunc(new ServerSpeedItem
								{
									ProxyUp = (long)unchecked(up / 1000),
									ProxyDown = (long)unchecked(down / 1000)
								}).ConfigureAwait(continueOnCapturedContext: false);
							}
						}
					}
				}
				catch (OperationCanceledException) when (token.IsCancellationRequested)
				{
					break;
				}
				catch
				{
					await Task.Delay(3000, token).ConfigureAwait(continueOnCapturedContext: false);
				}
			}
		}
	}

	private void ParseOutput(string source, out ulong up, out ulong down)
	{
		up = 0uL;
		down = 0uL;
		try
		{
			TrafficItem trafficItem = JsonUtils.Deserialize<TrafficItem>(source);
			if (trafficItem != null)
			{
				up = trafficItem.Up;
				down = trafficItem.Down;
			}
		}
		catch
		{
		}
	}
}
