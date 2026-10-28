using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using System.Threading;
using System.Threading.Tasks;
using Downloader;
using ServiceLib.Common;
using ServiceLib.Manager;
using ServiceLib.Models.Dto;

namespace ServiceLib.Helper;

public class DownloaderHelper
{
	private static readonly Lazy<DownloaderHelper> _instance = new Lazy<DownloaderHelper>(() => new DownloaderHelper());

	public static DownloaderHelper Instance => _instance.Value;

	public async Task<string?> DownloadStringAsync(IWebProxy? webProxy, string url, string? userAgent, IReadOnlyDictionary<string, string>? requestHeaders = null, string? acceptHeader = null, CancellationToken cancellationToken = default(CancellationToken))
	{
		if (url.IsNullOrEmpty())
		{
			return null;
		}
		Uri uri = new Uri(url);
		WebHeaderCollection webHeaderCollection = new WebHeaderCollection();
		if (uri.UserInfo.IsNotEmpty())
		{
			webHeaderCollection.Add(HttpRequestHeader.Authorization, "Basic " + Utils.Base64Encode(uri.UserInfo));
		}
		RequestConfiguration requestConfiguration = new RequestConfiguration
		{
			Headers = webHeaderCollection,
			Accept = acceptHeader,
			UserAgent = userAgent,
			ConnectTimeout = GetConnectTimeoutMs(webProxy != null),
			Proxy = webProxy
		};
		DownloadConfiguration options = new DownloadConfiguration
		{
			MaxTryAgainOnFailure = 2,
			RequestConfiguration = requestConfiguration,
			CustomHttpMessageHandlerFactory = () => HttpRequestHeadersHelper.CreateHandler(GetSocketsHttpHandler(requestConfiguration), requestHeaders)
		};
		string result;
		await using (DownloadService downloader = new DownloadService(options))
		{
			downloader.DownloadFileCompleted += delegate(object? sender, AsyncCompletedEventArgs value)
			{
				if (value.Error != null)
				{
					throw value.Error;
				}
			};
			string text;
			await using (Stream stream = await downloader.DownloadFileTaskAsync(url, cancellationToken))
			{
				using StreamReader reader = new StreamReader(stream);
				text = await reader.ReadToEndAsync(cancellationToken);
			}
			result = text;
		}
		return result;
	}

	public async Task DownloadDataAsync4Speed(IWebProxy webProxy, string url, Action<string> onProgress, CancellationToken cancellationToken = default(CancellationToken))
	{
		if (url.IsNullOrEmpty())
		{
			throw new ArgumentNullException("url");
		}
		RequestConfiguration requestConfiguration = new RequestConfiguration
		{
			ConnectTimeout = GetConnectTimeoutMs(isProxy: true),
			Proxy = webProxy
		};
		DownloadConfiguration options = new DownloadConfiguration
		{
			MaxTryAgainOnFailure = 2,
			RequestConfiguration = requestConfiguration,
			CustomHttpMessageHandlerFactory = () => GetSocketsHttpHandler(requestConfiguration)
		};
		DateTime lastUpdateTime = DateTime.Now;
		bool hasValue = false;
		double maxSpeed = 0.0;
		await using DownloadService downloader = new DownloadService(options);
		downloader.DownloadProgressChanged += delegate(object? sender, DownloadProgressChangedEventArgs value)
		{
			if (value.BytesPerSecondSpeed > 0.0)
			{
				hasValue = true;
				if (value.BytesPerSecondSpeed > maxSpeed)
				{
					maxSpeed = value.BytesPerSecondSpeed;
				}
				if ((DateTime.Now - lastUpdateTime).TotalMilliseconds >= 1000.0)
				{
					lastUpdateTime = DateTime.Now;
					string obj = (maxSpeed / 1000.0 / 1000.0).ToString("#0.0");
					onProgress(obj);
				}
			}
		};
		downloader.DownloadFileCompleted += delegate(object? sender, AsyncCompletedEventArgs value)
		{
			if (hasValue && maxSpeed > 0.0)
			{
				string obj = (maxSpeed / 1000.0 / 1000.0).ToString("#0.0");
				onProgress(obj);
			}
			else if (value.Error != null)
			{
				onProgress(value.Error?.Message);
			}
			else
			{
				onProgress("0");
			}
		};
		await using (await downloader.DownloadFileTaskAsync(url, cancellationToken))
		{
		}
	}

