import { Component, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { AdminSparksService, Coverage } from 'src/app/service/admin/admin-sparks.service';
import { firstValueFrom } from 'rxjs';

@Component({
    selector: 'app-premium-sparks',
    imports: [DatePipe, FormsModule, MatButtonModule, MatFormFieldModule, MatInputModule, MatProgressBarModule],
    host: { lang: 'en' },
    templateUrl: './premium-sparks.component.html',
    styleUrl: './premium-sparks.component.scss',
})
export class PremiumSparksComponent {
    private readonly api = inject(AdminSparksService);
    readonly data = signal<Coverage | null>(null);
    readonly busy = signal(false);
    readonly feedback = signal('');
    readonly updateFailed = signal(false);
    demand = 75;
    margin = 20;

    ngOnInit(): void {
        void this.run('load');
    }

    async run(action: 'load'|'check'|'save'): Promise<void> {
        if (this.busy()) return;
        this.busy.set(true);
        this.feedback.set('');
        this.updateFailed.set(false);
        try {
            const data = await firstValueFrom(this.api.coverage(action, this.demand, this.margin));
            this.demand = data.demand;
            this.margin = data.margin;
            this.data.set(data);
            this.feedback.set(action === 'save' ? 'Saved' : '');
        } catch {
            this.updateFailed.set(true);
        } finally {
            this.busy.set(false);
        }
    }
}
