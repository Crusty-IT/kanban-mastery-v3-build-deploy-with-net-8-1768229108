export function getErrorMessage(error, fallback) {
    const data = error.response?.data;
    if (typeof data === 'string') return data || fallback;
    return data?.message || fallback;
}
