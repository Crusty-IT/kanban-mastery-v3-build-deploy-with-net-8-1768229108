import { useEffect, useState } from 'react';
import api, { assetUrl } from '../services/api';
import Modal from './Modal';

export default function MembersModal({ projectId, canRemove, onClose }) {
    const [members, setMembers] = useState([]);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState('');
    const membersUrl = `/api/projects/${projectId}/members`;

    useEffect(() => {
        let ignore = false;
        api.get(membersUrl)
            .then(response => { if (!ignore) setMembers(response.data); })
            .catch(() => { if (!ignore) setError('Failed to load members'); })
            .finally(() => { if (!ignore) setLoading(false); });
        return () => { ignore = true; };
    }, [membersUrl]);

    const handleRemove = async (memberId) => {
        setError('');
        try {
            await api.delete(`${membersUrl}/${memberId}`);
            setMembers(prev => prev.filter(m => m.userId !== memberId));
        } catch {
            setError('Failed to remove member');
        }
    };

    return (
        <Modal label="Project Members" onClose={onClose}>
            <h2>Project Members</h2>
            {error && <p className="error-msg">{error}</p>}
            {!error && members.length === 0 && (
                <p style={{ color: 'var(--text-secondary)', fontSize: '13px' }}>
                    {loading ? 'Loading members...' : 'No members yet.'}
                </p>
            )}
            {members.length > 0 && (
                <ul style={{ listStyle: 'none', padding: 0, margin: '12px 0', display: 'flex', flexDirection: 'column', gap: '10px' }}>
                    {members.map(m => (
                        <li key={m.userId} style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: '10px' }}>
                            <div style={{ display: 'flex', alignItems: 'center', gap: '10px' }}>
                                {m.profilePictureUrl
                                    ? <img src={assetUrl(m.profilePictureUrl)} alt="" style={{ width: '32px', height: '32px', borderRadius: '50%', objectFit: 'cover' }} />
                                    : <div style={{ width: '32px', height: '32px', borderRadius: '50%', background: 'var(--surface-2)', display: 'flex', alignItems: 'center', justifyContent: 'center', fontSize: '14px' }}>👤</div>
                                }
                                <div>
                                    <div style={{ fontSize: '13px', fontWeight: 500 }}>{m.userName}</div>
                                    <div style={{ fontSize: '11px', color: 'var(--text-secondary)' }}>{m.role}</div>
                                </div>
                            </div>
                            {canRemove && (
                                <button className="btn-danger" onClick={() => handleRemove(m.userId)} style={{ padding: '2px 8px', fontSize: '12px' }}>Remove</button>
                            )}
                        </li>
                    ))}
                </ul>
            )}
            <div className="modal-actions">
                <button className="btn-secondary" onClick={onClose}>Close</button>
            </div>
        </Modal>
    );
}
