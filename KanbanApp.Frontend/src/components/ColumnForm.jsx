import { useState } from 'react';
import { DEFAULT_COLOR } from '../utils/colors';
import ColorPicker from './ColorPicker';

export default function ColumnForm({ column, onSubmit, onClose }) {
    const [name, setName] = useState(column?.name ?? '');
    const [color, setColor] = useState(column?.color ?? DEFAULT_COLOR);

    const handleSubmit = (e) => {
        e.preventDefault();
        if (name.trim()) onSubmit({ name: name.trim(), color });
    };

    return (
        <div style={{ minWidth: '260px', background: 'var(--bg-card)', border: '1px solid var(--border)', borderRadius: 'var(--radius-lg)', padding: '14px', flexShrink: 0 }}>
            <h3 style={{ fontSize: '13px', marginBottom: '10px', color: 'var(--text-primary)' }}>
                {column ? 'Edit Column' : 'New Column'}
            </h3>
            <form onSubmit={handleSubmit} style={{ display: 'flex', flexDirection: 'column', gap: '10px' }}>
                <div className="form-group">
                    <label htmlFor="column-name-input">Column name</label>
                    <input
                        id="column-name-input"
                        type="text"
                        value={name}
                        onChange={e => setName(e.target.value)}
                        placeholder="Column name..."
                        autoFocus
                    />
                </div>
                <div>
                    <p style={{ fontSize: '11px', color: 'var(--text-secondary)', marginBottom: '6px', fontFamily: 'var(--font-mono)', textTransform: 'uppercase', letterSpacing: '0.08em' }}>
                        Color
                    </p>
                    <ColorPicker value={color} onChange={setColor} size="22px" />
                </div>
                <div style={{ display: 'flex', gap: '6px' }}>
                    <button type="submit" className="btn-primary" style={{ flex: 1 }}>
                        {column ? 'Update' : 'Add'}
                    </button>
                    <button type="button" className="btn-secondary" onClick={onClose}>✕</button>
                </div>
            </form>
        </div>
    );
}
