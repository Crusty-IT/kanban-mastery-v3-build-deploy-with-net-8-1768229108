import { useState } from 'react';
import { act, renderHook } from '@testing-library/react';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import api from '../services/api';
import { useDragDrop } from '../hooks/useDragDrop';

const card = id => ({ id, title: `Card ${id}`, description: null, assignedToUserId: null, dueDate: null, priority: 2, columnId: 1 });
const initialBoard = {
    columns: [
        { id: 1, name: 'To Do', color: '#00d4ff', position: 0, cards: [card(11), card(12)] },
        { id: 2, name: 'Done', color: '#10b981', position: 1, cards: [card(13)] }
    ]
};
const cardMove = {
    type: 'CARD', draggableId: '11',
    source: { droppableId: '1', index: 0 }, destination: { droppableId: '2', index: 1 }
};
const columnMove = {
    type: 'COLUMN', draggableId: 'col-2',
    source: { droppableId: 'board', index: 1 }, destination: { droppableId: 'board', index: 0 }
};

function renderBoard(isVisible = () => true) {
    const showError = vi.fn();
    const { result } = renderHook(() => {
        const [board, setBoard] = useState(initialBoard);
        return { board, ...useDragDrop(1, board, setBoard, showError, isVisible) };
    });
    return { result, showError };
}

const cardIds = column => column.cards.map(c => c.id);

beforeEach(() => {
    api.put.mockReset();
    api.put.mockResolvedValue({ data: {} });
});

describe('useDragDrop', () => {
    it('moves a card and assigns it to the target column', async () => {
        const { result } = renderBoard();

        await act(() => result.current.handleDragEnd(cardMove));

        const [toDo, done] = result.current.board.columns;
        expect(cardIds(toDo)).toEqual([12]);
        expect(cardIds(done)).toEqual([13, 11]);
        expect(done.cards[1].columnId).toBe(2);
        expect(api.put).toHaveBeenCalledWith('/api/boards/1/cards/11', {
            title: 'Card 11', description: null, columnId: 2, assignedToUserId: null, dueDate: null, priority: 2, position: 1
        });
    });

    it('places a card next to its visible neighbour when cards are filtered', async () => {
        const { result } = renderBoard(c => c.id !== 11);
        const move = {
            type: 'CARD', draggableId: '13',
            source: { droppableId: '2', index: 0 }, destination: { droppableId: '1', index: 0 }
        };

        await act(() => result.current.handleDragEnd(move));

        expect(cardIds(result.current.board.columns[0])).toEqual([11, 13, 12]);
        expect(api.put).toHaveBeenCalledWith('/api/boards/1/cards/13', expect.objectContaining({ columnId: 1, position: 1 }));
    });

    it('renumbers columns after a move', async () => {
        const { result } = renderBoard();

        await act(() => result.current.handleDragEnd(columnMove));

        expect(result.current.board.columns.map(c => [c.id, c.position])).toEqual([[2, 0], [1, 1]]);
        expect(api.put).toHaveBeenCalledWith('/api/boards/1/columns/2', { name: 'Done', color: '#10b981', position: 0 });
    });

    it.each([
        [cardMove, 'Failed to move card'],
        [columnMove, 'Failed to reorder columns']
    ])('restores the board when saving fails', async (move, message) => {
        api.put.mockRejectedValueOnce(new Error('Network Error'));
        const { result, showError } = renderBoard();

        await act(() => result.current.handleDragEnd(move));

        expect(result.current.board).toEqual(initialBoard);
        expect(showError.mock.calls[0][0]).toBe(message);
    });

    it.each([
        ['dropped outside a column', { ...cardMove, destination: null }],
        ['dropped in the same place', { ...cardMove, destination: cardMove.source }]
    ])('saves nothing when a card is %s', async (_, move) => {
        const { result } = renderBoard();

        await act(() => result.current.handleDragEnd(move));

        expect(result.current.board).toEqual(initialBoard);
        expect(api.put).not.toHaveBeenCalled();
    });
});
