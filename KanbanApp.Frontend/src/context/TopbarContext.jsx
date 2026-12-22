import { createContext, useContext, useState, useCallback } from 'react';
import api from '../services/api';

const TopbarContext = createContext(null);

export function TopbarProvider({ children }) {
    const [title, setTitle] = useState('');
    const [actions, setActions] = useState(null);
    const [notifications, setNotifications] = useState([]);
    const [toasts, setToasts] = useState([]);
    const unreadCount = notifications.filter(n => !n.isRead).length;

    const fetchNotifications = useCallback(async () => {
        try {
            const res = await api.get('/api/notifications');
            setNotifications(res.data);
        } catch {
            setNotifications([]);
        }
    }, []);

    const addNotification = useCallback((notification) => {
        setNotifications(prev => [notification, ...prev]);
    }, []);

    const markAllRead = async () => {
        try {
            await api.put('/api/notifications/read-all');
            setNotifications(prev => prev.map(n => ({ ...n, isRead: true })));
        } catch {
            return;
        }
    };

    const markOneRead = async (id) => {
        try {
            await api.put(`/api/notifications/${id}/read`);
            setNotifications(prev => prev.map(n => n.id === id ? { ...n, isRead: true } : n));
        } catch {
            return;
        }
    };

    const removeToast = useCallback((id) => {
        setToasts(prev => prev.filter(t => t.id !== id));
    }, []);

    const addToast = useCallback((message) => {
        const id = Date.now() + Math.random();
        setToasts(prev => [...prev, { id, message }]);
    }, []);

    return (
        <TopbarContext.Provider value={{
            title, setTitle,
            actions, setActions,
            notifications, unreadCount,
            fetchNotifications, addNotification, markAllRead, markOneRead,
            toasts, addToast, removeToast,
        }}>
            {children}
        </TopbarContext.Provider>
    );
}

export function useTopbar() {
    return useContext(TopbarContext);
}
