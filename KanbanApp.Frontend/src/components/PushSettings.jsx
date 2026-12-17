import { usePushNotifications } from '../hooks/usePushNotifications';

const EVENTS = [
    ['cardCreated', 'Card created'],
    ['cardUpdated', 'Card updated'],
    ['cardMoved', 'Card moved'],
    ['cardDeleted', 'Card deleted'],
    ['cardAssigned', 'Card assigned to me'],
];

const STATUS_MESSAGES = {
    loading: 'Checking this device...',
    unsupported: 'This browser does not support push notifications. On iPhone and iPad, add the app to the Home Screen first.',
    unavailable: 'Push notifications are not available right now.',
    failed: 'Failed to load push notification settings. Please refresh the page.',
    blocked: 'Notifications are blocked. Allow them in your browser settings and refresh the page.',
    disabled: 'Get notified about changes on your boards, even when the app is closed.',
    enabled: 'This device receives notifications about changes made by other board members.',
};

export default function PushSettings() {
    const { status, preferences, busy, error, enable, disable, updatePreference } = usePushNotifications();

    return (
        <section className="push-settings" aria-labelledby="push-settings-title">
            <h2 id="push-settings-title">Push Notifications</h2>
            <p className="push-settings-status" role="status">{STATUS_MESSAGES[status]}</p>
            {error && <p className="error-msg" role="alert">{error}</p>}

            {status === 'disabled' && (
                <button type="button" className="btn-primary" onClick={enable} disabled={busy}>
                    {busy ? 'Enabling...' : 'Enable on this device'}
                </button>
            )}

            {status === 'enabled' && (
                <>
                    <fieldset disabled={busy}>
                        <legend>Notify me about</legend>
                        {EVENTS.map(([name, label]) => (
                            <label key={name}>
                                <input
                                    type="checkbox"
                                    checked={preferences[name]}
                                    onChange={e => updatePreference(name, e.target.checked)}
                                />
                                {label}
                            </label>
                        ))}
                    </fieldset>
                    <button type="button" className="btn-secondary" onClick={disable} disabled={busy}>
                        Disable on this device
                    </button>
                </>
            )}
        </section>
    );
}
