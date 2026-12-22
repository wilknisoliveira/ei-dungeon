import { Component, inject } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { PremiumOfferService } from 'src/app/service/subscription/premium-offer.service';
import { PremiumOfferComponent } from 'src/app/shared/premium-offer/premium-offer.component';
import { ThemeService } from 'src/app/service/theme/theme.service';
@Component({
    selector: 'app-premium',
    imports: [RouterLink, MatButtonModule, PremiumOfferComponent],
    templateUrl: './premium.component.html',
    styleUrl: './premium.component.scss',
})
export class PremiumComponent {
    readonly plan = inject(PremiumOfferService);
    private readonly route = inject(ActivatedRoute);
    private readonly theme = inject(ThemeService);

    ngOnInit(): void {
        this.theme.forceDark();
        if (this.route.snapshot.queryParamMap.get('resume') === '1' && this.plan.hasPendingOffer()) void this.plan.resume();
        else void this.plan.load();
    }

    ngOnDestroy(): void {
        this.theme.restoreStoredTheme();
    }
}
