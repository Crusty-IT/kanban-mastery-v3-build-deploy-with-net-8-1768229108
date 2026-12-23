import { useState } from 'react';
import { useParams, useNavigate } from 'react-router-dom';
import { DragDropContext, Droppable } from '@hello-pangea/dnd';
import Column from '../components/Column';
import ColumnForm from '../components/ColumnForm';
import ConfirmDialog from '../components/ConfirmDialog';
import InviteModal from '../components/InviteModal';
import MembersModal from '../components/MembersModal';
import { useBoardData } from '../hooks/useBoardData';
import { useBoardPresence } from '../hooks/useBoardPresence';
import { useColumns } from '../hooks/useColumns';
import { useCards } from '../hooks/useCards';
import { useCardSearch } from '../hooks/useCardSearch';
import { useDragDrop } from '../hooks/useDragDrop';
import { useBoardTopbar } from '../hooks/useBoardTopbar';
import { useSignalR } from '../hooks/useSignalR';
import { useTransientError } from '../hooks/useTransientError';
import { sortColumns } from '../utils/board';

export default function BoardView() {
    const { boardId } = useParams();
    const navigate = useNavigate();
    const [showInvite, setShowInvite] = useState(false);
    const [showMembers, setShowMembers] = useState(false);
    const [showColumnForm, setShowColumnForm] = useState(false);
    const [editingColumn, setEditingColumn] = useState(null);
    const [pendingDeleteColumn, setPendingDeleteColumn] = useState(null);
    const [filterUserId, setFilterUserId] = useState('');
    const { error, showError } = useTransientError();

    const { board, updateBoard, boardMembers, loading, fetchError, refreshMembers } = useBoardData(boardId);
    const { connection } = useSignalR(boardId);
    const { presenceUsers, editingByCard, startEditingCard, stopEditingCard } = useBoardPresence(boardId, connection);
    const { handleCreateColumn, handleUpdateColumn, handleDeleteColumn } = useColumns(boardId, updateBoard, showError, connection);
    const { handleCreateCard, handleUpdateCard, handleDeleteCard, handleUploadCardImage, handleDeleteCardImage } = useCards(boardId, updateBoard, showError, connection);
    const { searchQuery, setSearchQuery, searchResults, handleSearch, clearSearch } = useCardSearch(boardId, showError);

    const isVisible = (card) =>
        (!filterUserId || card.assignedToUserId === filterUserId) &&
        (!searchResults || searchResults.some(r => r.id === card.id));
    const { handleDragEnd } = useDragDrop(boardId, board, updateBoard, showError, isVisible);

    useBoardTopbar({
        board,
        boardMembers,
        filterUserId,
        setFilterUserId,
        searchQuery,
        setSearchQuery,
        handleSearch,
        clearSearch,
        navigate,
        setShowInvite,
        setShowMembers,
        presenceUsers
    });

    const openColumnForm = (column = null) => {
        setEditingColumn(column);
        setShowColumnForm(true);
    };

    const handleColumnSubmit = async (values) => {
        const saved = editingColumn
            ? await handleUpdateColumn(editingColumn.id, values)
            : await handleCreateColumn(values);
        if (saved) setShowColumnForm(false);
    };

    const handleDeleteColumnConfirmed = async () => {
        await handleDeleteColumn(pendingDeleteColumn.id);
        setPendingDeleteColumn(null);
    };

    if (loading) return <div className="loading">Loading board...</div>;
    if (fetchError) return (
        <div className="page-content">
            <p className="error-msg">Failed to load board. Please refresh the page or try again later.</p>
        </div>
    );

    const visibleColumns = sortColumns(board.columns)
        .map(column => ({
            ...column,
            cardIds: column.cards.map(card => card.id),
            cards: column.cards.filter(isVisible)
        }));

    return (
        <div className="fade-in" style={{ display: 'flex', flexDirection: 'column', flex: 1, overflow: 'hidden' }}>
            {error && <div style={{ padding: '8px 24px' }}><span className="error-msg">{error}</span></div>}

            {searchResults && (
                <div style={{ padding: '8px 24px', background: 'var(--bg-secondary)', borderBottom: '1px solid var(--border)', fontSize: '13px', color: 'var(--text-secondary)', display: 'flex', gap: '12px', alignItems: 'center' }}>
                    <span>🔍 Found <strong style={{ color: 'var(--text-primary)' }}>{searchResults.length}</strong> card(s) for "{searchQuery}"</span>
                    <button onClick={clearSearch} style={{ fontSize: '12px', color: 'var(--accent-cyan)', background: 'none', border: 'none', cursor: 'pointer' }}>Clear search</button>
                </div>
            )}

            {board.columns.length === 0 && (
                <div className="empty-state" style={{ margin: '40px 24px' }}>
                    <span className="empty-icon">📋</span>
                    <p>No columns yet. Add your first column to get started.</p>
                </div>
            )}

            <div style={{ flex: 1, overflowX: 'auto', padding: '24px', display: 'flex', gap: '16px', alignItems: 'flex-start' }}>
                <DragDropContext onDragEnd={handleDragEnd}>
                    <Droppable droppableId="board" type="COLUMN" direction="horizontal">
                        {(provided) => (
                            <div ref={provided.innerRef} {...provided.droppableProps} style={{ display: 'flex', gap: '16px', alignItems: 'flex-start' }}>
                                {visibleColumns.map((column, index) => (
                                    <Column
                                        key={column.id}
                                        column={column}
                                        cardIds={column.cardIds}
                                        index={index}
                                        onCreateCard={handleCreateCard}
                                        onEdit={openColumnForm}
                                        onDelete={setPendingDeleteColumn}
                                        onUpdateCard={handleUpdateCard}
                                        onDeleteCard={handleDeleteCard}
                                        onUploadCardImage={handleUploadCardImage}
                                        onDeleteCardImage={handleDeleteCardImage}
                                        boardMembers={boardMembers}
                                        editingByCard={editingByCard}
                                        onStartEditingCard={startEditingCard}
                                        onStopEditingCard={stopEditingCard}
                                    />
                                ))}
                                {provided.placeholder}
                            </div>
                        )}
                    </Droppable>
                </DragDropContext>

                {showColumnForm ? (
                    <ColumnForm
                        key={editingColumn?.id ?? 'new'}
                        column={editingColumn}
                        onSubmit={handleColumnSubmit}
                        onClose={() => setShowColumnForm(false)}
                    />
                ) : (
                    <button className="btn-secondary" onClick={() => openColumnForm()} style={{ minWidth: '360px', flexShrink: 0, padding: '14px' }}>
                        + Add Column
                    </button>
                )}
            </div>

            {pendingDeleteColumn && (
                <ConfirmDialog
                    title="Delete Column"
                    message={`Delete column "${pendingDeleteColumn.name}"? This cannot be undone.`}
                    onConfirm={handleDeleteColumnConfirmed}
                    onCancel={() => setPendingDeleteColumn(null)}
                />
            )}

            {showInvite && (
                <InviteModal
                    title="Invite Member"
                    membersUrl={`/api/boards/${boardId}/members`}
                    onInvited={refreshMembers}
                    onClose={() => setShowInvite(false)}
                />
            )}

            {showMembers && (
                <MembersModal projectId={board.projectId} canRemove={board.isOwner} onClose={() => setShowMembers(false)} />
            )}
        </div>
    );
}
