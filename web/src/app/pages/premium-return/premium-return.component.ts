import { Component, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { DatePipe } from '@angular/common';
import { PremiumOfferService } from 'src/app/service/subscription/premium-offer.service';
import { DestroyRef } from '@angular/core';
@Component({
    selector: 'app-premium-return',
    imports: [RouterLink, MatButtonModule, DatePipe],
    templateUrl: './premium-return.component.html',
    styleUrl: './premium-return.component.scss',
})
export class PremiumReturnComponent {
    readonly plan = inject(PremiumOfferService);
    readonly router = inject(Router);
    private readonly destroy = inject(DestroyRef);
    readonly waiting = signal(false);
    readonly canceled = this.router.url.includes('canceled=true');
    readonly portal = this.router.url.includes('portal=true');
    readonly origin = sessionStorage.getItem('premium-origin') || '/premium';

    ngOnInit(): void {
        void this.check();
    }

    async check(): Promise<void> {
        if (this.waiting()) return;
        this.waiting.set(true);
        this.plan.member.set(null);
        this.plan.busy.set(false);
        const end = Date.now() + 60000;
        try {
            if (this.canceled) await this.plan.abandon();
            do {
                if (this.destroy.destroyed) return;
                const member = await this.plan.status();
                if (this.destroy.destroyed) return;
                if (this.portal) {
                    await this.router.navigate(['/settings'], {fragment:'subscription',replaceUrl:true});
                    return;
                }
                if (this.canceled && this.plan.eligible()) {
                    await this.back();
                    return;
                }
                if (!['Processing','Free'].includes(member.state)) break;
                await new Promise(resolve => setTimeout(resolve, 3000));
            } while (Date.now() < end);
        } catch {
            this.plan.member.set(null);
        } finally {
            this.waiting.set(false);
        }
    }

    back(): Promise<boolean> {
        if (this.origin === '/settings') return this.router.navigate(['/settings'], {fragment:'subscription'});
        return this.router.navigate([this.canceled && this.origin === '/premium' ? '/premium' : '/home']);
    }
}
