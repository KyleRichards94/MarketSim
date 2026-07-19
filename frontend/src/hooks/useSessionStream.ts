import {useCallback, useEffect, useRef, useState} from "react";
import * as signalR from "@microsoft/signalr";
import {useAuth} from "@/components/layout/Auth/AuthProvider.tsx";
import {ensureFreshAccessToken} from "@/lib/auth/tokenRefresh.ts";
import type {SessionLoadProgress, SessionTick, SessionWarmup} from "@/types/Sessions/MarketTick.ts";
import type {PortfolioView} from "@/types/Sessions/Portfolio.ts";
import type {PlaceOrderRequest, PlayerOrderView} from "@/types/Sessions/Orders.ts";
import type {NewsFeedItem} from "@/types/Sessions/NewsFeed.ts";
import type {NewsWave} from "@/types/Sessions/NewsWave.ts";
import {SessionHistoryCache} from "@/lib/market/PriceHistoryCache.ts";

// How many recent equity marks the client keeps for the sidebar's equity sparkline.
const EQUITY_SERIES_LENGTH = 240;

// How many articles the news wire retains (oldest fall off the back).
const NEWS_WIRE_LENGTH = 60;

// Connects to the session hub and exposes the session's lifecycle: load progress while the
// server fast-tracks the pre-game warm-up, the warm-up payload that pre-seeds the history
// cache, then the live frame stream. The whole session shares one clock, so setTickRate ramps
// time + volume for every instrument at once.
//
// ORDERING GATE: live frames are IGNORED until the warm-up has arrived and seeded the cache —
// the warm-up is strictly older history, so folding a stray early frame first would corrupt
// the timeline (matters for late joiners, whose group stream is already flowing on join).
export interface SessionStreamState {
    tick: SessionTick | null;
    // The session's accumulated price history — the warm-up seed plus every live frame, as raw
    // rolling ticks and consolidated OHLCV levels per instrument. Mutated in place as frames
    // arrive; the tick state update that follows each fold triggers consumers to re-read it.
    history: SessionHistoryCache;
    // The latest warm-up progress beat (null until the first arrives). Feeds the loading bar.
    loadProgress: SessionLoadProgress | null;
    // The pre-game payload, kept for its metadata — digest (the verifiably-identical
    // fingerprint), sim open time — once the session is live. Null while loading.
    warmup: SessionWarmup | null;
    // The caller's account marked against the latest frame ("PortfolioUpdate"). Null while
    // loading — and stays null for anonymous connections, which spectate without an account.
    portfolio: PortfolioView | null;
    // Rolling recent equity marks (oldest first), mutated in place like the history cache;
    // the portfolio state update after each frame triggers consumers to re-read it.
    equitySeries: number[];
    // The caller's orders in this session, newest placement first — every "OrderUpdate"
    // replaces that order's entry, so each order appears once at its latest state.
    orders: PlayerOrderView[];
    // The session's news wire, newest article first: each shock is captured ONCE as it breaks
    // on the stream. Late joiners only see stories still in force when they arrived — the
    // server does not replay expired news.
    news: NewsFeedItem[];
    // True once the run's tick budget is spent ("SessionEnded") — the result is final.
    sessionEnded: boolean;
    // Active TurnBased wave ceremony (null between waves / for non-TurnBased runs).
    newsWave: NewsWave | null;
    // Set when the hub connection cannot be established, join fails, or reconnect is exhausted.
    connectionError: string | null;
    // True while SignalR is attempting to restore a dropped connection.
    isReconnecting: boolean;
    // Set the session's wall-clock pacing in ms between ticks (server clamps; locked game-types reject).
    setTickRate: (milliseconds: number) => void;
    // Place an order into the session's live market (same book as the bots). Resolves to the
    // order id; the lifecycle streams back on "OrderUpdate". Rejects with the server's reason.
    placeOrder: (request: PlaceOrderRequest) => Promise<string>;
    // Withdraw a working order (resting limit or armed stop/take-profit).
    cancelOrder: (orderId: string) => Promise<void>;
    // End a PlayerPaced TurnBased freeze after reading the wave cards.
    acknowledgeWave: () => void;
    // Drop the local wave ceremony (Timed windows end without a hub ack).
    dismissNewsWave: () => void;
}

