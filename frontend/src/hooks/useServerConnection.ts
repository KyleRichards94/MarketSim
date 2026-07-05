import {useEffect, useState} from "react";
import {CheckHealth} from "@/lib/api/Health/HealthCheck.ts";

export type ServerConnectionStatus = 'checking' | 'connected' | 'disconnected';

const PollIntervalMs = 5000;

export function useServerConnection() : ServerConnectionStatus {
    const [status, setStatus] = useState<ServerConnectionStatus>('checking');

    useEffect(() => {
        let _Cancelled = false;

        async function Poll(){
            let _Connected: boolean;
            try {
                const _Result = await CheckHealth();
                _Connected = _Result.ok;
            } catch {
                // fetch throws (rather than resolving) when the server can't be reached at all
                _Connected = false;
            }

            if(!_Cancelled){
                setStatus(_Connected ? 'connected' : 'disconnected');
            }
        }

        Poll();
        const _IntervalId = setInterval(Poll, PollIntervalMs);

        return () => {
            _Cancelled = true;
            clearInterval(_IntervalId);
        };
    }, []);

    return status;
}
