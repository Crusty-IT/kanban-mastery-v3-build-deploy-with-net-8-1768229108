import { useEffect, useState } from 'react';
import { BASE_URL } from '../services/api';

const NOTICE_DELAY_MS = 700;
const WAKE_ENDPOINT = '/health';
const MAX_ATTEMPTS = 8;
const INITIAL_RETRY_DELAY_MS = 1500;
const MAX_RETRY_DELAY_MS = 12000;
const SESSION_KEY = 'backendWakeConfirmed';

async function isBackendAwake() {
    try {
        const response = await fetch(`${BASE_URL}${WAKE_ENDPOINT}`, { cache: 'no-store' });
        await response.text();
        return response.ok;
    } catch {
        return false;
    }
}

export default function BackendWakeNotice() {
    const [visible, setVisible] = useState(false);

    useEffect(() => {
        if (sessionStorage.getItem(SESSION_KEY) === 'true') {
            return;
        }

        let isMounted = true;
        let retryId;
        const noticeDelayId = window.setTimeout(() => setVisible(true), NOTICE_DELAY_MS);

        const pingBackend = async (attempt = 0) => {
            const awake = await isBackendAwake();
            if (awake) sessionStorage.setItem(SESSION_KEY, 'true');
            if (!isMounted) return;

            if (awake || attempt >= MAX_ATTEMPTS) {
                window.clearTimeout(noticeDelayId);
                setVisible(false);
                return;
            }

            const retryDelay = Math.min(INITIAL_RETRY_DELAY_MS * 2 ** attempt, MAX_RETRY_DELAY_MS);
            retryId = window.setTimeout(() => pingBackend(attempt + 1), retryDelay);
        };

        pingBackend();

        return () => {
            isMounted = false;
            window.clearTimeout(noticeDelayId);
            window.clearTimeout(retryId);
        };
    }, []);

    if (!visible) return null;

    return (
        <div className="backend-wake-notice" role="status" aria-live="polite">
            <span className="backend-wake-notice__dot" aria-hidden="true" />
            Connecting to backend...
        </div>
    );
}
