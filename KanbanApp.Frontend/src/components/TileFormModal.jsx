import { useState } from 'react';
import api from '../services/api';
import { uploadImage } from '../services/images';
import { DEFAULT_COLOR } from '../utils/colors';
import { getErrorMessage } from '../utils/errors';
import ColorPicker from './ColorPicker';
import ImageField from './ImageField';
import Modal from './Modal';

export default function TileFormModal({ kind, item, itemsUrl, namePlaceholder, descriptionPlaceholder, onSubmit, onCoverChange, onClose }) {
    const [name, setName] = useState(item?.name ?? '');
    const [description, setDescription] = useState(item?.description ?? '');
    const [color, setColor] = useState(item?.color || DEFAULT_COLOR);
    const [error, setError] = useState('');
    const coverUrl = `${itemsUrl}/${item?.id}/cover`;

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
        if (!name.trim()) return;
        await run(
            () => onSubmit({ name: name.trim(), description: description.trim(), color }),
            `Failed to ${item ? 'update' : 'create'} ${kind.toLowerCase()}`
        );
    };

    const handleCoverUpload = (file, position) => run(
        async () => onCoverChange(await uploadImage(coverUrl, file, position)),
        'Failed to upload cover'
    );

    const handleCoverRemove = () => run(async () => {
        await api.delete(coverUrl);
        onCoverChange({ coverImageUrl: null, coverObjectPosition: null });
    }, 'Failed to remove cover');

    return (
        <Modal label={`${item ? 'Edit' : 'New'} ${kind}`} onClose={onClose} style={{ maxHeight: '90vh', overflowY: 'auto' }}>
            <h2>{item ? 'Edit' : 'New'} {kind}</h2>
            {error && <p className="error-msg" style={{ marginBottom: '12px' }}>{error}</p>}
            <form className="auth-form" onSubmit={handleSubmit}>
                <div className="form-group">
                    <label htmlFor="tile-name">{kind} Name</label>
                    <input id="tile-name" type="text" value={name} onChange={e => setName(e.target.value)} placeholder={namePlaceholder} required />
                </div>
                {descriptionPlaceholder && (
                    <div className="form-group">
                        <label htmlFor="tile-description">Description</label>
                        <input id="tile-description" type="text" value={description} onChange={e => setDescription(e.target.value)} placeholder={descriptionPlaceholder} />
                    </div>
                )}
                {item && (
                    <div className="form-group">
                        <label>Cover Image</label>
                        <ImageField
                            url={item.coverImageUrl}
                            position={item.coverObjectPosition}
                            alt="Cover"
                            addLabel="+ Add Cover Image"
                            pickerAspectRatio="16 / 9"
                            onUpload={handleCoverUpload}
                            onRemove={handleCoverRemove}
                        />
                    </div>
                )}
                <div className="form-group">
                    <label>Color</label>
                    <ColorPicker value={color} onChange={setColor} />
                </div>
                <div className="modal-actions">
                    <button type="submit" className="btn-primary">{item ? 'Update' : 'Create'} {kind}</button>
                    <button type="button" className="btn-secondary" onClick={onClose}>Cancel</button>
                </div>
            </form>
        </Modal>
    );
}
