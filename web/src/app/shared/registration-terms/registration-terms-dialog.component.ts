import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatDialogModule } from '@angular/material/dialog';

@Component({
    selector: 'app-registration-terms-dialog',
    imports: [MatDialogModule, MatButtonModule, RouterLink],
    styles: `
        .document-links {
            display: grid;
            gap: 0.5rem;
            list-style: none;
            margin: 1rem 0 0;
            padding: 0;
        }

        .document-links a {
            display: flex;
            align-items: center;
            min-block-size: 44px;
            padding-inline: 0.875rem;
            border: 1px solid var(--mat-sys-outline-variant);
            border-radius: var(--mat-sys-corner-medium);
            background-color: var(--mat-sys-surface-container);
            color: var(--mat-sys-primary);
            font: var(--mat-sys-label-large);
            text-decoration: none;
        }

        .document-links a:hover,
        .document-links a:focus-visible {
            border-color: var(--mat-sys-primary);
            background-color: var(--mat-sys-surface-container-high);
        }

        .document-links a:focus-visible {
            outline: 2px solid var(--mat-sys-primary);
            outline-offset: 2px;
        }
    `,
    template: `
        <h2 mat-dialog-title i18n="@@registrationTermsTitle">Before creating your account</h2>
        <mat-dialog-content>
            <p i18n="@@registrationTermsInstructions">Review the documents before creating your EI Dungeon account.</p>
            <ul class="document-links">
                <li><a routerLink="/terms" target="_blank" rel="noopener" i18n="@@termsTitle">Terms of Use</a></li>
                <li><a routerLink="/privacy" target="_blank" rel="noopener" i18n="@@privacyTitle">Privacy Policy</a></li>
            </ul>
        </mat-dialog-content>
        <mat-dialog-actions align="end">
            <button mat-button [mat-dialog-close]="false" i18n="@@registrationTermsBack">Back</button>
            <button mat-flat-button [mat-dialog-close]="true" i18n="@@registrationTermsConfirm">Accept the Terms and create account</button>
        </mat-dialog-actions>
    `,
})
export class RegistrationTermsDialogComponent {}