	public async Task DownloadFileAsync(IWebProxy? webProxy, FileDownloadRequest request, Action<FileDownloadState> onProgress, CancellationToken cancellationToken = default(CancellationToken))
	{
		ArgumentNullException.ThrowIfNull(request, "request");
		if (request.FilePath.IsNullOrEmpty())
		{
			throw new ArgumentNullException("FilePath");
		}
		if (File.Exists(request.FilePath))
		{
			File.Delete(request.FilePath);
		}
		FileDownloadState state = new FileDownloadState
		{
			Request = request
		};
		RequestConfiguration requestConfiguration = new RequestConfiguration
		{
			ConnectTimeout = GetConnectTimeoutMs(webProxy != null),
			Proxy = webProxy
		};
		DownloadConfiguration options = new DownloadConfiguration
		{
			ChunkCount = 100,
			MinimumChunkSize = 8388608L,
			MinimumSizeOfChunking = 8388608L,
			ParallelDownload = true,
			ParallelCount = 4,
			RequestConfiguration = requestConfiguration,
			CustomHttpMessageHandlerFactory = () => GetSocketsHttpHandler(requestConfiguration)
		};
		await using DownloadService downloader = new DownloadService(options);
		downloader.DownloadStarted += delegate(object? sender, DownloadStartedEventArgs value)
		{
			state = state with
			{
				TotalBytes = value.TotalBytesToReceive
			};
			onProgress(state);
		};
		downloader.DownloadProgressChanged += delegate(object? sender, DownloadProgressChangedEventArgs value)
		{
			state = state with
			{
				DownloadedBytes = value.ReceivedBytesSize,
				TotalBytes = value.TotalBytesToReceive,
				SpeedBytesPerSecond = value.BytesPerSecondSpeed
			};
			onProgress(state);
		};
		downloader.DownloadFileCompleted += delegate(object? sender, AsyncCompletedEventArgs value)
		{
			state = state with
			{
				Completed = true,
				Error = value.Error
			};
			onProgress(state);
		};
		await downloader.DownloadFileTaskAsync(request.FileUrl, request.FilePath, cancellationToken);
	}

	public async Task DownloadSmallFilesAsync(IWebProxy? webProxy, List<FileDownloadRequest> requests, Action<ReadOnlyMemory<FileDownloadState>> onProgress, CancellationToken cancellationToken = default(CancellationToken))
	{
		if (requests == null || requests.Count <= 0)
		{
			throw new ArgumentNullException("requests");
		}
		FileDownloadState[] states = new FileDownloadState[requests.Count];
		for (int i = 0; i < requests.Count; i = checked(i + 1))
		{
			states[i] = new FileDownloadState
			{
				Request = requests[i]
			};
		}
		ReadOnlyMemory<FileDownloadState> readOnlyStates = new ReadOnlyMemory<FileDownloadState>(states);
		RequestConfiguration requestConfiguration = new RequestConfiguration
		{
			ConnectTimeout = GetConnectTimeoutMs(webProxy != null),
			Proxy = webProxy,
			KeepAlive = true
		};
		SocketsHttpHandler socketsHttpHandler = GetSocketsHttpHandler(requestConfiguration);
		try
		{
			ParallelOptions parallelOptions = new ParallelOptions
			{
				MaxDegreeOfParallelism = 4,
				CancellationToken = cancellationToken
			};
			await Parallel.ForEachAsync(Enumerable.Range(0, requests.Count), parallelOptions, async delegate(int index, CancellationToken parallelCancellationToken)
			{
				FileDownloadRequest fileDownloadRequest = requests[index];
				DownloadConfiguration options = new DownloadConfiguration
				{
					RequestConfiguration = requestConfiguration,
					CustomHttpMessageHandlerFactory = () => socketsHttpHandler
				};
				await using DownloadService downloader = new DownloadService(options);
				downloader.DownloadStarted += delegate(object? sender, DownloadStartedEventArgs value)
				{
					states[index] = states[index]with
					{
						DownloadedBytes = 0L,
						TotalBytes = value.TotalBytesToReceive,
						SpeedBytesPerSecond = 0.0,
						Completed = false
					};
					onProgress(readOnlyStates);
				};
				downloader.DownloadProgressChanged += delegate(object? sender, DownloadProgressChangedEventArgs value)
				{
					states[index] = states[index]with
					{
						DownloadedBytes = value.ReceivedBytesSize,
						TotalBytes = value.TotalBytesToReceive,
						SpeedBytesPerSecond = value.BytesPerSecondSpeed,
						Completed = false
					};
					onProgress(readOnlyStates);
				};
				downloader.DownloadFileCompleted += delegate(object? sender, AsyncCompletedEventArgs value)
				{
					FileDownloadState fileDownloadState = states[index]with
					{
						Completed = true
					};
					if (value.Error != null)
					{
						fileDownloadState = fileDownloadState with
						{
							Error = value.Error
						};
					}
					states[index] = fileDownloadState;
					onProgress(readOnlyStates);
				};
				await downloader.DownloadFileTaskAsync(fileDownloadRequest.FileUrl, fileDownloadRequest.FilePath, parallelCancellationToken);
			});
		}
		finally
		{
			if (socketsHttpHandler != null)
			{
				((IDisposable)socketsHttpHandler).Dispose();
			}
		}
	}

