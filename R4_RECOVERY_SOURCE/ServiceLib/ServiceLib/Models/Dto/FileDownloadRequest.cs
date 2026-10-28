using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Runtime.CompilerServices;

namespace ServiceLib.Models.Dto;

public record FileDownloadRequest
{
	public required string FileUrl { get; init; }

	public required string FilePath { get; init; }

	public string? DisplayFileName { get; init; }

	public string FileName => DisplayFileName ?? Path.GetFileName(FilePath);

	[CompilerGenerated]
	[SetsRequiredMembers]
	protected FileDownloadRequest(FileDownloadRequest original)
	{
		FileUrl = original.FileUrl;
		FilePath = original.FilePath;
		DisplayFileName = original.DisplayFileName;
	}

	public FileDownloadRequest()
	{
	}
}
