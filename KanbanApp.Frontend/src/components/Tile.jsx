import { assetUrl } from '../services/api';

function formatDate(dateStr) {
    if (!dateStr) return '';
    const date = new Date(dateStr.endsWith('Z') ? dateStr : dateStr + 'Z');
    return isNaN(date.getTime()) ? '' : date.toLocaleDateString('en-GB');
}

export function Tile({ item, color, badge, canManage, onOpen, onEdit, onDelete }) {
    return (
        <div
            className="project-card"
            style={{ '--project-color': color, position: 'relative', overflow: 'hidden', padding: 0 }}
            onClick={onOpen}
        >
            {item.coverImageUrl && (
                <div style={{ aspectRatio: '16 / 9', width: '100%', background: 'var(--bg-secondary)' }}>
                    <img src={assetUrl(item.coverImageUrl)} alt={item.name} style={{ width: '100%', height: '100%', objectFit: 'cover', objectPosition: item.coverObjectPosition || '50% 50%', display: 'block' }} />
                </div>
            )}
            <div style={{ padding: '14px 16px' }}>
                <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start', gap: '8px' }}>
                    <h3 style={{ color, margin: 0, flex: 1 }}>{item.name}</h3>
                    {canManage && (
                        <div style={{ display: 'flex', gap: '6px', flexShrink: 0 }}>
                            <button aria-label={`Edit ${item.name}`} className="btn-secondary" onClick={(e) => { e.stopPropagation(); onEdit(); }} style={{ padding: '4px 8px', fontSize: '12px' }}>✏️</button>
                            <button aria-label={`Delete ${item.name}`} className="btn-danger" onClick={(e) => { e.stopPropagation(); onDelete(); }} style={{ padding: '4px 8px', fontSize: '12px' }}>🗑️</button>
                        </div>
                    )}
                    {badge && (
                        <span style={{ fontSize: '11px', background: 'rgba(255,255,255,0.1)', padding: '2px 8px', borderRadius: '10px', color: 'var(--text-secondary)', flexShrink: 0 }}>{badge}</span>
                    )}
                </div>
                {item.description && <p style={{ marginTop: '6px' }}>{item.description}</p>}
                <div className="project-card-footer">
                    <span className="project-card-meta">{formatDate(item.createdAt)}</span>
                    <span className="project-color-dot" style={{ background: color }} />
                </div>
            </div>
        </div>
    );
}

export function AddTile({ label, onClick }) {
    return (
        <div
            className="project-card"
            style={{ '--project-color': 'var(--border)', border: '1px dashed var(--border)', display: 'flex', alignItems: 'center', justifyContent: 'center', minHeight: '120px', cursor: 'pointer' }}
            onClick={onClick}
        >
            <span style={{ fontSize: '13px', color: 'var(--text-secondary)' }}>{label}</span>
        </div>
    );
}
