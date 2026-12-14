import SYSTEM from '@/app/consts/system';

export function markSessionExpiryNotice(): void {
    try {
        sessionStorage.setItem(SYSTEM.SESSION_AUTH_NOTICE, 'true');
    } catch (error: unknown) {
        console.warn('Could not store the session-expiry notice marker.', error);
    }
}

export function consumeSessionExpiryNotice(): boolean {
    try {
        const hadSession = sessionStorage.getItem(SYSTEM.SESSION_AUTH_NOTICE) === 'true';
        sessionStorage.removeItem(SYSTEM.SESSION_AUTH_NOTICE);

        return hadSession;
    } catch (error: unknown) {
        console.warn('Could not read the session-expiry notice marker.', error);
        return false;
    }
}

export function clearSessionExpiryNotice(): void {
    try {
        sessionStorage.removeItem(SYSTEM.SESSION_AUTH_NOTICE);
    } catch (error: unknown) {
        console.warn('Could not clear the session-expiry notice marker.', error);
    }
}