import { AuthService } from 'src/app/service/auth/auth.service';
import { EmailAuthFlowService } from 'src/app/service/auth/email-auth-flow.service';
import { SESSION_STORAGE } from 'src/app/core/storage/app-storage';
import { RegistrationTermsFlowService } from 'src/app/service/auth/registration-terms-flow.service';
import { TERMS_VERSION } from 'src/app/types/auth/user-signup';
import { HttpErrorResponse } from '@angular/common/http';
import { ActivatedRoute, Router, convertToParamMap } from '@angular/router';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { RouterTestingModule } from '@angular/router/testing';
import { HttpClientTestingModule } from '@angular/common/http/testing';
import { NoopAnimationsModule } from '@angular/platform-browser/animations';
import { provideZonelessChangeDetection } from '@angular/core';

import { AuthComponent } from './auth.component';

describe('AuthComponent', () => {
    let component: AuthComponent;
    let fixture: ComponentFixture<AuthComponent>;

    beforeEach(() => {
        TestBed.configureTestingModule({
            providers: [provideZonelessChangeDetection(), { provide: SESSION_STORAGE, useValue: { getItem: () => null, setItem: () => undefined } }],
            imports: [
                AuthComponent,
                RouterTestingModule,
                HttpClientTestingModule,
                NoopAnimationsModule,
            ],
        });
        fixture = TestBed.createComponent(AuthComponent);
        component = fixture.componentInstance;
        fixture.detectChanges();
    });

    it('resumes Premium after signing in with an existing account', async () => {
        spyOnProperty(TestBed.inject(ActivatedRoute).snapshot, 'queryParamMap')
            .and.returnValue(convertToParamMap({ premium: '1' }));
        spyOn(TestBed.inject(SESSION_STORAGE), 'getItem').and.callFake(key => key === 'premium-intent' ? JSON.stringify({ token: 'original', currency: 'USD', amount: 799, expiresAt: '2099-01-01T00:00:00Z' }) : null);
        const navigate = spyOn(TestBed.inject(Router), 'navigate').and.resolveTo(true);
        spyOn(TestBed.inject(AuthService), 'login').and.resolveTo({
            authenticated: true, created: '', expiration: '', accessToken: 'access',
        });
        component.userLogin.email = 'existing-player@example.test';
        component.userLogin.password = 'example-password';
        await component.onSubmit();
        expect(navigate).toHaveBeenCalledOnceWith(['/premium'], { queryParams: { resume: 1 } });
        expect(component.premiumPrice?.token).toBe('original');
    });

    it('should create', () => {
        expect(component).toBeTruthy();
    });

    it('uses the same unchecked-by-default setting for email and Google', async () => {
        const login = spyOn(TestBed.inject(AuthService), 'login').and.resolveTo({
            authenticated: true, created: '', expiration: '', accessToken: 'access',
        });
        const google = spyOn(component.google, 'signin').and.resolveTo();
        spyOn(TestBed.inject(Router), 'navigate').and.resolveTo(true);
        const checkbox: HTMLInputElement = fixture.nativeElement.querySelector('input[type="checkbox"]');
        const proof = { challengeId: 'challenge', credential: 'credential' };
        expect(checkbox.checked).toBeFalse();
        component.userLogin.email = 'player@example.com';
        component.userLogin.password = 'password';

        for (const rememberMe of [false, true]) {
            component.userLogin.rememberMe = rememberMe;
            await component.onSubmit();
            expect(login).toHaveBeenCalledWith(jasmine.objectContaining({ rememberMe }));
            await component.onGoogle(proof);
            expect(google).toHaveBeenCalledWith(proof, rememberMe);
        }
    });

    it('reveals and masks the password without submitting or changing its value', async () => {
        const submit = spyOn(component, 'onSubmit');
        await fixture.whenStable();

        const field = fixture.nativeElement.querySelector('input[name="password"]').closest('mat-form-field');
        const password: HTMLInputElement = field.querySelector('input');
        const toggle: HTMLButtonElement = field.querySelector('button');
        password.value = 'example-password';
        password.dispatchEvent(new Event('input', { bubbles: true }));
        fixture.detectChanges();

        expect(field.querySelectorAll('button').length).toBe(1);
        expect(password.type).toBe('password');
        expect(toggle.getAttribute('aria-pressed')).toBe('false');

        toggle.click();
        fixture.detectChanges();
        expect(password.type).toBe('text');
        expect(toggle.getAttribute('aria-pressed')).toBe('true');

        toggle.click();
        fixture.detectChanges();
        expect(password.type).toBe('password');
        expect(password.value).toBe('example-password');
        expect(submit).not.toHaveBeenCalled();
    });

    it('preserves the Sparks panel intent through email and Google sign-in', async () => {
        const route = TestBed.inject(ActivatedRoute);
        spyOnProperty(route.snapshot, 'queryParamMap').and.returnValue(convertToParamMap({ sparks: '1' }));
        const navigate = spyOn(TestBed.inject(Router), 'navigate').and.resolveTo(true);
        spyOn(TestBed.inject(AuthService), 'login').and.resolveTo({
            authenticated: true, created: '', expiration: '', accessToken: 'access',
        });
        spyOn(component.google, 'signin').and.resolveTo();
        component.userLogin = { email: 'player@example.com', password: 'password' };
        await component.onSubmit();
        await component.onGoogle({ challengeId: 'challenge', credential: 'credential' });
        expect(navigate.calls.allArgs()).toEqual([
            [['/home'], { queryParams: { sparks: '1' } }],
            [['/home'], { queryParams: { sparks: '1' } }],
        ]);
    });

    it('confirms the Terms for a new Google identity and retries the same proof', async () => {
        const route = TestBed.inject(ActivatedRoute);
        spyOnProperty(route.snapshot, 'queryParamMap').and.returnValue(convertToParamMap({ sparks: '1' }));
        const navigate = spyOn(TestBed.inject(Router), 'navigate').and.resolveTo(true);
        const confirm = spyOn(TestBed.inject(RegistrationTermsFlowService), 'confirm').and.resolveTo(true);
        const signin = spyOn(component.google, 'signin').and.returnValues(
            Promise.reject(new HttpErrorResponse({ status: 400, error: { code: 'terms_acceptance_required' } })),
            Promise.resolve(),
        );
        const credential = { challengeId: 'challenge', credential: 'signed-credential' };

        await component.onGoogle(credential);

        expect(signin).toHaveBeenCalledWith(credential, false);
        expect(confirm).toHaveBeenCalledTimes(1);
        expect(signin).toHaveBeenCalledWith(credential, false, TERMS_VERSION);
        expect(navigate).toHaveBeenCalledOnceWith(['/home'], { queryParams: { sparks: '1' } });
    });

    it('stops a new Google signup when the terms dialog is dismissed', async () => {
        const navigate = spyOn(TestBed.inject(Router), 'navigate').and.resolveTo(true);
        spyOn(TestBed.inject(RegistrationTermsFlowService), 'confirm').and.resolveTo(false);
        const signin = spyOn(component.google, 'signin').and.rejectWith(
            new HttpErrorResponse({ status: 400, error: { code: 'terms_acceptance_required' } }),
        );

        await component.onGoogle({ challengeId: 'challenge', credential: 'signed-credential' });

        expect(signin).toHaveBeenCalledTimes(1);
        expect(navigate).not.toHaveBeenCalled();
        expect(component.loading()).toBeFalse();
    });

    it('restores a Guild Mail link after email or Google sign-in', async () => {
        const ticket = '3617ec15-fae5-4cfc-a613-ddc845970b80';
        const route = TestBed.inject(ActivatedRoute);
        spyOnProperty(route.snapshot, 'queryParamMap').and.returnValue(convertToParamMap({ ticket }));
        const navigate = spyOn(TestBed.inject(Router), 'navigate').and.resolveTo(true);
        spyOn(TestBed.inject(AuthService), 'login').and.resolveTo({
            authenticated: true, created: '', expiration: '', accessToken: 'access',
        });
        spyOn(component.google, 'signin').and.resolveTo();
        component.userLogin = { email: 'player@example.com', password: 'password' };

        await component.onSubmit();
        await component.onGoogle({ challengeId: 'challenge', credential: 'credential' });

        expect(navigate.calls.allArgs()).toEqual([
            [['/support-tickets'], { queryParams: { ticket } }],
            [['/support-tickets'], { queryParams: { ticket } }],
        ]);
    });

    it('routes only the specific unverified response to verification without inferring email', async () => {
        const auth = TestBed.inject(AuthService);
        spyOn(auth, 'login').and.rejectWith(new HttpErrorResponse({ status: 403, error: { code: 'email_verification_required' } }));
        const router = TestBed.inject(Router);
        spyOn(router, 'navigate').and.resolveTo(true);
        component.userLogin = { email: 'player@example.com', password: 'password' };
        await component.onSubmit();
        expect(router.navigate).toHaveBeenCalledWith(['/email-verification']);
        expect(TestBed.inject(EmailAuthFlowService).context('verification').email).toBe('player@example.com');
        expect(component.userLogin.password).toBe('');
    });
    it('keeps incorrect credentials on login with localized error', async () => {
        spyOn(TestBed.inject(AuthService), 'login').and.rejectWith(new HttpErrorResponse({ status: 401 }));
        const router = TestBed.inject(Router);
        spyOn(router, 'navigate').and.resolveTo(true);
        component.userLogin = { email: 'player@example.com', password: 'wrong' };
        await component.onSubmit();
        expect(router.navigate).not.toHaveBeenCalled();
        expect(component.error()).toContain('Invalid email or password');
    });

    it('hides the spinner and renders the error after an asynchronous 401, allowing another attempt', async () => {
        let rejectLogin!: (error: HttpErrorResponse) => void;
        const login = spyOn(TestBed.inject(AuthService), 'login').and.returnValue(
            new Promise((_, reject) => { rejectLogin = reject; }),
        );
        spyOn(TestBed.inject(Router), 'navigate').and.resolveTo(true);
        const onSubmit = spyOn(component, 'onSubmit').and.callThrough();
        fixture.autoDetectChanges();
        component.userLogin = { email: 'player@example.com', password: 'wrong' };
        await fixture.whenStable();

        const submit = () => fixture.nativeElement.querySelector('form')
            .dispatchEvent(new Event('submit', { bubbles: true, cancelable: true }));
        submit();
        await fixture.whenStable();
        expect(fixture.nativeElement.querySelector('mat-spinner')).not.toBeNull();
        expect(fixture.nativeElement.querySelector('form button[type="submit"]').disabled).toBeTrue();

        rejectLogin(new HttpErrorResponse({ status: 401 }));
        await onSubmit.calls.mostRecent().returnValue;
        await fixture.whenStable();

        expect(fixture.nativeElement.querySelector('mat-spinner')).toBeNull();
        expect(fixture.nativeElement.querySelector('[role="alert"]')?.textContent)
            .toContain('Invalid email or password');
        expect(fixture.nativeElement.querySelector('form')).not.toBeNull();

        login.and.rejectWith(new HttpErrorResponse({ status: 401 }));
        submit();
        await onSubmit.calls.mostRecent().returnValue;
        await fixture.whenStable();
        expect(login).toHaveBeenCalledTimes(2);
    });
});
