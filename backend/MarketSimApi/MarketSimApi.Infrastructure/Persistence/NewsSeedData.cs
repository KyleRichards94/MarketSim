using MarketSimApi.Domain.Entities;

namespace MarketSimApi.Infrastructure.Persistence;

/// <summary>
/// Deterministic seed for the 100 hand-authored news-shock templates. Built from a small set
/// of authored archetypes (per sector) crossed with five intensity tiers, so the prose is
/// consistent and the shock parameters scale sensibly. IDs derive from the row index so
/// migrations don't drift. Prose keeps {ticker}/{sector} tokens for runtime substitution.
/// Later this table is fed by a shock portal / AI generation — the runtime shape is unchanged.
/// </summary>
public static class NewsSeedData
{
    #region - - - Fields - - -

    // Five intensity tiers shared by every archetype: label, target move (fraction of price),
    // and how long (simulated seconds) the shock decays over.
    private static readonly (string Label, decimal Magnitude, int DurationSeconds)[] s_Intensities =
    [
        ("Rumored", 0.02m, 1800),
        ("Minor", 0.05m, 3600),
        ("Notable", 0.09m, 7200),
        ("Major", 0.14m, 14400),
        ("Historic", 0.20m, 23400),
    ];

    // Five authored archetypes per sector. FlowOn is a JSON map of *other* sector -> coefficient.
    private static readonly Archetype[] s_Archetypes =
    [
        // --- Tech ---
        new("Tech", "{ticker} unveils breakthrough chip", ShockDirection.Bullish,
            "{ticker} revealed a next-generation processor that early benchmarks suggest could redraw the {sector} landscape and pressure every rival's roadmap.",
            "Analysts expect order books to swell over the coming quarters as {sector} buyers scramble to secure supply.",
            "\"This is the kind of leap that resets a category,\" said one sell-side analyst. \"Everyone else is now a generation behind.\"",
            "{\"Social\":0.35,\"Infrastructure\":0.15,\"Commodities\":-0.10}"),
        new("Tech", "{ticker} hit by major data breach", ShockDirection.Bearish,
            "A breach at {ticker} exposed millions of records, triggering regulatory scrutiny and a scramble to reassure customers across the {sector} space.",
            "Forecasts point to elevated compliance costs and softer guidance until the fallout is contained.",
            "\"Trust is the product in {sector}, and that just took a hit,\" a cybersecurity strategist warned.",
            "{\"Social\":-0.30,\"Infrastructure\":-0.05}"),
        new("Tech", "{ticker} faces antitrust probe", ShockDirection.Bearish,
            "Regulators opened an antitrust investigation into {ticker}, casting a shadow over the wider {sector} sector's deal-making.",
            "Expect overhang on the stock until the scope of remedies becomes clear.",
            "\"Litigation risk is notoriously hard to price,\" noted a governance expert. \"Markets hate that.\"",
            "{\"Social\":-0.20}"),
        new("Tech", "{ticker} posts blockbuster earnings", ShockDirection.Bullish,
            "{ticker} smashed expectations, with margins and cloud growth both surprising to the upside and lifting sentiment across {sector}.",
            "Upgrades are likely as the Street re-rates the growth trajectory.",
            "\"A clean beat-and-raise,\" one portfolio manager said. \"Momentum begets momentum here.\"",
            "{\"Social\":0.25,\"Infrastructure\":0.10}"),
        new("Tech", "{ticker} issues product recall", ShockDirection.Bearish,
            "{ticker} recalled a flagship device over a safety defect, denting its brand and rippling through {sector} supplier relationships.",
            "Near-term unit sales are likely to slip while the fix is rolled out.",
            "\"Recalls are survivable, but the timing here is brutal,\" a hardware analyst observed.",
            "{\"Social\":-0.15,\"Commodities\":-0.05}"),

        // --- Infrastructure ---
        new("Infrastructure", "{ticker} wins landmark grid contract", ShockDirection.Bullish,
            "{ticker} secured a multi-year contract to expand regional capacity, a marquee win for the {sector} sector.",
            "Backlog visibility improves markedly; expect steadier revenue for years.",
            "\"This is annuity-like revenue,\" an infrastructure analyst said. \"The market loves predictability.\"",
            "{\"Commodities\":0.30,\"Tech\":0.10}"),
        new("Infrastructure", "{ticker} suffers cascading outage", ShockDirection.Bearish,
            "A cascading outage at {ticker} disrupted service for hours, raising hard questions about resilience across {sector}.",
            "Remediation spend and possible penalties weigh on the outlook.",
            "\"Reliability is the whole promise,\" a utilities expert said. \"Breaking it is expensive.\"",
            "{\"Tech\":-0.20,\"Social\":-0.10}"),
        new("Infrastructure", "{ticker} clears key regulatory approval", ShockDirection.Bullish,
            "{ticker} received regulatory approval to proceed with a major project, unblocking growth for the {sector} sector.",
            "Capital can now be deployed with far less headline risk.",
            "\"Approval was the gating item,\" a project-finance specialist noted. \"The path is clearer now.\"",
            "{\"Commodities\":0.20}"),
        new("Infrastructure", "{ticker} flags major cost overrun", ShockDirection.Bearish,
            "{ticker} disclosed a significant cost overrun on a flagship build, souring sentiment toward {sector} capital projects.",
            "Guidance is likely to be trimmed as budgets are reset.",
            "\"Overruns rarely come alone,\" a construction analyst cautioned.",
            "{\"Commodities\":-0.15}"),
        new("Infrastructure", "{ticker} reports record throughput", ShockDirection.Bullish,
            "{ticker} moved record volumes this period, signalling robust demand across the {sector} network.",
            "Operating leverage should flow through to earnings.",
            "\"Volume at these levels is a very good problem to have,\" an analyst remarked.",
            "{\"Tech\":0.15,\"Commodities\":0.15}"),

        // --- Commodities ---
        new("Commodities", "{ticker} rocked by supply shock", ShockDirection.Bullish,
            "A sudden supply disruption sent prices sharply higher, and {ticker} stands to benefit as {sector} scarcity bites.",
            "Spot prices could stay elevated until supply normalises.",
            "\"Scarcity is a producer's best friend,\" a commodities strategist said.",
            "{\"Infrastructure\":-0.25,\"Tech\":-0.15}"),
        new("Commodities", "{ticker} hit by demand collapse", ShockDirection.Bearish,
            "Weakening demand undercut {ticker}, dragging on the broader {sector} complex.",
            "Inventories are building; expect price pressure to persist near-term.",
            "\"Demand destruction is hard to reverse quickly,\" an economist warned.",
            "{\"Infrastructure\":-0.10}"),
        new("Commodities", "{ticker} announces major discovery", ShockDirection.Bullish,
            "{ticker} announced a sizeable new discovery, expanding its resource base and reshaping {sector} reserve rankings.",
            "Reserve upgrades typically drive a re-rating over time.",
            "\"More barrels in the ground is more optionality,\" a resources analyst said.",
            "{\"Infrastructure\":0.15}"),
        new("Commodities", "{ticker} caught in export ban", ShockDirection.Bullish,
            "A surprise export ban tightened availability, lifting {ticker} as {sector} buyers compete for constrained supply.",
            "Expect volatile pricing while trade flows re-route.",
            "\"Policy shocks are the wild card in commodities,\" a trader noted.",
            "{\"Infrastructure\":-0.20,\"Social\":-0.05}"),
        new("Commodities", "{ticker} pressured by record glut", ShockDirection.Bearish,
            "A bumper season flooded the market, weighing on {ticker} and the wider {sector} sector.",
            "Prices may stay soft until the surplus clears.",
            "\"Gluts unwind slowly,\" a market analyst cautioned.",
            "{\"Social\":0.10}"),

        // --- Social ---
        new("Social", "{ticker} sees user growth surge", ShockDirection.Bullish,
            "{ticker} reported a surge in active users, reigniting enthusiasm for the {sector} sector's engagement story.",
            "Monetisation upside comes into focus as the base expands.",
            "\"Growth at scale is rare and richly rewarded,\" an internet analyst said.",
            "{\"Tech\":0.30}"),
        new("Social", "{ticker} faces advertiser boycott", ShockDirection.Bearish,
            "A wave of advertisers paused spending on {ticker}, pressuring {sector} ad revenue expectations.",
            "Near-term revenue guidance is at risk until sponsors return.",
            "\"Ad dollars are fickle and follow headlines,\" a media strategist observed.",
            "{\"Tech\":-0.20}"),
        new("Social", "{ticker} launches viral product", ShockDirection.Bullish,
            "{ticker}'s new product went viral, driving downloads and buzz across the {sector} sector.",
            "Sustained engagement could translate into a durable revenue stream.",
            "\"Virality is a spark; retention is the fire,\" a growth expert said.",
            "{\"Tech\":0.25,\"Commodities\":0.05}"),
        new("Social", "{ticker} embroiled in content scandal", ShockDirection.Bearish,
            "A content-moderation scandal engulfed {ticker}, inviting scrutiny of the whole {sector} sector.",
            "Reputational repair costs and regulatory attention loom.",
            "\"Moderation failures scale as fast as the platforms do,\" a policy analyst warned.",
            "{\"Tech\":-0.15}"),
        new("Social", "{ticker} loses top creators", ShockDirection.Bearish,
            "Several marquee creators left {ticker} for rivals, raising doubts about {sector} platform stickiness.",
            "Engagement could soften if audiences follow the talent.",
            "\"Creators are the supply side here,\" a media economist noted. \"Losing them hurts.\"",
            "{\"Tech\":-0.10}"),
    ];

