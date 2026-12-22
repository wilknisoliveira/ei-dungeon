import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { SESSION_STORAGE } from 'src/app/core/storage/app-storage';
import { pendingPremiumOffer } from 'src/app/service/subscription/premium-offer.service';
import { AuthService } from '../service/auth/auth.service';
import { getSupportTicketId } from 'src/app/types/support-tickets/support-ticket';

export const AuthGuard: CanActivateFn = async (route) => {
    const router = inject(Router);
    const authService = inject(AuthService);
    const storage = inject(SESSION_STORAGE);
    const signedIn = await authService.restoreSession();
    const path = route.routeConfig?.path;
    const ticket = getSupportTicketId(route.queryParamMap.get('ticket'));

    if (path === 'login') {
        if (!signedIn) return true;
        if (ticket) return router.createUrlTree(['/support-tickets'], { queryParams: { ticket } });
        if (route.queryParamMap.get('premium') === '1' && pendingPremiumOffer(storage))
            return router.createUrlTree(['/premium'], { queryParams: { resume: 1 } });
        const sparks = route.queryParamMap.get('sparks') === '1';
        return router.createUrlTree(['/home'], { queryParams: sparks ? { sparks: '1' } : undefined });
    }

    if (signedIn) return true;
    if (path === 'premium/return') {
        const mode = route.queryParamMap.get('canceled') === 'true' ? 'canceled'
            : route.queryParamMap.get('portal') === 'true' ? 'portal' : 'payment';
        sessionStorage.setItem('premium-return', mode);
    }
    return router.createUrlTree(['/login'], {
        queryParams: path === 'support-tickets' && ticket ? { ticket } : undefined,
    });
};
