import {useState} from "react";
import {Button} from "react-bootstrap";
import {StartSession} from "@/lib/api/Sessions/StartSession.ts";
import {useSessionStream} from "@/hooks/useSessionStream.ts";
import {JoinSession} from "@/lib/api/Sessions/JoinSession.ts";
import {ListErrors} from "@/pages/CreateAccountPage/CreateAccountPage.tsx";

// Skeleton page for the main application (route: "/main"). Build out the app shell here.
export function Experimental() {
    const [sessionId, setSessionId] = useState<string | null>(null);
    const [joinSessionId, setJoinSessionId] = useState<string>("");
    const ticks = useSessionStream(sessionId);
    const ticksJoin = useSessionStream(joinSessionId);

    const [startError, startStartError] = useState<string[] >([]);
    const [joinError, setJoinError] = useState<string[]>([]);
    async function HandleStartSession() {
        const _Result = await StartSession();

        if (_Result.ok) {
            setSessionId(_Result.data.sessionID);
        } else {
            console.error(_Result.error);
            startStartError(_Result.error.errors);
        }
    }

    async function HandleJoinSession() {
        const _Result = await JoinSession(joinSessionId);

        if (_Result.ok) {
            setJoinSessionId(_Result.data.sessionID);
        } else {
            console.error(_Result.error);
            setJoinError(_Result.error.errors);
        }
    }

    return (
        <main className="experimental-page text-white">
                <h1> WIP </h1>
            <div className="container row">
                <div className="col-md-6">
                    <Button onClick={HandleStartSession}>Start Session</Button>
                    {sessionId && <p>Session: {sessionId}</p>}
                    <div>
                        {ticks.slice(ticks.length-20, ticks.length).map((tick, i) => <li key={i}>{tick}</li>)}
                    </div>
                     <ListErrors errors={startError} filter={() => true} />
                </div>

                <div className="col-md-6">
                    <input className="form-control" type="text" value={joinSessionId} onInput={(e) => setJoinSessionId(e.currentTarget.value)} />
                    <Button onClick={HandleJoinSession}>Join Session</Button>
                    {joinSessionId && <p>Session: {joinSessionId}</p>}
                    <div>
                        {ticksJoin.slice(ticksJoin.length-20, ticksJoin.length).map((tickJ, i) => <li key={i}>{tickJ}</li>)}
                    </div>
                    <ListErrors errors={joinError} filter={() => true} />
                </div>
            </div>

        </main>
    )
}
