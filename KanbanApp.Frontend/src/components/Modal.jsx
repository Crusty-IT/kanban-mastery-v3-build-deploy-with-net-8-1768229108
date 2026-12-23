import { useLayoutEffect, useRef } from 'react';

export default function Modal({ label, onClose, style, children }) {
    const dialogRef = useRef(null);

    useLayoutEffect(() => {
        const dialog = dialogRef.current;
        dialog.showModal();
        dialog.querySelector('input, button')?.focus();
        return () => dialog.close();
    }, []);

    const handleCancel = (e) => {
        if (e.target !== dialogRef.current) return;
        e.preventDefault();
        onClose();
    };

    const handleClose = (e) => {
        if (e.target === dialogRef.current && !dialogRef.current.open) onClose();
    };

    return (
        <dialog
            ref={dialogRef}
            className="modal-overlay"
            aria-label={label}
            onClick={e => { e.stopPropagation(); if (e.target === dialogRef.current) onClose(); }}
            onKeyDown={e => e.stopPropagation()}
            onCancel={handleCancel}
            onClose={handleClose}
        >
            <div className="modal-box" style={style}>
                {children}
            </div>
        </dialog>
    );
}