    #endregion

    #region - - - Methods - - -

    // 5 archetypes x 4 sectors x 5 intensity tiers = 100 deterministic rows.
    public static NewsEvent[] Build()
    {
        var _Events = new List<NewsEvent>(s_Archetypes.Length * s_Intensities.Length);

        for (var _A = 0; _A < s_Archetypes.Length; _A++)
        {
            var _Arch = s_Archetypes[_A];
            for (var _I = 0; _I < s_Intensities.Length; _I++)
            {
                var _Intensity = s_Intensities[_I];
                _Events.Add(new NewsEvent
                {
                    ID = EventId(_A * s_Intensities.Length + _I),
                    Sector = _Arch.Sector,
                    Headline = $"{_Intensity.Label}: {_Arch.Headline}",
                    Details = _Arch.Details,
                    Forecasts = _Arch.Forecasts,
                    ExpertOpinions = _Arch.ExpertOpinions,
                    Direction = _Arch.Direction,
                    Magnitude = _Intensity.Magnitude,
                    DurationSeconds = _Intensity.DurationSeconds,
                    FlowOn = _Arch.FlowOn,
                });
            }
        }

        return _Events.ToArray();
    }

    private static Guid EventId(int index) => Guid.Parse($"e0e00000-0000-0000-0000-{index:D12}");

    #endregion

    #region - - - Nested Types - - -

    private sealed record Archetype(
        string Sector,
        string Headline,
        ShockDirection Direction,
        string Details,
        string Forecasts,
        string ExpertOpinions,
        string FlowOn);

    #endregion
}
