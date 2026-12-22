export default function Modal({ onClose, style, children }) {
    return (
        <div className="modal-overlay" onClick={onClose}>
            <div className="modal-box" onClick={e => e.stopPropagation()} style={style}>
                {children}
            </div>
        </div>
    );
}
