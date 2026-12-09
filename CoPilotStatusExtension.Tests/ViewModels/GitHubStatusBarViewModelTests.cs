using System;
using System.Globalization;

using CoPilotStatusExtension.GitHubApiModels;
using CoPilotStatusExtension.ViewModels;
using CoPilotStatusExtension.Views.Converters;

using Xunit;

//-----------------------------------------------------------------------------------------------------------------------------------------
namespace CoPilotStatusExtension.Tests.ViewModels;

//-----------------------------------------------------------------------------------------------------------------------------------------
public sealed class GitHubStatusBarViewModelTests
{
	//-----------------------------------------------------------------------------------------------------------------
	#region Test Helper

	private static CopilotQuotaResponse CreateQuotaResponse(long premiumResetAt, DateTimeOffset responseResetDate, int premiumEntitlement = 300)
	{
		return new()
		{
			QuotaResetDateUtc	= responseResetDate,
			QuotaSnapshots		= new QuotaSnapshots
			{
				PremiumInteractions = new ()
				{
					Entitlement		= premiumEntitlement,
					QuotaResetAt	= premiumResetAt
				},
			},
		};
	}

	#endregion Test Helper

	//-----------------------------------------------------------------------------------------------------------------
	#region Test Data

	public static TheoryData<DateTimeOffset, DateTimeOffset, double> CalculateCurrentPeriodElapsedPercentTestData()
	{
		DateTimeOffset periodEnd = new(2026, 10, 1, 0, 0, 0, TimeSpan.Zero);
		return new()
		{
			{ periodEnd, periodEnd.AddMonths(-1).AddTicks(-1),	0d },
			{ periodEnd, periodEnd.AddMonths(-1),				0d },
			{ periodEnd, periodEnd,								1d },
			{ periodEnd, periodEnd.AddTicks(1),					1d },
		};
	}

	#endregion Test Data

	//-----------------------------------------------------------------------------------------------------------------
	#region Meta Tests

	[Fact]
	public void CalculateCurrentPeriodElapsedPercentTestData_ContainsTestData()
		=> Assert.NotEmpty(CalculateCurrentPeriodElapsedPercentTestData());

	#endregion Meta Tests

	//-----------------------------------------------------------------------------------------------------------------
	#region Test Methods: Displayed Quota

	[Theory]
	[InlineData(1d)]
	[InlineData(0.75d)]
	[InlineData(0d)]
	public void SetData_UsesChatUsageWhenPremiumEntitlementIsZero(double chatPercentRemaining)
	{
		//---- ARRANGE --------------------------------------------------------
		GitHubStatusBarViewModel viewModel = new ();
		QuotaDetail premiumQuota = new () { Entitlement = 0, PercentRemaining = 0d };
		QuotaDetail chatQuota = new () { Entitlement = 50, PercentRemaining = chatPercentRemaining };
		CopilotQuotaResponse quota = new ()
		{
			Login = "free-user",
			QuotaSnapshots = new () { PremiumInteractions = premiumQuota, Chat = chatQuota },
		};

		//---- ACT ------------------------------------------------------------
		viewModel.SetData(null, null, quota, null);

		//---- ASSERT ---------------------------------------------------------
		Assert.Equal(chatQuota.PercentUsed, viewModel.PremiumInteractionsUsedPercent);
		Assert.Equal($"free-user: {chatQuota.PercentUsed:P1}", viewModel.StatusText);
		Assert.Collection(viewModel.QuotaDetails,
			detail => Assert.Same(premiumQuota, detail),
			detail => Assert.Same(chatQuota, detail),
			detail => Assert.Same(quota.QuotaSnapshots.Completions, detail));
	}

