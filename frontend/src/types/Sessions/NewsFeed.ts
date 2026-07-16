// One article on the session's news wire, captured client-side the moment its shock first
// appears on the stream. DELIBERATELY carries no direction, magnitude, or countdown — the whole
// point of the wire is that players must READ the story and form a view, not react to a green
// or red arrow. (The shock metadata still exists on the frame; the wire just refuses to show it.)
export interface NewsFeedItem {
    // Stable key: symbol + the sim time the article broke.
    id: string;
    symbol: string;
    sector: string;
    // Sim-clock time the article first appeared; rendered as a game-calendar stamp.
    brokeAtSimTime: string;
    headline: string;
    details: string;
    forecasts: string;
    expertOpinions: string;
}