export function useSessionStream(sessionId: string | null): SessionStreamState {
    const {accessToken} = useAuth();
    const [tick, setTick] = useState<SessionTick | null>(null);
    const [history, setHistory] = useState<SessionHistoryCache>(() => new SessionHistoryCache());
    const [loadProgress, setLoadProgress] = useState<SessionLoadProgress | null>(null);
    const [warmup, setWarmup] = useState<SessionWarmup | null>(null);
    const [portfolio, setPortfolio] = useState<PortfolioView | null>(null);
    const [orders, setOrders] = useState<PlayerOrderView[]>([]);
    const [news, setNews] = useState<NewsFeedItem[]>([]);
    const [sessionEnded, setSessionEnded] = useState(false);
    const [newsWave, setNewsWave] = useState<NewsWave | null>(null);
    const [connectionError, setConnectionError] = useState<string | null>(null);
    const [isReconnecting, setIsReconnecting] = useState(false);
    const equitySeriesRef = useRef<number[]>([]);
    const ordersByIdRef = useRef<Map<string, PlayerOrderView>>(new Map());
    // The headline currently in force per symbol — the edge detector that turns the frame's
    // activeShock snapshots into one wire entry per story.
    const runningHeadlinesRef = useRef<Map<string, string>>(new Map());
    const connectionRef = useRef<signalR.HubConnection | null>(null);

    useEffect(() => {
        if (!sessionId) {
            const _StaleConnection = connectionRef.current;
            connectionRef.current = null;
            _StaleConnection?.stop();
            setTick(null);
            setHistory(new SessionHistoryCache());
            setLoadProgress(null);
            setWarmup(null);
            setPortfolio(null);
            setOrders([]);
            setNews([]);
            setSessionEnded(false);
            setNewsWave(null);
            setConnectionError(null);
            setIsReconnecting(false);
            equitySeriesRef.current = [];
            ordersByIdRef.current = new Map();
            runningHeadlinesRef.current = new Map();
            return;
        }

        // A fresh cache per session — history must never bleed across joins.
        const _Cache = new SessionHistoryCache();
        setTick(null);
        setHistory(_Cache);
        setLoadProgress(null);
        setWarmup(null);
        setPortfolio(null);
        setOrders([]);
        setNews([]);
        setSessionEnded(false);
        setNewsWave(null);
        setConnectionError(null);
        setIsReconnecting(false);
        equitySeriesRef.current = [];
        ordersByIdRef.current = new Map();
        runningHeadlinesRef.current = new Map();

        // The ordering gate: flips when the warm-up seeds the cache; frames before it are dropped.
        let _WarmupSeeded = false;
        let _Mounted = true;

        // The JWT rides the connection as ?access_token= (websockets cannot carry an
        // Authorization header) — this is what turns the hub connection into "me", and a
        // portfolio only exists for authenticated connections. Anonymous still connects fine.
        const _Connection = new signalR.HubConnectionBuilder()
            .withUrl("/hubs/session", {
                accessTokenFactory: () => ensureFreshAccessToken().then(token => token ?? ""),
            })
            .withAutomaticReconnect()
            .build();
        connectionRef.current = _Connection;

        async function joinSession() {
            try {
                await _Connection.invoke("JoinSession", sessionId);
                if (_Mounted) setConnectionError(null);
            } catch (error) {
                console.error(error);
                if (_Mounted)
                    setConnectionError(error instanceof Error ? error.message : "Failed to join the session.");
            }
        }

        _Connection.on("SessionLoadProgress", (progress: SessionLoadProgress) => {
            if (!_Mounted) return;
            setLoadProgress(progress);
        });

        _Connection.on("SessionEnded", () => {
            if (_Mounted) {
                setSessionEnded(true);
                setNewsWave(null);
            }
        });

        _Connection.on("NewsWave", (wave: NewsWave) => {
            if (_Mounted) setNewsWave(wave);
        });

        _Connection.on("SessionWarmup", (payload: SessionWarmup) => {
            if (!_Mounted) return;
            _Cache.seedWarmup(payload);
            _WarmupSeeded = true;
            setWarmup(payload);
        });

        _Connection.on("SessionTick", (frame: SessionTick) => {
            if (!_Mounted || !_WarmupSeeded) return;
            _Cache.appendFrame(frame);

            // Break fresh stories onto the wire: an instrument whose shock headline differs
            // from the one we recorded is a new article; a cleared shock re-arms the detector
            // so the same template can break again later in the session.
            const _FreshStories: NewsFeedItem[] = [];
            for (const _Instrument of frame.instruments) {
                if (!_Instrument.activeShock) {
                    runningHeadlinesRef.current.delete(_Instrument.symbol);
                    continue;
                }
                if (runningHeadlinesRef.current.get(_Instrument.symbol) === _Instrument.activeShock.headline)
                    continue;

                runningHeadlinesRef.current.set(_Instrument.symbol, _Instrument.activeShock.headline);
                _FreshStories.push({
                    id: `${_Instrument.symbol}:${frame.simTime}`,
                    symbol: _Instrument.symbol,
                    sector: _Instrument.sector,
                    brokeAtSimTime: frame.simTime,
                    headline: _Instrument.activeShock.headline,
                    details: _Instrument.activeShock.details,
                    forecasts: _Instrument.activeShock.forecasts,
                    expertOpinions: _Instrument.activeShock.expertOpinions,
                });
            }
            if (_FreshStories.length > 0)
                setNews(wire => [..._FreshStories, ...wire].slice(0, NEWS_WIRE_LENGTH));

            setTick(frame);
        });

        _Connection.on("PortfolioUpdate", (view: PortfolioView) => {
            if (!_Mounted) return;
            equitySeriesRef.current.push(view.equity);
            if (equitySeriesRef.current.length > EQUITY_SERIES_LENGTH)
                equitySeriesRef.current.shift();
            setPortfolio(view);
        });

        // Each update replaces that order's entry — the map holds every order at its latest
        // lifecycle state, surfaced newest placement first.
        _Connection.on("OrderUpdate", (view: PlayerOrderView) => {
            if (!_Mounted) return;
            ordersByIdRef.current.set(view.orderID, view);
            setOrders([...ordersByIdRef.current.values()].sort((a, b) => b.placedAtTick - a.placedAtTick));
        });

        _Connection.onreconnecting(() => {
            if (!_Mounted) return;
            setIsReconnecting(true);
        });

        _Connection.onreconnected(() => {
            if (!_Mounted) return;
            setIsReconnecting(false);
            // Re-gate ticks until the server re-sends warm-up on the fresh connection id.
            _WarmupSeeded = false;
            void joinSession();
        });

        _Connection.onclose((error) => {
            if (!_Mounted) return;
            setIsReconnecting(false);
            if (error)
                setConnectionError("Lost connection to the session.");
        });

        _Connection.start()
            .then(() => joinSession())
            .catch((error) => {
                console.error(error);
                if (_Mounted)
                    setConnectionError(error instanceof Error ? error.message : "Failed to connect to the session.");
            });

        return () => {
            _Mounted = false;
            connectionRef.current = null;
            _Connection.stop();
        };
    }, [sessionId, accessToken]);

    const setTickRate = useCallback((milliseconds: number) => {
        connectionRef.current?.invoke("SetTickRate", milliseconds).catch(console.error);
    }, []);

    const placeOrder = useCallback(async (request: PlaceOrderRequest): Promise<string> => {
        if (!connectionRef.current) throw new Error("Not connected to a session.");
        return await connectionRef.current.invoke<string>("PlaceOrder", request);
    }, []);

    const cancelOrder = useCallback(async (orderId: string): Promise<void> => {
        if (!connectionRef.current) throw new Error("Not connected to a session.");
        await connectionRef.current.invoke("CancelOrder", orderId);
    }, []);

    const acknowledgeWave = useCallback(() => {
        const connection = connectionRef.current;
        if (!connection) return;
        setNewsWave(null);
        connection.invoke("AcknowledgeWave").catch(console.error);
    }, []);

    const dismissNewsWave = useCallback(() => setNewsWave(null), []);

    return {
        tick, history, loadProgress, warmup, portfolio,
        equitySeries: equitySeriesRef.current, orders, news, sessionEnded, newsWave,
        connectionError, isReconnecting,
        setTickRate, placeOrder, cancelOrder, acknowledgeWave, dismissNewsWave,
    };
}
