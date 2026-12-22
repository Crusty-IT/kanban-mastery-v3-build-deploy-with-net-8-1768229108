import { useCallback, useEffect, useRef, useState } from 'react';

const DURATION_MS = 3000;

export function useTransientError() {
    const [error, setError] = useState(null);
    const timerRef = useRef(null);

    const showError = useCallback((message) => {
        clearTimeout(timerRef.current);
        setError(message);
        timerRef.current = setTimeout(() => setError(null), DURATION_MS);
    }, []);

    useEffect(() => () => clearTimeout(timerRef.current), []);

    return { error, showError };
}