	private static SocketsHttpHandler GetSocketsHttpHandler(RequestConfiguration config)
	{
		SocketsHttpHandler socketsHttpHandler = new SocketsHttpHandler
		{
			AllowAutoRedirect = config.AllowAutoRedirect,
			MaxAutomaticRedirections = config.MaximumAutomaticRedirections,
			AutomaticDecompression = config.AutomaticDecompression,
			PreAuthenticate = config.PreAuthenticate,
			UseCookies = (config.CookieContainer != null),
			UseProxy = (config.Proxy != null),
			MaxConnectionsPerServer = 1000,
			PooledConnectionIdleTimeout = config.KeepAliveTimeout,
			PooledConnectionLifetime = Timeout.InfiniteTimeSpan,
			EnableMultipleHttp2Connections = true,
			ConnectTimeout = TimeSpan.FromMilliseconds(config.ConnectTimeout)
		};
		X509CertificateCollection clientCertificates = config.ClientCertificates;
		if (clientCertificates != null && clientCertificates.Count > 0)
		{
			socketsHttpHandler.SslOptions.ClientCertificates = config.ClientCertificates;
		}
		socketsHttpHandler.SslOptions.EnabledSslProtocols = SslProtocols.Tls12 | SslProtocols.Tls13;
		X509ChainPolicy x509ChainPolicy = CertPemManager.Instance.BuildCertificateChainPolicy();
		if (x509ChainPolicy != null)
		{
			socketsHttpHandler.SslOptions.CertificateChainPolicy = x509ChainPolicy;
			socketsHttpHandler.SslOptions.RemoteCertificateValidationCallback = null;
		}
		if (config.KeepAlive)
		{
			socketsHttpHandler.KeepAlivePingTimeout = config.KeepAliveTimeout;
			socketsHttpHandler.KeepAlivePingPolicy = HttpKeepAlivePingPolicy.WithActiveRequests;
		}
		if (config.Credentials != null)
		{
			socketsHttpHandler.Credentials = config.Credentials;
			socketsHttpHandler.PreAuthenticate = config.PreAuthenticate;
		}
		if (socketsHttpHandler.UseCookies && config.CookieContainer != null)
		{
			socketsHttpHandler.CookieContainer = config.CookieContainer;
		}
		if (socketsHttpHandler.UseProxy && config.Proxy != null)
		{
			socketsHttpHandler.Proxy = config.Proxy;
		}
		if (!string.IsNullOrWhiteSpace(config.Expect))
		{
			socketsHttpHandler.Expect100ContinueTimeout = TimeSpan.FromSeconds(1L);
		}
		return socketsHttpHandler;
	}

	private int GetConnectTimeoutMs(bool isProxy)
	{
		return checked((int)(isProxy ? Global.ProxyDownloadConnect : Global.DirectDownloadConnect).TotalMilliseconds);
	}
}
