import { render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import api from '../services/api';
import { signOut } from '../services/auth';
import DeleteAccount from '../components/DeleteAccount';

vi.mock('../services/auth', () => ({ signOut: vi.fn().mockResolvedValue(undefined) }));

async function openDialog() {
    render(
        <MemoryRouter initialEntries={['/profile']}>
            <Routes>
                <Route path="/profile" element={<DeleteAccount />} />
                <Route path="/login" element={<p>Login page</p>} />
            </Routes>
        </MemoryRouter>
    );
    await userEvent.click(screen.getByRole('button', { name: 'Delete account' }));
    return within(screen.getByRole('dialog'));
}

beforeEach(() => vi.clearAllMocks());

describe('DeleteAccount', () => {
    it('deletes the account only after confirmation and signs out', async () => {
        const dialog = await openDialog();
        expect(api.delete).not.toHaveBeenCalled();

        await userEvent.click(dialog.getByRole('button', { name: 'Delete account' }));

        expect(await screen.findByText('Login page')).toBeInTheDocument();
        expect(api.delete).toHaveBeenCalledWith('/api/users/me');
        expect(signOut).toHaveBeenCalled();
    });

    it('keeps the account when cancelled', async () => {
        const dialog = await openDialog();

        await userEvent.click(dialog.getByRole('button', { name: 'Cancel' }));

        expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
        expect(api.delete).not.toHaveBeenCalled();
    });

    it('keeps the session and reports an error when deletion fails', async () => {
        api.delete.mockRejectedValueOnce(new Error('Network error'));
        const dialog = await openDialog();

        await userEvent.click(dialog.getByRole('button', { name: 'Delete account' }));

        expect(await screen.findByRole('alert')).toHaveTextContent('Failed to delete account');
        expect(signOut).not.toHaveBeenCalled();
    });
});
