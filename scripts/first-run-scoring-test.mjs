// Authenticated first-run smoke: publish a short budgeted definition, play it to the end,
// confirm a ChallengeRun lands on the leaderboard (and SC-4 placement fields are present).
import {createRequire} from "node:module";
const require = createRequire(import.meta.url);
const signalR = require("../frontend/node_modules/@microsoft/signalr/dist/cjs/index.js");

const API = "http://localhost:5008/api";
const HUB = "http://localhost:5008/hubs/session";

async function json(method, path, body, token) {
    const response = await fetch(`${API}${path}`, {
        method,
        headers: {
            "Content-Type": "application/json",
            ...(token ? {Authorization: `Bearer ${token}`} : {}),
        },
        body: body === undefined ? undefined : JSON.stringify(body),
    });
    const text = await response.text();
    const data = text ? JSON.parse(text) : null;
    if (!response.ok) {
        throw new Error(`${method} ${path} -> ${response.status}: ${text}`);
    }
    return data;
}

const login = await json("POST", "/auth/login", {
    userNameOrEmail: "admin",
    password: "Admin123!",
});
const token = login.accessToken;
console.log("logged in as admin");

const definitionBody = {
    name: `SC smoke ${new Date().toISOString().slice(11, 19)}`,
    description: "Short budgeted run for scoring first-run verification.",
    seedPolicy: "Fixed",
    fixedSeed: 0x5EED_5C04_0001_0001,
    simSpanPerTickSeconds: 1,
    startingCash: 100_000,
    maxTradesPerRun: 50,
    tickRatePolicy: "Locked",
    tickRateMs: 25,
    durationPolicy: "TickBudget",
    tickBudget: 40,
    simStartTime: "2026-01-05T09:30:00Z",
    universeSymbols: null,
    newsMode: "None",
    newsSpawnIntervalTicks: null,
};

const definitionId = await json("POST", "/sessiondefinitions", definitionBody, token);
console.log("created definition", definitionId);

const published = await json("POST", `/sessiondefinitions/${definitionId}/publish`, null, token);
console.log("published baseline", published.baselineDigest?.slice(0, 16));

const started = await json("POST", "/sessions", {definitionId}, token);
const sessionId = started.rejoinSessionId ?? started.sessionID;
console.log("started session", sessionId, "budget", started.tickBudget);

const ended = new Promise((resolve, reject) => {
    const timeout = setTimeout(() => reject(new Error("timed out waiting for SessionEnded")), 180_000);
    const connection = new signalR.HubConnectionBuilder()
        .withUrl(HUB, {accessTokenFactory: () => token})
        .build();

    connection.on("SessionEnded", () => {
        clearTimeout(timeout);
        resolve();
    });
    connection.on("SessionLoadProgress", (p) => {
        if (p?.phase) process.stdout.write(`\rload: ${p.phase} ${p.progress ?? ""}   `);
    });

    connection.start()
        .then(() => connection.invoke("JoinSession", sessionId))
        .then(() => console.log("\njoined; waiting for budget end…"))
        .catch(reject);
});

await ended;
console.log("SessionEnded received");

const board = await json("GET", `/sessions/definitions/${definitionId}/leaderboard`);
console.log(JSON.stringify(board, null, 2));

if (!board.entries?.length) {
    throw new Error("leaderboard empty — ChallengeRun did not land");
}
if (board.totalParticipants < 1) {
    throw new Error("totalParticipants missing/zero — SC-4 response shape incomplete");
}
if (!board.entries[0].userId) {
    throw new Error("entry.userId missing — SC-4 response shape incomplete");
}

console.log(`OK — You placed #1 of ${board.totalParticipants} (${board.entries[0].userName}, equity ${board.entries[0].finalEquity})`);
process.exit(0);
