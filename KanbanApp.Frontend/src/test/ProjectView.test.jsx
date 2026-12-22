import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { beforeEach, describe, expect, it } from 'vitest';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import api from '../services/api';
import { TopbarProvider, useTopbar } from '../context/TopbarContext';
import ProjectView from '../views/ProjectView';

const project = { id: 3, name: 'Website', color: '#3b82f6', isOwner: true, boards: [] };
const members = [{ userId: 'u1', userName: 'anna', profilePictureUrl: null, role: 'Member' }];

function TopbarActions() {
    return useTopbar().actions?.right ?? null;
}

async function renderProject() {
    render(
        <TopbarProvider>
            <TopbarActions />
            <MemoryRouter initialEntries={['/projects/3']}>
                <Routes>
                    <Route path="/projects/:projectId" element={<ProjectView />} />
                </Routes>
            </MemoryRouter>
        </TopbarProvider>
    );
    await screen.findByRole('button', { name: /members/i });
}

beforeEach(() => {
    api.get.mockImplementation(async url => ({ data: url.endsWith('/members') ? members : project }));
    api.post.mockReset();
    api.delete.mockReset();
});

describe('ProjectView', () => {
    it('removes a member from the list', async () => {
        api.delete.mockResolvedValueOnce({});
        await renderProject();
        await userEvent.click(screen.getByRole('button', { name: /members/i }));
        await screen.findByText('anna');

        await userEvent.click(screen.getByRole('button', { name: 'Remove' }));

        expect(await screen.findByText('No members yet.')).toBeInTheDocument();
        expect(api.delete).toHaveBeenCalledWith('/api/projects/3/members/u1');
    });

    it('reports a failed member removal', async () => {
        api.delete.mockRejectedValueOnce(new Error('Network Error'));
        await renderProject();
        await userEvent.click(screen.getByRole('button', { name: /members/i }));
        await screen.findByText('anna');

        await userEvent.click(screen.getByRole('button', { name: 'Remove' }));

        expect(await screen.findByText('Failed to remove member')).toBeInTheDocument();
        expect(screen.getByText('anna')).toBeInTheDocument();
    });

    it('shows the reason when an invitation is rejected', async () => {
        api.post.mockRejectedValueOnce({ response: { data: { message: 'User not found' } } });
        await renderProject();
        await userEvent.click(screen.getByRole('button', { name: '+ Invite' }));
        await userEvent.type(screen.getByLabelText('Email address'), 'nobody@test.com');

        await userEvent.click(screen.getByRole('button', { name: 'Send Invite' }));

        expect(await screen.findByText('User not found')).toBeInTheDocument();
    });
});
