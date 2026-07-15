import {useEffect, useRef, useState} from "react";
import * as signalR from "@microsoft/signalr";
import type {SessionLoadProgress, SessionTick, SessionWarmup} from "@/types/Sessions/MarketTick.ts";
import type {PortfolioView} from "@/types/Sessions/Portfolio.ts";
import type {PlaceOrderRequest, PlayerOrderView} from "@/types/Sessions/Orders.ts";
import {SessionHistoryCache} from "@/lib/market/PriceHistoryCache.ts";

// How many recent equity marks the client keeps for the sidebar's equity sparkline.
const EQUITY_SERIES_LENGTH = 240;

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
    // Set the session's wall-clock pacing in ms between ticks (server clamps; locked game-types reject).
    setTickRate: (milliseconds: number) => void;
    // Place an order into the session's live market (same book as the bots). Resolves to the
    // order id; the lifecycle streams back on "OrderUpdate". Rejects with the server's reason.
    placeOrder: (request: PlaceOrderRequest) => Promise<string>;
    // Withdraw a working order (resting limit or armed stop/take-profit).
    cancelOrder: (orderId: string) => Promise<void>;
}

export function useSessionStream(sessionId: string | null): SessionStreamState {
    const [tick, setTick] = useState<SessionTick | null>(null);
    const [history, setHistory] = useState<SessionHistoryCache>(() => new SessionHistoryCache());
    const [loadProgress, setLoadProgress] = useState<SessionLoadProgress | null>(null);
    const [warmup, setWarmup] = useState<SessionWarmup | null>(null);
    const [portfolio, setPortfolio] = useState<PortfolioView | null>(null);
    const [orders, setOrders] = useState<PlayerOrderView[]>([]);
    const equitySeriesRef = useRef<number[]>([]);
    const ordersByIdRef = useRef<Map<string, PlayerOrderView>>(new Map());
    const connectionRef = useRef<signalR.HubConnection | null>(null);

    useEffect(() => {
        if (!sessionId) return;

        // A fresh cache per session — history must never bleed across joins.
        const _Cache = new SessionHistoryCache();
        setTick(null);
        setHistory(_Cache);
        setLoadProgress(null);
        setWarmup(null);
        setPortfolio(null);
        setOrders([]);
        equitySeriesRef.current = [];
        ordersByIdRef.current = new Map();

        // The ordering gate: flips when the warm-up seeds the cache; frames before it are dropped.
        let _WarmupSeeded = false;

        // The JWT rides the connection as ?access_token= (websockets cannot carry an
        // Authorization header) — this is what turns the hub connection into "me", and a
        // portfolio only exists for authenticated connections. Anonymous still connects fine.
        const _Connection = new signalR.HubConnectionBuilder()
            .withUrl("/hubs/session", {accessTokenFactory: () => localStorage.getItem("accessToken") ?? ""})
            .withAutomaticReconnect()
            .build();
        connectionRef.current = _Connection;

        _Connection.on("SessionLoadProgress", (progress: SessionLoadProgress) => {
            setLoadProgress(progress);
        });

        _Connection.on("SessionWarmup", (payload: SessionWarmup) => {
            _Cache.seedWarmup(payload);
            _WarmupSeeded = true;
            setWarmup(payload);
        });

        _Connection.on("SessionTick", (frame: SessionTick) => {
            if (!_WarmupSeeded) return;
            _Cache.appendFrame(frame);
            setTick(frame);
        });

        _Connection.on("PortfolioUpdate", (view: PortfolioView) => {
            equitySeriesRef.current.push(view.equity);
            if (equitySeriesRef.current.length > EQUITY_SERIES_LENGTH)
                equitySeriesRef.current.shift();
            setPortfolio(view);
        });

        // Each update replaces that order's entry — the map holds every order at its latest
        // lifecycle state, surfaced newest placement first.
        _Connection.on("OrderUpdate", (view: PlayerOrderView) => {
            ordersByIdRef.current.set(view.orderID, view);
            setOrders([...ordersByIdRef.current.values()].sort((a, b) => b.placedAtTick - a.placedAtTick));
        });

        _Connection.start()
            .then(() => _Connection.invoke("JoinSession", sessionId))
            .catch(console.error);

        return () => {
            connectionRef.current = null;
            _Connection.stop();
        };
    }, [sessionId]);

    //Calls SetTickRate on the session hub
    function setTickRate(milliseconds: number) {
        connectionRef.current?.invoke("SetTickRate", milliseconds).catch(console.error);
    }

    async function placeOrder(request: PlaceOrderRequest): Promise<string> {
        if (!connectionRef.current) throw new Error("Not connected to a session.");
        return await connectionRef.current.invoke<string>("PlaceOrder", request);
    }

    async function cancelOrder(orderId: string): Promise<void> {
        if (!connectionRef.current) throw new Error("Not connected to a session.");
        await connectionRef.current.invoke("CancelOrder", orderId);
    }

    return {
        tick, history, loadProgress, warmup, portfolio,
        equitySeries: equitySeriesRef.current, orders,
        setTickRate, placeOrder, cancelOrder,
    };
}
