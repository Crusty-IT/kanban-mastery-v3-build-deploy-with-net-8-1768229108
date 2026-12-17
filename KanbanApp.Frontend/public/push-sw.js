self.addEventListener('push', event => {
    const { body, url } = event.data.json();

    event.waitUntil(self.registration.showNotification('Shellty.Kanban', {
        body,
        icon: '/android-chrome-192x192.png',
        data: { url }
    }));
});

self.addEventListener('notificationclick', event => {
    event.notification.close();
    const targetUrl = new URL(event.notification.data.url, self.location.origin).href;

    event.waitUntil(
        self.clients.matchAll({ type: 'window', includeUncontrolled: true }).then(windows => {
            const openWindow = windows.find(client => client.url === targetUrl);
            return openWindow ? openWindow.focus() : self.clients.openWindow(targetUrl);
        })
    );
});
