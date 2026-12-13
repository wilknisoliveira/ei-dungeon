import { DOCUMENT, isPlatformBrowser } from '@angular/common';
import { CurrentAccount, GoogleCredential } from 'src/app/types/auth/google-auth';
import { HttpClient, HttpContext, HttpErrorResponse } from '@angular/common/http';
import { DestroyRef, Injectable, Injector, PLATFORM_ID, inject } from '@angular/core';
import { UserLogin } from 'src/app/types/auth/user-login';
import { Observable, lastValueFrom } from 'rxjs';
import { TokenObject } from 'src/app/types/auth/token-object';
import { environment } from 'src/environments/environment';
import { jwtDecode } from 'jwt-decode';
import { UserSignUp } from 'src/app/types/auth/user-signup';
import { PUBLIC_AUTH, EmailRequest, EmailConfirmation, RecoveryConfirmation, RegistrationResponse } from 'src/app/types/auth/email-auth';
import { LOCAL_STORAGE } from 'src/app/core/storage/app-storage';
import { Router } from '@angular/router';
import { SnackbarService } from 'src/app/service/snackbar/snackbar.service';

@Injectable({
    providedIn: 'root',
})
export class AuthService {
    private readonly http = inject(HttpClient);
    private readonly browser = isPlatformBrowser(inject(PLATFORM_ID));
    private readonly window = this.browser ? inject(DOCUMENT).defaultView : null;
    private readonly injector = inject(Injector);
    private readonly baseUrl = environment.api;
    private readonly sessionUpdates = typeof BroadcastChannel === 'function' && this.window
        ? new BroadcastChannel('ei-dungeon-auth') : null;

    private accessToken = '';
    private canRestore = true;
    private expirationReported = false;
    private sessionRevision = 0;
    private pendingRefresh?: Promise<string | null>;
    private authWrite?: Promise<unknown>;

    constructor() {
        inject(LOCAL_STORAGE).removeItem('tokenInfo');
        if (this.sessionUpdates) {
            this.sessionUpdates.onmessage = ({ data }) => {
                if (data === 'signed-out') this.logout();
                if (data === 'signed-in') {
                    this.clearSession();
                    this.canRestore = true;
                    this.expirationReported = false;
                }
            };
            inject(DestroyRef).onDestroy(() => this.sessionUpdates?.close());
        }
    }

    login(userLogin: UserLogin): Promise<TokenObject> {
        return this.signIn('signin', userLogin);
    }

    loginWithGoogle(credential: GoogleCredential & { acceptedTermsVersion?: string }, rememberMe: boolean): Promise<TokenObject> {
        return this.signIn('google', { ...credential, rememberMe });
    }

    private signIn(path: string, body: UserLogin | (GoogleCredential & { rememberMe: boolean })): Promise<TokenObject> {
        return this.withAuthWrite(async () => {
            const tokens = await lastValueFrom(this.http.post<TokenObject>(
                `${this.baseUrl}/api/user/auth/${path}`, body, this.sessionOptions(),
            ));
            this.sessionRevision++;
            this.canRestore = true;
            this.expirationReported = false;
            this.accessToken = tokens.accessToken;
            this.sessionUpdates?.postMessage('signed-in');
            return tokens;
        });
    }

    logout(): void {
        this.clearSession();
        this.canRestore = false;
    }

    private clearSession(): void {
        this.sessionRevision++;
        this.accessToken = '';
        this.pendingRefresh = undefined;
    }

    get sessionVersion(): number {
        return this.sessionRevision;
    }

    getAuthToken(): string {
        return this.accessToken;
    }

    isUserLoggedIn(): boolean {
        return !this.isTokenExpired(this.accessToken);
    }

    async restoreSession(): Promise<boolean> {
        try {
            return !!await this.refreshSession();
        } catch {
            return false;
        }
    }

    reportSessionExpired(): void {
        if (this.expirationReported) return;
        this.expirationReported = true;
        this.injector.get(SnackbarService).addError($localize`:@@sessionExpired:Session expired. Please log in again.`);
        void this.injector.get(Router).navigate(['/login']);
    }

    isTokenExpired(token?: string): boolean {
        if (!token) {
            return true;
        }

        const expirationDate = this.getTokenExpirationDate(token);
        return !expirationDate || expirationDate.valueOf() <= Date.now();
    }

    getTokenExpirationDate(token: string) {
        try {
            const { exp } = jwtDecode(token);
            return typeof exp === 'number' && Number.isFinite(exp) ? new Date(exp * 1000) : null;
        } catch {
            return null;
        }
    }

    getRole(): string {
        const token = this.getAuthToken();

        if (token) {
            const decoded: any = jwtDecode(token);
            return decoded.role || '';
        }
        return '';
    }

