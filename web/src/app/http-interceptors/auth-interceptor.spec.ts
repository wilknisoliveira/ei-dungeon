import { TestBed } from '@angular/core/testing';
import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter, Router } from '@angular/router';
import { AuthService } from 'src/app/service/auth/auth.service';
import { SnackbarService } from 'src/app/service/snackbar/snackbar.service';
import { environment } from 'src/environments/environment';
import { authInterceptor } from './auth-interceptor';

describe('authInterceptor', () => {
    let auth: AuthService;
    let http: HttpClient;
    let controller: HttpTestingController;
    let router: Router;
    beforeEach(() => {
        spyOnProperty(navigator, 'locks').and.returnValue(undefined as unknown as LockManager);
        TestBed.configureTestingModule({ providers: [
            provideRouter([]), provideHttpClient(withInterceptors([authInterceptor])), provideHttpClientTesting(),
            { provide: SnackbarService, useValue: { addError: jasmine.createSpy('addError') } },
        ] });
        auth = TestBed.inject(AuthService);
        http = TestBed.inject(HttpClient);
        controller = TestBed.inject(HttpTestingController);
        router = TestBed.inject(Router);
        spyOn(router, 'navigate').and.resolveTo(true);
    });
    afterEach(() => controller.verify());

    async function signIn(): Promise<void> {
        const login = auth.login({ email: 'player@example.com', password: 'password' });
        controller.expectOne(environment.api + '/api/user/auth/signin').flush({ accessToken: 'old-token-string' });
        await login;
    }

    it('preserves public login failures without Authorization or refresh', async () => {
        const result = auth.login({ email: 'player@example.com', password: 'password' }).catch(e => e);
        const req = controller.expectOne(environment.api + '/api/user/auth/signin');
        expect(req.request.headers.has('Authorization')).toBeFalse();
        req.flush({ code: 'email_verification_required' }, { status: 403, statusText: 'Forbidden' });
        expect((await result).error.code).toBe('email_verification_required');
        expect(router.navigate).not.toHaveBeenCalled();
        const second = auth.login({ email: 'player@example.com', password: 'wrong' }).catch(e => e);
        controller.expectOne(environment.api + '/api/user/auth/signin').flush(null, { status: 401, statusText: 'Unauthorized' });
        expect((await second).status).toBe(401);
        expect(auth.getAuthToken()).toBe('');
    });
    it('shares failed refresh and terminates both concurrent requests', async () => {
        await signIn();
        const first = new Promise(resolve => http.get('/private/one').subscribe({ error: resolve }));
        const second = new Promise(resolve => http.get('/private/two').subscribe({ error: resolve }));
        const one = controller.expectOne('/private/one');
        expect(one.request.headers.get('Authorization')).toBe('Bearer old-token-string');
        one.flush(null, { status: 401, statusText: 'Unauthorized' });
        controller.expectOne('/private/two').flush(null, { status: 401, statusText: 'Unauthorized' });
        const refresh = controller.expectOne(environment.api + '/api/user/auth/refresh');
        expect(refresh.request.headers.has('Authorization')).toBeFalse();
        refresh.flush(null, { status: 401, statusText: 'Unauthorized' });
        await Promise.all([first, second]);
        expect(auth.getAuthToken()).toBe('');
        expect(router.navigate).toHaveBeenCalledTimes(1);
    });
    it('retries a protected request once with the refreshed token', async () => {
        const result = new Promise(resolve => http.get('/private').subscribe(resolve));
        controller.expectOne('/private').flush(null, { status: 401, statusText: 'Unauthorized' });
        controller.expectOne(environment.api + '/api/user/auth/refresh').flush({ accessToken: 'new-token' });
        await new Promise(resolve => setTimeout(resolve, 0));
        const retry = controller.expectOne('/private');
        expect(retry.request.headers.get('Authorization')).toBe('Bearer new-token');
        retry.flush({ ok: true });
        expect(await result).toEqual({ ok: true });
    });

    it('does not replay a rejected request after a new sign-in', async () => {
        await signIn();
        const result = new Promise(resolve => http.post('/private', {}).subscribe({ error: resolve }));
        const request = controller.expectOne('/private');
        const login = auth.login({ email: 'other@example.com', password: 'password' });
        controller.expectOne(environment.api + '/api/user/auth/signin').flush({ accessToken: 'another-user-token' });
        await login;
        request.flush(null, { status: 401, statusText: 'Unauthorized' });

        expect(await result).toEqual(jasmine.objectContaining({ status: 401 }));
        controller.expectNone('/private');
        controller.expectNone(environment.api + '/api/user/auth/refresh');
    });

    it('does not refresh or replay a rejected Google proof operation', async () => {
        await signIn();
        const refresh = spyOn(auth, 'refreshSession');
        let failed = false;
        http.post(environment.api + '/api/user/auth/google/link', { credential: 'proof' }).subscribe({ error: () => failed = true });
        const request = controller.expectOne(environment.api + '/api/user/auth/google/link');
        expect(request.request.headers.get('Authorization')).toBe('Bearer old-token-string');
        request.flush({ code: 'google_invalid_credential' }, { status: 401, statusText: 'Unauthorized' });
        expect(failed).toBeTrue();
        expect(refresh).not.toHaveBeenCalled();
    });

});
