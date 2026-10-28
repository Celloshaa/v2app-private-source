using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using ServiceLib.Common;
using ServiceLib.Helper;
using ServiceLib.Models.Dto;

namespace ServiceLib.Manager;

public sealed class ClashApiManager
{
	private const string _tag = "ClashApiManager";

	private static readonly Lazy<ClashApiManager> instance = new Lazy<ClashApiManager>(() => new ClashApiManager());

	public static ClashApiManager Instance => instance.Value;

	private static string ApiUrl => $"{"http://"}{"127.0.0.1"}:{AppManager.Instance.StatePort2}";

	public async Task<ClashItem?> GetProxies()
	{
		for (int i = 0; i < 3; i = checked(i + 1))
		{
			string url = ApiUrl + "/proxies";
			Task<string?> resultTask = HttpClientHelper.Instance.TryGetAsync(url);
			string url2 = ApiUrl + "/providers/proxies";
			Task<string?> result2Task = HttpClientHelper.Instance.TryGetAsync(url2);
			global::_003C_003Ey__InlineArray2<Task<string>> buffer = default(global::_003C_003Ey__InlineArray2<Task<string>>);
			global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<global::_003C_003Ey__InlineArray2<Task<string>>, Task<string>>(ref buffer, 0) = resultTask;
			global::_003CPrivateImplementationDetails_003E.InlineArrayElementRef<global::_003C_003Ey__InlineArray2<Task<string>>, Task<string>>(ref buffer, 1) = result2Task;
			await Task.WhenAll(global::_003CPrivateImplementationDetails_003E.InlineArrayAsReadOnlySpan<global::_003C_003Ey__InlineArray2<Task<string>>, Task<string>>(in buffer, 2));
			string result = await resultTask;
			string strJson = await result2Task;
			ClashProxies clashProxies = JsonUtils.Deserialize<ClashProxies>(result);
			ClashProviders clashProviders = JsonUtils.Deserialize<ClashProviders>(strJson);
			if ((object)clashProxies != null || (object)clashProviders != null)
			{
				ClashItem clashItem = new ClashItem();
				Dictionary<string, ClashProxy> dictionary = clashProxies?.proxies;
				if (dictionary != null && dictionary.Count > 0)
				{
					clashItem = clashItem with
					{
						Proxies = dictionary
					};
				}
				Dictionary<string, ClashProvider> providers = clashProviders.providers;
				if (providers != null && providers.Count > 0)
				{
					foreach (KeyValuePair<string, ClashProvider> item in providers)
					{
						foreach (ClashProxy item2 in item.Value.proxies ?? new List<ClashProxy>())
						{
							if (!string.IsNullOrEmpty(item2.name) && clashItem.Proxies.TryAdd(item2.name, item2))
							{
								clashItem.ProviderIndexMap.Add(item2.name, item.Key);
							}
						}
					}
				}
				return clashItem;
			}
			await Task.Delay(2000);
		}
		return null;
	}

	public async Task<int> TestDelay(string name, ClashItem? clashItem)
	{
		string value = default(string);
		if (clashItem?.ProviderIndexMap.TryGetValue(name, out value) ?? false)
		{
			return await TestProviderProxyDelay(name, value);
		}
		return await TestProxyDelay(name);
	}

	private async Task<int> TestProxyDelay(string name)
	{
		string url = ApiUrl + "/proxies/" + Utils.UrlEncode(name) + "/delay?timeout=10000&url=" + Utils.UrlEncode(AppManager.Instance.Config.SpeedTestItem.SpeedPingTestUrl);
		return await SendTestRequest(url);
	}

	private async Task<int> TestProviderProxyDelay(string name, string providerName)
	{
		string url = $"{ApiUrl}/providers/proxies/{Utils.UrlEncode(providerName)}/{Utils.UrlEncode(name)}/healthcheck?timeout=10000&url=" + Utils.UrlEncode(AppManager.Instance.Config.SpeedTestItem.SpeedPingTestUrl);
		return await SendTestRequest(url);
	}

	private async Task<int> SendTestRequest(string url)
	{
		JsonNode jsonNode = (JsonUtils.ParseJson(await HttpClientHelper.Instance.TryGetAsync(url)) as JsonObject)?["delay"];
		int value;
		return (jsonNode != null && jsonNode.GetValueKind() == JsonValueKind.Number && jsonNode.GetValue<JsonElement>().TryGetInt32(out value)) ? value : (-1);
	}

	public async Task SetActiveProxy(string groupName, string nodeName)
	{
		try
		{
			string url = ApiUrl + "/proxies/" + Utils.UrlEncode(groupName);
			Dictionary<string, string> dictionary = new Dictionary<string, string>();
			dictionary.Add("name", nodeName);
			await HttpClientHelper.Instance.PutAsync(url, dictionary);
		}
		catch (Exception ex)
		{
			Logging.SaveLog("ClashApiManager", ex);
		}
	}

	public async Task UpdateClashMode(string mode)
	{
		Dictionary<string, string> headers = new Dictionary<string, string> { { "mode", mode } };
		await UpdateConfig(headers);
	}

	public async Task UpdateConfig(Dictionary<string, string> headers)
	{
		string url = ApiUrl + "/configs";
		await HttpClientHelper.Instance.PatchAsync(url, headers);
	}

	public async Task<List<string>> GetClashModes()
	{
		JsonObject jsonObject = await GetConfig();
		if (!((jsonObject?["mode-list"] ?? jsonObject?["modes"]) is JsonArray { Count: >0 } jsonArray))
		{
			return new List<string>();
		}
		List<string> list = new List<string>();
		foreach (JsonNode item in jsonArray)
		{
			if (item is JsonValue jsonValue && jsonValue.GetValueKind() == JsonValueKind.String)
			{
				list.Add(jsonValue.GetValue<string>());
			}
		}
		return list;
	}

	public async Task<string?> GetClashMode()
	{
		if (!((await GetConfig())["mode"] is JsonValue jsonValue) || jsonValue.GetValueKind() != JsonValueKind.String)
		{
			return null;
		}
		return jsonValue.GetValue<string>();
	}

	public async Task<JsonObject> GetConfig()
	{
		string url = ApiUrl + "/configs";
		if (!(JsonUtils.ParseJson(await HttpClientHelper.Instance.TryGetAsync(url)) is JsonObject result))
		{
			return new JsonObject();
		}
		return result;
	}

	public async Task<ClashConnections?> GetConnections()
	{
		try
		{
			string url = ApiUrl + "/connections";
			return JsonUtils.Deserialize<ClashConnections>(await HttpClientHelper.Instance.TryGetAsync(url));
		}
		catch (Exception ex)
		{
			Logging.SaveLog("ClashApiManager", ex);
		}
		return null;
	}

	public async Task CloseConnection(string id)
	{
		try
		{
			string url = ApiUrl + "/connections/" + id;
			await HttpClientHelper.Instance.DeleteAsync(url);
		}
		catch (Exception ex)
		{
			Logging.SaveLog("ClashApiManager", ex);
		}
	}
}
