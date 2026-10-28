using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Threading;
using System.Threading.Tasks;
using ServiceLib.Common;
using ServiceLib.Models.Configs;

namespace ServiceLib.Manager;

public class CertPemManager
{
	private static readonly string _tag = "CertPemManager";

	private static readonly Lazy<CertPemManager> _instance = new Lazy<CertPemManager>(() => new CertPemManager());

	private Config _config;

	private static readonly Lazy<X509Certificate2Collection> _chromeRootCerts = new Lazy<X509Certificate2Collection>(delegate
	{
		string embedText = EmbedUtils.GetEmbedText("ServiceLib.Sample.chrome_roots_pem");
		X509Certificate2Collection x509Certificate2Collection = new X509Certificate2Collection();
		x509Certificate2Collection.ImportFromPem(embedText.AsSpan());
		return x509Certificate2Collection;
	});

	private static readonly Lazy<X509Certificate2Collection> _mozillaRootCerts = new Lazy<X509Certificate2Collection>(delegate
	{
		string embedText = EmbedUtils.GetEmbedText("ServiceLib.Sample.mozilla_roots_pem");
		X509Certificate2Collection x509Certificate2Collection = new X509Certificate2Collection();
		x509Certificate2Collection.ImportFromPem(embedText.AsSpan());
		return x509Certificate2Collection;
	});

	public static CertPemManager Instance => _instance.Value;

	public async Task Init(Config config)
	{
		if (_config == null)
		{
			_config = config;
			await Task.CompletedTask;
		}
	}

	public async Task<(string?, string?)> GetCertPemAsync(string target, string serverName, List<string>? verifyPeerCertByName = null)
	{
		try
		{
			var (host, _, num, _) = Utils.ParseUrl(target);
			using (CancellationTokenSource cts = new CancellationTokenSource(Global.LocalFetch))
			{
				using TcpClient client = new TcpClient();
				await client.ConnectAsync(host, (num > 0) ? num : 443, cts.Token);
				RemoteCertificateValidationCallback remoteCertificateValidationCallback = (object sender, X509Certificate? certificate, X509Chain? chain, SslPolicyErrors sslPolicyErrors) => ValidateServerCertificate(sender, certificate, chain, sslPolicyErrors, verifyPeerCertByName ?? new List<string>());
				(string?, string?) result;
				await using (SslStream ssl = new SslStream(client.GetStream(), leaveInnerStreamOpen: false, remoteCertificateValidationCallback))
				{
					SslClientAuthenticationOptions sslClientAuthenticationOptions = new SslClientAuthenticationOptions
					{
						TargetHost = serverName,
						RemoteCertificateValidationCallback = remoteCertificateValidationCallback
					};
					await ssl.AuthenticateAsClientAsync(sslClientAuthenticationOptions, cts.Token);
					X509Certificate remoteCertificate = ssl.RemoteCertificate;
					if (remoteCertificate == null)
					{
						result = (null, null);
					}
					else
					{
						X509Certificate2 cert = new X509Certificate2(remoteCertificate);
						result = (ExportCertToPem(cert), null);
					}
				}
				return result;
			}
			IL_0314:;
		}
		catch (OperationCanceledException)
		{
			Logging.SaveLog(_tag, new TimeoutException($"Connection timeout after {Global.LocalFetch.TotalSeconds} seconds"));
			return (null, $"Connection timeout after {Global.LocalFetch.TotalSeconds} seconds");
		}
		catch (Exception ex2)
		{
			Logging.SaveLog(_tag, ex2);
			return (null, ex2.Message);
		}
		throw null;
	}

