import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from '../service/auth/auth.service';
import { getSupportTicketId } from 'src/app/types/support-tickets/support-ticket';

export const AuthGuard: CanActivateFn = async (route) => {
    const router = inject(Router);
    const authService = inject(AuthService);
    const signedIn = await authService.restoreSession();
    const path = route.routeConfig?.path;
    const ticket = getSupportTicketId(route.queryParamMap.get('ticket'));

    if (path === 'login') {
        if (!signedIn) return true;
        if (ticket) return router.createUrlTree(['/support-tickets'], { queryParams: { ticket } });
        const sparks = route.queryParamMap.get('sparks') === '1';
        return router.createUrlTree(['/home'], { queryParams: sparks ? { sparks: '1' } : undefined });
    }

    if (signedIn) return true;
    return router.createUrlTree(['/login'], {
        queryParams: path === 'support-tickets' && ticket ? { ticket } : undefined,
    });
};
