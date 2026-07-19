// Mirrors NewsWaveEvent — a TurnBased batch at a turn boundary.
export type NewsWaveStory = {
    headline: string;
    details: string;
    forecasts: string;
    expertOpinions: string;
    direction: string;
    magnitude: number;
    durationSeconds: number;
    remainingSeconds: number;
    flowOn: Record<string, number>;
};

export type NewsWave = {
    turnIndex: number;
    totalTurns: number | null;
    actionWindowMode: "PlayerPaced" | "Timed";
    actionWindowSeconds: number | null;
    stories: NewsWaveStory[];
};
