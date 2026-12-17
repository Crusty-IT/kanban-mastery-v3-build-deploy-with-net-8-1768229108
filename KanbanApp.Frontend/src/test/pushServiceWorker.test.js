import { beforeEach, describe, expect, it, vi } from 'vitest';
import serviceWorkerSource from '../../public/push-sw.js?raw';

let worker;

async function dispatch(type, event) {
    let done;
    worker.listeners[type]({ ...event, waitUntil: promise => { done = promise; } });
    await done;
}

beforeEach(() => {
    worker = {
        listeners: {},
        location: { origin: 'https://kanban.shellty.pl' },
        registration: { showNotification: vi.fn().mockResolvedValue(undefined) },
        clients: { matchAll: vi.fn().mockResolvedValue([]), openWindow: vi.fn().mockResolvedValue(undefined) },
        addEventListener: (type, listener) => { worker.listeners[type] = listener; },
    };
    new Function('self', serviceWorkerSource)(worker);
});

describe('push service worker', () => {
    const click = () => ({ notification: { close: vi.fn(), data: { url: '/board/7' } } });

    it('shows the received message', async () => {
        await dispatch('push', { data: { json: () => ({ body: 'Card moved', url: '/board/7' }) } });

        expect(worker.registration.showNotification).toHaveBeenCalledWith(
            'Shellty.Kanban',
            expect.objectContaining({ body: 'Card moved', data: { url: '/board/7' } })
        );
    });

    it('opens the board when no tab shows it', async () => {
        const otherTab = { url: 'https://kanban.shellty.pl/board/8', focus: vi.fn() };
        worker.clients.matchAll.mockResolvedValue([otherTab]);

        await dispatch('notificationclick', click());

        expect(worker.clients.openWindow).toHaveBeenCalledWith('https://kanban.shellty.pl/board/7');
        expect(otherTab.focus).not.toHaveBeenCalled();
    });

    it('focuses the tab that already shows the board', async () => {
        const boardTab = { url: 'https://kanban.shellty.pl/board/7', focus: vi.fn() };
        worker.clients.matchAll.mockResolvedValue([boardTab]);

        await dispatch('notificationclick', click());

        expect(boardTab.focus).toHaveBeenCalledOnce();
        expect(worker.clients.openWindow).not.toHaveBeenCalled();
    });
});
