using System;
using System.Threading.Tasks;

using CoPilotStatusExtension.GitHubApiModels;
using CoPilotStatusExtension.Models;
using CoPilotStatusExtension.ViewModels;

using Xunit;

//-----------------------------------------------------------------------------------------------------------------------------------------
namespace CoPilotStatusExtension.Tests.ViewModels;

//-----------------------------------------------------------------------------------------------------------------------------------------
public sealed class GitHubStatusBarViewModelTests
{
	//-----------------------------------------------------------------------------------------------------------------
	#region Test Helper

	private static GitHubStatusBarViewModel CreateViewModelWithPremiumQuota(long premiumResetAt, DateTimeOffset responseResetDate)
	{
		CopilotQuotaResponse quota = new ()
		{
			QuotaResetDateUtc	= responseResetDate,
			QuotaSnapshots		= new ()
			{
				PremiumInteractions = new ()
				{
					Entitlement		= 100,
					QuotaResetAt	= premiumResetAt,
				},
			},
		};

		GitHubStatusBarViewModel viewModel = new ();
		viewModel.SetData(null, null, quota, null);
		return viewModel;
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
	#region Test Methods: Main Quota

	[Fact]
	public void SetData_KeepsPremiumQuotaWhenFullyUsedEvenWithCompletionsPreferred()
	{
		CopilotQuotaResponse quota = new ()
		{
			Login = "octocat",
			CopilotPlan = "individual",
			QuotaSnapshots = new ()
			{
				PremiumInteractions = new () { QuotaId = "premium_interactions", Entitlement = 100, PercentRemaining = 0d },
				Completions = new () { QuotaId = "completions", Entitlement = 2000, PercentRemaining = 0.95d },
			},
		};
		GitHubStatusBarViewModel viewModel = new (EFreeQuotaIndicator.Completions);

		viewModel.SetData(null, null, quota, null);

		Assert.Equal("premium_interactions", viewModel.MainQuotaId);
		Assert.Equal(1d, viewModel.MainQuotaUsedPercent);
		Assert.True(viewModel.CanOpenPremiumUsagePage);
	}

	[Theory]
	[InlineData(null, "chat", 0.593d, 0)]
	[InlineData("Chat", "chat", 0.593d, 0)]
	[InlineData("Completions", "completions", 0.046d, 1)]
	public async Task SetData_UsesConfiguredQuotaWhenPremiumEntitlementIsZero(string? setting, string expectedQuotaId, double expectedUsage, int resetOffsetDays)
	{
		const string SettingName = "COPILOT_STATUS_FREE_QUOTA";
		DateTimeOffset chatReset = new (2026, 12, 1, 0, 0, 0, TimeSpan.Zero);
		CopilotQuotaResponse quota = new ()
		{
			Login = "octocat",
			QuotaResetDateUtc = chatReset.AddDays(2),
			QuotaSnapshots = new ()
			{
				PremiumInteractions = new () { QuotaId = "premium_interactions" },
				Chat = new () { QuotaId = "chat", Entitlement = 200, PercentRemaining = 0.407d, QuotaResetAt = chatReset.ToUnixTimeSeconds() },
				Completions = new () { QuotaId = "completions", Entitlement = 2000, PercentRemaining = 0.954d, QuotaResetAt = chatReset.AddDays(1).ToUnixTimeSeconds() },
			},
		};

		string? originalSetting = Environment.GetEnvironmentVariable(SettingName);
		EFreeQuotaIndicator freeQuotaIndicator;
		try
		{
			Environment.SetEnvironmentVariable(SettingName, setting);
			freeQuotaIndicator = await ExtensionSettings.LoadFreeQuotaIndicatorAsync();
		}
		finally
		{
			Environment.SetEnvironmentVariable(SettingName, originalSetting);
		}

		GitHubStatusBarViewModel viewModel = new (freeQuotaIndicator);
		viewModel.SetData(null, null, quota, null);

		Assert.Equal(expectedQuotaId, viewModel.MainQuotaId);
		Assert.Equal(expectedUsage, Assert.IsType<double>(viewModel.MainQuotaUsedPercent), precision: 8);
		Assert.Equal($"octocat: {expectedUsage:P1}", viewModel.StatusText);
		Assert.Equal(chatReset.AddDays(resetOffsetDays), viewModel.MainQuotaResetDateUtc);
		Assert.Collection(viewModel.QuotaDetails,
			detail => Assert.Equal("premium_interactions", detail.QuotaId),
			detail => Assert.Equal("chat", detail.QuotaId),
			detail => Assert.Equal("completions", detail.QuotaId));
	}

	[Fact]
	public void SetData_FallsBackToChatWhenPreferredCompletionsQuotaIsUnlimited()
	{
		CopilotQuotaResponse quota = new ()
		{
			Login = "octocat",
			CopilotPlan = "individual",
			QuotaSnapshots = new ()
			{
				Chat = new () { QuotaId = "chat", Entitlement = 200, PercentRemaining = 1d },
				Completions = new () { QuotaId = "completions", Entitlement = 2000, Unlimited = true },
			},
		};
		GitHubStatusBarViewModel viewModel = new (EFreeQuotaIndicator.Completions);

		viewModel.SetData(null, null, quota, null);

		Assert.Equal("chat", viewModel.MainQuotaId);
		Assert.Equal(0d, viewModel.MainQuotaUsedPercent);
		Assert.False(viewModel.CanOpenPremiumUsagePage);
	}

	[Fact]
	public void SetData_ClearsIndicatorWhenRefreshedQuotasAreUnavailable()
	{
		GitHubStatusBarViewModel viewModel = CreateViewModelWithPremiumQuota(0, DateTimeOffset.UtcNow.AddDays(1));
		CopilotQuotaResponse quota = new ()
		{
			Login = "octocat",
			QuotaResetDateUtc = DateTimeOffset.UtcNow.AddDays(1),
		};

		viewModel.SetData(null, null, quota, null);

		Assert.Equal("octocat", viewModel.StatusText);
		Assert.Null(viewModel.MainQuotaUsedPercent);
		Assert.Null(viewModel.CurrentPeriodElapsedPercent);
	}

	#endregion Test Methods: Main Quota

	//-----------------------------------------------------------------------------------------------------------------
	#region Test Methods: Quota Period

	[Fact]
	public void MainQuotaResetDateUtc_PrefersSelectedQuotaTimestamp()
	{
		//---- ARRANGE --------------------------------------------------------
		DateTimeOffset premiumResetDate		= new(2026, 11, 1, 0, 0, 0, TimeSpan.Zero);
		DateTimeOffset responseResetDate	= new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);

		//---- ACT ------------------------------------------------------------
		GitHubStatusBarViewModel viewModel = CreateViewModelWithPremiumQuota(premiumResetDate.ToUnixTimeSeconds(), responseResetDate);

		//---- ASSERT ---------------------------------------------------------
		Assert.Equal(premiumResetDate, viewModel.MainQuotaResetDateUtc);
	}

	[Theory]
	[InlineData(-1)]
	[InlineData(0)]
	[InlineData(long.MaxValue)]
	public void MainQuotaResetDateUtc_FallsBackWhenQuotaTimestampIsInvalid(long testUnixSeconds)
	{
		//---- ARRANGE --------------------------------------------------------
		DateTimeOffset responseResetDate = new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);

		//---- ACT ------------------------------------------------------------
		GitHubStatusBarViewModel viewModel = CreateViewModelWithPremiumQuota(testUnixSeconds, responseResetDate);

		//---- ASSERT ---------------------------------------------------------
		Assert.Equal(responseResetDate, viewModel.MainQuotaResetDateUtc);
	}

	[Fact]
	public void MainQuotaResetDateUtc_ReturnsNullWhenNoResetDateIsAvailable()
	{
		GitHubStatusBarViewModel viewModel = CreateViewModelWithPremiumQuota(0, default);

		Assert.Null(viewModel.MainQuotaResetDateUtc);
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
