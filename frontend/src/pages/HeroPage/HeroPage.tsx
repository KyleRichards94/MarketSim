import {Link} from "react-router-dom";
import {useAuth} from "@/components/layout/Auth/AuthProvider.tsx";
import {LiveCandlesCanvas} from "@/components/marketing/LiveCandlesCanvas.tsx";
import "./hero.css";

// Landing / hero page (route: "/"). Sells the sim, then points into the trading floor. Ticker
// figures are static marketing flavour — the real market lives inside a session.
export function HeroPage() {
    const {accessToken} = useAuth();
    const signedIn = accessToken !== null;

    return (
        <main className="hero">
            <section className="hero-stage">
                {/* Live candlestick tape, blurred through the frosted-glass panel below. */}
                <LiveCandlesCanvas/>
                <div className="hero-inner">
                    <div className="hero-glass">
                        <span className="hero-eyebrow"><span className="hero-live-dot"/> Trade the headlines</span>
                        <h1 className="hero-headline">
                            The <span className="accent">news</span> breaks. You trade it.
                        </h1>
                        <p className="hero-lede">
                            A headline hits the wire and the whole market lurches — sectors gap, the
                            crowd piles in, the spread blows wide open. MarketLab is one test: read the
                            news and move before everyone else does. Catch the wave, or get run over by it.
                        </p>
                        <div className="hero-cta-row">
                            <Link className="hero-btn-primary" to="/play">
                                {signedIn ? "Enter the trading floor" : "Start trading — free"} →
                            </Link>
                            {!signedIn && <Link className="hero-btn-ghost" to="/login">Sign in</Link>}
                        </div>
                    </div>
                </div>

                <TickerTape/>
            </section>

            <div className="hero-body">
                <div className="hero-section-label">What you're stepping into</div>
                <div className="hero-features">
                    {FEATURES.map((feature) => (
                        <div className="hero-feature" key={feature.title}>
                            <div className="hero-feature-tag">{feature.tag}</div>
                            <h3 className="hero-feature-title">{feature.title}</h3>
                            <p className="hero-feature-body">{feature.body}</p>
                        </div>
                    ))}
                </div>

                <div className="hero-closer">
                    <h2 className="hero-closer-title">Think you can trade the news?</h2>
                    <p className="hero-closer-sub">Pick a challenge, start a private run, climb the board.</p>
                    <Link className="hero-btn-primary" to="/play">
                        {signedIn ? "Go to the trading floor" : "Play your first run"} →
                    </Link>
                </div>

                <p className="hero-foot-note">MarketLab · a simulated market for sharpening real instincts</p>
            </div>
        </main>
    );
}

const FEATURES = [
    {
        tag: "Breaking news",
        title: "Headlines that move markets",
        body: "Sector-correlated stories hit the wire mid-run and prices react instantly. In wave mode the market even pauses so you can position — then it rips.",
    },
    {
        tag: "React first",
        title: "Beat the crowd to it",
        body: "The bots read the same news you do and pile in fast. Get there before them and the move is yours; hesitate and you're paying their price.",
    },
    {
        tag: "Live order book",
        title: "Real depth, real impact",
        body: "Every order lands in the same book the bots trade. Cross the spread and you move the price — there is no risk-free fill.",
    },
    {
        tag: "Ranked play",
        title: "Scores that stick",
        body: "Fair challenges pin the same market for everyone, so the leaderboard is an even fight. Finish a run, bank your equity, take your rank.",
    },
];

// A looping tape of illustrative quotes. Duplicated inline so the marquee wraps seamlessly.
function TickerTape() {
    const quotes = [
        {sym: "NVDX", px: "412.60", chg: "+2.4%", dir: "up"},
        {sym: "AURM", px: "88.15", chg: "-1.1%", dir: "down"},
        {sym: "HELX", px: "233.40", chg: "+0.8%", dir: "up"},
        {sym: "VOLT", px: "57.02", chg: "+3.9%", dir: "up"},
        {sym: "CRUX", px: "119.88", chg: "-0.6%", dir: "down"},
        {sym: "ZEPH", px: "14.73", chg: "+1.5%", dir: "up"},
        {sym: "ORBT", px: "305.10", chg: "-2.2%", dir: "down"},
        {sym: "FERN", px: "76.44", chg: "+0.3%", dir: "up"},
    ];
    return (
        <div className="hero-tape" aria-hidden="true">
            <div className="hero-tape-track">
                {[...quotes, ...quotes].map((quote, index) => (
                    <span className="hero-tape-item" key={index}>
                        <span className="hero-tape-sym">{quote.sym}</span>
                        <span className="hero-tape-px">{quote.px}</span>
                        <span className={`hero-tape-chg ${quote.dir}`}>{quote.chg}</span>
                    </span>
                ))}
            </div>
        </div>
    );
}
