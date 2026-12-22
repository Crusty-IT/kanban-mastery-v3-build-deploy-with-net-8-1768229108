const mapColumns = (board, change) => ({ ...board, columns: board.columns.map(change) });

const hasColumn = (board, columnId) => board.columns.some(column => column.id === columnId);

export function findCard(board, cardId) {
    return board.columns.flatMap(column => column.cards).find(card => card.id === cardId);
}

export function addCard(board, columnId, card) {
    if (findCard(board, card.id)) return board;
    return mapColumns(board, column =>
        column.id === columnId ? { ...column, cards: [...column.cards, card] } : column);
}

export function updateCard(board, cardId, changes) {
    return mapColumns(board, column => ({
        ...column,
        cards: column.cards.map(card => card.id === cardId ? { ...card, ...changes } : card)
    }));
}

export function removeCard(board, cardId) {
    return mapColumns(board, column => ({
        ...column,
        cards: column.cards.filter(card => card.id !== cardId)
    }));
}

export function moveCard(board, cardId, toColumnId, position) {
    const card = findCard(board, cardId);
    if (!card || !hasColumn(board, toColumnId)) return board;

    return mapColumns(removeCard(board, cardId), column =>
        column.id === toColumnId
            ? { ...column, cards: column.cards.toSpliced(position, 0, { ...card, columnId: toColumnId }) }
            : column);
}

export function getFullIndex(column, cardId, visibleIndex, isVisible) {
    const others = column.cards.filter(card => card.id !== cardId);
    const nextVisible = others.filter(isVisible)[visibleIndex];
    return nextVisible ? others.indexOf(nextVisible) : others.length;
}

export function addColumn(board, column) {
    if (hasColumn(board, column.id)) return board;
    return { ...board, columns: [...board.columns, { ...column, cards: [] }] };
}

export function updateColumn(board, columnId, changes) {
    return mapColumns(board, column => column.id === columnId ? { ...column, ...changes } : column);
}

export function removeColumn(board, columnId) {
    return { ...board, columns: board.columns.filter(column => column.id !== columnId) };
}

export function sortColumns(columns) {
    return [...columns].sort((a, b) => a.position - b.position);
}

export function moveColumn(board, columnId, position) {
    const column = board.columns.find(c => c.id === columnId);
    if (!column) return board;

    const others = sortColumns(board.columns).filter(c => c.id !== columnId);
    return {
        ...board,
        columns: others.toSpliced(position, 0, column).map((c, index) => ({ ...c, position: index }))
    };
}
