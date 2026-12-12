import { By } from '@angular/platform-browser';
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

    it('should create', () => {
        expect(component).toBeTruthy();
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
        const security = page.querySelectorAll<HTMLElement>('mat-nav-list mat-list-item')[1];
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
    it('links explicitly and refreshes authoritative account capabilities', async () => {
        const proof = { challengeId: 'id', credential: 'proof' };
        const link = spyOn(component.google, 'link').and.resolveTo();
        await component.linkGoogle(proof);
        expect(link).toHaveBeenCalledWith(proof);
        expect(TestBed.inject(AuthService).getAccount).toHaveBeenCalledTimes(2);
    });

});
