using System;
using System.Threading.Tasks;

using CoPilotStatusExtension.Helper;

namespace CoPilotStatusExtension.Models;

internal enum EFreeQuotaIndicator
{
	Chat,
	Completions,
}

internal static class ExtensionSettings
{
	private const string FreeQuotaIndicatorVariable = "COPILOT_STATUS_FREE_QUOTA";

	internal static async Task<EFreeQuotaIndicator> LoadFreeQuotaIndicatorAsync()
	{
		string? value = Environment.GetEnvironmentVariable(FreeQuotaIndicatorVariable)?.Trim();

		if (string.Equals(value, nameof(EFreeQuotaIndicator.Completions), StringComparison.OrdinalIgnoreCase))
			return EFreeQuotaIndicator.Completions;

		if (!string.IsNullOrEmpty(value) && !string.Equals(value, nameof(EFreeQuotaIndicator.Chat), StringComparison.OrdinalIgnoreCase))
			await ExtensionLogger.LogAsync($"Invalid {FreeQuotaIndicatorVariable} setting. Expected Chat or Completions; using Chat.");

		return EFreeQuotaIndicator.Chat;
	}
}
