import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { TERMS_VERSION } from 'src/app/types/auth/user-signup';
import { TermsComponent } from './terms.component';

describe('TermsComponent', () => {
    it('shows the version sent with signup and links to the Privacy Policy', () => {
        TestBed.configureTestingModule({ providers: [provideRouter([])] });
        const fixture = TestBed.createComponent(TermsComponent);
        fixture.detectChanges();
        const page: HTMLElement = fixture.nativeElement;

        expect(page.textContent).toContain(TERMS_VERSION);
        expect(page.querySelector('a[href="/privacy"]')).not.toBeNull();
    });
});
