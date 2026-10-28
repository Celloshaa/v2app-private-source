using System;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

namespace ServiceLib.Models.Dto;

public record FileDownloadState
{
	public required FileDownloadRequest Request { get; init; }

	public long DownloadedBytes { get; init; }

	public long TotalBytes { get; init; }

	public double SpeedBytesPerSecond { get; init; }

	public bool Completed { get; init; }

	public Exception? Error { get; init; }

	public bool IsFailed => Error != null;

	[CompilerGenerated]
	[SetsRequiredMembers]
	protected FileDownloadState(FileDownloadState original)
	{
		Request = original.Request;
		DownloadedBytes = original.DownloadedBytes;
		TotalBytes = original.TotalBytes;
		SpeedBytesPerSecond = original.SpeedBytesPerSecond;
		Completed = original.Completed;
		Error = original.Error;
	}

	public FileDownloadState()
	{
	}
}
