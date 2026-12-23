import { useState } from 'react';
import { assetUrl } from '../services/api';
import { PRIORITY_COLORS } from '../utils/colors';
import CardModal from './CardModal';
import ConfirmDialog from './ConfirmDialog';
import Modal from './Modal';

function formatDate(dateStr) {
    return new Date(dateStr).toLocaleDateString('en-GB', { day: '2-digit', month: 'short', year: 'numeric' });
}

export default function Card({
    card,
    isDragging,
    dragHandleProps,
    onUpdate,
    onDelete,
    onUploadImage,
    onDeleteImage,
    boardMembers,
    columnColor,
    editingUser,
    onStartEditing,
    onStopEditing
}) {
    const [showModal, setShowModal] = useState(false);
    const [showConfirm, setShowConfirm] = useState(false);
    const [showLightbox, setShowLightbox] = useState(false);

    const firstImage = card.images[0];
    const assignedMember = boardMembers.find(m => m.userId === card.assignedToUserId);
    const assignedLabel = assignedMember?.userName || assignedMember?.email;
    const overdue = card.dueDate && new Date(card.dueDate) < new Date();
    const borderColor = isDragging ? 'var(--accent-cyan)' : `${columnColor}33`;

    const handleDelete = async () => {
        await onDelete(card.id);
        setShowConfirm(false);
        setShowModal(false);
    };

    return (
        <>
            <div
                {...dragHandleProps}
                onClick={() => setShowModal(true)}
                onKeyDown={e => {
                    if (e.key !== 'Enter' || e.defaultPrevented) return;
                    e.preventDefault();
                    setShowModal(true);
                }}
                style={{
                    background: isDragging ? 'var(--bg-hover)' : 'var(--bg-card)',
                    borderTop: `1px solid ${borderColor}`,
                    borderRight: `1px solid ${borderColor}`,
                    borderBottom: `1px solid ${borderColor}`,
                    borderLeft: `3px solid ${isDragging ? 'var(--accent-cyan)' : columnColor}`,
                    borderRadius: 'var(--radius)',
                    padding: '12px',
                    boxShadow: isDragging ? 'var(--glow-cyan)' : 'none',
                    transition: 'border-color 0.2s, box-shadow 0.2s',
                    cursor: 'pointer'
                }}
            >
                <div style={{ display: 'flex', gap: '10px', alignItems: 'flex-start' }}>
                    <div style={{ flex: 1, minWidth: 0 }}>
                        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start', gap: '6px', marginBottom: card.description ? '6px' : '8px' }}>
                            <p style={{ fontSize: '15px', fontWeight: '600', color: 'var(--text-primary)', lineHeight: 1.35, overflowWrap: 'anywhere', margin: 0 }}>
                                {card.title}
                            </p>
                            {card.priority && (
                                <span style={{
                                    fontSize: '10px',
                                    fontFamily: 'var(--font-mono)',
                                    color: PRIORITY_COLORS[card.priority],
                                    background: `${PRIORITY_COLORS[card.priority]}22`,
                                    padding: '2px 6px',
                                    borderRadius: '4px',
                                    whiteSpace: 'nowrap',
                                    flexShrink: 0
                                }}>
                                    P{card.priority}
                                </span>
                            )}
                        </div>

                        {editingUser && (
                            <div className="card-editing-badge" title={`${editingUser.userName} is editing this card`}>
                                Editing: {editingUser.userName}
                            </div>
                        )}

                        {card.description && (
                            <p style={{ fontSize: '13px', color: 'var(--text-secondary)', marginBottom: '8px', lineHeight: '1.45', overflowWrap: 'anywhere' }}>
                                {card.description}
                            </p>
                        )}

                        <div style={{ display: 'flex', alignItems: 'center', flexWrap: 'wrap', gap: '6px' }}>
                            {card.dueDate && (
                                <span style={{
                                    fontSize: '11px',
                                    fontFamily: 'var(--font-mono)',
                                    color: overdue ? 'var(--color-red)' : 'var(--color-green)',
                                    background: overdue ? '#ef444422' : '#10b98122',
                                    padding: '2px 6px',
                                    borderRadius: '4px'
                                }}>
                                    {overdue ? 'Overdue ' : 'Due '}{formatDate(card.dueDate)}
                                </span>
                            )}
                            {assignedLabel && (
                                <div style={{ display: 'flex', alignItems: 'center', gap: '4px', marginLeft: 'auto' }}>
                                    <span style={{ fontSize: '11px', color: 'var(--text-muted)', fontFamily: 'var(--font-mono)' }}>{assignedLabel}</span>
                                    <div style={{
                                        width: '22px', height: '22px', borderRadius: '50%',
                                        background: 'var(--accent-indigo)', color: '#fff',
                                        display: 'flex', alignItems: 'center', justifyContent: 'center',
                                        fontSize: '9px', fontWeight: '600', fontFamily: 'var(--font-mono)', flexShrink: 0
                                    }}>
                                        {assignedLabel.slice(0, 2).toUpperCase()}
                                    </div>
                                </div>
                            )}
                        </div>
                    </div>

                    {firstImage && (
                        <div
                            onClick={e => { e.stopPropagation(); setShowLightbox(true); }}
                            style={{ width: '64px', height: '64px', borderRadius: '6px', overflow: 'hidden', border: '1px solid var(--border)', flexShrink: 0, cursor: 'zoom-in', background: 'var(--bg-secondary)' }}
                        >
                            <img src={assetUrl(firstImage.url)} alt="" style={{ width: '100%', height: '100%', objectFit: 'cover', objectPosition: firstImage.objectPosition || '50% 50%', display: 'block' }} />
                        </div>
                    )}
                </div>
            </div>

            {showModal && (
                <CardModal
                    card={card}
                    boardMembers={boardMembers}
                    onUpdate={onUpdate}
                    onRequestDelete={() => setShowConfirm(true)}
                    onUploadImage={onUploadImage}
                    onDeleteImage={onDeleteImage}
                    onPreviewImage={() => setShowLightbox(true)}
                    onStartEditing={onStartEditing}
                    onStopEditing={onStopEditing}
                    onClose={() => setShowModal(false)}
                />
            )}

            {showConfirm && (
                <ConfirmDialog
                    title="Delete Card"
                    message={`Delete card "${card.title}"? This cannot be undone.`}
                    onConfirm={handleDelete}
                    onCancel={() => setShowConfirm(false)}
                />
            )}

            {showLightbox && firstImage && (
                <Modal label="Card image" onClose={() => setShowLightbox(false)} style={{ position: 'relative', width: 'auto', maxWidth: '90vw', padding: 0, border: 'none' }}>
                    <img
                        src={assetUrl(firstImage.url)}
                        alt={firstImage.fileName}
                        style={{ maxWidth: '90vw', maxHeight: '90vh', objectFit: 'contain', display: 'block', borderRadius: 'var(--radius)' }}
                    />
                    <button
                        aria-label="Close image"
                        onClick={() => setShowLightbox(false)}
                        style={{ position: 'absolute', top: '8px', right: '8px', background: 'rgba(0,0,0,0.6)', border: 'none', color: '#fff', borderRadius: '50%', width: '32px', height: '32px', cursor: 'pointer', fontSize: '18px', lineHeight: 1, display: 'flex', alignItems: 'center', justifyContent: 'center' }}
                    >×</button>
                </Modal>
            )}
        </>
    );
}
