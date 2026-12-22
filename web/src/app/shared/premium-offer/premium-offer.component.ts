import { Component, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { DatePipe } from '@angular/common';
import { PremiumOfferService } from 'src/app/service/subscription/premium-offer.service';
import { input } from '@angular/core';
import { MatDialogRef } from '@angular/material/dialog';
@Component({
    selector: 'app-premium-offer',
    imports: [RouterLink, MatButtonModule, DatePipe],
    templateUrl: './premium-offer.component.html',
    styleUrl: './premium-offer.component.scss',
})
export class PremiumOfferComponent {
    readonly plan = inject(PremiumOfferService);
    readonly router = inject(Router);
    readonly mode = input<'panel' | 'public' | 'settings'>('panel');
    private readonly dialog = inject(MatDialogRef, { optional: true });

    ngOnInit(): void {
        if (this.mode() !== 'public') void this.plan.load();
    }

    leave(): void {
        sessionStorage.setItem('premium-origin', this.router.url.split(/[?#]/)[0]);
        this.dialog?.close();
    }
}
