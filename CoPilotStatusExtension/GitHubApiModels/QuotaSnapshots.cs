
using System.Collections.Generic;

using Newtonsoft.Json;

//-----------------------------------------------------------------------------------------------------------------------------------------
namespace CoPilotStatusExtension.GitHubApiModels;

//-----------------------------------------------------------------------------------------------------------------------------------------
public sealed class QuotaSnapshots
{
	[JsonProperty("chat")]
	public QuotaDetail? Chat { get; set; }

	[JsonProperty("completions")]
	public QuotaDetail? Completions { get; set; }

	[JsonProperty("premium_interactions")]
	public QuotaDetail? PremiumInteractions { get; set; }

	internal IEnumerable<QuotaDetail> GetDetails()
	{
		if (PremiumInteractions is { } premiumInteractions)
			yield return premiumInteractions;

		if (Chat is { } chat)
			yield return chat;

		if (Completions is { } completions)
			yield return completions;
	}
}
