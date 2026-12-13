import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from '../service/auth/auth.service';
import { inject } from '@angular/core';
import { SnackbarService } from '../service/snackbar/snackbar.service';

export const HasRoleGuard: CanActivateFn = async (route) => {
    const router: Router = inject(Router);
    const authService: AuthService = inject(AuthService);
    const snackBar: SnackbarService = inject(SnackbarService);

    // Angular subscribes to guards together. Wait for the same restoration before reading claims.
    if (!await authService.restoreSession()) return false;

    const rolesRoute = route.data['roles'] as string[];
    const userRole = authService.getRole();

    const isAuthorized = rolesRoute.includes(userRole);

    if (!isAuthorized) {
        console.error("You don't has access to this route.");
        snackBar.addError("You don't has access to this page.");
        router.navigate(['home']);
    }

    return isAuthorized || false;
};
