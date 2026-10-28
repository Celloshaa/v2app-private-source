using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Security.Cryptography.X509Certificates;
using System.Threading;
using System.Threading.Tasks;
using ServiceLib.Common;
using ServiceLib.Enums;
using ServiceLib.Helper;
using ServiceLib.Manager;
using ServiceLib.Models.Dto;
using ServiceLib.Resx;

namespace ServiceLib.Services;

public class DownloadService
{
	private static readonly string _tag = "DownloadService";

	public string? AcceptHeader { get; init; }

	public IReadOnlyDictionary<string, string>? RequestHeaders { get; init; }

	public event EventHandler<UpdateResult>? UpdateCompleted;

	public event ErrorEventHandler? Error;

	public async Task<int> DownloadDataAsync(string url, IWebProxy webProxy, Func<bool, string, Task> updateFunc, CancellationToken cancellationToken = default(CancellationToken))
	{
		try
		{
			await DownloaderHelper.Instance.DownloadDataAsync4Speed(webProxy, url, OnProgress, cancellationToken);
		}
		catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
		{
			throw;
		}
		catch (Exception ex2)
		{
			await updateFunc(arg1: false, ex2.Message);
			if (ex2.InnerException != null)
			{
				await updateFunc(arg1: false, ex2.InnerException.Message);
			}
		}
		return 0;
		void OnProgress(string message)
		{
			cancellationToken.ThrowIfCancellationRequested();
			updateFunc(arg1: false, message ?? "");
		}
	}

	public async Task DownloadFileAsync(FileDownloadRequest request, bool blProxy, CancellationToken cancellationToken = default(CancellationToken))
	{
		try
		{
			this.UpdateCompleted?.Invoke(this, new UpdateResult(success: false, ResUI.Downloading + "   " + request.FileUrl));
			WebProxy webProxy = await GetWebProxy(blProxy, cancellationToken);
			await DownloaderHelper.Instance.DownloadFileAsync(webProxy, request, OnProgress, cancellationToken);
		}
		catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
		{
			throw;
		}
		catch (Exception ex2)
		{
			Logging.SaveLog(_tag, ex2);
			this.Error?.Invoke(this, new ErrorEventArgs(ex2));
			if (ex2.InnerException != null)
			{
				this.Error?.Invoke(this, new ErrorEventArgs(ex2.InnerException));
			}
		}
		void OnProgress(FileDownloadState state)
		{
			cancellationToken.ThrowIfCancellationRequested();
			this.UpdateCompleted?.Invoke(this, new UpdateResult(state.Completed, $"{Utils.HumanFy(checked((long)state.SpeedBytesPerSecond) / 1024)}/s | {Utils.HumanFy(state.DownloadedBytes / 1024)}/{Utils.HumanFy(state.TotalBytes / 1024)}"));
		}
	}

	public async Task DownloadSmallFilesAsync(List<FileDownloadRequest> requests, bool blProxy, CancellationToken cancellationToken = default(CancellationToken))
	{
		try
		{
			this.UpdateCompleted?.Invoke(this, new UpdateResult(success: false, $"{ResUI.Downloading} 0/{requests.Count}"));
			WebProxy webProxy = await GetWebProxy(blProxy, cancellationToken);
			await DownloaderHelper.Instance.DownloadSmallFilesAsync(webProxy, requests, OnProgress, cancellationToken);
		}
		catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
		{
			throw;
		}
		catch (Exception ex2)
		{
			Logging.SaveLog(_tag, ex2);
			this.Error?.Invoke(this, new ErrorEventArgs(ex2));
			if (ex2.InnerException != null)
			{
				this.Error?.Invoke(this, new ErrorEventArgs(ex2.InnerException));
			}
		}
		void OnProgress(ReadOnlyMemory<FileDownloadState> states)
		{
			cancellationToken.ThrowIfCancellationRequested();
			ReadOnlySpan<FileDownloadState> span = states.Span;
			int num = 0;
			List<FileDownloadState> list = new List<FileDownloadState>();
			ReadOnlySpan<FileDownloadState> readOnlySpan = span;
			for (int i = 0; i < readOnlySpan.Length; i++)
			{
				ref readonly FileDownloadState reference = ref readOnlySpan[i];
				if (reference.Completed)
				{
					num = checked(num + 1);
				}
				else if (reference.TotalBytes > 0)
				{
					list.Add(reference);
				}
			}
			double num2 = list.Sum((FileDownloadState x) => x.SpeedBytesPerSecond);
			long num3 = list.Sum((FileDownloadState x) => x.DownloadedBytes);
			long num4 = list.Sum((FileDownloadState x) => x.TotalBytes);
			string value = string.Join(", ", list.Select((FileDownloadState x) => x.Request.FileName));
			bool flag = num == span.Length;
			if (flag)
			{
				FileDownloadState fileDownloadState = null;
				ReadOnlySpan<FileDownloadState> readOnlySpan2 = span;
				for (int i = 0; i < readOnlySpan2.Length; i++)
				{
					ref readonly FileDownloadState reference2 = ref readOnlySpan2[i];
					if (reference2.IsFailed)
					{
						fileDownloadState = reference2;
						break;
					}
				}
				if (fileDownloadState?.Error != null)
				{
					throw fileDownloadState.Error;
				}
			}
			this.UpdateCompleted?.Invoke(this, new UpdateResult(flag, $"{num}/{span.Length} | {Utils.HumanFy(checked((long)num2) / 1024)}/s {Utils.HumanFy(num3 / 1024)}/{Utils.HumanFy(num4 / 1024)} {value}"));
		}
	}

