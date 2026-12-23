import { useEffect, useState } from 'react';
import { PRIORITY_COLORS } from '../utils/colors';
import { getErrorMessage } from '../utils/errors';
import ImageField from './ImageField';
import Modal from './Modal';

export default function CardModal({ card, boardMembers, onUpdate, onRequestDelete, onUploadImage, onDeleteImage, onPreviewImage, onStartEditing, onStopEditing, onClose }) {
    const [title, setTitle] = useState(card.title);
    const [description, setDescription] = useState(card.description || '');
    const [assignedTo, setAssignedTo] = useState(card.assignedToUserId || '');
    const [dueDate, setDueDate] = useState(card.dueDate ? card.dueDate.split('T')[0] : '');
    const [priority, setPriority] = useState(card.priority);
    const [saving, setSaving] = useState(false);
    const [error, setError] = useState('');
    const image = card.images[0];

    useEffect(() => {
        onStartEditing(card.id);
        return () => onStopEditing(card.id);
    }, [card.id, onStartEditing, onStopEditing]);

    const run = async (action, fallbackMessage) => {
        setError('');
        try {
            await action();
        } catch (err) {
            setError(getErrorMessage(err, fallbackMessage));
        }
    };

    const handleSubmit = async (e) => {
        e.preventDefault();
        setSaving(true);
        await run(async () => {
            await onUpdate(card.id, {
                title: title.trim(),
                description: description.trim() || null,
                columnId: card.columnId,
                assignedToUserId: assignedTo || null,
                dueDate: dueDate || null,
                priority
            });
            onClose();
        }, 'Failed to update card');
        setSaving(false);
    };

    return (
        <Modal label="Edit Card" onClose={onClose} style={{ maxWidth: '760px', maxHeight: '90vh', overflowY: 'auto' }}>
            <h2>Edit Card</h2>
            <form className="auth-form" onSubmit={handleSubmit}>
                <div className="form-group">
                    <label htmlFor={`card-title-${card.id}`}>Title</label>
                    <input id={`card-title-${card.id}`} type="text" value={title} onChange={e => setTitle(e.target.value)} required />
                </div>
                <div className="form-group">
                    <label htmlFor={`card-desc-${card.id}`}>Description</label>
                    <textarea id={`card-desc-${card.id}`} value={description} onChange={e => setDescription(e.target.value)} rows={4} style={{ resize: 'vertical' }} />
                </div>
                <div className="form-group">
                    <label>Image</label>
                    <ImageField
                        url={image?.url}
                        position={image?.objectPosition}
                        alt={image?.fileName}
                        addLabel="+ Add Image"
                        pickerAspectRatio="4 / 3"
                        onUpload={(file, position) => run(() => onUploadImage(card.id, file, position), 'Failed to upload image')}
                        onRemove={() => run(() => onDeleteImage(card.id, image.id), 'Failed to delete image')}
                        onPreview={onPreviewImage}
                    />
                </div>
                <div className="form-group">
                    <label>Priority</label>
                    <div style={{ display: 'flex', gap: '6px', marginTop: '4px' }}>
                        <button type="button" onClick={() => setPriority(null)} style={{
                            flex: 1, padding: '8px', fontSize: '12px', borderRadius: 'var(--radius)',
                            border: `1px solid ${priority === null ? 'var(--accent-cyan)' : 'var(--border)'}`,
                            background: priority === null ? 'var(--bg-hover)' : 'var(--bg-secondary)',
                            color: priority === null ? 'var(--accent-cyan)' : 'var(--text-secondary)',
                            cursor: 'pointer'
                        }}>None</button>
                        {[1, 2, 3, 4, 5].map(p => (
                            <button key={p} type="button" onClick={() => setPriority(p)} style={{
                                flex: 1, padding: '8px', fontSize: '12px', borderRadius: 'var(--radius)',
                                border: `1px solid ${priority === p ? PRIORITY_COLORS[p] : 'var(--border)'}`,
                                background: priority === p ? `${PRIORITY_COLORS[p]}22` : 'var(--bg-secondary)',
                                color: priority === p ? PRIORITY_COLORS[p] : 'var(--text-secondary)',
                                cursor: 'pointer', fontFamily: 'var(--font-mono)'
                            }}>P{p}</button>
                        ))}
                    </div>
                </div>
                <div className="form-group">
                    <label>Due Date</label>
                    <input type="date" value={dueDate} onChange={e => setDueDate(e.target.value)} style={{ colorScheme: 'dark' }} />
                </div>
                <div className="form-group">
                    <label id={`card-assignee-${card.id}`}>Assign to</label>
                    <div role="group" aria-labelledby={`card-assignee-${card.id}`} style={{ display: 'flex', flexDirection: 'column', gap: '6px', marginTop: '4px' }}>
                        <button type="button" aria-pressed={assignedTo === ''} onClick={() => setAssignedTo('')} style={{
                            padding: '8px 12px', borderRadius: 'var(--radius)',
                            border: `1px solid ${assignedTo === '' ? 'var(--accent-cyan)' : 'var(--border)'}`,
                            background: assignedTo === '' ? 'var(--bg-hover)' : 'var(--bg-secondary)',
                            cursor: 'pointer', fontSize: '13px', textAlign: 'left',
                            color: assignedTo === '' ? 'var(--accent-cyan)' : 'var(--text-secondary)'
                        }}>Unassigned</button>
                        {boardMembers.map(member => (
                            <button key={member.userId} type="button" aria-pressed={assignedTo === member.userId} onClick={() => setAssignedTo(member.userId)} style={{
                                padding: '8px 12px', borderRadius: 'var(--radius)',
                                border: `1px solid ${assignedTo === member.userId ? 'var(--accent-cyan)' : 'var(--border)'}`,
                                background: assignedTo === member.userId ? 'var(--bg-hover)' : 'var(--bg-secondary)',
                                cursor: 'pointer', display: 'flex', alignItems: 'center', gap: '10px'
                            }}>
                                <span aria-hidden="true" style={{
                                    width: '28px', height: '28px', borderRadius: '50%',
                                    background: 'var(--accent-indigo)', color: '#fff',
                                    display: 'flex', alignItems: 'center', justifyContent: 'center',
                                    fontSize: '11px', fontWeight: '600', flexShrink: 0
                                }}>{(member.userName || member.email || '??').slice(0, 2).toUpperCase()}</span>
                                <span style={{ fontSize: '13px', color: assignedTo === member.userId ? 'var(--accent-cyan)' : 'var(--text-primary)' }}>
                                    {member.userName || member.email}
                                </span>
                            </button>
                        ))}
                    </div>
                </div>
                {error && <p className="error-msg" role="alert">{error}</p>}
                <div className="modal-actions">
                    <button type="submit" className="btn-primary" disabled={saving}>{saving ? 'Saving...' : 'Update'}</button>
                    <button type="button" className="btn-danger" onClick={onRequestDelete}>Delete</button>
                    <button type="button" className="btn-secondary" onClick={onClose}>Cancel</button>
                </div>
            </form>
        </Modal>
    );
}
