import { Router, provideRouter } from '@angular/router';
import { SESSION_STORAGE } from 'src/app/core/storage/app-storage';
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting, HttpTestingController } from '@angular/common/http/testing';
import { AuthService } from 'src/app/service/auth/auth.service';
import { PremiumOfferService } from './premium-offer.service';

describe('PremiumOfferService', () => {
    let service: PremiumOfferService;
    let http: HttpTestingController;
    const selected = { token: 'selected-offer', currency: 'USD', amount: 799, expiresAt: '2099-01-01T00:00:00Z' };
    let storage: Storage;
    const auth = { restoreSession: async () => false, getUserInfo: () => ({ id: 'owner' }), getRole: () => 'CommonUser' };

    beforeEach(() => {
        TestBed.configureTestingModule({providers: [
            provideHttpClient(), provideHttpClientTesting(), provideRouter([]), { provide: AuthService, useValue: auth },
        ]});
        storage = TestBed.inject(SESSION_STORAGE) as Storage;
        storage.removeItem('premium-intent');
        service = TestBed.inject(PremiumOfferService);
        http = TestBed.inject(HttpTestingController);
    });

    afterEach(() => {
        storage.removeItem('premium-intent');
        http.verify();
    });

    it('starts at signup with the chosen offer and makes no checkout request as a guest', async () => {
        const navigate = spyOn(TestBed.inject(Router), 'navigate').and.resolveTo(true);
        service.member.set({ state: 'Free' });
        service.offer.set(selected);

        await service.start();

        expect(navigate).toHaveBeenCalledOnceWith(['/signup'], { queryParams: { premium: '1' } });
        expect(JSON.parse(storage.getItem('premium-intent')!)).toEqual(selected);
        http.expectNone(r => r.url.endsWith('/checkout'));
    });

    it('submits the original offer once after authentication', async () => {
        spyOn(auth, 'restoreSession').and.resolveTo(true);
        storage.setItem('premium-intent', JSON.stringify(selected));
        const pending = service.resume();
        await Promise.resolve();
        http.expectOne(r => r.url.endsWith('/subscription')).flush({ state: 'Free' });
        await Promise.resolve();
        await Promise.resolve();
        await Promise.resolve();
        const checkout = http.expectOne(r => r.url.endsWith('/checkout'));
        expect(checkout.request.body.token).toBe(selected.token);
        checkout.flush({}, { status: 503, statusText: 'Unavailable' });
        await pending;
        expect(storage.getItem('premium-intent')).toBeNull();
        expect(service.offer()).toEqual(selected);
    });

    for (const [currency, amount] of [['USD',799], ['BRL',3990]] as const) {
        it('shows server pricing in ' + currency, async () => {
            const pending = service.load();
            await Promise.resolve();
            http.expectOne(r => r.url.endsWith('/offer')).flush({token:'offer',currency,amount});
            await pending;
            expect(service.price(service.offer()!)).toContain(currency);
        });
    }

    it('requires a second click for a changed offer and ignores double clicks', async () => {
        const status = service.status();
        http.expectOne(r => r.url.endsWith('/subscription')).flush({state:'Free'});
        await status;
        service.offer.set({token:'one',currency:'USD',amount:799,expiresAt:''});
        const attempt = service.start();
        await service.start();
        const checkout = http.expectOne(r => r.url.endsWith('/checkout'));
        expect(checkout.request.body.token).toBe('one');
        checkout.flush({token:'two',currency:'BRL',amount:3990},{status:409,statusText:'Conflict'});
        await attempt;
        expect(service.changed()).toBeTrue();
        expect(service.offer()?.token).toBe('two');
    });

    it('refreshes an expired offer with identical terms without charging twice', async () => {
        const status = service.status();
        http.expectOne(r => r.url.endsWith('/subscription')).flush({ state: 'Free' });
        await status;
        const selected = { token: 'expired', currency: 'USD', amount: 799, expiresAt: '' };
        service.offer.set(selected);
        const attempt = service.start();
        http.expectOne(r => r.url.endsWith('/checkout')).flush({ ...selected, token: 'fresh' },
            { status: 409, statusText: 'Conflict' });
        await Promise.resolve();
        const retry = http.expectOne(r => r.url.endsWith('/checkout'));
        expect(retry.request.body.token).toBe('fresh');
        retry.flush({}, { status: 503, statusText: 'Unavailable' });
        await attempt;
        expect(service.changed()).toBeFalse();
    });

    it('does not allow another payment while unresolved', async () => {
        service.member.set({state:'Processing'});
        await service.start();
        expect(service.eligible()).toBeFalse();
    });
});
