import { fireEvent, render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import { MemoryRouter } from 'react-router-dom';
import api from '../services/api';
import { TopbarProvider } from '../context/TopbarContext';
import Dashboard from '../views/Dashboard';

const project = {
    id: 1, name: 'Website', description: 'Landing page', color: '#3b82f6',
    coverImageUrl: null, coverObjectPosition: null, createdAt: '2026-01-02T10:00:00Z', isOwner: true
};

async function renderDashboard() {
    const { container } = render(
        <TopbarProvider>
            <MemoryRouter><Dashboard /></MemoryRouter>
        </TopbarProvider>
    );
    await screen.findByText('Website');
    return container;
}

async function chooseCover(container) {
    await userEvent.click(screen.getByRole('button', { name: 'Edit Website' }));
    fireEvent.change(container.querySelector('input[type="file"]'), {
        target: { files: [new File(['x'], 'cover.png', { type: 'image/png' })] }
    });
    await userEvent.click(screen.getByRole('button', { name: 'Use this' }));
}

beforeEach(() => {
    URL.createObjectURL = vi.fn(() => 'blob:cover');
    URL.revokeObjectURL = vi.fn();
    api.get.mockReset();
    api.post.mockReset();
    api.get.mockResolvedValue({ data: [project] });
});

describe('Dashboard', () => {
    it('adds a created project to the list and closes the form', async () => {
        api.post.mockResolvedValueOnce({ data: { ...project, id: 2, name: 'Mobile app' } });
        await renderDashboard();

        await userEvent.click(screen.getByText('+ New Project'));
        await userEvent.type(screen.getByLabelText('Project Name'), ' Mobile app ');
        await userEvent.click(screen.getByRole('button', { name: 'Create Project' }));

        expect(await screen.findByText('Mobile app')).toBeInTheDocument();
        expect(screen.queryByLabelText('Project Name')).not.toBeInTheDocument();
        expect(api.post).toHaveBeenCalledWith('/api/projects', { name: 'Mobile app', description: '', color: '#00d4ff' });
    });

    it('shows an uploaded cover on the project tile', async () => {
        api.post.mockResolvedValueOnce({ data: { coverImageUrl: '/covers/1.png', coverObjectPosition: '50% 50%' } });
        const container = await renderDashboard();

        await chooseCover(container);

        expect(await screen.findByAltText('Website')).toHaveAttribute('src', '/covers/1.png');
        expect(api.post.mock.calls[0][0]).toContain('/api/projects/1/cover');
    });

    it('shows a readable message when the server rejects a cover without a text reason', async () => {
        api.post.mockRejectedValueOnce({ response: { data: { title: 'Bad Request', status: 400 } } });
        const container = await renderDashboard();

        await chooseCover(container);

        expect((await screen.findAllByText('Failed to upload cover')).length).toBeGreaterThan(0);
    });

    it('reports when project details cannot be loaded before deletion', async () => {
        await renderDashboard();
        api.get.mockRejectedValueOnce(new Error('Network Error'));

        await userEvent.click(screen.getByRole('button', { name: 'Delete Website' }));

        expect(await screen.findByText('Failed to load project details')).toBeInTheDocument();
    });
});
