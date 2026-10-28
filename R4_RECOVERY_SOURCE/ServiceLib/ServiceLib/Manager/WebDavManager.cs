using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using ServiceLib.Common;
using ServiceLib.Models.Configs;
using WebDav;

namespace ServiceLib.Manager;

public sealed class WebDavManager
{
	private static readonly Lazy<WebDavManager> _instance = new Lazy<WebDavManager>(() => new WebDavManager());

	private readonly Config? _config;

	private WebDavClient? _client;

	private string? _lastDescription;

	private string _webDir = "v2rayN_backup";

	private readonly string _webFileName = "backup.zip";

	private readonly string _tag = "WebDav--";

	public static WebDavManager Instance => _instance.Value;

	public WebDavManager()
	{
		_config = AppManager.Instance.Config;
	}

	private async Task<bool> GetClient()
	{
		try
		{
			if (_config.WebDavItem.Url.IsNullOrEmpty() || _config.WebDavItem.UserName.IsNullOrEmpty() || _config.WebDavItem.Password.IsNullOrEmpty())
			{
				throw new ArgumentException("webdav parameter error or null");
			}
			if (_client != null)
			{
				_client?.Dispose();
				_client = null;
			}
			if (_config.WebDavItem.DirName.IsNullOrEmpty())
			{
				_webDir = "v2rayN_backup";
			}
			else
			{
				_webDir = _config.WebDavItem.DirName.TrimEx();
			}
			string uriString = _config.WebDavItem.Url.Trim().TrimEnd('/') + "/";
			WebDavClientParams webDavClientParams = new WebDavClientParams
			{
				BaseAddress = new Uri(uriString),
				Credentials = new NetworkCredential(_config.WebDavItem.UserName, _config.WebDavItem.Password)
			};
			_client = new WebDavClient(webDavClientParams);
		}
		catch (Exception ex)
		{
			SaveLog(ex);
			return false;
		}
		return await Task.FromResult(result: true);
	}

	private async Task<bool> TryCreateDir()
	{
		if (_client == null)
		{
			return false;
		}
		try
		{
			WebDavResponse webDavResponse = await _client.Mkcol(_webDir);
			if (webDavResponse.IsSuccessful)
			{
				return true;
			}
			SaveLog(webDavResponse.Description);
		}
		catch (Exception ex)
		{
			SaveLog(ex);
		}
		return false;
	}

	private void SaveLog(string desc)
	{
		_lastDescription = desc;
		Logging.SaveLog(_tag + desc);
	}

	private void SaveLog(Exception ex)
	{
		_lastDescription = ex.Message;
		Logging.SaveLog(_tag, ex);
	}

	public async Task<bool> CheckConnection()
	{
		if (!(await GetClient()))
		{
			return false;
		}
		await TryCreateDir();
		try
		{
			string testName = "readme_test";
			StringContent content = new StringContent(testName);
			WebDavResponse webDavResponse = await _client.PutFile(_webDir + "/" + testName, content);
			if (webDavResponse.IsSuccessful)
			{
				await _client.Delete(_webDir + "/" + testName);
				return true;
			}
			SaveLog(webDavResponse.Description);
		}
		catch (Exception ex)
		{
			SaveLog(ex);
		}
		return false;
	}

	public async Task<bool> PutFile(string fileName)
	{
		if (!(await GetClient()))
		{
			return false;
		}
		await TryCreateDir();
		try
		{
			await using FileStream fs = File.OpenRead(fileName);
			WebDavResponse webDavResponse = await _client.PutFile(_webDir + "/" + _webFileName, fs);
			if (webDavResponse.IsSuccessful)
			{
				return true;
			}
			SaveLog(webDavResponse.Description);
		}
		catch (Exception ex)
		{
			SaveLog(ex);
		}
		return false;
	}

	public async Task<bool> GetRawFile(string fileName)
	{
		if (!(await GetClient()))
		{
			return false;
		}
		await TryCreateDir();
		try
		{
			WebDavStreamResponse webDavStreamResponse = await _client.GetRawFile(_webDir + "/" + _webFileName);
			if (!webDavStreamResponse.IsSuccessful)
			{
				SaveLog(webDavStreamResponse.Description);
				return false;
			}
			bool result;
			await using (FileStream outputFileStream = new FileStream(fileName, FileMode.Create))
			{
				await webDavStreamResponse.Stream.CopyToAsync(outputFileStream);
				result = true;
			}
			return result;
		}
		catch (Exception ex)
		{
			SaveLog(ex);
		}
		return false;
	}

	public string GetLastError()
	{
		return _lastDescription ?? string.Empty;
	}
}
