import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { PremiumSparksComponent } from './premium-sparks.component';

describe('PremiumSparksComponent', () => {
  let component: PremiumSparksComponent;
  let fixture: ComponentFixture<PremiumSparksComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
      imports: [PremiumSparksComponent]
    })
      .compileComponents();

    fixture = TestBed.createComponent(PremiumSparksComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
