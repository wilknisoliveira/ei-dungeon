import { Component, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { AdminSparksService, Coverage } from 'src/app/service/admin/admin-sparks.service';
import { firstValueFrom } from 'rxjs';

@Component({
    selector: 'app-premium-sparks',
    imports: [DatePipe, FormsModule, MatButtonModule],
    templateUrl: './premium-sparks.component.html',
    styleUrl: './premium-sparks.component.scss',
})
export class PremiumSparksComponent {
    private readonly api = inject(AdminSparksService);
    readonly data = signal<Coverage | null>(null);
    readonly busy = signal(false);
    readonly feedback = signal('');
    demand = 75;
    margin = 20;

    ngOnInit(): void {
        void this.run('load');
    }

    async run(action: 'load'|'check'|'save'): Promise<void> {
        if (this.busy()) return;
        this.busy.set(true);
        this.feedback.set('');
        try {
            const data = await firstValueFrom(this.api.coverage(action, this.demand, this.margin));
            this.demand = data.demand;
            this.margin = data.margin;
            this.data.set(data);
            this.feedback.set(action === 'save' ? 'Saved' : '');
        } catch {
            this.feedback.set('Could not update coverage. Try again.');
        } finally {
            this.busy.set(false);
        }
    }
}