	public async Task<string?> UrlRedirectAsync(string url, bool blProxy, CancellationToken cancellationToken = default(CancellationToken))
	{
		SocketsHttpHandler socketsHttpHandler = new SocketsHttpHandler
		{
			AllowAutoRedirect = false
		};
		SocketsHttpHandler socketsHttpHandler2 = socketsHttpHandler;
		socketsHttpHandler2.Proxy = await GetWebProxy(blProxy, cancellationToken);
		SocketsHttpHandler socketsHttpHandler3 = socketsHttpHandler;
		X509ChainPolicy x509ChainPolicy = CertPemManager.Instance.BuildCertificateChainPolicy();
		if (x509ChainPolicy != null)
		{
			socketsHttpHandler3.SslOptions.CertificateChainPolicy = x509ChainPolicy;
			socketsHttpHandler3.SslOptions.RemoteCertificateValidationCallback = null;
		}
		using HttpClient client = new HttpClient(socketsHttpHandler3);
		HttpResponseMessage httpResponseMessage = await client.GetAsync(url, cancellationToken);
		if (httpResponseMessage.StatusCode == HttpStatusCode.Found && (object)httpResponseMessage.Headers.Location != null)
		{
			return httpResponseMessage.Headers.Location.ToString();
		}
		this.Error?.Invoke(this, new ErrorEventArgs(new Exception("StatusCode error: " + httpResponseMessage.StatusCode)));
		Logging.SaveLog("StatusCode error: " + url);
		return null;
	}

	public async Task<string?> TryDownloadString(string url, bool blProxy, string userAgent, CancellationToken cancellationToken = default(CancellationToken))
	{
		return await TryDownloadString(url, await GetWebProxy(blProxy, cancellationToken), userAgent, cancellationToken);
	}

	public async Task<string?> TryDownloadString(string url, IWebProxy? webProxy, string userAgent, CancellationToken cancellationToken = default(CancellationToken))
	{
		try
		{
			string text = await DownloadStringAsync(url, webProxy, userAgent, cancellationToken);
			if (text.IsNotEmpty())
			{
				return text;
			}
		}
		catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
		{
			throw;
		}
		catch (Exception ex2)
		{
			Logging.SaveLog(_tag, ex2);
			this.Error?.Invoke(this, new ErrorEventArgs(ex2));
			if (ex2.InnerException != null)
			{
				this.Error?.Invoke(this, new ErrorEventArgs(ex2.InnerException));
			}
		}
		try
		{
			string text2 = await DownloadStringViaDownloader(url, webProxy, userAgent, cancellationToken);
			if (text2.IsNotEmpty())
			{
				return text2;
			}
		}
		catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
		{
			throw;
		}
		catch (Exception ex4)
		{
			Logging.SaveLog(_tag, ex4);
			this.Error?.Invoke(this, new ErrorEventArgs(ex4));
			if (ex4.InnerException != null)
			{
				this.Error?.Invoke(this, new ErrorEventArgs(ex4.InnerException));
			}
		}
		return null;
	}

