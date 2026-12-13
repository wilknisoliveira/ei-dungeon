import { TERMS_VERSION } from 'src/app/types/auth/user-signup';
import { AuthService } from 'src/app/service/auth/auth.service';
import { EmailAuthFlowService } from 'src/app/service/auth/email-auth-flow.service';
import { SESSION_STORAGE } from 'src/app/core/storage/app-storage';
import { HttpErrorResponse } from '@angular/common/http';
import { Router } from '@angular/router';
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
        fixture = TestBed.createComponent(SignupComponent);
        component = fixture.componentInstance;
        fixture.detectChanges();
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
        component.formGroup.setValue({ email: 'p@example.com', password: 'password123', confirmPassword: 'password123', acceptedTerms: true });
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
        component.formGroup.setValue({ email: 'p@example.com', password: 'password123', confirmPassword: 'password123', acceptedTerms: true });
        await component.onSubmit();
        expect(component.error).toContain('Check your registration details');
    });

    it('rejects mismatched passwords and sends the displayed Terms version with the signup credentials', async () => {
        const auth = TestBed.inject(AuthService);
        spyOn(auth, 'signup').and.resolveTo({ email: 'p@example.com' });
        spyOn(TestBed.inject(Router), 'navigate').and.resolveTo(true);
        component.formGroup.setValue({ email: 'p@example.com', password: 'password123', confirmPassword: 'different', acceptedTerms: true });
        await component.onSubmit();
        expect(auth.signup).not.toHaveBeenCalled();
        component.formGroup.controls['confirmPassword'].setValue('password123');
        await component.onSubmit();
        expect(auth.signup).toHaveBeenCalledWith({ email: 'p@example.com', password: 'password123', acceptedTermsVersion: TERMS_VERSION });
    });
    it('requires email acceptance and resets the checkbox after a stale version response', async () => {
        const signup = spyOn(TestBed.inject(AuthService), 'signup').and.rejectWith(
            new HttpErrorResponse({ status: 400, error: { code: 'terms_version_outdated' } }),
        );
        component.formGroup.setValue({
            email: 'p@example.com', password: 'password123', confirmPassword: 'password123', acceptedTerms: false,
        });

        await component.onSubmit();
        expect(signup).not.toHaveBeenCalled();

        component.formGroup.controls['acceptedTerms'].setValue(true);
        await component.onSubmit();
        expect(signup).toHaveBeenCalledTimes(1);
        expect(component.acceptedTerms).toBeFalse();
        expect(component.error).toContain('Reload this page');
    });

    it('takes Google users directly home or to explicit registration guidance', async () => {
        const signin = spyOn(component.google, 'signin').and.resolveTo();
        const navigate = spyOn(TestBed.inject(Router), 'navigate').and.resolveTo(true);
        await component.onGoogle({ challengeId: 'unaccepted', credential: 'proof' });
        expect(signin).not.toHaveBeenCalled();
        component.formGroup.controls['acceptedTerms'].setValue(true);
        await component.onGoogle({ challengeId: 'id', credential: 'proof' });
        expect(signin).toHaveBeenCalledWith({ challengeId: 'id', credential: 'proof' }, false, TERMS_VERSION);
        expect(navigate).toHaveBeenCalledWith(['/home']);
        signin.and.rejectWith(new HttpErrorResponse({ status: 422, error: { code: 'google_registration_required' } }));
        await component.onGoogle({ challengeId: 'next', credential: 'proof' });
        expect(component.googleAction).toBe('signup');
        expect(component.error).toContain('traditional registration');
    });

});
