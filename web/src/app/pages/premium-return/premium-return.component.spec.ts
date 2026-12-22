import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter } from '@angular/router';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { PremiumReturnComponent } from './premium-return.component';

describe('PremiumReturnComponent', () => {
  let component: PremiumReturnComponent;
  let fixture: ComponentFixture<PremiumReturnComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
      imports: [PremiumReturnComponent]
    })
      .compileComponents();

    fixture = TestBed.createComponent(PremiumReturnComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
