import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import api from '../services/api';
import PushSettings from '../components/PushSettings';
import { removePushSubscription } from '../services/pushNotifications';

const preferences = { cardCreated: true, cardUpdated: true, cardMoved: true, cardDeleted: true, cardAssigned: true };
const keys = { p256dh: 'public-key', auth: 'auth-secret' };
const endpoint = 'https://fcm.googleapis.com/fcm/send/1';

let subscription;
let pushManager;
let requestPermission;

function createSubscription() {
    return {
        endpoint,
        toJSON: () => ({ endpoint, keys }),
        unsubscribe: vi.fn(async () => {
            subscription = null;
            return true;
        }),
    };
}

beforeEach(() => {
    subscription = null;
    pushManager = {
        getSubscription: vi.fn(async () => subscription),
        subscribe: vi.fn(async () => {
            subscription = createSubscription();
            return subscription;
        }),
    };
    const registration = { pushManager };
    Object.defineProperty(navigator, 'serviceWorker', {
        configurable: true,
        value: {
            register: vi.fn().mockResolvedValue(registration),
            getRegistration: vi.fn().mockResolvedValue(registration),
            ready: Promise.resolve(registration),
        },
    });
    requestPermission = vi.fn().mockResolvedValue('granted');
    vi.stubGlobal('PushManager', class {});
    vi.stubGlobal('Notification', { permission: 'default', requestPermission });

    vi.clearAllMocks();
    api.get.mockResolvedValue({ data: { publicKey: 'AQID' } });
    api.put.mockImplementation(async (_url, body) => ({ data: body.preferences ?? preferences }));
    api.delete.mockResolvedValue({});
});

afterEach(() => {
    vi.unstubAllGlobals();
    delete navigator.serviceWorker;
});

describe('PushSettings', () => {
    it('explains when the browser does not support push', () => {
        delete navigator.serviceWorker;
        render(<PushSettings />);

        expect(screen.getByRole('status')).toHaveTextContent(/does not support push/i);
        expect(screen.queryByRole('button')).not.toBeInTheDocument();
    });

    it('hides the controls when the server has no keys', async () => {
        api.get.mockResolvedValue({ data: { publicKey: null } });
        render(<PushSettings />);

        expect(await screen.findByText(/not available right now/i)).toBeInTheDocument();
        expect(screen.queryByRole('button')).not.toBeInTheDocument();
    });

    it('asks for permission only after the user enables notifications', async () => {
        render(<PushSettings />);
        const enable = await screen.findByRole('button', { name: /enable on this device/i });
        expect(requestPermission).not.toHaveBeenCalled();

        await userEvent.click(enable);

        expect(await screen.findAllByRole('checkbox')).toHaveLength(5);
        expect(requestPermission).toHaveBeenCalledOnce();
        expect(navigator.serviceWorker.register).toHaveBeenCalledWith('/push-sw.js');
        expect(pushManager.subscribe).toHaveBeenCalledWith({
            userVisibleOnly: true,
            applicationServerKey: new Uint8Array([1, 2, 3]),
        });
        expect(api.put).toHaveBeenCalledWith('/api/push/subscriptions', { endpoint, keys, preferences: undefined });
    });

    it('does not subscribe when permission is denied', async () => {
        requestPermission.mockImplementation(async () => {
            Notification.permission = 'denied';
            return 'denied';
        });
        render(<PushSettings />);

        await userEvent.click(await screen.findByRole('button', { name: /enable/i }));

        expect(await screen.findByText(/notifications are blocked/i)).toBeInTheDocument();
        expect(pushManager.subscribe).not.toHaveBeenCalled();
        expect(api.put).not.toHaveBeenCalled();
    });

    it('lets the user try again after dismissing the permission prompt', async () => {
        requestPermission.mockResolvedValue('default');
        render(<PushSettings />);
        const enable = await screen.findByRole('button', { name: /enable/i });

        await userEvent.click(enable);

        await waitFor(() => expect(enable).toBeEnabled());
        expect(pushManager.subscribe).not.toHaveBeenCalled();
    });

    it('saves a changed preference for this device', async () => {
        subscription = createSubscription();
        render(<PushSettings />);
        const moved = await screen.findByRole('checkbox', { name: 'Card moved' });

        await userEvent.click(moved);

        await waitFor(() => expect(moved).not.toBeChecked());
        expect(api.put).toHaveBeenLastCalledWith('/api/push/subscriptions', {
            endpoint, keys, preferences: { ...preferences, cardMoved: false },
        });
    });

    it('keeps the previous preference and shows an error when saving fails', async () => {
        subscription = createSubscription();
        render(<PushSettings />);
        const moved = await screen.findByRole('checkbox', { name: 'Card moved' });
        api.put.mockRejectedValueOnce(new Error('offline'));

        await userEvent.click(moved);

        expect(await screen.findByRole('alert')).toHaveTextContent(/failed to update/i);
        expect(moved).toBeChecked();
    });

    it('removes only this device when disabled', async () => {
        subscription = createSubscription();
        const { unsubscribe } = subscription;
        render(<PushSettings />);

        await userEvent.click(await screen.findByRole('button', { name: /disable on this device/i }));

        expect(await screen.findByRole('button', { name: /enable on this device/i })).toBeInTheDocument();
        expect(unsubscribe).toHaveBeenCalledOnce();
        expect(api.delete).toHaveBeenCalledWith('/api/push/subscriptions', { data: { endpoint }, timeout: 3000 });
    });
});

describe('removePushSubscription', () => {
    it('unsubscribes the browser even when the server is unreachable', async () => {
        subscription = createSubscription();
        const { unsubscribe } = subscription;
        api.delete.mockRejectedValueOnce(new Error('offline'));

        await expect(removePushSubscription()).resolves.toBeUndefined();

        expect(unsubscribe).toHaveBeenCalledOnce();
    });

    it('does nothing when push is not supported', async () => {
        delete navigator.serviceWorker;

        await removePushSubscription();

        expect(api.delete).not.toHaveBeenCalled();
    });
});
