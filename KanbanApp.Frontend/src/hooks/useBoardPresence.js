import { useCallback, useState } from 'react';
import { getCurrentUserId } from '../services/session';
import { useSignalREvents } from './useSignalREvents';

const NO_PRESENCE = { boardId: null, users: [] };
const NO_EDITING = { boardId: null, byCard: {} };

export function useBoardPresence(boardId, connection) {
    const [presence, setPresence] = useState(NO_PRESENCE);
    const [editing, setEditing] = useState(NO_EDITING);

    useSignalREvents({
        connection,
        eventName: 'PresenceUpdated',
        handler: (users) => setPresence({ boardId, users }),
    });

    useSignalREvents({
        connection,
        eventName: 'CardEditingStarted',
        handler: ({ cardId, userId, userName }) => {
            if (userId && userId === getCurrentUserId()) return;
            setEditing(prev => ({
                boardId,
                byCard: {
                    ...(prev.boardId === boardId ? prev.byCard : {}),
                    [cardId]: { userId, userName: userName || 'Someone' }
                }
            }));
        },
    });

    useSignalREvents({
        connection,
        eventName: 'CardEditingStopped',
        handler: ({ cardId, userId }) => {
            setEditing(prev => {
                if (prev.boardId !== boardId || prev.byCard[cardId]?.userId !== userId) return prev;
                const byCard = { ...prev.byCard };
                delete byCard[cardId];
                return { boardId, byCard };
            });
        },
    });

    const startEditingCard = useCallback((cardId) => {
        connection.invoke('StartEditingCard', String(boardId), cardId).catch(() => {});
    }, [boardId, connection]);

    const stopEditingCard = useCallback((cardId) => {
        connection.invoke('StopEditingCard', String(boardId), cardId).catch(() => {});
    }, [boardId, connection]);

    return {
        presenceUsers: (presence.boardId === boardId ? presence : NO_PRESENCE).users,
        editingByCard: (editing.boardId === boardId ? editing : NO_EDITING).byCard,
        startEditingCard,
        stopEditingCard
    };
}