	public async Task<(List<string>, string?)> GetCertChainPemAsync(string target, string serverName, List<string>? verifyPeerCertByName = null)
	{
		List<string> pemList = new List<string>();
		try
		{
			var (host, _, num, _) = Utils.ParseUrl(target);
			using (CancellationTokenSource cts = new CancellationTokenSource(Global.LocalFetch))
			{
				using TcpClient client = new TcpClient();
				await client.ConnectAsync(host, (num > 0) ? num : 443, cts.Token);
				RemoteCertificateValidationCallback remoteCertificateValidationCallback = (object sender, X509Certificate? certificate2, X509Chain? chain, SslPolicyErrors sslPolicyErrors) => ValidateServerCertificate(sender, certificate2, chain, sslPolicyErrors, verifyPeerCertByName ?? new List<string>());
				(List<string> pemList, string?) result;
				await using (SslStream ssl = new SslStream(client.GetStream(), leaveInnerStreamOpen: false, remoteCertificateValidationCallback))
				{
					SslClientAuthenticationOptions sslClientAuthenticationOptions = new SslClientAuthenticationOptions
					{
						TargetHost = serverName,
						RemoteCertificateValidationCallback = remoteCertificateValidationCallback
					};
					await ssl.AuthenticateAsClientAsync(sslClientAuthenticationOptions, cts.Token);
					if (!(ssl.RemoteCertificate is X509Certificate2 certificate))
					{
						result = (pemList: pemList, null);
					}
					else
					{
						X509Chain x509Chain = new X509Chain();
						x509Chain.Build(certificate);
						pemList.AddRange(x509Chain.ChainElements.Select((X509ChainElement element) => ExportCertToPem(element.Certificate)));
						result = (pemList: pemList, null);
					}
				}
				return result;
			}
			IL_0366:;
		}
		catch (OperationCanceledException)
		{
			Logging.SaveLog(_tag, new TimeoutException($"Connection timeout after {Global.LocalFetch.TotalSeconds} seconds"));
			return (pemList, $"Connection timeout after {Global.LocalFetch.TotalSeconds} seconds");
		}
		catch (Exception ex2)
		{
			Logging.SaveLog(_tag, ex2);
			return (pemList, ex2.Message);
		}
		throw null;
	}

	private bool ValidateServerCertificate(object _, X509Certificate? certificate, X509Chain? chain, SslPolicyErrors sslPolicyErrors, List<string> verifyPeerCertByName)
	{
		if (certificate == null)
		{
			return false;
		}
		X509Certificate2 x509Certificate = (certificate as X509Certificate2) ?? new X509Certificate2(certificate);
		X509Chain x509Chain = chain ?? new X509Chain();
		if (chain == null)
		{
			x509Chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
			x509Chain.ChainPolicy.VerificationFlags = X509VerificationFlags.AllowUnknownCertificateAuthority;
			x509Chain.ChainPolicy.VerificationTime = DateTime.UtcNow;
			if (!x509Chain.Build(x509Certificate))
			{
				return false;
			}
		}
		if (x509Chain.ChainElements.Count == 0)
		{
			return false;
		}
		X509ChainElementCollection chainElements = x509Chain.ChainElements;
		X509Certificate2 certificate2 = chainElements[chainElements.Count - 1].Certificate;
		if (!BuildTrustedCertificateCollection().Contains(certificate2))
		{
			return false;
		}
		if (!sslPolicyErrors.HasFlag(SslPolicyErrors.RemoteCertificateNameMismatch))
		{
			return true;
		}
		if (verifyPeerCertByName.Count == 0)
		{
			return false;
		}
		foreach (X509Extension extension in x509Certificate.Extensions)
		{
			if (extension is X509SubjectAlternativeNameExtension x509SubjectAlternativeNameExtension)
			{
				return x509SubjectAlternativeNameExtension.EnumerateDnsNames().Any((string dnsName) => verifyPeerCertByName.Contains<string>(dnsName, StringComparer.OrdinalIgnoreCase));
			}
		}
		return false;
	}

