using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using ServiceLib.Common;
using ServiceLib.Models.Dto;

namespace ServiceLib.Manager;

public sealed class Zapret2ProfileManager
{
	public const string CustomProfilePrefix = "custom:zapret2:";

	private const string FileName = "zapret2-custom-profiles.json";

	private static readonly Regex TokenRegex = new Regex("^[A-Za-z0-9_.-]+$", RegexOptions.CultureInvariant);

	private static readonly Regex PositionsRegex = new Regex("^[A-Za-z0-9,+\\-]+$", RegexOptions.CultureInvariant);

	private static readonly Lazy<Zapret2ProfileManager> _instance = new Lazy<Zapret2ProfileManager>(() => new Zapret2ProfileManager());

	private readonly object _sync = new object();

	private readonly string? _storagePath;

	private List<Zapret2ProfileDefinition>? _customProfiles;

	public static Zapret2ProfileManager Instance => _instance.Value;

	public Zapret2ProfileManager(string? storagePath = null)
	{
		_storagePath = storagePath;
	}

	public IReadOnlyList<Zapret2ProfileDefinition> GetAllProfiles()
	{
		lock (_sync)
		{
			EnsureLoaded();
			List<Zapret2ProfileDefinition> list = new List<Zapret2ProfileDefinition>();
			list.AddRange(from x in GetBuiltInProfiles()
				select x.Clone());
			list.AddRange(_customProfiles.Select((Zapret2ProfileDefinition x) => x.Clone()));
			return new _003C_003Ez__ReadOnlyList<Zapret2ProfileDefinition>(list);
		}
	}

	public IReadOnlyList<Zapret2ProfileDefinition> GetCustomProfiles()
	{
		lock (_sync)
		{
			EnsureLoaded();
			return _customProfiles.Select((Zapret2ProfileDefinition x) => x.Clone()).ToList();
		}
	}

	public bool TryGetProfile(string profileId, out Zapret2ProfileDefinition profile)
	{
		profile = new Zapret2ProfileDefinition();
		if (profileId.IsNullOrEmpty())
		{
			return false;
		}
		Zapret2ProfileDefinition zapret2ProfileDefinition = GetBuiltInProfiles().FirstOrDefault((Zapret2ProfileDefinition x) => x.Id == profileId);
		if (zapret2ProfileDefinition != null)
		{
			profile = zapret2ProfileDefinition.Clone();
			return true;
		}
		lock (_sync)
		{
			EnsureLoaded();
			Zapret2ProfileDefinition zapret2ProfileDefinition2 = _customProfiles.FirstOrDefault((Zapret2ProfileDefinition x) => x.Id == profileId);
			if (zapret2ProfileDefinition2 == null)
			{
				return false;
			}
			profile = zapret2ProfileDefinition2.Clone();
			return true;
		}
	}

