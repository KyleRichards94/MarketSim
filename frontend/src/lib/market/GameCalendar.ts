// The game's playful calendar: turns the streamed sim clock into "Year 3, mid-August" feelings.
// Mirrors the backend GamePace recipe — a flat 365-day year, no leap days — because the point
// is the sense of years sliding past, not astronomical accuracy.

const MS_PER_DAY = 86_400_000;
export const GAME_DAYS_PER_YEAR = 365;

export type Season = "Spring" | "Summer" | "Autumn" | "Winter";

export interface GameDate {
    // 1-based: play opens in Year 1.
    year: number;
    season: Season;
    // e.g. "14 Aug" — the small print under the year count.
    dayLabel: string;
    // The season dial's needle angle in degrees, 0° = 1 Jan at 12 o'clock, clockwise.
    // MONOTONIC: keeps accumulating past 360 so a CSS transition never spins backwards
    // across the new-year wrap; renderers apply it directly to rotate().
    dialAngle: number;
}

const MONTH_LABELS = ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"];

// Meteorological seasons by month (northern-hemisphere flavour).
const SEASON_BY_MONTH: Season[] = [
    "Winter", "Winter", "Spring", "Spring", "Spring", "Summer",
    "Summer", "Summer", "Autumn", "Autumn", "Autumn", "Winter",
];

function dayOfYear(date: Date): number {
    return (date.getTime() - Date.UTC(date.getUTCFullYear(), 0, 1)) / MS_PER_DAY;
}

// Where play began (simOpenTime) vs where the sim clock is now (simTime). Elapsed game days
// drive the year count and the needle's accumulated rotation; the actual calendar date drives
// the labels. The two drift apart by leap days over long sessions — invisible at dial scale.
export function toGameDate(simOpenTime: string, simTime: string): GameDate {
    const open = new Date(simOpenTime);
    const now = new Date(simTime);
    const elapsedDays = Math.max(0, (now.getTime() - open.getTime()) / MS_PER_DAY);

    return {
        year: Math.floor(elapsedDays / GAME_DAYS_PER_YEAR) + 1,
        season: SEASON_BY_MONTH[now.getUTCMonth()],
        dayLabel: `${now.getUTCDate()} ${MONTH_LABELS[now.getUTCMonth()]}`,
        dialAngle: ((dayOfYear(open) + elapsedDays) / GAME_DAYS_PER_YEAR) * 360,
    };
}

// Compact stamp for the news wire: "14 Aug · Yr 2".
export function gameDateStamp(simOpenTime: string, simTime: string): string {
    const gameDate = toGameDate(simOpenTime, simTime);
    return `${gameDate.dayLabel} · Yr ${gameDate.year}`;
}