	public static string ExportCertToPem(X509Certificate2 cert)
	{
		string text = Convert.ToBase64String(cert.Export(X509ContentType.Cert));
		return "-----BEGIN CERTIFICATE-----\n" + text + "\n-----END CERTIFICATE-----\n";
	}

	public static List<string> ParsePemChain(string pemChain)
	{
		List<string> list = new List<string>();
		if (string.IsNullOrWhiteSpace(pemChain))
		{
			return list;
		}
		pemChain = pemChain.Replace("\r\n", "\n").Replace("\r", "\n");
		int num = 0;
		checked
		{
			while (num < pemChain.Length)
			{
				int num2 = pemChain.IndexOf("-----BEGIN CERTIFICATE-----", num, StringComparison.Ordinal);
				if (num2 == -1)
				{
					break;
				}
				int num3 = pemChain.IndexOf("-----END CERTIFICATE-----", num2, StringComparison.Ordinal);
				if (num3 == -1)
				{
					break;
				}
				int num4 = num2 + "-----BEGIN CERTIFICATE-----".Length;
				string source = pemChain.Substring(num4, num3 - num4);
				source = new string(source.Where((char c) => !char.IsWhiteSpace(c)).ToArray());
				string item = $"{"-----BEGIN CERTIFICATE-----"}\n{source}\n{"-----END CERTIFICATE-----"}\n";
				list.Add(item);
				num = num3 + "-----END CERTIFICATE-----".Length;
			}
			return list;
		}
	}

	public static string ConcatenatePemChain(IEnumerable<string>? pemList)
	{
		if (pemList != null)
		{
			return string.Concat(pemList);
		}
		return string.Empty;
	}

	public static string GetCertSha256Thumbprint(string pemCert, bool includeColon = false)
	{
		try
		{
			string certHashString = X509Certificate2.CreateFromPem(pemCert.AsSpan()).GetCertHashString(HashAlgorithmName.SHA256);
			return includeColon ? string.Join(":", from c in certHashString.Chunk(2)
				select new string(c)) : certHashString;
		}
		catch
		{
			return string.Empty;
		}
	}

	public static string GetLeafCertSha256Thumbprint(string pemCertChain, bool includeColon = false)
	{
		List<string> list = ParsePemChain(pemCertChain);
		if (list.Count == 0)
		{
			return string.Empty;
		}
		foreach (string item in list)
		{
			try
			{
				X509Certificate2 x509Certificate = X509Certificate2.CreateFromPem(item.AsSpan());
				X509BasicConstraintsExtension? x509BasicConstraintsExtension = x509Certificate.Extensions.OfType<X509BasicConstraintsExtension>().FirstOrDefault();
				if (x509BasicConstraintsExtension != null && x509BasicConstraintsExtension.CertificateAuthority)
				{
					continue;
				}
				string certHashString = x509Certificate.GetCertHashString(HashAlgorithmName.SHA256);
				return includeColon ? string.Join(":", from c in certHashString.Chunk(2)
					select new string(c)) : certHashString;
			}
			catch
			{
			}
		}
		return string.Empty;
	}

	private X509Certificate2Collection BuildTrustedCertificateCollection()
	{
		if (_config.GuiItem.RootCertProvider == "chrome")
		{
			return _chromeRootCerts.Value;
		}
		return _mozillaRootCerts.Value;
	}

	private bool IsSystemRootCertProvider()
	{
		if (_config.GuiItem.RootCertProvider != "chrome")
		{
			return _config.GuiItem.RootCertProvider != "mozilla";
		}
		return false;
	}

	public X509ChainPolicy? BuildCertificateChainPolicy()
	{
		if (IsSystemRootCertProvider())
		{
			return null;
		}
		X509Certificate2Collection certificates = BuildTrustedCertificateCollection();
		X509ChainPolicy x509ChainPolicy = new X509ChainPolicy();
		x509ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
		x509ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
		x509ChainPolicy.CustomTrustStore.AddRange(certificates);
		return x509ChainPolicy;
	}
}
