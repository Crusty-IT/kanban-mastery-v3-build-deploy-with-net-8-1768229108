import { useState, useEffect } from 'react';
import { useNavigate } from 'react-router-dom';
import api from '../services/api';
import { useTopbar } from '../context/TopbarContext';
import { useTransientError } from '../hooks/useTransientError';
import { DEFAULT_COLOR } from '../utils/colors';
import ConfirmDialog from '../components/ConfirmDialog';
import { AddTile, Tile } from '../components/Tile';
import TileFormModal from '../components/TileFormModal';

const PROJECTS_URL = '/api/projects';

export default function Dashboard() {
    const [projects, setProjects] = useState([]);
    const [loading, setLoading] = useState(true);
    const [fetchError, setFetchError] = useState(false);
    const [formOpen, setFormOpen] = useState(false);
    const [editingId, setEditingId] = useState(null);
    const [pendingDelete, setPendingDelete] = useState(null);
    const { error, showError } = useTransientError();
    const navigate = useNavigate();
    const { setTitle } = useTopbar();
    const editingProject = projects.find(p => p.id === editingId);

    useEffect(() => {
        setTitle('Projects');
        return () => setTitle('');
    }, [setTitle]);

    useEffect(() => {
        let ignore = false;
        async function fetchProjects() {
            try {
                const response = await api.get(PROJECTS_URL);
                if (!ignore) setProjects(response.data);
            } catch {
                if (!ignore) setFetchError(true);
            } finally {
                if (!ignore) setLoading(false);
            }
        }
        fetchProjects();
        return () => { ignore = true; };
    }, []);

    const openForm = (projectId = null) => {
        setEditingId(projectId);
        setFormOpen(true);
    };

    const updateProject = (projectId, changes) =>
        setProjects(prev => prev.map(p => p.id === projectId ? { ...p, ...changes } : p));

    const handleSubmit = async (values) => {
        if (editingId) {
            const response = await api.put(`${PROJECTS_URL}/${editingId}`, values);
            updateProject(editingId, response.data);
        } else {
            const response = await api.post(PROJECTS_URL, values);
            setProjects(prev => [response.data, ...prev]);
        }
        setFormOpen(false);
    };

    const handleDeleteClick = async ({ id, name }) => {
        try {
            const { data } = await api.get(`${PROJECTS_URL}/${id}`);
            const boardCount = data.boards.length;
            const message = boardCount > 0
                ? `"${name}" contains ${boardCount} board${boardCount > 1 ? 's' : ''} with all their cards. This action cannot be undone.`
                : `Are you sure you want to delete "${name}"? This action cannot be undone.`;
            setPendingDelete({ id, message });
        } catch {
            showError('Failed to load project details');
        }
    };

    const handleDeleteConfirmed = async () => {
        const { id } = pendingDelete;
        setPendingDelete(null);
        try {
            await api.delete(`${PROJECTS_URL}/${id}`);
            setProjects(prev => prev.filter(p => p.id !== id));
        } catch {
            showError('Failed to delete project');
        }
    };

    if (loading) return <div className="loading">Loading projects...</div>;
    if (fetchError) return (
        <div className="page-content">
            <p className="error-msg">Failed to load projects. Please refresh the page.</p>
        </div>
    );

    return (
        <div className="page-content fade-in">
            {error && <p className="error-msg" style={{ marginBottom: '12px' }}>{error}</p>}

            {pendingDelete && (
                <ConfirmDialog
                    title="Delete Project"
                    message={pendingDelete.message}
                    onConfirm={handleDeleteConfirmed}
                    onCancel={() => setPendingDelete(null)}
                />
            )}

            {formOpen && (
                <TileFormModal
                    kind="Project"
                    item={editingProject}
                    itemsUrl={PROJECTS_URL}
                    namePlaceholder="My awesome project"
                    descriptionPlaceholder="What is this project about?"
                    onSubmit={handleSubmit}
                    onCoverChange={cover => updateProject(editingId, cover)}
                    onClose={() => setFormOpen(false)}
                />
            )}

            {projects.length === 0 ? (
                <div className="empty-state">
                    <span className="empty-icon">🗂</span>
                    <p>No projects yet. Create your first workspace.</p>
                    <button className="btn-primary" onClick={() => openForm()}>+ New Project</button>
                </div>
            ) : (
                <div className="projects-grid">
                    {projects.map(project => (
                        <Tile
                            key={project.id}
                            item={project}
                            color={project.color || DEFAULT_COLOR}
                            canManage={project.isOwner}
                            badge={project.isOwner ? null : 'Member'}
                            onOpen={() => navigate(`/projects/${project.id}`)}
                            onEdit={() => openForm(project.id)}
                            onDelete={() => handleDeleteClick(project)}
                        />
                    ))}
                    <AddTile label="+ New Project" onClick={() => openForm()} />
                </div>
            )}
        </div>
    );
}
