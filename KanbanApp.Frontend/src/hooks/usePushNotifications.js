import { useState, useEffect } from 'react';
import {
    createPushSubscription,
    getPushPublicKey,
    getPushSubscription,
    isPushSupported,
    removePushSubscription,
    savePushSubscription
} from '../services/pushNotifications';

const disabledStatus = () => Notification.permission === 'denied' ? 'blocked' : 'disabled';

export function usePushNotifications() {
    const [status, setStatus] = useState(() => isPushSupported() ? 'loading' : 'unsupported');
    const [publicKey, setPublicKey] = useState(null);
    const [preferences, setPreferences] = useState(null);
    const [busy, setBusy] = useState(false);
    const [error, setError] = useState(null);

    useEffect(() => {
        if (!isPushSupported()) return;

        let ignore = false;
        async function fetchStatus() {
            try {
                const key = await getPushPublicKey();
                const subscription = key ? await getPushSubscription() : null;
                const saved = subscription ? await savePushSubscription(subscription) : null;
                if (ignore) return;

                setPublicKey(key);
                setPreferences(saved);
                if (!key) setStatus('unavailable');
                else setStatus(saved ? 'enabled' : disabledStatus());
            } catch {
                if (!ignore) setStatus('failed');
            }
        }
        fetchStatus();
        return () => { ignore = true; };
    }, []);

    const run = async (action, errorMessage) => {
        setBusy(true);
        setError(null);
        try {
            await action();
        } catch {
            setError(errorMessage);
        } finally {
            setBusy(false);
        }
    };

    const enable = () => run(async () => {
        const permission = await Notification.requestPermission();
        if (permission !== 'granted') {
            setStatus(disabledStatus());
            return;
        }

        const subscription = await createPushSubscription(publicKey);
        setPreferences(await savePushSubscription(subscription));
        setStatus('enabled');
    }, 'Failed to enable push notifications');

    const disable = () => run(async () => {
        await removePushSubscription();
        setStatus('disabled');
    }, 'Failed to disable push notifications');

    const updatePreference = (name, value) => run(async () => {
        const subscription = await getPushSubscription();
        setPreferences(await savePushSubscription(subscription, { ...preferences, [name]: value }));
    }, 'Failed to update notification settings');

    return { status, preferences, busy, error, enable, disable, updatePreference };
}
