import api from '../services/api';
import { findCard, getFullIndex, moveCard, moveColumn } from '../utils/board';

export function useDragDrop(boardId, board, updateBoard, showError, isVisible) {
    const applyMove = async (move, save, errorMessage) => {
        updateBoard(move);
        try {
            await save();
        } catch {
            updateBoard(() => board);
            showError(errorMessage);
        }
    };

    const handleColumnMove = (columnId, position) => {
        const { name, color } = board.columns.find(column => column.id === columnId);
        return applyMove(
            prev => moveColumn(prev, columnId, position),
            () => api.put(`/api/boards/${boardId}/columns/${columnId}`, { name, color, position }),
            'Failed to reorder columns'
        );
    };

    const handleCardMove = (cardId, columnId, visibleIndex) => {
        const column = board.columns.find(c => c.id === columnId);
        const position = getFullIndex(column, cardId, visibleIndex, isVisible);
        const { title, description, assignedToUserId, dueDate, priority } = findCard(board, cardId);
        return applyMove(
            prev => moveCard(prev, cardId, columnId, position),
            () => api.put(`/api/boards/${boardId}/cards/${cardId}`, {
                title, description, assignedToUserId, dueDate, priority, columnId, position
            }),
            'Failed to move card'
        );
    };

    const handleDragEnd = async ({ source, destination, draggableId, type }) => {
        if (!destination) return;
        if (source.droppableId === destination.droppableId && source.index === destination.index) return;

        if (type === 'COLUMN') {
            await handleColumnMove(parseInt(draggableId.replace('col-', '')), destination.index);
        } else {
            await handleCardMove(parseInt(draggableId), parseInt(destination.droppableId), destination.index);
        }
    };

    return { handleDragEnd };
}
