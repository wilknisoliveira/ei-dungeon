import { RegistrationTermsFlowService } from 'src/app/service/auth/registration-terms-flow.service';
import { TERMS_VERSION } from 'src/app/types/auth/user-signup';
import { AuthService } from 'src/app/service/auth/auth.service';
import { EmailAuthFlowService } from 'src/app/service/auth/email-auth-flow.service';
import { SESSION_STORAGE } from 'src/app/core/storage/app-storage';
import { HttpErrorResponse } from '@angular/common/http';
import { OverlayContainer } from '@angular/cdk/overlay';
import { ActivatedRoute, Router, convertToParamMap } from '@angular/router';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { RouterTestingModule } from '@angular/router/testing';
import { HttpClientTestingModule } from '@angular/common/http/testing';
import { FormsModule, ReactiveFormsModule } from '@angular/forms';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { NoopAnimationsModule } from '@angular/platform-browser/animations';

import { SignupComponent } from './signup.component';

describe('SignupComponent', () => {
    let component: SignupComponent;
    let fixture: ComponentFixture<SignupComponent>;

    beforeEach(() => {
        TestBed.configureTestingModule({
            providers: [{ provide: SESSION_STORAGE, useValue: { getItem: () => null, setItem: () => undefined } }],
            imports: [
                SignupComponent,
                RouterTestingModule,
                HttpClientTestingModule,
                FormsModule,
                ReactiveFormsModule,
                MatFormFieldModule,
                MatInputModule,
                NoopAnimationsModule,
            ],
        });
        spyOn(TestBed.inject(RegistrationTermsFlowService), 'confirm').and.resolveTo(true);
        fixture = TestBed.createComponent(SignupComponent);
        component = fixture.componentInstance;
        fixture.detectChanges();
    });

    it('keeps the Premium offer for both the login link and email verification', async () => {
        const route = TestBed.inject(ActivatedRoute);
        spyOnProperty(route.snapshot, 'queryParamMap').and.returnValue(convertToParamMap({ premium: '1' }));
        spyOn(TestBed.inject(SESSION_STORAGE), 'getItem').and.returnValue(JSON.stringify({ token: 'original', currency: 'USD', amount: 799, expiresAt: '2099-01-01T00:00:00Z' }));
        const navigate = spyOn(TestBed.inject(Router), 'navigate').and.resolveTo(true);
        spyOn(TestBed.inject(AuthService), 'signup').and.resolveTo({ email: 'new-player@example.test' });
        component.formGroup.setValue({ email: 'new-player@example.test', password: 'example-password', confirmPassword: 'example-password' });
        fixture.detectChanges();
        const link = fixture.nativeElement.querySelector('.sign-up a') as HTMLAnchorElement;
        expect(link.textContent?.trim()).toBe('I already have an account');
        expect(link.getAttribute('href')).toBe('/login?premium=1');
        await component.onSubmit();
        expect(navigate).toHaveBeenCalledOnceWith(['/email-verification'], { queryParams: { premium: '1' } });
        expect(component.premiumPrice?.token).toBe('original');
    });

    it('should create', () => {
        expect(component).toBeTruthy();
    });

    it('toggles the password and confirmation independently without changing form values', () => {
        const submit = spyOn(component, 'onSubmit');
        component.formGroup.patchValue({ password: 'example-password', confirmPassword: 'example-password' });
        fixture.detectChanges();

        const password: HTMLInputElement = fixture.nativeElement.querySelector('[formControlName="password"]');
        const confirmation: HTMLInputElement = fixture.nativeElement.querySelector('[formControlName="confirmPassword"]');
        const toggle = password.closest('mat-form-field')!.querySelector('button')!;
        const toggleConfirmation = confirmation.closest('mat-form-field')!.querySelector('button')!;
        expect(password.type).toBe('password');
        expect(confirmation.type).toBe('password');

        toggle.click();
        fixture.detectChanges();
        expect(password.type).toBe('text');
        expect(confirmation.type).toBe('password');

        toggleConfirmation.click();
        toggle.click();
        fixture.detectChanges();
        expect(password.type).toBe('password');
        expect(confirmation.type).toBe('text');
        expect(component.formGroup.value.password).toBe('example-password');
        expect(component.formGroup.value.confirmPassword).toBe('example-password');
        expect(submit).not.toHaveBeenCalled();
    });

    it('routes to verification with returned context and no immediate duplicate request', async () => {
        const auth = TestBed.inject(AuthService);
        spyOn(auth, 'signup').and.resolveTo({ email: 'p@example.com' });
        spyOn(auth, 'requestEmailVerification');
        const router = TestBed.inject(Router);
        spyOn(router, 'navigate').and.resolveTo(true);
        component.formGroup.setValue({ email: 'p@example.com', password: 'password123', confirmPassword: 'password123' });
        await component.onSubmit();
        expect(router.navigate).toHaveBeenCalledWith(['/email-verification']);
        expect(TestBed.inject(EmailAuthFlowService).context('verification').email).toBe('p@example.com');
        expect(TestBed.inject(EmailAuthFlowService).remaining('verification')).toBe(60);
        expect(auth.requestEmailVerification).not.toHaveBeenCalled();
    });
    it('does not submit invalid registration or expose registration conflicts', async () => {
        const auth = TestBed.inject(AuthService);
        spyOn(auth, 'signup').and.rejectWith(new HttpErrorResponse({ status: 400 }));
        await component.onSubmit();
        expect(auth.signup).not.toHaveBeenCalled();
        component.formGroup.setValue({ email: 'p@example.com', password: 'password123', confirmPassword: 'password123' });
        await component.onSubmit();
        expect(component.error).toContain('Check your registration details');
    });

    it('rejects mismatched passwords and sends the displayed Terms version with the signup credentials', async () => {
        const auth = TestBed.inject(AuthService);
        spyOn(auth, 'signup').and.resolveTo({ email: 'p@example.com' });
        spyOn(TestBed.inject(Router), 'navigate').and.resolveTo(true);
        component.formGroup.setValue({ email: 'p@example.com', password: 'password123', confirmPassword: 'different' });
        await component.onSubmit();
        expect(auth.signup).not.toHaveBeenCalled();
        component.formGroup.controls['confirmPassword'].setValue('password123');
        await component.onSubmit();
        expect(auth.signup).toHaveBeenCalledWith({ email: 'p@example.com', password: 'password123', acceptedTermsVersion: TERMS_VERSION });
    });
    it('creates an email account after confirmation in the shared dialog', async () => {
        const confirm = TestBed.inject(RegistrationTermsFlowService).confirm as jasmine.Spy;
        confirm.and.callThrough();
        const signup = spyOn(TestBed.inject(AuthService), 'signup').and.resolveTo({ email: 'p@example.com' });
        spyOn(TestBed.inject(Router), 'navigate').and.resolveTo(true);
        component.formGroup.setValue({ email: 'p@example.com', password: 'password123', confirmPassword: 'password123' });

        const registration = component.onSubmit();
        const overlay = TestBed.inject(OverlayContainer).getContainerElement();
        fixture.detectChanges();
        await fixture.whenStable();
        const dialog = overlay.querySelector('[role="dialog"]')!;
        expect(dialog.querySelector('a[href="/terms"]')?.textContent).toBe('Terms of Use');
        expect(dialog.querySelector('a[href="/privacy"]')?.textContent).toBe('Privacy Policy');
        expect(signup).not.toHaveBeenCalled();
        const accept = Array.from(dialog.querySelectorAll('button')).find(button =>
            button.textContent?.trim() === 'Accept the Terms and create account');
        expect(accept).toBeDefined();
        accept?.click();

        await registration;
        expect(signup).toHaveBeenCalledOnceWith({
            email: 'p@example.com', password: 'password123', acceptedTermsVersion: TERMS_VERSION,
        });
    });

    it('preserves the email form on cancellation and handles a stale Terms version', async () => {
        const signup = spyOn(TestBed.inject(AuthService), 'signup').and.rejectWith(
            new HttpErrorResponse({ status: 400, error: { code: 'terms_version_outdated' } }),
        );
        component.formGroup.setValue({
            email: 'p@example.com', password: 'password123', confirmPassword: 'password123',
        });

        const confirm = TestBed.inject(RegistrationTermsFlowService).confirm as jasmine.Spy;
        confirm.and.resolveTo(false);
        await component.onSubmit();
        expect(signup).not.toHaveBeenCalled();
        expect(component.formGroup.value.email).toBe('p@example.com');

        confirm.and.resolveTo(true);
        await component.onSubmit();
        expect(signup).toHaveBeenCalledTimes(1);
        expect(component.error).toContain('Reload this page');
    });

    it('takes Google users directly home or to explicit registration guidance', async () => {
        const signin = spyOn(component.google, 'signin').and.resolveTo();
        const navigate = spyOn(TestBed.inject(Router), 'navigate').and.resolveTo(true);
        await component.onGoogle({ challengeId: 'id', credential: 'proof' });
        expect(signin).toHaveBeenCalledWith({ challengeId: 'id', credential: 'proof' }, false);
        expect(navigate).toHaveBeenCalledWith(['/home']);
        signin.and.rejectWith(new HttpErrorResponse({ status: 422, error: { code: 'google_registration_required' } }));
        await component.onGoogle({ challengeId: 'next', credential: 'proof' });
        expect(component.googleAction).toBe('signup');
        expect(component.error).toContain('traditional registration');
    });

});
