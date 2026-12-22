import { HubConnectionBuilder, HubConnectionState } from '@microsoft/signalr';
import { BASE_URL } from './api';
import { getAccessToken } from './session';

let _connection = null;
const _trackedBoards = new Set();
const _reconnectListeners = new Set();

export function getConnection() {
    if (!_connection) {
        _connection = new HubConnectionBuilder()
            .withUrl(`${BASE_URL}/hubs/kanban`, {
                accessTokenFactory: getAccessToken,
            })
            .withAutomaticReconnect([0, 2000, 5000, 10000, 30000])
            .build();

        _connection.onreconnected(async () => {
            _reconnectListeners.forEach(listener => listener());
            for (const boardId of _trackedBoards) {
                try {
                    await _connection.invoke('JoinBoard', boardId);
                } catch {
                    continue;
                }
            }
        });
    }
    return _connection;
}

export function subscribeReconnected(listener) {
    _reconnectListeners.add(listener);
    return () => _reconnectListeners.delete(listener);
}

export function trackBoard(boardId) {
    _trackedBoards.add(String(boardId));
}

export function untrackBoard(boardId) {
    _trackedBoards.delete(String(boardId));
}

export async function stopConnection() {
    _trackedBoards.clear();
    if (_connection && _connection.state !== HubConnectionState.Disconnected) {
        await _connection.stop();
    }
}
