using MarketSimApi.Application.Simulation.Determinism;
using MarketSimApi.Application.Simulation.Strategies;

namespace MarketSimApi.Application.Simulation;

// One archetype's slot in a bot mix: its tape tag (bot ids read "{symbol}-{tag}-{index}"),
// how many of it exist at base scale, and the factory that gives each member its strategy
// (each member gets its own seeded stream, so members of one archetype still differ).
public sealed record BotArchetype(
    string Tag,
    int BaseCount,
    Func<IRandomSource, ITradingStrategy> CreateStrategy);

// The population recipe for one instrument — THE game-design lever, confined in one place.
// A mix is (archetype table × population scale): actual head-count per archetype is
// BaseCount x PopulationScale, and the per-tick acting range scales the same way, so trade
// volume rises with population density. Today every session runs BotMix.Default; a
// SessionDefinition can hand a custom mix to the SessionMarket constructor (via
// SessionMarketConfig) once per-game-type populations become a designed feature.
//
// DETERMINISM: the mix is part of the scenario. Bot ids and stream indices are assigned in
// table order across the whole population, so a given (mix, symbol) always yields the same
// bots with the same streams — and a DIFFERENT mix is legitimately a different market.
// Seeded-challenge digests therefore pin the default mix; changing Default (or scale)
// re-fingerprints every pinned scenario, exactly like editing the news catalogue.
public sealed class BotMix
{
    #region - - - Fields - - -

    // How many of the population act on one tick, expressed at base scale (per 25 base
    // bots): between 3 and 12, scaled by PopulationScale like the head-counts.
    private const int BaseActingBotsMin = 3;
    private const int BaseActingBotsMax = 12;

    // The shipped mix: amplifiers, brakes, liquidity, leverage & risk, event-driven — see
    // the Trading Bot Architecture canvas. Scale 10 => 250 bots per instrument (3,000 per
    // 12-instrument session); the scale doubles as the stress-testing knob.
    public static readonly BotMix Default = new(
        populationScale: 10,
        archetypes:
        [
            new BotArchetype("mm", 5, stream => new MarketMakerStrategy(stream)),
            new BotArchetype("mom", 4, stream => new MomentumStrategy(stream)),
            new BotArchetype("rev", 3, stream => new MeanReversionStrategy(stream)),
            new BotArchetype("val", 3, stream => new ValueAnchorStrategy(stream)),
            new BotArchetype("herd", 2, stream => new HerdStrategy(stream)),
            new BotArchetype("lev", 2, stream => new LeveragedLongStrategy(stream)),
            new BotArchetype("short", 2, stream => new ShortSellerStrategy(stream)),
            new BotArchetype("news", 2, stream => new NewsOverreactorStrategy(stream)),
            new BotArchetype("whale", 1, stream => new WhaleStrategy(stream)),
            new BotArchetype("noise", 1, stream => new RandomStrategy(stream)),
        ]);

    #endregion

    #region - - - Constructors - - -

    public BotMix(int populationScale, IReadOnlyList<BotArchetype> archetypes)
    {
        if (populationScale < 1)
            throw new ArgumentOutOfRangeException(nameof(populationScale), "Population scale must be at least 1.");
        if (archetypes.Count == 0)
            throw new ArgumentException("A bot mix needs at least one archetype.", nameof(archetypes));

        this.PopulationScale = populationScale;
        this.Archetypes = archetypes;
    }

    #endregion

    #region - - - Properties - - -

    public int PopulationScale { get; }

    public IReadOnlyList<BotArchetype> Archetypes { get; }

    // Per-tick acting range for a population of this density.
    public int ActingBotsMin => BaseActingBotsMin * this.PopulationScale;

    public int ActingBotsMax => BaseActingBotsMax * this.PopulationScale;

    #endregion

    #region - - - Methods - - -

    // Build one instrument's population. The bot-stream index runs across the WHOLE
    // population in table order — so streams are stable per (symbol, index) — and each bot's
    // id is "{symbol}-{tag}-{memberIndex:D3}", the tag every order it places carries on the
    // shared tape.
    public List<TradingBot> BuildPopulation(SimulationSeed scenarioSeed, string symbol)
    {
        var _Population = new List<TradingBot>();
        var _BotStreamIndex = 0;

        foreach (var _Archetype in this.Archetypes)
        {
            var _HeadCount = _Archetype.BaseCount * this.PopulationScale;
            for (var _MemberIndex = 0; _MemberIndex < _HeadCount; _MemberIndex++)
            {
                var _BotStream = scenarioSeed.CreateStream("bot", symbol, _BotStreamIndex++);
                _Population.Add(new TradingBot(
                    $"{symbol}-{_Archetype.Tag}-{_MemberIndex:D3}",
                    _Archetype.CreateStrategy(_BotStream)));
            }
        }

        return _Population;
    }

    #endregion
}
