using System;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using ServiceLib.Common;

namespace ServiceLib.Manager;

public class PacManager
{
	private const string Tag = "PacManager";

	private CancellationTokenSource? _cts;

	private int _pacPort;

	private TcpListener? _tcpListener;

	private byte[] _writeContent = Array.Empty<byte>();

	public async Task StartAsync(int httpPort, int pacPort)
	{
		_writeContent = await InitText(httpPort);
		if (_tcpListener == null || _pacPort != pacPort)
		{
			Stop();
			CancellationTokenSource cancellationTokenSource = new CancellationTokenSource();
			TcpListener tcpListener = TcpListener.Create(pacPort);
			tcpListener.Start();
			_cts = cancellationTokenSource;
			_pacPort = pacPort;
			_tcpListener = tcpListener;
			ListenLoopAsync(tcpListener, cancellationTokenSource.Token);
		}
	}

	private async Task<byte[]> InitText(int httpPort)
	{
		string customSystemProxyPacPath = AppManager.Instance.Config.SystemProxyItem.CustomSystemProxyPacPath;
		string fileName = ((customSystemProxyPacPath.IsNotEmpty() && File.Exists(customSystemProxyPacPath)) ? customSystemProxyPacPath : Path.Combine(Utils.GetConfigPath(), "pac.txt"));
		NoticeManager.Instance.SendMessage(fileName);
		if (!File.Exists(fileName))
		{
			string embedText = EmbedUtils.GetEmbedText("ServiceLib.Sample.pac");
			await File.AppendAllTextAsync(fileName, embedText);
		}
		string text = (await File.ReadAllTextAsync(fileName)).Replace("__PROXY__", $"PROXY 127.0.0.1:{httpPort};DIRECT;");
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.AppendLine("HTTP/1.0 200 OK");
		stringBuilder.AppendLine("Content-type:application/x-ns-proxy-autoconfig");
		stringBuilder.AppendLine("Connection:close");
		stringBuilder.AppendLine("Content-Length:" + Encoding.UTF8.GetByteCount(text));
		stringBuilder.AppendLine();
		stringBuilder.Append(text);
		return Encoding.UTF8.GetBytes(stringBuilder.ToString());
	}

	private async Task ListenLoopAsync(TcpListener listener, CancellationToken token)
	{
		byte[] buffer = new byte[1024];
		try
		{
			while (!token.IsCancellationRequested)
			{
				using TcpClient client = await listener.AcceptTcpClientAsync(token).ConfigureAwait(continueOnCapturedContext: false);
				await using NetworkStream stream = client.GetStream();
				await stream.ReadAsync(buffer, token).ConfigureAwait(continueOnCapturedContext: false);
				await stream.WriteAsync(_writeContent, token).ConfigureAwait(continueOnCapturedContext: false);
				await stream.FlushAsync(token).ConfigureAwait(continueOnCapturedContext: false);
			}
		}
		catch (OperationCanceledException) when (token.IsCancellationRequested)
		{
		}
		catch (Exception ex2)
		{
			Logging.SaveLog("PacManager", ex2);
		}
		finally
		{
			listener.Stop();
		}
	}

	public void Stop()
	{
		_cts?.Cancel();
		_tcpListener?.Stop();
		_cts?.Dispose();
		_cts = null;
		_pacPort = 0;
		_tcpListener = null;
	}
}
