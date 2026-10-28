using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using ServiceLib.Resx;

namespace ServiceLib.Helper;

public static class HttpRequestHeadersHelper
{
	private sealed class RequestHeadersHandler : DelegatingHandler
	{
		public RequestHeadersHandler(HttpMessageHandler innerHandler, IReadOnlyDictionary<string, string> headers)
		{
			_003Cheaders_003EP = headers;
			base._002Ector(innerHandler);
		}

		protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
		{
			using HttpRequestMessage httpRequestMessage = new HttpRequestMessage
			{
				Content = new ByteArrayContent(Array.Empty<byte>())
			};
			foreach (KeyValuePair<string, string> item in _003Cheaders_003EP)
			{
				if (!TryAddHeader(httpRequestMessage, item.Key, item.Value))
				{
					throw new FormatException(ResUI.SubRequestHeadersInvalid);
				}
			}
			foreach (KeyValuePair<string, HeaderStringValues> item2 in httpRequestMessage.Headers.NonValidated)
			{
				request.Headers.Remove(item2.Key);
				request.Headers.TryAddWithoutValidation(item2.Key, item2.Value);
			}
			foreach (KeyValuePair<string, HeaderStringValues> item3 in httpRequestMessage.Content.Headers.NonValidated)
			{
				if (request.Content == null)
				{
					HttpContent httpContent = (request.Content = new ByteArrayContent(Array.Empty<byte>()));
				}
				request.Content.Headers.Remove(item3.Key);
				request.Content.Headers.TryAddWithoutValidation(item3.Key, item3.Value);
			}
			return base.SendAsync(request, cancellationToken);
		}
	}

	public static bool TryParse(string? json, out Dictionary<string, string> headers)
	{
		headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
		if (string.IsNullOrWhiteSpace(json))
		{
			return true;
		}
		try
		{
			using JsonDocument jsonDocument = JsonDocument.Parse(json);
			if (jsonDocument.RootElement.ValueKind != JsonValueKind.Object)
			{
				return false;
			}
			Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
			using HttpRequestMessage request = new HttpRequestMessage
			{
				Content = new ByteArrayContent(Array.Empty<byte>())
			};
			foreach (JsonProperty item in jsonDocument.RootElement.EnumerateObject())
			{
				if (item.Value.ValueKind != JsonValueKind.String || !dictionary.TryAdd(item.Name, item.Value.GetString()) || !TryAddHeader(request, item.Name, dictionary[item.Name]))
				{
					return false;
				}
			}
			headers = dictionary;
			return true;
		}
		catch (Exception ex) when (((ex is JsonException || ex is ArgumentException || ex is FormatException) ? 1 : 0) != 0)
		{
			return false;
		}
	}

	public static HttpMessageHandler CreateHandler(HttpMessageHandler innerHandler, IReadOnlyDictionary<string, string>? headers)
	{
		if (headers == null || headers.Count <= 0)
		{
			return innerHandler;
		}
		return new RequestHeadersHandler(innerHandler, headers);
	}

	private static bool TryAddHeader(HttpRequestMessage request, string name, string value)
	{
		if (value.Any((char c) => char.IsControl(c) && c != '\t'))
		{
			return false;
		}
		if (!request.Headers.TryAddWithoutValidation(name, value))
		{
			return request.Content.Headers.TryAddWithoutValidation(name, value);
		}
		return true;
	}
}
