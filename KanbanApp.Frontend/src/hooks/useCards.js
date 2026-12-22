import api from '../services/api';
import { uploadImage } from '../services/images';
import { getCurrentUserId } from '../services/session';
import { addCard, findCard, moveCard, removeCard, updateCard } from '../utils/board';
import { getErrorMessage } from '../utils/errors';
import { useSignalREvents } from './useSignalREvents';

export function useCards(boardId, board, updateBoard, showError, connection) {
    const cardsUrl = `/api/boards/${boardId}/cards`;

    useSignalREvents({
        connection,
        eventName: 'CardMoved',
        handler: ({ cardId, toColumnId, newPosition, movedByUserId }) => {
            if (movedByUserId && movedByUserId === getCurrentUserId()) return;
            updateBoard(prev => moveCard(prev, cardId, toColumnId, newPosition));
        },
    });

    useSignalREvents({
        connection,
        eventName: 'CardCreated',
        handler: ({ card, columnId }) => updateBoard(prev => addCard(prev, columnId, card)),
    });

    useSignalREvents({
        connection,
        eventName: 'CardUpdated',
        handler: ({ card }) => updateBoard(prev => updateCard(prev, card.id, card)),
    });

    useSignalREvents({
        connection,
        eventName: 'CardDeleted',
        handler: ({ cardId }) => updateBoard(prev => removeCard(prev, cardId)),
    });

    useSignalREvents({
        connection,
        eventName: 'CardAssigned',
        handler: ({ cardId, assignedToUserId }) =>
            updateBoard(prev => updateCard(prev, cardId, { assignedToUserId })),
    });

    const handleCreateCard = async (columnId, title) => {
        try {
            const response = await api.post(cardsUrl, { title, columnId });
            updateBoard(prev => addCard(prev, columnId, response.data));
        } catch {
            showError('Failed to create card');
        }
    };

    const handleUpdateCard = async (cardId, values) => {
        const card = findCard(board, cardId);
        if (!card) {
            showError('Card not found');
            return;
        }

        try {
            const response = await api.put(`${cardsUrl}/${cardId}`, { ...values, columnId: card.columnId });
            updateBoard(prev => updateCard(prev, cardId, response.data));
        } catch (err) {
            showError(getErrorMessage(err, 'Failed to update card'));
        }
    };

    const handleUploadCardImage = async (cardId, file, position) => {
        try {
            const image = await uploadImage(`${cardsUrl}/${cardId}/images`, file, position);
            updateBoard(prev => updateCard(prev, cardId, { images: [...findCard(prev, cardId)?.images ?? [], image] }));
        } catch (err) {
            showError(getErrorMessage(err, 'Failed to upload image'));
        }
    };

    const handleDeleteCardImage = async (cardId, imageId) => {
        try {
            await api.delete(`${cardsUrl}/${cardId}/images/${imageId}`);
            updateBoard(prev => updateCard(prev, cardId, {
                images: (findCard(prev, cardId)?.images ?? []).filter(image => image.id !== imageId)
            }));
        } catch {
            showError('Failed to delete image');
        }
    };

    const handleDeleteCard = async (cardId) => {
        try {
            await api.delete(`${cardsUrl}/${cardId}`);
            updateBoard(prev => removeCard(prev, cardId));
        } catch {
            showError('Failed to delete card');
        }
    };

    return { handleCreateCard, handleUpdateCard, handleDeleteCard, handleUploadCardImage, handleDeleteCardImage };
}