	private async Task<string?> DownloadStringAsync(string url, IWebProxy? webProxy, string userAgent, CancellationToken cancellationToken = default(CancellationToken))
	{
		try
		{
			SocketsHttpHandler socketsHttpHandler = new SocketsHttpHandler
			{
				Proxy = webProxy,
				UseProxy = (webProxy != null),
				AutomaticDecompression = DecompressionMethods.All,
				ConnectTimeout = ((webProxy == null) ? Global.DirectDownloadConnect : Global.ProxyDownloadConnect)
			};
			X509ChainPolicy x509ChainPolicy = CertPemManager.Instance.BuildCertificateChainPolicy();
			if (x509ChainPolicy != null)
			{
				socketsHttpHandler.SslOptions.CertificateChainPolicy = x509ChainPolicy;
				socketsHttpHandler.SslOptions.RemoteCertificateValidationCallback = null;
			}
			using HttpClient client = new HttpClient(HttpRequestHeadersHelper.CreateHandler(socketsHttpHandler, RequestHeaders));
			client.Timeout = Timeout.InfiniteTimeSpan;
			if (userAgent.IsNullOrEmpty())
			{
				userAgent = Utils.GetVersion(blFull: false);
			}
			client.DefaultRequestHeaders.UserAgent.TryParseAdd(userAgent);
			if (AcceptHeader.IsNotEmpty())
			{
				client.DefaultRequestHeaders.Accept.ParseAdd(AcceptHeader);
			}
			Uri uri = new Uri(url);
			if (uri.UserInfo.IsNotEmpty())
			{
				client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic", Utils.Base64Encode(uri.UserInfo));
			}
			using CancellationTokenSource timeoutCts = new CancellationTokenSource();
			timeoutCts.CancelAfter((webProxy == null) ? Global.DirectFetch : Global.ProxyFetch);
			using CancellationTokenSource linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutCts.Token);
			return await client.GetStringAsync(url, linkedCts.Token);
		}
		catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
		{
			throw;
		}
		catch (Exception ex2)
		{
			Logging.SaveLog(_tag, ex2);
			this.Error?.Invoke(this, new ErrorEventArgs(ex2));
			if (ex2.InnerException != null)
			{
				this.Error?.Invoke(this, new ErrorEventArgs(ex2.InnerException));
			}
		}
		return null;
	}

	private async Task<string?> DownloadStringViaDownloader(string url, IWebProxy? webProxy, string userAgent, CancellationToken cancellationToken = default(CancellationToken))
	{
		try
		{
			if (userAgent.IsNullOrEmpty())
			{
				userAgent = Utils.GetVersion(blFull: false);
			}
			return await DownloaderHelper.Instance.DownloadStringAsync(webProxy, url, userAgent, RequestHeaders, AcceptHeader, cancellationToken);
		}
		catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
		{
			throw;
		}
		catch (Exception ex2)
		{
			Logging.SaveLog(_tag, ex2);
			this.Error?.Invoke(this, new ErrorEventArgs(ex2));
			if (ex2.InnerException != null)
			{
				this.Error?.Invoke(this, new ErrorEventArgs(ex2.InnerException));
			}
		}
		return null;
	}

	private async Task<WebProxy?> GetWebProxy(bool blProxy, CancellationToken cancellationToken = default(CancellationToken))
	{
		if (!blProxy)
		{
			return null;
		}
		int port = AppManager.Instance.GetLocalPort(EInboundProtocol.socks);
		if (!(await SocksPortCheck("127.0.0.1", port, cancellationToken)))
		{
			return null;
		}
		return new WebProxy($"socks5://{"127.0.0.1"}:{port}");
	}

	private async Task<bool> SocksPortCheck(string ip, int port, CancellationToken cancellationToken = default(CancellationToken))
	{
		using CancellationTokenSource rootTimeOutCts = new CancellationTokenSource(Global.LocalFetch);
		using CancellationTokenSource rootCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, rootTimeOutCts.Token);
		CancellationToken rootToken = rootCts.Token;
		ReadOnlyMemory<byte> greeting = new byte[3] { 5, 1, 0 };
		byte[] buf = new byte[2];
		while (!rootToken.IsCancellationRequested)
		{
			using TcpClient tcp = new TcpClient();
			using CancellationTokenSource attemptCts = new CancellationTokenSource(TimeSpan.FromMilliseconds(50L));
			using CancellationTokenSource linkedCts = CancellationTokenSource.CreateLinkedTokenSource(rootToken, attemptCts.Token);
			CancellationToken linkedToken = linkedCts.Token;
			try
			{
				await tcp.ConnectAsync(ip, port, linkedToken);
				NetworkStream stream = tcp.GetStream();
				await stream.WriteAsync(greeting, linkedToken);
				if (await stream.ReadAsync(buf.AsMemory(0, 2), linkedToken) == 2 && buf[0] == 5)
				{
					return true;
				}
			}
			catch (OperationCanceledException)
			{
				if (!rootToken.IsCancellationRequested)
				{
					continue;
				}
				Logging.SaveLog($"SocksPortCheck Timeout waiting for proxy port {port} to be ready.");
				return false;
			}
			catch (SocketException ex2) when (ex2.SocketErrorCode == SocketError.ConnectionRefused)
			{
				try
				{
					await Task.Delay(50, rootToken);
				}
				catch (OperationCanceledException)
				{
					Logging.SaveLog($"SocksPortCheck Timeout waiting for proxy port {port} to be ready.");
					return false;
				}
			}
			catch
			{
			}
		}
		return false;
	}
}
