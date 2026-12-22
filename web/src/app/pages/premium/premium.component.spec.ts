import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { PremiumComponent } from './premium.component';
import { ThemeService } from 'src/app/service/theme/theme.service';

describe('PremiumComponent', () => {
  let component: PremiumComponent;
  let fixture: ComponentFixture<PremiumComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
      imports: [PremiumComponent]
    })
      .compileComponents();

    fixture = TestBed.createComponent(PremiumComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('uses dark mode while open and restores the player preference on exit', () => {
    const theme = TestBed.inject(ThemeService);
    const restore = spyOn(theme, 'restoreStoredTheme').and.callThrough();

    expect(theme.isDarkMode()).toBeTrue();
    expect(fixture.nativeElement.querySelector('app-theme-toggle')).toBeNull();

    fixture.destroy();
    expect(restore).toHaveBeenCalled();
  });
});
