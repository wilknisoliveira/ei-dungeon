import { HttpClient, HttpContext, HttpErrorResponse } from '@angular/common/http';
import { Injectable, inject, signal, LOCALE_ID } from '@angular/core';
import { Router } from '@angular/router';
import { firstValueFrom, timeout } from 'rxjs';
import { AppStorage, SESSION_STORAGE } from 'src/app/core/storage/app-storage';
import { AuthService } from 'src/app/service/auth/auth.service';
import { PUBLIC_AUTH } from 'src/app/types/auth/email-auth';
import { environment } from 'src/environments/environment';

export interface Offer { token: string; currency: string; amount: number; expiresAt: string }
export function pendingPremiumOffer(storage: AppStorage): Offer | null {
    const saved = storage.getItem('premium-intent');
    if (!saved) return null;
    try {
        const offer = JSON.parse(saved) as Offer | null;
        return offer && typeof offer.token === 'string' && offer.token
            && (offer.currency === 'BRL' || offer.currency === 'USD')
            && Number.isInteger(offer.amount) && offer.amount > 0
            && Number.isFinite(Date.parse(offer.expiresAt)) ? offer : null;
    } catch {
        return null;
    }
}

export interface Membership {
    state: 'Free' | 'Processing' | 'Active' | 'Canceling' | 'Pending' | 'Disputed' | 'Ended' | 'Failed' | 'Canceled' | 'Restored';
    currency?: string; amount?: number; expiresAt?: string; remaining?: number; periodId?: string; url?: string;
}

@Injectable({ providedIn: 'root' })
export class PremiumOfferService {
    private readonly http = inject(HttpClient);
    private readonly auth = inject(AuthService);
    private readonly router = inject(Router);
    private readonly locale = inject(LOCALE_ID);
    private readonly storage = inject(SESSION_STORAGE);
    private readonly api = environment.api + '/api/subscription';
    readonly offer = signal<Offer | null>(null);
    readonly member = signal<Membership | null>(null);
    readonly busy = signal(false);
    readonly error = signal(false);
    readonly changed = signal(false);
    readonly guest = signal(true);
    private owner = '';

    hasPendingOffer(): boolean {
        return pendingPremiumOffer(this.storage) !== null;
    }

    price(value: Offer | Membership, currencyDisplay: 'code' | 'symbol' = 'code'): string {
        return value.amount && value.currency ? new Intl.NumberFormat(this.locale,
            { style: 'currency', currency: value.currency, currencyDisplay }).format(value.amount / 100) : '';
    }

    getRegionalOffer(): Promise<Offer> {
        return firstValueFrom(this.http.get<Offer>(this.api + '/offer',
            { context: new HttpContext().set(PUBLIC_AUTH, true) }).pipe(timeout(9000)));
    }

    eligible(): boolean {
        return ['Free', 'Ended', 'Failed', 'Canceled'].includes(this.member()?.state ?? '');
    }

    async status(): Promise<Membership> {
        const owner = this.auth.getUserInfo()?.id ?? '';
        const member = await firstValueFrom(this.http.get<Membership>(this.api).pipe(timeout(8000)));
        if (!owner || owner !== this.auth.getUserInfo()?.id) throw new Error('Session changed');
        this.owner = owner;
        this.member.set(member);
        this.guest.set(false);
        return member;
    }

    async load(): Promise<void> {
        if (this.busy()) return;
        this.busy.set(true);
        this.error.set(false);
        this.member.set(null);
        try {
            if (await this.auth.restoreSession()) {
                if (this.auth.getRole() === 'Admin') return;
                await this.status();
            } else {
                this.guest.set(true);
                this.owner = '';
                this.member.set({ state: 'Free' });
            }
            if (this.eligible() && (!this.offer() || Date.parse(this.offer()!.expiresAt) <= Date.now())) {
                this.offer.set(await this.getRegionalOffer());
            }
        } catch {
            this.error.set(true);
        } finally {
            this.busy.set(false);
        }
    }

    async start(portal = false): Promise<void> {
        if (this.busy() || (!portal && !this.eligible())) return;
        if (!this.router.url.startsWith('/premium')) sessionStorage.setItem('premium-origin', this.router.url.split(/[?#]/)[0]);
        if (this.guest()) {
            const offer = this.offer();
            if (!offer || portal) return;
            this.storage.setItem('premium-intent', JSON.stringify(offer));
            await this.router.navigate(['/signup'], { queryParams: { premium: '1' } });
            return;
        }
        this.busy.set(true);
        this.error.set(false);
        this.changed.set(false);
        try {
            if (!this.owner || this.owner !== this.auth.getUserInfo()?.id) throw new Error('Session changed');
            const { url } = portal
                ? await firstValueFrom(this.http.post<{ url: string }>(this.api + '/portal', { locale: this.locale }))
                : await this.checkout();
            if (this.owner === this.auth.getUserInfo()?.id) location.assign(url);
        } catch (e) {
            if (e instanceof HttpErrorResponse && e.status === 409 && e.error?.token) {
                this.offer.set(e.error);
                this.changed.set(true);
            } else this.error.set(true);
            this.busy.set(false);
        }
    }

    private async checkout(): Promise<{ url: string }> {
        const selected = this.offer();
        if (!selected) throw new Error('The offer is unavailable');
        const submit = (offer: Offer) => firstValueFrom(this.http.post<{ url: string }>(this.api + '/checkout',
            { token: offer.token, locale: this.locale }));
        try {
            return await submit(selected);
        } catch (error) {
            const updated = error instanceof HttpErrorResponse && error.status === 409
                ? error.error as Offer | null : null;
            if (!updated?.token || updated.currency !== selected.currency || updated.amount !== selected.amount)
                throw error;
            if (this.owner !== this.auth.getUserInfo()?.id) throw new Error('Session changed');
            this.offer.set(updated);
            return submit(updated);
        }
    }

    async resume(): Promise<void> {
        const offer = pendingPremiumOffer(this.storage);
        if (!offer || this.busy()) return;
        this.storage.removeItem('premium-intent');
        this.offer.set(offer);
        await this.load();
        if (this.error() || this.guest()) return;
        if (!this.eligible()) {
            await this.router.navigate(['/settings'], {fragment:'subscription'});
        } else if (offer.amount !== this.offer()?.amount || offer.currency !== this.offer()?.currency) {
            this.changed.set(true);
        } else await this.start();
    }

    abandon(): Promise<void> {
        return firstValueFrom(this.http.post<void>(this.api + '/abandon', {}));
    }
}
