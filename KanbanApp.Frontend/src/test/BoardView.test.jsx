import { act, render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import api from '../services/api';
import { TopbarProvider, useTopbar } from '../context/TopbarContext';
import { useSignalREvents } from '../hooks/useSignalREvents';
import BoardView from '../views/BoardView';

const RENDER_LIMIT = 100;

const card = {
    id: 11, title: 'Old title', description: null, position: 0, columnId: 1,
    assignedToUserId: null, dueDate: null, priority: null, images: []
};
const board = {
    id: 5, name: 'Sprint 1', projectId: 3, isOwner: true,
    columns: [
        { id: 1, name: 'To Do', position: 0, color: '#00d4ff', cards: [card] },
        { id: 2, name: 'Done', position: 1, color: '#10b981', cards: [] }
    ]
};

function TopbarProbe({ onRender }) {
    useTopbar();
    onRender();
    return null;
}

function broadcast(eventName, payload) {
    const [options] = vi.mocked(useSignalREvents).mock.calls.findLast(([o]) => o.eventName === eventName);
    act(() => options.handler(payload));
}

async function renderBoard(onRender = () => {}) {
    render(
        <TopbarProvider>
            <TopbarProbe onRender={onRender} />
            <MemoryRouter initialEntries={['/board/5']}>
                <Routes>
                    <Route path="/board/:boardId" element={<BoardView />} />
                </Routes>
            </MemoryRouter>
        </TopbarProvider>
    );
    await screen.findByText('Old title');
}

beforeEach(() => {
    vi.mocked(useSignalREvents).mockClear();
    api.get.mockImplementation(async url => ({ data: url === '/api/boards/5' ? structuredClone(board) : [] }));
    api.post.mockReset();
});

describe('BoardView', () => {
    it('opens the edit form with changes made by another user', async () => {
        await renderBoard();
        broadcast('CardUpdated', { card: { ...card, title: 'New title' } });

        await userEvent.click(screen.getByText('New title'));

        expect(screen.getByLabelText('Title')).toHaveValue('New title');
    });

    it('discards unsaved changes when the edit form is cancelled', async () => {
        await renderBoard();
        await userEvent.click(screen.getByText('Old title'));
        await userEvent.type(screen.getByLabelText('Title'), ' draft');
        await userEvent.click(screen.getByRole('button', { name: 'Cancel' }));

        await userEvent.click(screen.getByText('Old title'));

        expect(screen.getByLabelText('Title')).toHaveValue('Old title');
    });

    it('reports a failed column creation and keeps the form open', async () => {
        api.post.mockRejectedValueOnce(new Error('Network Error'));
        await renderBoard();
        await userEvent.click(screen.getByRole('button', { name: '+ Add Column' }));
        await userEvent.type(screen.getByLabelText('Column name'), 'Review');
        await userEvent.click(screen.getAllByRole('button', { name: 'Add' }).at(-1));

        expect(await screen.findByText('Failed to create column')).toBeInTheDocument();
        expect(screen.getByLabelText('Column name')).toHaveValue('Review');
    });

    it('stops updating the topbar while presence is unknown', async () => {
        let renders = 0;
        await renderBoard(() => {
            renders += 1;
            if (renders > RENDER_LIMIT) throw new Error('Topbar render loop');
        });
        await act(() => new Promise(resolve => setTimeout(resolve, 100)));

        expect(renders).toBeLessThan(RENDER_LIMIT);
    });

    it('ignores events that arrive before the board is loaded', async () => {
        let resolveBoard;
        api.get.mockImplementation(url => url === '/api/boards/5'
            ? new Promise(resolve => { resolveBoard = () => resolve({ data: structuredClone(board) }); })
            : Promise.resolve({ data: [] }));
        const rendered = renderBoard();

        broadcast('CardUpdated', { card });
        await act(async () => resolveBoard());
        await rendered;

        expect(screen.getByText('Old title')).toBeInTheDocument();
    });
});