	[Theory]
	[InlineData(300, false, 0.75d)]
	[InlineData(300, false, 0d)]
	[InlineData(0, true, 1d)]
	public void SetData_PreservesPremiumUsageWhenEntitledOrUnlimited(int entitlement, bool unlimited, double percentRemaining)
	{
		//---- ARRANGE --------------------------------------------------------
		GitHubStatusBarViewModel viewModel = new ();
		QuotaDetail premiumQuota = new ()
		{
			Entitlement = entitlement,
			Unlimited = unlimited,
			PercentRemaining = percentRemaining,
		};
		CopilotQuotaResponse quota = new ()
		{
			Login = "paid-user",
			QuotaSnapshots = new ()
			{
				PremiumInteractions = premiumQuota,
				Chat = new () { Entitlement = 50, PercentRemaining = 0.5d },
			},
		};

		//---- ACT ------------------------------------------------------------
		viewModel.SetData(null, null, quota, null);

		//---- ASSERT ---------------------------------------------------------
		Assert.Equal(premiumQuota.PercentUsed, viewModel.PremiumInteractionsUsedPercent);
		Assert.Equal($"paid-user: {premiumQuota.PercentUsed:P1}", viewModel.StatusText);
	}

	[Fact]
	public void SetData_PreservesPremiumUsageWhenChatIsUnavailable()
	{
		//---- ARRANGE --------------------------------------------------------
		GitHubStatusBarViewModel viewModel = new ();
		CopilotQuotaResponse quota = CreateQuotaResponse(0, default, premiumEntitlement: 0);
		quota.QuotaSnapshots!.Chat = null!;

		//---- ACT ------------------------------------------------------------
		viewModel.SetData(null, null, quota, null);

		//---- ASSERT ---------------------------------------------------------
		Assert.Equal(quota.QuotaSnapshots!.PremiumInteractions!.PercentUsed, viewModel.PremiumInteractionsUsedPercent);
	}

	[Fact]
	public void SetData_ReturnsNoUsageWhenQuotaIsUnavailable()
	{
		//---- ARRANGE --------------------------------------------------------
		GitHubStatusBarViewModel viewModel = new ();

		//---- ACT ------------------------------------------------------------
		viewModel.SetData(null, null, null, null);

		//---- ASSERT ---------------------------------------------------------
		Assert.Null(viewModel.PremiumInteractionsUsedPercent);
		Assert.Equal("Status not available", viewModel.StatusText);
	}

	[Theory]
	[InlineData(0)]
	[InlineData(-1)]
	[InlineData(long.MaxValue)]
	public void GetPremiumInteractionsResetDateUtc_UsesResponseResetWhenChatTimestampIsInvalid(long chatResetAt)
	{
		//---- ARRANGE --------------------------------------------------------
		DateTimeOffset responseResetDate = new (2026, 12, 1, 0, 0, 0, TimeSpan.Zero);
		CopilotQuotaResponse quota = CreateQuotaResponse(responseResetDate.AddMonths(-1).ToUnixTimeSeconds(), responseResetDate, premiumEntitlement: 0);
		quota.QuotaSnapshots!.Chat = new () { Entitlement = 50, QuotaResetAt = chatResetAt };

		//---- ACT ------------------------------------------------------------
		DateTimeOffset? resetDate = GitHubStatusBarViewModel.GetPremiumInteractionsResetDateUtc(quota);

		//---- ASSERT ---------------------------------------------------------
		Assert.Equal(responseResetDate, resetDate);
	}

	[Fact]
	public void GetPremiumInteractionsResetDateUtc_UsesChatResetWhenPremiumEntitlementIsZero()
	{
		//---- ARRANGE --------------------------------------------------------
		DateTimeOffset chatResetDate = new (2026, 11, 1, 0, 0, 0, TimeSpan.Zero);
		DateTimeOffset premiumResetDate = chatResetDate.AddMonths(1);
		CopilotQuotaResponse quota = CreateQuotaResponse(premiumResetDate.ToUnixTimeSeconds(), premiumResetDate, premiumEntitlement: 0);
		quota.QuotaSnapshots!.Chat = new () { Entitlement = 50, QuotaResetAt = chatResetDate.ToUnixTimeSeconds() };

		//---- ACT ------------------------------------------------------------
		DateTimeOffset? resetDate = GitHubStatusBarViewModel.GetPremiumInteractionsResetDateUtc(quota);

		//---- ASSERT ---------------------------------------------------------
		Assert.Equal(chatResetDate, resetDate);
	}

