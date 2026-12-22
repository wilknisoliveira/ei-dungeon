import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { AuthGuard } from '../guards/auth.guard';
import { HasRoleGuard } from '../guards/has-role.guard';

export const routes: Routes = [
    {
        path: 'premium/return',
        loadComponent: () => import('./premium-return/premium-return.component').then(m => m.PremiumReturnComponent),
        canActivate: [AuthGuard, HasRoleGuard],
        data: { roles: ['CommonUser', 'PremiumUser'] },
    },
    {
        path: 'premium',
        loadComponent: () => import('./premium/premium.component').then(m => m.PremiumComponent),
    },
    {
        path: 'login',
        loadComponent: () => import('./auth/auth.component').then(module => module.AuthComponent),
        canActivate: [AuthGuard],
    },
    {
        path: 'forgot-password',
        loadComponent: () => import('./forgot-password/forgot-password.component').then(module => module.ForgotPasswordComponent),
    },
    {
        path: 'reset-password',
        loadComponent: () => import('./reset-password/reset-password.component').then(module => module.ResetPasswordComponent),
    },
    {
        path: 'email-verification',
        loadComponent: () => import('./email-verification/email-verification.component').then(module => module.EmailVerificationComponent),
    },
    {
        path: 'signup',
        loadComponent: () => import('./signup/signup.component').then(module => module.SignupComponent),
    },
    {
        path: 'terms',
        loadComponent: () => import('./legal/terms.component').then(module => module.TermsComponent),
    },
    {
        path: 'privacy',
        loadComponent: () => import('./legal/privacy.component').then(module => module.PrivacyComponent),
    },
    {
        path: 'settings',
        loadComponent: () => import('./settings/settings.component').then(module => module.SettingsComponent),
        canActivate: [AuthGuard, HasRoleGuard],
        data: {
            roles: ['Admin', 'CommonUser', 'PremiumUser'],
        },
    },
    {
        path: 'home',
        loadComponent: () => import('./home/home.component').then(module => module.HomeComponent),
        canActivate: [AuthGuard, HasRoleGuard],
        data: {
            roles: ['Admin', 'CommonUser', 'PremiumUser'],
        },
    },
    {
        path: 'support-tickets',
        loadComponent: () => import('./support-tickets/support-tickets.component').then(module => module.SupportTicketsComponent),
        canActivate: [AuthGuard, HasRoleGuard],
        data: {
            roles: ['Admin', 'CommonUser', 'PremiumUser'],
        },
    },
    {
        path: 'admin',
        loadComponent: () => import('./admin/admin.component').then(module => module.AdminComponent),
        canActivate: [AuthGuard, HasRoleGuard],
        data: {
            roles: ['Admin'],
        },
    },
    {
        path: '',
        loadComponent: () => import('./landing/landing.component').then(module => module.LandingComponent),
        pathMatch: 'full',
    },
];

@NgModule({
    imports: [RouterModule.forChild(routes)],
    exports: [RouterModule],
})
export class RoutingModule {}
