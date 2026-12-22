import { ComponentFixture, TestBed } from '@angular/core/testing';
import { RouterTestingModule } from '@angular/router/testing';
import { HttpClientTestingModule } from '@angular/common/http/testing';
import { NoopAnimationsModule } from '@angular/platform-browser/animations';
import { DOCUMENT } from '@angular/common';

import { LandingComponent } from './landing.component';
import { AuthService } from 'src/app/service/auth/auth.service';
import { SparksService } from 'src/app/service/sparks/sparks.service';
import { Offer, PremiumOfferService } from 'src/app/service/subscription/premium-offer.service';
import {
    DARK_THEME,
    LIGHT_THEME,
    THEME_STORAGE_KEY,
} from 'src/app/service/theme/theme.service';

describe('LandingComponent', () => {
    let fixture: ComponentFixture<LandingComponent>;
    let document: Document;
    let authService: AuthService;
    let initialGrant: jasmine.Spy;
    let regionalOffer: jasmine.Spy<PremiumOfferService['getRegionalOffer']>;

    const create = (loggedIn: boolean): ComponentFixture<LandingComponent> => {
        spyOn(authService, 'restoreSession').and.resolveTo(loggedIn);
        const created = TestBed.createComponent(LandingComponent);
        created.detectChanges();
        TestBed.tick();
        created.detectChanges();
        return created;
    };

    beforeEach(() => {
        TestBed.configureTestingModule({
            imports: [
                LandingComponent,
                RouterTestingModule,
                HttpClientTestingModule,
                NoopAnimationsModule,
            ],
        });

        document = TestBed.inject(DOCUMENT);
        authService = TestBed.inject(AuthService);
        initialGrant = spyOn(TestBed.inject(SparksService), 'getInitialGrant').and.resolveTo(15);
        regionalOffer = spyOn(TestBed.inject(PremiumOfferService), 'getRegionalOffer').and.resolveTo({
            amount: 799,
            currency: 'USD',
            token: 'test-offer',
            expiresAt: '2099-01-01T00:00:00Z',
        });

        localStorage.removeItem(THEME_STORAGE_KEY);
        document.body.classList.remove(DARK_THEME, LIGHT_THEME);
    });

    afterEach(() => {
        localStorage.removeItem(THEME_STORAGE_KEY);
        document.body.classList.remove(DARK_THEME, LIGHT_THEME);
    });

    it('should create', () => {
        fixture = create(false);
        expect(fixture.componentInstance).toBeTruthy();
    });

    it('shows the initial grant amount returned by the backend', async () => {
        initialGrant.and.resolveTo(20);
        fixture = create(false);
        await fixture.whenStable();
        fixture.detectChanges();
        const link = fixture.nativeElement.querySelector('app-landing-hero a.cta-primary') as HTMLAnchorElement;
        expect(link.getAttribute('href')).toBe('/login?sparks=1');
        expect(link.textContent).toContain('Request free Sparks');
        expect(fixture.nativeElement.querySelector('.hero-note').textContent).toContain('20 Sparks');
    });

    it('should start with the anonymous state before the first render', () => {
        spyOn(authService, 'restoreSession').and.resolveTo(true);

        fixture = TestBed.createComponent(LandingComponent);

        expect(fixture.componentInstance.isLoggedIn()).toBeFalse();
        expect(authService.restoreSession).not.toHaveBeenCalled();
        expect(regionalOffer).not.toHaveBeenCalled();
    });

    it('should render every section in order', () => {
        fixture = create(false);
        const host: HTMLElement = fixture.nativeElement;
        const selectors = [
            'app-landing-header',
            'app-landing-hero',
            'app-landing-problem',
            'app-landing-how-it-works',
            'app-landing-features',
            '.premium',
            'app-landing-development',
            'app-landing-faq',
            'app-landing-cta',
            'app-landing-footer',
        ];

        selectors.forEach((selector) => {
            expect(host.querySelector(selector))
                .withContext(selector)
                .toBeTruthy();
        });
    });

    it('shows the regional monthly price and links to the Premium details', async () => {
        const offer: Offer = { amount: 3990, currency: 'BRL', token: 'test-offer', expiresAt: '2099-01-01T00:00:00Z' };
        regionalOffer.and.resolveTo(offer);
        fixture = create(false);
        await fixture.whenStable();
        fixture.detectChanges();

        const host: HTMLElement = fixture.nativeElement;
        expect(host.querySelector('.premium-price')?.textContent).toContain('R$39.90');
        expect(host.querySelector('.premium-price')?.textContent).toContain('per month');
        expect(host.querySelector('.premium-link')?.getAttribute('href')).toBe('/premium');
        expect(host.querySelector('app-landing-hero a.cta-primary')?.getAttribute('href')).toBe('/login?sparks=1');
    });

    it('keeps the plan link available when the regional offer request fails', async () => {
        regionalOffer.and.rejectWith(new Error('Unavailable'));
        fixture = create(false);
        await fixture.whenStable();
        fixture.detectChanges();

        const host: HTMLElement = fixture.nativeElement;
        expect(host.querySelector('.premium-price strong')).toBeNull();
        expect(host.querySelector('.premium-link')?.getAttribute('href')).toBe('/premium');
    });

    it('should render for a logged-in visitor instead of redirecting', async () => {
        fixture = create(true);
        await fixture.whenStable();
        fixture.detectChanges();

        expect(fixture.componentInstance.isLoggedIn()).toBeTrue();
        expect(
            (fixture.nativeElement as HTMLElement).querySelector('.landing'),
        ).toBeTruthy();
    });

    [false, true].forEach((loggedIn) => {
        it(`should offer Sparks to ${loggedIn ? 'a logged-in' : 'an anonymous'} visitor`, async () => {
            fixture = create(loggedIn);
            await fixture.whenStable();
            fixture.detectChanges();
            const host: HTMLElement = fixture.nativeElement;
            const actions = host.querySelectorAll<HTMLAnchorElement>('a.cta-primary');
            const destination = loggedIn ? '/home' : '/login';

            expect(actions.length).toBe(2);
            actions.forEach((link) => {
                expect(link.getAttribute('href')).toBe(`${destination}?sparks=1`);
                expect(link.textContent?.trim()).toBe('Request free Sparks');
            });
            expect(host.querySelector('a.signin')?.getAttribute('href')).toBe(destination);
        });
    });

    it('should force the dark theme on init', () => {
        fixture = create(false);
        expect(document.body.classList.contains(DARK_THEME)).toBeTrue();
    });

    it('should not persist the forced dark theme', () => {
        localStorage.setItem(THEME_STORAGE_KEY, LIGHT_THEME);
        fixture = create(false);

        expect(document.body.classList.contains(DARK_THEME)).toBeTrue();
        expect(localStorage.getItem(THEME_STORAGE_KEY)).toBe(LIGHT_THEME);
    });

    it('should restore the stored theme on destroy', () => {
        localStorage.setItem(THEME_STORAGE_KEY, LIGHT_THEME);
        fixture = create(false);
        fixture.destroy();

        expect(document.body.classList.contains(LIGHT_THEME)).toBeTrue();
        expect(document.body.classList.contains(DARK_THEME)).toBeFalse();
    });

    it('should apply indexable landing metadata and remove it when leaving', () => {
        fixture = create(false);

        expect(document.head.querySelector('link[rel="canonical"]')?.getAttribute('href')).toContain(
            '/en/',
        );
        expect(document.head.querySelector('meta[name="robots"]')?.getAttribute('content')).toBe(
            'index, follow',
        );

        fixture.destroy();

        expect(document.head.querySelector('link[rel="canonical"]')).toBeNull();
        expect(document.head.querySelector('meta[name="robots"]')?.getAttribute('content')).toBe(
            'noindex, nofollow',
        );
    });

    it('should not render a theme toggle', () => {
        fixture = create(false);
        expect(
            (fixture.nativeElement as HTMLElement).querySelector(
                'app-theme-toggle',
            ),
        ).toBeNull();
    });
});