	#endregion Test Methods: Displayed Quota

	//-----------------------------------------------------------------------------------------------------------------
	#region Test Methods: GetPremiumInteractionsResetDateUtc

	[Fact]
	public void GetPremiumInteractionsResetDateUtc_PrefersPremiumInteractionsTimestamp()
	{
		//---- ARRANGE --------------------------------------------------------
		DateTimeOffset premiumResetDate		= new(2026, 11, 1, 0, 0, 0, TimeSpan.Zero);
		DateTimeOffset responseResetDate	= new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);

		//---- ACT ------------------------------------------------------------
		CopilotQuotaResponse quota = CreateQuotaResponse(premiumResetDate.ToUnixTimeSeconds(), responseResetDate);

		//---- ASSERT ---------------------------------------------------------
		Assert.Equal(premiumResetDate, GitHubStatusBarViewModel.GetPremiumInteractionsResetDateUtc(quota));
	}

	[Theory]
	[InlineData(-1)]
	[InlineData(0)]
	[InlineData(long.MaxValue)]
	public void GetPremiumInteractionsResetDateUtc_FallsBackWhenPremiumTimestampIsInvalid(long testUnixSeconds)
	{
		//---- ARRANGE --------------------------------------------------------
		DateTimeOffset responseResetDate = new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);

		//---- ACT ------------------------------------------------------------
		CopilotQuotaResponse quota = CreateQuotaResponse(testUnixSeconds, responseResetDate);

		//---- ASSERT ---------------------------------------------------------
		Assert.Equal(responseResetDate, GitHubStatusBarViewModel.GetPremiumInteractionsResetDateUtc(quota));
	}

	[Fact]
	public void GetPremiumInteractionsResetDateUtc_ReturnsNullWhenNoResetDateIsAvailable()
	{
		//---- ARRANGE --------------------------------------------------------
		//---- ACT ------------------------------------------------------------
		//---- ASSERT ---------------------------------------------------------
		Assert.Null(GitHubStatusBarViewModel.GetPremiumInteractionsResetDateUtc(null));
		Assert.Null(GitHubStatusBarViewModel.GetPremiumInteractionsResetDateUtc(new CopilotQuotaResponse()));
	}

	[Fact]
	public void CalculateCurrentPeriodElapsedPercent_ReturnsNull_WhenResetIsUnavailable()
	{
		//---- ARRANGE --------------------------------------------------------
		//---- ACT ------------------------------------------------------------
		double? elapsed = GitHubStatusBarViewModel.CalculateCurrentPeriodElapsedPercent(null, DateTimeOffset.UtcNow);

		//---- ASSERT ---------------------------------------------------------
		Assert.Null(elapsed);
	}

	[Theory]
	[MemberData(nameof(CalculateCurrentPeriodElapsedPercentTestData))]
	public void CalculateCurrentPeriodElapsedPercent_ClampsAtPeriodBoundaries(DateTimeOffset testPeriodEnd, DateTimeOffset testNowDateTime, double expectedElapsedPercent)
	{
		//---- ARRANGE --------------------------------------------------------
		//---- ACT ------------------------------------------------------------
		//---- ASSERT ---------------------------------------------------------
		Assert.Equal(expectedElapsedPercent, GitHubStatusBarViewModel.CalculateCurrentPeriodElapsedPercent(testPeriodEnd, testNowDateTime));
	}

	[Fact]
	public void CalculateCurrentPeriodElapsedPercent_UsesCalendarMonthLength()
	{
		//---- ARRANGE --------------------------------------------------------
		DateTimeOffset periodEnd	= new(2026, 3, 31, 0, 0, 0, TimeSpan.Zero);
		DateTimeOffset now			= new(2026, 3, 15, 12, 0, 0, TimeSpan.Zero);

		//---- ACT ------------------------------------------------------------
		double? elapsed = GitHubStatusBarViewModel.CalculateCurrentPeriodElapsedPercent(periodEnd, now);

		//---- ASSERT ---------------------------------------------------------
		Assert.Equal(0.5d, elapsed!.Value, 0.0000001d);
	}

	#endregion Test Methods
}
