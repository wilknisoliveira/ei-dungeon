import { By } from '@angular/platform-browser';
import { HttpErrorResponse } from '@angular/common/http';
import { throwError } from 'rxjs';
import { SnackbarService } from 'src/app/service/snackbar/snackbar.service';
import { RouterLink } from '@angular/router';
import { AuthService } from 'src/app/service/auth/auth.service';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { RouterTestingModule } from '@angular/router/testing';
import { HttpClientTestingModule } from '@angular/common/http/testing';
import { ReactiveFormsModule, FormsModule } from '@angular/forms';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSnackBarModule } from '@angular/material/snack-bar';
import { MatIconModule } from '@angular/material/icon';
import { MatDividerModule } from '@angular/material/divider';
import { NoopAnimationsModule } from '@angular/platform-browser/animations';

import { SettingsComponent } from './settings.component';

describe('SettingsComponent', () => {
    let component: SettingsComponent;
    let fixture: ComponentFixture<SettingsComponent>;

    beforeEach(async () => {
        TestBed.configureTestingModule({
            imports: [
                SettingsComponent,
                RouterTestingModule,
                HttpClientTestingModule,
                ReactiveFormsModule,
                FormsModule,
                MatFormFieldModule,
                MatInputModule,
                MatSnackBarModule,
                MatIconModule,
                MatDividerModule,
                NoopAnimationsModule,
            ],
        });
        spyOn(TestBed.inject(AuthService), 'getAccount').and.resolveTo({
            id: 'user', email: 'player@example.com', role: 'CommonUser', hasPassword: true, googleLinked: false,
        });
        fixture = TestBed.createComponent(SettingsComponent);
        component = fixture.componentInstance;
        fixture.detectChanges();
        await fixture.whenStable();
    });

    it('keeps the player signed in and explains a Stripe cancellation failure', async () => {
        component.userInfo = { id: 'user', email: 'player@example.com', role: 'CommonUser', hasPassword: true, googleLinked: false };
        const auth = TestBed.inject(AuthService);
        spyOn(auth, 'deleteUser').and.returnValue(throwError(() => new HttpErrorResponse({
            status: 503, error: { code: 'account_billing_closure_failed' },
        })));
        const logout = spyOn(auth, 'logout');
        const notice = spyOn(TestBed.inject(SnackbarService), 'addError');

        await component.deleteAccount();

        expect(auth.deleteUser).toHaveBeenCalledOnceWith('user');
        expect(logout).not.toHaveBeenCalled();
        expect(component.loading).toBeFalse();
        expect(notice).toHaveBeenCalledOnceWith(
            'We could not confirm cancellation of your Stripe subscription or Checkout. Your account is still open. Please try again.',
        );
    });

    it('should create', () => {
        expect(component).toBeTruthy();
    });

    it('links both public documents from an Account card before the Danger Zone', () => {
        component.userInfo = { id: 'user', email: 'player@example.com', role: 'CommonUser', hasPassword: true, googleLinked: false };
        fixture.detectChanges();
        const view: HTMLElement = fixture.nativeElement;
        const card = view.querySelector('.settings-card[aria-labelledby="settings-legal-title"]')!;
        expect(card.querySelector('a[href="/terms"]')?.textContent?.trim()).toBe('Terms of Use');
        expect(card.querySelector('a[href="/privacy"]')?.textContent?.trim()).toBe('Privacy Policy');
        expect(card.nextElementSibling?.classList.contains('danger-zone')).toBeTrue();

        view.querySelectorAll<HTMLElement>('mat-action-list .section-link')[1].click();
        fixture.detectChanges();
        expect(view.querySelector('#settings-legal-title')).toBeNull();
    });

    it('shows the Settings title and the current section above the cards', () => {
        component.userInfo = null;
        fixture.detectChanges();

        const page: HTMLElement = fixture.nativeElement;
        expect(page.querySelector('main h1')?.textContent?.trim()).toBe('Settings');
        expect(page.querySelector('main h2')?.textContent?.trim()).toBe('Account');
        expect(page.querySelector('header.app-header h1, header.app-header h2')).toBeNull();

        spyOn(component, 'isHandset').and.returnValue(true);
        component.drawerOpened.set(true);
        const security = page.querySelectorAll<HTMLElement>('mat-action-list .section-link')[1];
        security.click();
        fixture.detectChanges();

        expect(page.querySelector('main h2')?.textContent?.trim()).toBe('Security');
        expect(component.drawerOpened()).toBeFalse();
    });

    it('places the drawer trigger at the start of the header and the campaign link above the title', () => {
        const page: HTMLElement = fixture.nativeElement;
        const firstControl = page.querySelector('header.app-header .header-group > :first-child');
        expect(firstControl?.getAttribute('aria-controls')).toBe('settings-drawer');
        expect(page.querySelector('header.app-header a')).toBeNull();

        const link = fixture.debugElement.query(By.css('main .section-heading > a'));
        expect(link.nativeElement.textContent).toContain('Campaigns');
        expect(link.nativeElement.nextElementSibling?.tagName).toBe('H1');
        expect(link.nativeElement.getAttribute('href')).toBe('/home');
        expect(link.injector.get(RouterLink).info).toBe('show-campaign-list');
    });

    it('shows first-password creation for Google-only accounts and requires a proof', async () => {
        component.userInfo = { id: 'user', email: 'player@example.com', role: 'CommonUser', hasPassword: false, googleLinked: true };
        component.activeSection = 'security';
        fixture.detectChanges();
        expect(fixture.nativeElement.textContent).toContain('Create password');
        expect(fixture.nativeElement.querySelector('[formControlName="currentPassword"]')).toBeNull();
        const create = spyOn(component.google, 'createPassword').and.resolveTo();
        component.createPasswordForm.setValue({ password: 'password123', confirmPassword: 'password123' });
        await component.onCreatePassword();
        expect(create).not.toHaveBeenCalled();
        component.passwordProof = { challengeId: 'id', credential: 'proof' };
        await component.onCreatePassword();
        expect(create).toHaveBeenCalledWith({ challengeId: 'id', credential: 'proof' }, 'password123');
        expect(component.passwordProof).toBeNull();
        expect(component.createPasswordForm.controls.password.value).toBeNull();
    });
    it('retains current-password changes for password-bearing accounts', async () => {
        const change = spyOn(TestBed.inject(AuthService), 'changePassword').and.resolveTo({});
        component.changePasswordForm.setValue({ currentPassword: 'current', newPassword: 'new-password' });
        await component.onChangePassword();
        expect(change).toHaveBeenCalledWith('current', 'new-password');
    });

    for (const scenario of [
        {
            name: 'changing a password',
            hasPassword: true,
            fields: [
                { control: 'currentPassword', label: 'Show current password' },
                { control: 'newPassword', label: 'Show new password' },
            ],
        },
        {
            name: 'creating a first password',
            hasPassword: false,
            fields: [
                { control: 'password', label: 'Show new password' },
                { control: 'confirmPassword', label: 'Show password confirmation' },
            ],
        },
    ]) {
        it(`toggles each field independently without submitting when ${scenario.name}`, () => {
            component.userInfo = { ...component.userInfo!, hasPassword: scenario.hasPassword };
            if (!scenario.hasPassword) {
                component.passwordProof = { challengeId: 'id', credential: 'proof' };
            }
            const change = spyOn(component, 'onChangePassword');
            const create = spyOn(component, 'onCreatePassword');
            const page: HTMLElement = fixture.nativeElement;
            const [account, security] = page.querySelectorAll<HTMLElement>('mat-action-list .section-link');
            security.click();
            fixture.detectChanges();

            const fields = scenario.fields.map(({ control, label }) => ({
                input: page.querySelector<HTMLInputElement>(`input[formControlName="${control}"]`)!,
                toggle: page.querySelector<HTMLButtonElement>(`button[aria-label="${label}"]`)!,
            }));
            for (const { input, toggle } of fields) {
                expect(input.type).toBe('password');
                expect(input.classList.contains('password-with-toggle')).toBeTrue();
                expect(toggle.closest('mat-form-field')).toBe(input.closest('mat-form-field'));
                expect(toggle.type).toBe('button');
                expect(toggle.getAttribute('aria-pressed')).toBe('false');
                input.value = 'example-password';
                input.dispatchEvent(new Event('input'));
            }

            for (const { input, toggle } of fields) {
                toggle.click();
                fixture.detectChanges();
                expect(toggle.getAttribute('aria-pressed')).toBe('true');
                expect(fields.map(field => field.input.type)).toEqual(
                    fields.map(field => field.input === input ? 'text' : 'password'),
                );
                expect(input.value).toBe('example-password');
                toggle.click();
                fixture.detectChanges();
                expect(input.type).toBe('password');
                expect(input.value).toBe('example-password');
            }

            fields[0].toggle.click();
            account.click();
            fixture.detectChanges();
            security.click();
            fixture.detectChanges();
            for (const { control } of scenario.fields) {
                const input = page.querySelector<HTMLInputElement>(`input[formControlName="${control}"]`)!;
                expect(input.type).toBe('password');
                expect(input.value).toBe('example-password');
            }
            expect(change).not.toHaveBeenCalled();
            expect(create).not.toHaveBeenCalled();
        });
    }

    it('links explicitly and refreshes authoritative account capabilities', async () => {
        const proof = { challengeId: 'id', credential: 'proof' };
        const link = spyOn(component.google, 'link').and.resolveTo();
        await component.linkGoogle(proof);
        expect(link).toHaveBeenCalledWith(proof);
        expect(TestBed.inject(AuthService).getAccount).toHaveBeenCalledTimes(2);
    });

});
