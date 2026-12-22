import { useCallback, useState } from 'react';
import api from '../services/api';

export function useCardSearch(boardId, showError) {
    const [searchQuery, setSearchQuery] = useState('');
    const [searchResults, setSearchResults] = useState(null);

    const handleSearch = useCallback(async () => {
        if (!searchQuery.trim()) return;
        try {
            const res = await api.get(`/api/boards/${boardId}/cards/search`, {
                params: { q: searchQuery.trim() }
            });
            setSearchResults(res.data);
        } catch {
            showError('Search failed');
        }
    }, [boardId, searchQuery, showError]);

    const clearSearch = useCallback(() => {
        setSearchQuery('');
        setSearchResults(null);
    }, []);

    return { searchQuery, setSearchQuery, searchResults, handleSearch, clearSearch };
}
