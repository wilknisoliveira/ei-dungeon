import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, from, switchMap, throwError } from 'rxjs';
import { AuthService } from 'src/app/service/auth/auth.service';
import { PUBLIC_AUTH } from 'src/app/types/auth/email-auth';

export const authInterceptor: HttpInterceptorFn = (req, next) => {
    if (req.context.get(PUBLIC_AUTH)) {
        return next(req.clone({ headers: req.headers.delete('Authorization') }));
    }

    const auth = inject(AuthService);
    const isGoogleProof = /\/api\/user\/auth\/(?:google(?:\/(?:challenge|link))?|password)(?:\?|$)/i.test(req.url);
    const accessToken = auth.getAuthToken();
    const sessionVersion = auth.sessionVersion;
    const request = accessToken
        ? req.clone({ setHeaders: { Authorization: 'Bearer ' + accessToken } }) : req;

    return next(request).pipe(catchError((error: HttpErrorResponse) => {
        if (error.status !== 401 || isGoogleProof || sessionVersion !== auth.sessionVersion) return throwError(() => error);

        return from(auth.refreshSession(accessToken)).pipe(switchMap(token => {
            if (!token) {
                auth.reportSessionExpired();
                return throwError(() => error);
            }
            return next(request.clone({ setHeaders: { Authorization: 'Bearer ' + token } }));
        }));
    }));
};