	public Zapret2ProfileValidationResult Validate(Zapret2ProfileDefinition profile)
	{
		if (profile.Name.IsNullOrEmpty() || profile.Name.Trim().Length > 80)
		{
			return new Zapret2ProfileValidationResult(Success: false, "Profile name is required and must be 80 characters or fewer.");
		}
		if (!TokenRegex.IsMatch(profile.Payload))
		{
			return new Zapret2ProfileValidationResult(Success: false, "Payload must use a Zapret2 token such as tls_client_hello.");
		}
		if (!TokenRegex.IsMatch(profile.L7))
		{
			return new Zapret2ProfileValidationResult(Success: false, "L7 must use a Zapret2 token such as tls.");
		}
		if (!PositionsRegex.IsMatch(profile.Positions))
		{
			return new Zapret2ProfileValidationResult(Success: false, "Position must be a comma-separated Zapret2 position expression such as 0,midsld.");
		}
		int repeats = profile.Repeats;
		if ((repeats < 1 || repeats > 1000) ? true : false)
		{
			return new Zapret2ProfileValidationResult(Success: false, "Repeats must be between 1 and 1000.");
		}
		bool flag;
		switch (profile.IpId)
		{
		case "rnd":
		case "seq":
		case "zero":
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		if (!flag)
		{
			return new Zapret2ProfileValidationResult(Success: false, "IP ID must be rnd, seq, or zero.");
		}
		string portMode = profile.PortMode;
		if ((!(portMode == "node") && !(portMode == "fixed")) || 1 == 0)
		{
			return new Zapret2ProfileValidationResult(Success: false, "Port mode must be node or fixed.");
		}
		flag = profile.PortMode == "fixed";
		if (flag)
		{
			repeats = profile.FixedPort;
			bool flag2 = ((repeats <= 0 || repeats >= 65536) ? true : false);
			flag = flag2;
		}
		if (flag)
		{
			return new Zapret2ProfileValidationResult(Success: false, "Fixed port must be between 1 and 65535.");
		}
		switch (profile.AddressFamily)
		{
		case "ipv4":
		case "ipv6":
		case "dual":
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		if (!flag)
		{
			return new Zapret2ProfileValidationResult(Success: false, "Address family must be ipv4, ipv6, or dual.");
		}
		portMode = profile.DestinationScope;
		if ((!(portMode == "node") && !(portMode == "all")) || 1 == 0)
		{
			return new Zapret2ProfileValidationResult(Success: false, "Destination scope must be node or all.");
		}
		string interfaceName = profile.InterfaceName;
		if (interfaceName != null && interfaceName.Length > 128)
		{
			return new Zapret2ProfileValidationResult(Success: false, "Interface name is too long.");
		}
		return new Zapret2ProfileValidationResult(Success: true, "OK");
	}

	public Zapret2ProfileDefinition SaveCustomProfile(Zapret2ProfileDefinition profile)
	{
		Zapret2ProfileDefinition copy = profile.Clone();
		copy.IsBuiltIn = false;
		copy.Name = copy.Name.Trim();
		copy.Payload = copy.Payload.Trim();
		copy.L7 = copy.L7.Trim();
		copy.Positions = copy.Positions.Trim();
		copy.InterfaceName = copy.InterfaceName?.Trim() ?? string.Empty;
		if (copy.Id.IsNullOrEmpty())
		{
			copy.Id = $"{"custom:zapret2:"}{Guid.NewGuid():N}";
		}
		if (!copy.Id.StartsWith("custom:zapret2:", StringComparison.Ordinal))
		{
			throw new InvalidDataException("Custom Zapret2 profile ID is invalid.");
		}
		Zapret2ProfileValidationResult zapret2ProfileValidationResult = Validate(copy);
		if (!zapret2ProfileValidationResult.Success)
		{
			throw new InvalidDataException(zapret2ProfileValidationResult.Message);
		}
		lock (_sync)
		{
			EnsureLoaded();
			int num = _customProfiles.FindIndex((Zapret2ProfileDefinition x) => x.Id == copy.Id);
			if (num >= 0)
			{
				_customProfiles[num] = copy;
			}
			else
			{
				_customProfiles.Add(copy);
			}
			Save();
		}
		return copy.Clone();
	}

	public bool DeleteCustomProfile(string profileId)
	{
		if (!profileId.StartsWith("custom:zapret2:", StringComparison.Ordinal))
		{
			return false;
		}
		lock (_sync)
		{
			EnsureLoaded();
			bool num = _customProfiles.RemoveAll((Zapret2ProfileDefinition x) => x.Id == profileId) > 0;
			if (num)
			{
				Save();
			}
			return num;
		}
	}

	public string ExportProfile(string profileId)
	{
		if (!TryGetProfile(profileId, out Zapret2ProfileDefinition profile) || profile.IsBuiltIn)
		{
			throw new InvalidDataException("Only custom Zapret2 profiles can be exported.");
		}
		return JsonSerializer.Serialize(new Zapret2ProfileExport
		{
			Profile = profile
		}, new JsonSerializerOptions
		{
			WriteIndented = true
		});
	}

	public Zapret2ProfileDefinition ImportProfile(string json)
	{
		Zapret2ProfileExport? obj = JsonSerializer.Deserialize<Zapret2ProfileExport>(json) ?? throw new InvalidDataException("Invalid Zapret2 profile JSON.");
		if (obj.Schema != "v2app.zapret2-profile/v1")
		{
			throw new InvalidDataException("Unsupported Zapret2 profile schema.");
		}
		Zapret2ProfileDefinition zapret2ProfileDefinition = obj.Profile ?? throw new InvalidDataException("Zapret2 profile payload is missing.");
		zapret2ProfileDefinition.IsBuiltIn = false;
		if (zapret2ProfileDefinition.Id.IsNullOrEmpty() || !zapret2ProfileDefinition.Id.StartsWith("custom:zapret2:", StringComparison.Ordinal))
		{
			zapret2ProfileDefinition.Id = $"{"custom:zapret2:"}{Guid.NewGuid():N}";
		}
		return SaveCustomProfile(zapret2ProfileDefinition);
	}

	public static IReadOnlyList<Zapret2ProfileDefinition> GetBuiltInProfiles()
	{
		return new global::_003C_003Ez__ReadOnlyArray<Zapret2ProfileDefinition>(new Zapret2ProfileDefinition[2]
		{
			new Zapret2ProfileDefinition
			{
				Id = "builtin:zapret2:tls-generic:v1",
				Name = "Zapret2 · tcpseg r260 (generic)",
				IsBuiltIn = true,
				Payload = "tls_client_hello",
				L7 = "tls",
				Positions = "0,midsld",
				Repeats = 260,
				IpId = "rnd",
				PortMode = "node",
				AddressFamily = "ipv4",
				DestinationScope = "node"
			},
			new Zapret2ProfileDefinition
			{
				Id = "builtin:zapret2:tls-ws:v1",
				Name = "Zapret2 · tcpseg pos 0,1 r260",
				IsBuiltIn = true,
				Payload = "tls_client_hello",
				L7 = "tls",
				Positions = "0,1",
				Repeats = 260,
				IpId = "rnd",
				PortMode = "node",
				AddressFamily = "ipv4",
				DestinationScope = "node"
			}
		});
	}

	private void EnsureLoaded()
	{
		if (_customProfiles != null)
		{
			return;
		}
		string storagePath = GetStoragePath();
		if (!File.Exists(storagePath))
		{
			_customProfiles = new List<Zapret2ProfileDefinition>();
			return;
		}
		try
		{
			_customProfiles = JsonSerializer.Deserialize<List<Zapret2ProfileDefinition>>(File.ReadAllText(storagePath)) ?? new List<Zapret2ProfileDefinition>();
			_customProfiles = _customProfiles.Where((Zapret2ProfileDefinition x) => x.Id.StartsWith("custom:zapret2:", StringComparison.Ordinal) && Validate(x).Success).Select(delegate(Zapret2ProfileDefinition x)
			{
				x.IsBuiltIn = false;
				return x;
			}).ToList();
		}
		catch (Exception ex)
		{
			Logging.SaveLog("Zapret2ProfileManager load", ex);
			_customProfiles = new List<Zapret2ProfileDefinition>();
		}
	}

	private void Save()
	{
		string storagePath = GetStoragePath();
		Directory.CreateDirectory(Path.GetDirectoryName(storagePath));
		File.WriteAllText(storagePath, JsonSerializer.Serialize(_customProfiles, new JsonSerializerOptions
		{
			WriteIndented = true
		}));
	}

	private string GetStoragePath()
	{
		return _storagePath ?? Utils.GetConfigPath("zapret2-custom-profiles.json");
	}
}