    async signup(userSignUp: UserSignUp): Promise<RegistrationResponse> {
        const result$ = this.http.post<RegistrationResponse>(
            `${this.baseUrl}/api/user`,
            userSignUp,
            this.publicOptions()
        );

        return lastValueFrom(result$);
    }

    private publicOptions() {
        return {
            context: new HttpContext().set(PUBLIC_AUTH, true),
            headers: { 'Content-Type': 'application/json', Accept: 'application/json' },
        };
    }

    async requestEmailVerification(body: EmailRequest): Promise<void> {
        await lastValueFrom(this.http.post<void>(`${this.baseUrl}/api/user/auth/email-verification`, body, this.publicOptions()));
    }

    async confirmEmailVerification(body: EmailConfirmation): Promise<void> {
        await lastValueFrom(this.http.post<void>(`${this.baseUrl}/api/user/auth/email-verification/confirm`, body, this.publicOptions()));
    }

    async requestPasswordRecovery(body: EmailRequest): Promise<void> {
        await lastValueFrom(this.http.post<void>(`${this.baseUrl}/api/user/auth/password-recovery`, body, this.publicOptions()));
    }

    async confirmPasswordRecovery(body: RecoveryConfirmation): Promise<void> {
        await lastValueFrom(this.http.post<void>(`${this.baseUrl}/api/user/auth/password-recovery/confirm`, body, this.publicOptions()));
    }

    refreshSession(rejectedToken?: string): Promise<string | null> {
        if (!this.browser || !this.canRestore) return Promise.resolve(null);
        if (this.isUserLoggedIn() && this.accessToken !== rejectedToken) return Promise.resolve(this.accessToken);
        if (this.pendingRefresh) return this.pendingRefresh;

        const revision = this.sessionRevision;
        const pending = this.withAuthWrite(async () => {
            if (revision !== this.sessionRevision) return null;
            try {
                const tokens = await this.requestRefresh();
                if (revision !== this.sessionRevision) return null;
                this.accessToken = tokens.accessToken;
                this.expirationReported = false;
                return this.accessToken;
            } catch (failure) {
                if (revision !== this.sessionRevision) return null;
                if (failure instanceof HttpErrorResponse && failure.status === 401) {
                    this.logout();
                    return null;
                }
                throw failure;
            }
        }).finally(() => {
            if (this.pendingRefresh === pending) this.pendingRefresh = undefined;
        });
        this.pendingRefresh = pending;
        return pending;
    }

    private async requestRefresh(): Promise<TokenObject> {
        const request = () => lastValueFrom(this.http.post<TokenObject>(
            `${this.baseUrl}/api/user/auth/refresh`, null, this.sessionOptions(),
        ));
        try {
            return await request();
        } catch (failure) {
            // A concurrent tab may have rotated the browser cookie just before this request.
            if (!(failure instanceof HttpErrorResponse) || failure.status !== 409) throw failure;
            await new Promise(resolve => setTimeout(resolve, 100));
            return request();
        }
    }

    private sessionOptions() {
        return { ...this.publicOptions(), withCredentials: true };
    }

    private withAuthWrite<T>(action: () => Promise<T>): Promise<T> {
        const run = () => {
            const locks = this.window?.navigator.locks;
            return locks ? locks.request('ei-dungeon-auth', action) : action();
        };
        const operation = this.authWrite ? this.authWrite.then(run, run) : run();
        this.authWrite = operation;
        const clear = () => {
            if (this.authWrite === operation) this.authWrite = undefined;
        };
        void operation.then(clear, clear);
        return operation;
    }

    getUserInfo(): { id: string; role: string; email: string } | null {
        const token = this.getAuthToken();
        if (!token) return null;
        const decoded: any = jwtDecode(token);
        return {
            id: decoded.sub || '',
            role: this.getRole(),
            email: decoded.email || '',
        };
    }

    async getAccount(): Promise<CurrentAccount> {
        return lastValueFrom(this.http.get<CurrentAccount>(
            `${this.baseUrl}/api/user/auth/account`
        ));
    }

    async changePassword(currentPassword: string, newPassword: string): Promise<any> {
        const result$ = this.http.patch<any>(
            `${this.baseUrl}/api/user/auth/change-password`,
            { currentPassword, newPassword },
        );
        return lastValueFrom(result$);
    }

    deleteUser(id: string): Observable<Object> {
        return this.http.delete(`${this.baseUrl}/api/user/${id}`);
    }

    serverLogout(): Promise<void> {
        return this.withAuthWrite(async () => {
            await lastValueFrom(this.http.post<void>(
                `${this.baseUrl}/api/user/auth/logout`, null, this.sessionOptions(),
            ));
            this.logout();
            this.sessionUpdates?.postMessage('signed-out');
        });
    }
}
