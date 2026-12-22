import { useState } from 'react';
import api from '../services/api';
import { getErrorMessage } from '../utils/errors';
import Modal from './Modal';

export default function InviteModal({ title, membersUrl, onInvited, onClose }) {
    const [email, setEmail] = useState('');
    const [error, setError] = useState('');
    const [invited, setInvited] = useState(false);
    const [loading, setLoading] = useState(false);

    const handleSubmit = async (e) => {
        e.preventDefault();
        setLoading(true);
        setError('');
        setInvited(false);
        try {
            await api.post(membersUrl, { email: email.trim() });
            await onInvited?.();
            setInvited(true);
            setEmail('');
        } catch (err) {
            setError(getErrorMessage(err, 'Failed to invite user'));
        } finally {
            setLoading(false);
        }
    };

    return (
        <Modal onClose={onClose}>
            <h2>{title}</h2>
            <form onSubmit={handleSubmit} className="auth-form">
                <div className="form-group">
                    <label htmlFor="invite-email">Email address</label>
                    <input
                        id="invite-email"
                        type="email"
                        value={email}
                        onChange={e => setEmail(e.target.value)}
                        placeholder="teammate@example.com"
                        autoFocus
                        required
                    />
                </div>
                {error && <p className="error-msg">{error}</p>}
                {invited && <p className="success-msg">User invited successfully!</p>}
                <div className="modal-actions">
                    <button type="submit" className="btn-primary" disabled={loading}>
                        {loading ? 'Inviting...' : 'Send Invite'}
                    </button>
                    <button type="button" className="btn-secondary" onClick={onClose}>Close</button>
                </div>
            </form>
        </Modal>
    );
}
