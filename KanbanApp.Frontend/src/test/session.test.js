import { describe, expect, it } from 'vitest';
import { getCurrentUserId } from '../services/session';

const token = payload => `header.${btoa(JSON.stringify(payload))}.signature`;

describe('getCurrentUserId', () => {
    it.each([
        ['sub claim', token({ sub: 'u1' }), 'u1'],
        ['nameid claim', token({ nameid: 'u2' }), 'u2'],
        ['malformed token', 'not-a-token', null],
        ['missing token', null, null]
    ])('handles a %s', (_, storedToken, expected) => {
        localStorage.getItem.mockReturnValueOnce(storedToken);
        expect(getCurrentUserId()).toBe(expected);
    });
});
