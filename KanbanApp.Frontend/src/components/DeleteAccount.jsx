import { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import api from '../services/api';
import { signOut } from '../services/auth';
import ConfirmDialog from './ConfirmDialog';

export default function DeleteAccount() {
    const navigate = useNavigate();
    const [confirming, setConfirming] = useState(false);
    const [deleting, setDeleting] = useState(false);
    const [failed, setFailed] = useState(false);

    const handleDelete = async () => {
        setConfirming(false);
        setDeleting(true);
        setFailed(false);
        try {
            await api.delete('/api/users/me');
        } catch {
            setFailed(true);
            setDeleting(false);
            return;
        }
        await signOut();
        navigate('/login');
    };

    return (
        <section className="delete-account" aria-labelledby="delete-account-title">
            <h2 id="delete-account-title">Delete Account</h2>
            <p>Permanently removes your account, your projects and your boards, also for the people you share them with.</p>
            {failed && <p className="error-msg" role="alert">Failed to delete account. Please try again.</p>}
            <button type="button" className="btn-danger" onClick={() => setConfirming(true)} disabled={deleting}>
                {deleting ? 'Deleting...' : 'Delete account'}
            </button>

            {confirming && (
                <ConfirmDialog
                    title="Delete Account"
                    message="Your account, projects and boards will be deleted immediately, together with all their cards and images. This cannot be undone."
                    confirmLabel="Delete account"
                    onConfirm={handleDelete}
                    onCancel={() => setConfirming(false)}
                />
            )}
        </section>
    );
}
