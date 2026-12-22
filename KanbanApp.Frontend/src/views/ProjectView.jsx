import { useState, useEffect } from 'react';
import { useParams, useNavigate } from 'react-router-dom';
import api from '../services/api';
import { useTopbar } from '../context/TopbarContext';
import { useTransientError } from '../hooks/useTransientError';
import { DEFAULT_COLOR } from '../utils/colors';
import ConfirmDialog from '../components/ConfirmDialog';
import InviteModal from '../components/InviteModal';
import MembersModal from '../components/MembersModal';
import { AddTile, Tile } from '../components/Tile';
import TileFormModal from '../components/TileFormModal';

const BOARDS_URL = '/api/boards';

export default function ProjectView() {
    const { projectId } = useParams();
    const navigate = useNavigate();
    const [project, setProject] = useState(null);
    const [loading, setLoading] = useState(true);
    const [fetchError, setFetchError] = useState(false);
    const [formOpen, setFormOpen] = useState(false);
    const [editingId, setEditingId] = useState(null);
    const [showInvite, setShowInvite] = useState(false);
    const [showMembers, setShowMembers] = useState(false);
    const [pendingDelete, setPendingDelete] = useState(null);
    const { error, showError } = useTransientError();
    const { setTitle, setActions } = useTopbar();
    const editingBoard = project?.boards.find(b => b.id === editingId);

    useEffect(() => {
        return () => { setTitle(''); setActions(null); };
    }, [setTitle, setActions]);

    useEffect(() => {
        if (!project) return;
        setTitle(project.name);
        setActions({
            left: <button className="btn-secondary" onClick={() => navigate('/dashboard')} style={{ fontSize: '14px' }}>← Back</button>,
            right: (
                <div style={{ display: 'flex', gap: '8px' }}>
                    <button className="btn-secondary" onClick={() => setShowMembers(true)} style={{ fontSize: '13px' }}>👥 Members</button>
                    {project.isOwner && (
                        <button className="btn-primary" onClick={() => setShowInvite(true)} style={{ fontSize: '13px' }}>+ Invite</button>
                    )}
                </div>
            )
        });
    }, [project, navigate, setTitle, setActions]);

    useEffect(() => {
        let ignore = false;
        async function fetchProject() {
            try {
                const response = await api.get(`/api/projects/${projectId}`);
                if (!ignore) setProject(response.data);
            } catch {
                if (!ignore) setFetchError(true);
            } finally {
                if (!ignore) setLoading(false);
            }
        }
        fetchProject();
        return () => { ignore = true; };
    }, [projectId]);

    const setBoards = (change) => setProject(prev => ({ ...prev, boards: change(prev.boards) }));

    const updateBoard = (boardId, changes) =>
        setBoards(boards => boards.map(b => b.id === boardId ? { ...b, ...changes } : b));

    const openForm = (boardId = null) => {
        setEditingId(boardId);
        setFormOpen(true);
    };

    const handleSubmit = async ({ name, description, color }) => {
        if (editingId) {
            const response = await api.put(`${BOARDS_URL}/${editingId}`, { name, description, color });
            updateBoard(editingId, response.data);
        } else {
            const response = await api.post(BOARDS_URL, { boardName: name, projectId: Number(projectId), color });
            setBoards(boards => [...boards, response.data]);
        }
        setFormOpen(false);
    };

    const handleDeleteClick = async ({ id, name }) => {
        try {
            const { data } = await api.get(`${BOARDS_URL}/${id}`);
            const cardCount = data.columns.reduce((sum, column) => sum + column.cards.length, 0);
            const message = cardCount > 0
                ? `"${name}" contains ${cardCount} card${cardCount > 1 ? 's' : ''}. This action cannot be undone.`
                : `Are you sure you want to delete "${name}"? This action cannot be undone.`;
            setPendingDelete({ id, message });
        } catch {
            showError('Failed to load board details');
        }
    };

    const handleDeleteConfirmed = async () => {
        const { id } = pendingDelete;
        setPendingDelete(null);
        try {
            await api.delete(`${BOARDS_URL}/${id}`);
            setBoards(boards => boards.filter(b => b.id !== id));
        } catch {
            showError('Failed to delete board');
        }
    };

    if (loading) return <div className="loading">Loading project...</div>;
    if (fetchError) return (
        <div className="page-content">
            <p className="error-msg">Failed to load project. Please refresh the page.</p>
        </div>
    );

    return (
        <div className="page-content fade-in">
            {error && <p className="error-msg" style={{ marginBottom: '12px' }}>{error}</p>}

            {pendingDelete && (
                <ConfirmDialog
                    title="Delete Board"
                    message={pendingDelete.message}
                    onConfirm={handleDeleteConfirmed}
                    onCancel={() => setPendingDelete(null)}
                />
            )}

            {showInvite && (
                <InviteModal
                    title="Invite to Project"
                    membersUrl={`/api/projects/${projectId}/members`}
                    onClose={() => setShowInvite(false)}
                />
            )}

            {showMembers && (
                <MembersModal projectId={projectId} canRemove={project.isOwner} onClose={() => setShowMembers(false)} />
            )}

            {formOpen && (
                <TileFormModal
                    kind="Board"
                    item={editingBoard}
                    itemsUrl={BOARDS_URL}
                    namePlaceholder="e.g. Sprint 1"
                    onSubmit={handleSubmit}
                    onCoverChange={cover => updateBoard(editingId, cover)}
                    onClose={() => setFormOpen(false)}
                />
            )}

            {project.boards.length === 0 ? (
                <div className="empty-state">
                    <span className="empty-icon">📋</span>
                    <p>No boards yet. Create your first board.</p>
                    {project.isOwner && <button className="btn-primary" onClick={() => openForm()}>+ New Board</button>}
                </div>
            ) : (
                <div className="projects-grid">
                    {project.boards.map(board => (
                        <Tile
                            key={board.id}
                            item={board}
                            color={board.color || project.color || DEFAULT_COLOR}
                            canManage={project.isOwner}
                            onOpen={() => navigate(`/board/${board.id}`)}
                            onEdit={() => openForm(board.id)}
                            onDelete={() => handleDeleteClick(board)}
                        />
                    ))}
                    {project.isOwner && <AddTile label="+ New Board" onClick={() => openForm()} />}
                </div>
            )}
        </div>
    );
}
