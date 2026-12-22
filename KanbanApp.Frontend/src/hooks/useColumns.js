import api from '../services/api';
import { getCurrentUserId } from '../services/session';
import { addColumn, moveColumn, removeColumn, updateColumn } from '../utils/board';
import { useSignalREvents } from './useSignalREvents';

export function useColumns(boardId, updateBoard, showError, connection) {
    const columnsUrl = `/api/boards/${boardId}/columns`;

    useSignalREvents({
        connection,
        eventName: 'ColumnCreated',
        handler: ({ column }) => updateBoard(prev => addColumn(prev, column)),
    });

    useSignalREvents({
        connection,
        eventName: 'ColumnUpdated',
        handler: ({ column, movedByUserId }) => {
            if (movedByUserId && movedByUserId === getCurrentUserId()) return;
            updateBoard(prev => {
                const updated = updateColumn(prev, column.id, column);
                return movedByUserId ? moveColumn(updated, column.id, column.position) : updated;
            });
        },
    });

    useSignalREvents({
        connection,
        eventName: 'ColumnDeleted',
        handler: ({ columnId }) => updateBoard(prev => removeColumn(prev, columnId)),
    });

    const handleCreateColumn = async ({ name, color }) => {
        try {
            const response = await api.post(columnsUrl, { name, color });
            updateBoard(prev => addColumn(prev, response.data));
            return true;
        } catch {
            showError('Failed to create column');
            return false;
        }
    };

    const handleUpdateColumn = async (columnId, values) => {
        try {
            const response = await api.put(`${columnsUrl}/${columnId}`, values);
            const { name, color } = response.data;
            updateBoard(prev => updateColumn(prev, columnId, { name, color }));
            return true;
        } catch {
            showError('Failed to update column');
            return false;
        }
    };

    const handleDeleteColumn = async (columnId) => {
        try {
            await api.delete(`${columnsUrl}/${columnId}`);
            updateBoard(prev => removeColumn(prev, columnId));
        } catch {
            showError('Failed to delete column');
        }
    };

    return { handleCreateColumn, handleUpdateColumn, handleDeleteColumn };
}
