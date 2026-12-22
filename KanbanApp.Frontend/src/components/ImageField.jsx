import { useRef, useState } from 'react';
import { assetUrl } from '../services/api';
import { IMAGE_TYPES } from '../services/images';
import FocalPointPicker from './FocalPointPicker';

export default function ImageField({ url, position, alt, addLabel, pickerAspectRatio, onUpload, onRemove, onPreview }) {
    const [pending, setPending] = useState(null);
    const [busy, setBusy] = useState(false);
    const inputRef = useRef(null);

    const run = async (action) => {
        setBusy(true);
        try {
            await action();
        } finally {
            setBusy(false);
        }
    };

    const handleFileChange = (e) => {
        const file = e.target.files?.[0];
        if (!file) return;
        setPending({ file, src: URL.createObjectURL(file) });
        e.target.value = '';
    };

    const closePicker = () => {
        URL.revokeObjectURL(pending.src);
        setPending(null);
    };

    const handleConfirm = (focalPoint) => {
        closePicker();
        run(() => onUpload(pending.file, focalPoint));
    };

    const openFileDialog = () => inputRef.current.click();

    return (
        <>
            {url ? (
                <div style={{ display: 'flex', flexDirection: 'column', gap: '8px', marginTop: '4px' }}>
                    <div
                        onClick={onPreview}
                        style={{ aspectRatio: '16 / 9', borderRadius: 'var(--radius)', overflow: 'hidden', border: '1px solid var(--border)', background: 'var(--bg-secondary)', cursor: onPreview ? 'zoom-in' : undefined }}
                    >
                        <img src={assetUrl(url)} alt={alt} style={{ width: '100%', height: '100%', objectFit: 'cover', objectPosition: position || '50% 50%', display: 'block' }} />
                    </div>
                    <div style={{ display: 'flex', gap: '8px' }}>
                        <button type="button" className="btn-secondary" onClick={openFileDialog} disabled={busy}>
                            {busy ? 'Uploading...' : 'Replace'}
                        </button>
                        <button type="button" className="btn-danger" onClick={() => run(onRemove)} disabled={busy}>Remove</button>
                    </div>
                </div>
            ) : (
                <button type="button" className="btn-secondary" onClick={openFileDialog} disabled={busy} style={{ width: '100%', padding: '20px', borderStyle: 'dashed' }}>
                    {busy ? 'Uploading...' : addLabel}
                </button>
            )}
            <input ref={inputRef} type="file" accept={IMAGE_TYPES} style={{ display: 'none' }} onChange={handleFileChange} />

            {pending && (
                <FocalPointPicker
                    src={pending.src}
                    aspectRatio={pickerAspectRatio}
                    onConfirm={handleConfirm}
                    onCancel={closePicker}
                />
            )}
        </>
    );
}
