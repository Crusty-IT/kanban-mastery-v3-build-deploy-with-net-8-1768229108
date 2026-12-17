import api from './api';

function decodeBase64Url(value) {
    const base64 = value.replace(/-/g, '+').replace(/_/g, '/');
    return Uint8Array.from(atob(base64), char => char.charCodeAt(0));
}

export function isPushSupported() {
    return 'serviceWorker' in navigator && 'PushManager' in window && 'Notification' in window;
}

export async function getPushPublicKey() {
    const response = await api.get('/api/push/config');
    return response.data.publicKey;
}

export async function getPushSubscription() {
    if (!isPushSupported()) return null;
    const registration = await navigator.serviceWorker.getRegistration();
    return registration ? registration.pushManager.getSubscription() : null;
}

export async function createPushSubscription(publicKey) {
    await navigator.serviceWorker.register('/push-sw.js');
    const registration = await navigator.serviceWorker.ready;
    const existing = await registration.pushManager.getSubscription();
    await existing?.unsubscribe();

    return registration.pushManager.subscribe({
        userVisibleOnly: true,
        applicationServerKey: decodeBase64Url(publicKey)
    });
}

export async function savePushSubscription(subscription, preferences) {
    const { endpoint, keys } = subscription.toJSON();
    const response = await api.put('/api/push/subscriptions', { endpoint, keys, preferences });
    return response.data;
}

export async function syncPushSubscription() {
    const subscription = await getPushSubscription();
    return subscription ? savePushSubscription(subscription) : null;
}

export async function removePushSubscription() {
    const subscription = await getPushSubscription();
    if (!subscription) return;

    await subscription.unsubscribe();
    await api.delete('/api/push/subscriptions', {
        data: { endpoint: subscription.endpoint },
        timeout: 3000
    }).catch(() => {});
}
