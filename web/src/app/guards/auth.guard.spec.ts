import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { AuthService } from 'src/app/service/auth/auth.service';
import { SnackbarService } from 'src/app/service/snackbar/snackbar.service';
import { AuthGuard } from './auth.guard';
import { HasRoleGuard } from './has-role.guard';

@Component({ template: 'Destination' })
class DestinationComponent {}

describe('AuthGuard session restoration', () => {
    it('waits for restoration and checks the resulting role on a direct Guild Mail link', async () => {
        let completeRestoration!: (value: boolean) => void;
        const restored = new Promise<boolean>(resolve => completeRestoration = resolve);
        const auth = jasmine.createSpyObj<AuthService>('AuthService', ['restoreSession', 'getRole']);
        auth.restoreSession.and.returnValue(restored);
        auth.getRole.and.returnValue('CommonUser');

        TestBed.configureTestingModule({ providers: [
            { provide: AuthService, useValue: auth },
            { provide: SnackbarService, useValue: jasmine.createSpyObj('SnackbarService', ['addError']) },
            provideRouter([
                {
                    path: 'support-tickets',
                    component: DestinationComponent,
                    data: { roles: ['CommonUser'] },
                    canActivate: [AuthGuard, HasRoleGuard],
                },
                { path: 'login', component: DestinationComponent },
            ]),
        ] });
        const harness = await RouterTestingHarness.create();
        const url = '/support-tickets?ticket=3617ec15-fae5-4cfc-a613-ddc845970b80';
        const navigation = harness.navigateByUrl(url);
        expect(auth.getRole).not.toHaveBeenCalled();

        completeRestoration(true);
        await navigation;
        expect(auth.getRole).toHaveBeenCalled();
        expect(TestBed.inject(Router).url).toBe(url);
    });
});
