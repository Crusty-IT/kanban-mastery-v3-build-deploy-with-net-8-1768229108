import api from './api';
import { removePushSubscription, syncPushSubscription } from './pushNotifications';
import { clearSession, getRefreshToken, saveSession } from './session';
import { stopConnection } from './signalr';

export async function signIn(email, password) {
    const response = await api.post('/login', { email, password });
    saveSession(response.data);
    syncPushSubscription().catch(() => {});
}

export async function signOut() {
    await removePushSubscription().catch(() => {});
    const refreshToken = getRefreshToken();
    if (refreshToken) {
        await api.post('/api/auth/logout', { refreshToken }, { timeout: 3000 }).catch(() => {});
    }
    await stopConnection().catch(() => {});
    clearSession();
}
