import { HttpTestingController } from '@angular/common/http/testing';
import { environment } from 'src/environments/environment';
import { PUBLIC_AUTH } from 'src/app/types/auth/email-auth';
import { TestBed } from '@angular/core/testing';
import { HttpClientTestingModule } from '@angular/common/http/testing';

import { AuthService } from './auth.service';
import { AppStorage, LOCAL_STORAGE } from 'src/app/core/storage/app-storage';

describe('AuthService session', () => {
    let service: AuthService;
    let http: HttpTestingController;
    let values: Map<string, string>;
    const base = environment.api + '/api/user/auth';
    const claims = btoa(JSON.stringify({ exp: 4102444800, sub: 'player', role: 'CommonUser' }));
    const accessToken = `eyJhbGciOiJub25lIn0.${claims}.signature`;

    beforeEach(() => {
        spyOnProperty(navigator, 'locks').and.returnValue(undefined as unknown as LockManager);
        values = new Map([['tokenInfo', JSON.stringify({ accessToken, refreshToken: 'legacy-refresh' })]]);
        const storage: AppStorage = {
            getItem: key => values.get(key) ?? null,
            setItem: (key, value) => values.set(key, value),
            removeItem: key => values.delete(key),
        };
        TestBed.configureTestingModule({
            imports: [HttpClientTestingModule],
            providers: [{ provide: LOCAL_STORAGE, useValue: storage }],
        });
        service = TestBed.inject(AuthService);
        http = TestBed.inject(HttpTestingController);
    });

    afterEach(() => http.verify());

    it('removes legacy credentials without restoring them', () => {
        expect(service.getAuthToken()).toBe('');
        expect(values.has('tokenInfo')).toBeFalse();
    });

    it('sends the preference and keeps the returned access token only in memory', async () => {
        const credentials = { email: 'p@example.com', password: 'password', rememberMe: true };
        const login = service.login(credentials);
        const request = http.expectOne(base + '/signin');
        expect(request.request.withCredentials).toBeTrue();
        expect(request.request.context.get(PUBLIC_AUTH)).toBeTrue();
        expect(request.request.body).toEqual(credentials);
        request.flush({ accessToken });
        await login;

        expect(service.getAuthToken()).toBe(accessToken);
        expect(service.getRole()).toBe('CommonUser');
        expect(values.size).toBe(0);
    });

    it('restores from the cookie in a single request and reuses the valid JWT', async () => {
        const callbacks = [service.restoreSession(), service.restoreSession()];
        const refresh = http.expectOne(base + '/refresh');
        expect(refresh.request.body).toBeNull();
        expect(refresh.request.withCredentials).toBeTrue();
        expect(refresh.request.context.get(PUBLIC_AUTH)).toBeTrue();
        refresh.flush({ accessToken });
        expect(await Promise.all(callbacks)).toEqual([true, true]);
        expect(await service.restoreSession()).toBeTrue();
        http.expectNone(base + '/refresh');
    });

    it('can retry after a transient renewal failure', async () => {
        const first = service.restoreSession();
        http.expectOne(base + '/refresh').flush(null, { status: 503, statusText: 'Service unavailable' });
        expect(await first).toBeFalse();

        const retry = service.restoreSession();
        http.expectOne(base + '/refresh').flush({ accessToken });
        expect(await retry).toBeTrue();
    });

    it('retries a rotation conflict with the same browser credentials', async () => {
        const restoration = service.restoreSession();
        http.expectOne(base + '/refresh').flush(null, { status: 409, statusText: 'Conflict' });
        await new Promise(resolve => setTimeout(resolve, 110));
        const retry = http.expectOne(base + '/refresh');
        expect(retry.request.withCredentials).toBeTrue();
        retry.flush({ accessToken });
        expect(await restoration).toBeTrue();
    });

    it('serializes logout after pending renewal and stops automatic restoration', async () => {
        const restoration = service.restoreSession();
        const refresh = http.expectOne(base + '/refresh');
        const logout = service.serverLogout();
        http.expectNone(base + '/logout');

        refresh.flush({ accessToken });
        await restoration;
        await Promise.resolve();
        const request = http.expectOne(base + '/logout');
        expect(request.request.body).toBeNull();
        expect(request.request.withCredentials).toBeTrue();
        request.flush(null, { status: 204, statusText: 'No Content' });
        await logout;

        expect(service.getAuthToken()).toBe('');
        expect(await service.restoreSession()).toBeFalse();
        http.expectNone(base + '/refresh');
    });

    it('does not claim a logout succeeded if the request failed', async () => {
        const restoration = service.restoreSession();
        http.expectOne(base + '/refresh').flush({ accessToken });
        expect(await restoration).toBeTrue();

        const logout = expectAsync(service.serverLogout()).toBeRejected();
        http.expectOne(base + '/logout').flush(null, { status: 503, statusText: 'Service unavailable' });
        await logout;
        expect(service.getAuthToken()).toBe(accessToken);
    });
});

// HTTP contract tests use empty success responses, just like the backend.
describe('AuthService email endpoints', () => {
    let service: AuthService;
    let http: import('@angular/common/http/testing').HttpTestingController;
    beforeEach(() => {
        TestBed.configureTestingModule({ imports: [HttpClientTestingModule] });
        service = TestBed.inject(AuthService);
        http = TestBed.inject(HttpTestingController);
    });
    afterEach(() => http.verify());
    for (const [method, suffix, status, body] of [
        ['requestEmailVerification', 'email-verification', 202, { email: 'p@example.com' }],
        ['confirmEmailVerification', 'email-verification/confirm', 204, { email: 'p@example.com', code: '000123' }],
        ['requestPasswordRecovery', 'password-recovery', 202, { email: 'p@example.com' }],
        ['confirmPasswordRecovery', 'password-recovery/confirm', 204, { email: 'p@example.com', code: '000123', newPassword: 'abcd' }],
    ] as const) {
        it('posts exact public payload for ' + suffix, async () => {
            const result = (service[method] as (value: unknown) => Promise<void>)(body);
            const req = http.expectOne(environment.api + '/api/user/auth/' + suffix);
            expect(req.request.method).toBe('POST');
            expect(req.request.body).toEqual(body);
            expect(req.request.context.get(PUBLIC_AUTH)).toBeTrue();
            expect(req.request.headers.get('Accept')).toBe('application/json');
            req.flush(null, { status, statusText: 'Success' });
            await result;
        });
    }

    it('retrieves authoritative account capabilities through an authenticated request', async () => {
        const pending = service.getAccount();
        const request = http.expectOne(environment.api + '/api/user/auth/account');
        expect(request.request.method).toBe('GET');
        expect(request.request.context.get(PUBLIC_AUTH)).toBeFalse();
        const account = { id: 'id', email: 'player@example.com', role: 'CommonUser', hasPassword: false, googleLinked: true };
        request.flush(account);
        expect(await pending).toEqual(account);
    });
    it('propagates current-account lookup failures without inventing capabilities', async () => {
        const pending = service.getAccount();
        const result = expectAsync(pending).toBeRejected();
        http.expectOne(environment.api + '/api/user/auth/account').flush(null, { status: 401, statusText: 'Unauthorized' });
        await result;
    });

});
