import { Component, inject } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { DatePipe } from '@angular/common';
import { PremiumOfferService } from 'src/app/service/subscription/premium-offer.service';
import { PremiumOfferComponent } from 'src/app/shared/premium-offer/premium-offer.component';
import { ThemeToggleComponent } from 'src/app/shared/theme-toggle/theme-toggle.component';
@Component({
    selector: 'app-premium',
    imports: [RouterLink, MatButtonModule, PremiumOfferComponent, ThemeToggleComponent],
    templateUrl: './premium.component.html',
    styleUrl: './premium.component.scss',
})
export class PremiumComponent {
    readonly plan = inject(PremiumOfferService);
    private readonly route = inject(ActivatedRoute);
    ngOnInit(): void {
        if (this.route.snapshot.queryParamMap.get('resume') === '1' && this.plan.hasPendingOffer()) void this.plan.resume();
        else void this.plan.load();
    }
}
