import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, it, expect, vi } from 'vitest';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import api from '../services/api';
import { syncPushSubscription } from '../services/pushNotifications';
import ProtectedRoute from '../components/ProtectedRoute';
import LoginPage from '../views/LoginPage';

vi.mock('../components/PrivacyPolicyModal', () => ({ default: () => null }));
vi.mock('../services/pushNotifications', () => ({ syncPushSubscription: vi.fn().mockResolvedValue(null) }));

function renderPage() {
    render(
        <MemoryRouter>
            <LoginPage />
        </MemoryRouter>
    );
}

describe('LoginPage', () => {
    it('renders email and password fields', () => {
        renderPage();
        expect(screen.getByLabelText(/email/i)).toBeInTheDocument();
        expect(screen.getByLabelText(/password/i)).toBeInTheDocument();
    });

    it('submit button is enabled by default', () => {
        renderPage();
        expect(screen.getByRole('button', { name: /sign in/i })).not.toBeDisabled();
    });

    it('shows error message on failed login', async () => {
        api.post.mockRejectedValueOnce({ response: { data: { message: 'Invalid credentials' } } });

        const user = userEvent.setup();
        renderPage();
        await user.type(screen.getByLabelText(/email/i), 'wrong@test.com');
        await user.type(screen.getByLabelText(/password/i), 'wrongpass');
        await user.click(screen.getByRole('button', { name: /sign in/i }));

        expect(await screen.findByText(/invalid credentials/i)).toBeInTheDocument();
        expect(syncPushSubscription).not.toHaveBeenCalled();
    });

    it('returns to the requested board after login and links this device to the signed-in user', async () => {
        localStorage.getItem.mockReturnValue(null);
        api.post.mockImplementationOnce(async () => {
            localStorage.getItem.mockReturnValue('mock-token');
            return { data: { accessToken: 'access', refreshToken: 'refresh' } };
        });
        render(
            <MemoryRouter initialEntries={['/board/5']}>
                <Routes>
                    <Route path="/login" element={<LoginPage />} />
                    <Route path="/board/:boardId" element={<ProtectedRoute>Board content</ProtectedRoute>} />
                </Routes>
            </MemoryRouter>
        );

        await userEvent.type(screen.getByLabelText(/email/i), 'user@test.com');
        await userEvent.type(screen.getByLabelText(/password/i), 'Test123!');
        await userEvent.click(screen.getByRole('button', { name: /sign in/i }));

        expect(await screen.findByText('Board content')).toBeInTheDocument();
        expect(syncPushSubscription).toHaveBeenCalledOnce();
    });
});
