import {toGameDate, GAME_DAYS_PER_YEAR, type Season} from "@/lib/market/GameCalendar.ts";

// The session's sense of time: a big year count beside a rotary season dial whose needle sweeps
// one full turn per game year (~one real minute at default pace). Deliberately analogue — the
// player should feel seasons wheeling past, not read a timestamp.

// One arc per meteorological season, angles in degrees from 1 Jan at 12 o'clock, clockwise.
// (Winter wraps the new year, so it is drawn as two arcs.)
const SEASON_ARCS: { season: Season; from: number; to: number; color: string }[] = [
    {season: "Winter", from: 0, to: dayAngle(59), color: "#a8c3dc"},     // Jan–Feb
    {season: "Spring", from: dayAngle(59), to: dayAngle(151), color: "#8fd694"},
    {season: "Summer", from: dayAngle(151), to: dayAngle(243), color: "#f2c94c"},
    {season: "Autumn", from: dayAngle(243), to: dayAngle(334), color: "#e08a4e"},
    {season: "Winter", from: dayAngle(334), to: 360, color: "#a8c3dc"},  // Dec
];

//TODO swap out for real assets
const SEASON_GLYPHS: { glyph: string; atDay: number }[] = [
    {glyph: "❄", atDay: 14},   // mid-winter (the Jan half)
    {glyph: "🌱", atDay: 105}, // mid-spring
    {glyph: "☀", atDay: 197},  // mid-summer
    {glyph: "🍂", atDay: 288}, // mid-autumn
];

const DIAL_RADIUS = 40;
const DIAL_CENTER = 50;

function dayAngle(day: number): number {
    return (day / GAME_DAYS_PER_YEAR) * 360;
}

function polar(angleDegrees: number, radius: number): { x: number; y: number } {
    const radians = ((angleDegrees - 90) * Math.PI) / 180; // 0° points up
    return {x: DIAL_CENTER + radius * Math.cos(radians), y: DIAL_CENTER + radius * Math.sin(radians)};
}

function arcPath(from: number, to: number, radius: number): string {
    const start = polar(from, radius);
    const end = polar(to, radius);
    const largeArc = to - from > 180 ? 1 : 0;
    return `M ${start.x} ${start.y} A ${radius} ${radius} 0 ${largeArc} 1 ${end.x} ${end.y}`;
}

export function GameClock({simOpenTime, simTime, eased = false}: {
    simOpenTime: string;
    simTime: string;
    // TurnBased wave freeze — dial opacity eases so the pause is felt, not just functional.
    eased?: boolean;
}) {
    const gameDate = toGameDate(simOpenTime, simTime);

    return (
        <span className="ml-game-clock" title={new Date(simTime).toUTCString()}
              style={{opacity: eased ? 0.55 : 1, transition: "opacity 0.4s ease"}}>
            <svg className="ml-season-dial" viewBox="0 0 100 100" role="img"
                 aria-label={`Season dial: ${gameDate.season}`}>
                {SEASON_ARCS.map((arc, index) => (
                    <path key={index} d={arcPath(arc.from, arc.to, DIAL_RADIUS)}
                          fill="none" stroke={arc.color} strokeWidth="9" strokeLinecap="butt"
                          opacity={arc.season === gameDate.season ? 1 : 0.35}/>
                ))}
                {SEASON_GLYPHS.map(({glyph, atDay}) => {
                    const position = polar(dayAngle(atDay), DIAL_RADIUS - 16);
                    return (
                        <text key={glyph} x={position.x} y={position.y} fontSize="11"
                              textAnchor="middle" dominantBaseline="central">{glyph}</text>
                    );
                })}
                {/* The needle */}
                <g style={{
                    transform: `rotate(${gameDate.dialAngle}deg)`,
                    transformOrigin: "50px 50px",
                    transition: eased ? "transform 1.2s ease-out" : "transform 0.2s linear",
                }}>
                    <line x1={DIAL_CENTER} y1={DIAL_CENTER} x2={DIAL_CENTER} y2={DIAL_CENTER - DIAL_RADIUS + 3}
                          stroke="var(--ml-blackberry)" strokeWidth="3" strokeLinecap="round"/>
                </g>
                <circle cx={DIAL_CENTER} cy={DIAL_CENTER} r="4.5" fill="var(--ml-blackberry)"/>
            </svg>
            <span className="ml-game-clock-readout">
                <span className="ml-game-year">Year {gameDate.year}</span>
                <span className="ml-game-day">{gameDate.dayLabel} · {gameDate.season}</span>
            </span>
        </span>
    );
}
