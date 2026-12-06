import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { PrivacyComponent } from './privacy.component';

describe('PrivacyComponent', () => {
    it('identifies the draft and describes the gameplay data sent to OpenRouter', () => {
        TestBed.configureTestingModule({ providers: [provideRouter([])] });
        const fixture = TestBed.createComponent(PrivacyComponent);
        fixture.detectChanges();
        const page: HTMLElement = fixture.nativeElement;

        expect(page.querySelector('.draft-notice')?.textContent).toContain('Draft for review before publication');
        expect(page.textContent).toContain('OpenRouter');
    });
});
