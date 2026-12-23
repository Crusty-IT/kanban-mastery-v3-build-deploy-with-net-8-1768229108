import { act, render, screen, within } from '@testing-library/react';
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
    const { actions } = useTopbar();
    onRender();
    return actions?.right ?? null;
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

    it('deletes cards hidden by the filter together with their column', async () => {
        api.get.mockImplementation(async url => ({
            data: url === '/api/boards/5' ? structuredClone(board) : url.endsWith('/members') ? [{ userId: 'u1', userName: 'Anna' }] : []
        }));
        await renderBoard();
        await userEvent.selectOptions(await screen.findByLabelText('Filter by member'), 'Anna');
        expect(screen.queryByText('Old title')).not.toBeInTheDocument();

        await userEvent.click(screen.getByRole('button', { name: 'Delete column To Do' }));
        await userEvent.click(screen.getByRole('button', { name: 'Clear All & Delete Column' }));

        expect(api.delete).toHaveBeenCalledWith('/api/boards/5/cards/11');
    });

    it('keeps the new card title when creating fails', async () => {
        api.post.mockRejectedValueOnce(new Error('Network Error'));
        await renderBoard();
        await userEvent.click(screen.getAllByRole('button', { name: '+ Add Card' })[0]);
        await userEvent.type(screen.getByLabelText('Card title'), 'Draft{Enter}');

        expect(await screen.findByText('Failed to create card')).toBeInTheDocument();
        expect(screen.getByLabelText('Card title')).toHaveValue('Draft');
    });

    it.each([[true, 1], [false, 0]])('shows the invite button only to owners (owner: %s)', async (isOwner, count) => {
        api.get.mockImplementation(async url => ({ data: url === '/api/boards/5' ? { ...structuredClone(board), isOwner } : [] }));
        await renderBoard();
        await screen.findByRole('button', { name: 'Members' });

        expect(screen.queryAllByRole('button', { name: 'Invite' })).toHaveLength(count);
    });

    it('keeps the edit form open with an error when saving fails', async () => {
        api.put.mockRejectedValueOnce(new Error('Network Error'));
        await renderBoard();
        await userEvent.click(screen.getByText('Old title'));
        await userEvent.type(screen.getByLabelText('Title'), ' draft');
        await userEvent.click(screen.getByRole('button', { name: 'Update' }));

        expect(await screen.findByRole('alert')).toHaveTextContent('Failed to update card');
        expect(screen.getByLabelText('Title')).toHaveValue('Old title draft');
        expect(screen.getByRole('button', { name: 'Update' })).toBeEnabled();
    });

    it('opens a card with Enter without submitting its form', async () => {
        await renderBoard();
        api.put.mockClear();

        screen.getByText('Old title').closest('[data-rfd-drag-handle-draggable-id]').focus();
        await userEvent.keyboard('{Enter}');

        expect(screen.getByLabelText('Title')).toHaveFocus();
        expect(api.put).not.toHaveBeenCalled();
    });

    it('assigns a card using the keyboard', async () => {
        api.get.mockImplementation(async url => ({
            data: url === '/api/boards/5' ? structuredClone(board) : url.endsWith('/members') ? [{ userId: 'u1', userName: 'Anna' }] : []
        }));
        await renderBoard();
        await userEvent.click(screen.getByText('Old title'));
        const dialog = screen.getByRole('dialog', { name: 'Edit Card' });

        within(dialog).getByRole('button', { name: 'Anna' }).focus();
        await userEvent.keyboard('{Enter}');
        await userEvent.click(within(dialog).getByRole('button', { name: 'Update' }));

        expect(api.put).toHaveBeenCalledWith('/api/boards/5/cards/11', expect.objectContaining({ assignedToUserId: 'u1', columnId: 1 }));
    });

    it('applies a column order changed by another user', async () => {
        await renderBoard();

        broadcast('ColumnUpdated', { column: { id: 2, name: 'Done', color: '#10b981', position: 0 }, movedByUserId: 'other' });

        expect(screen.getAllByRole('heading', { level: 3 }).map(h => h.textContent)).toEqual(['Done', 'To Do']);
    });

    it('keeps the column order when another user only renames a column', async () => {
        const gapped = structuredClone(board);
        gapped.columns.forEach((column, index) => { column.position = index + 1; });
        api.get.mockImplementation(async url => ({ data: url === '/api/boards/5' ? gapped : [] }));
        await renderBoard();

        broadcast('ColumnUpdated', { column: { id: 1, name: 'Renamed', color: '#10b981', position: 1 }, movedByUserId: null });

        expect(screen.getAllByRole('heading', { level: 3 }).map(h => h.textContent)).toEqual(['Renamed', 'Done']);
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
