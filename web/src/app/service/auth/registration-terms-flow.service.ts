import { HttpErrorResponse } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { MatDialog } from '@angular/material/dialog';
import { lastValueFrom } from 'rxjs';
import { RegistrationTermsDialogComponent } from 'src/app/shared/registration-terms/registration-terms-dialog.component';
import { GoogleCredential } from 'src/app/types/auth/google-auth';
import { TERMS_VERSION } from 'src/app/types/auth/user-signup';
import { GoogleAuthService } from './google-auth.service';

@Injectable({ providedIn: 'root' })
export class RegistrationTermsFlowService {
    private readonly dialog = inject(MatDialog);
    private readonly google = inject(GoogleAuthService);

    async confirm(): Promise<boolean> {
        const dialog = this.dialog.open<RegistrationTermsDialogComponent, undefined, boolean>(RegistrationTermsDialogComponent);
        return (await lastValueFrom(dialog.afterClosed())) === true;
    }

    async signInWithGoogle(credential: GoogleCredential, rememberMe = false): Promise<boolean> {
        try {
            await this.google.signin(credential, rememberMe);
        } catch (error) {
            if (!(error instanceof HttpErrorResponse) || error.error?.code !== 'terms_acceptance_required') throw error;
            if (!await this.confirm()) return false;
            await this.google.signin(credential, rememberMe, TERMS_VERSION);
        }
        return true;
    }
}
