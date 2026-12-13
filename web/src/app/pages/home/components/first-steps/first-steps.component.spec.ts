import { ComponentFixture, TestBed } from '@angular/core/testing';
import { HttpClientTestingModule } from '@angular/common/http/testing';
import { NoopAnimationsModule } from '@angular/platform-browser/animations';
import { By } from '@angular/platform-browser';
import { MatTooltip } from '@angular/material/tooltip';

import { FirstStepsComponent } from './first-steps.component';
import { AuthService } from 'src/app/service/auth/auth.service';
import { GameService } from 'src/app/service/game/game.service';
import { HttpErrorResponse } from '@angular/common/http';
import { of, Subject, throwError } from 'rxjs';
import { Game } from 'src/app/types/game/game';
import { GeneratedCharacter } from 'src/app/types/game/generated-character';

describe('FirstStepsComponent', () => {
    let component: FirstStepsComponent;
    let fixture: ComponentFixture<FirstStepsComponent>;
    let authService: jasmine.SpyObj<AuthService>;
    let gameService: jasmine.SpyObj<GameService>;

    beforeEach(() => {
        authService = jasmine.createSpyObj<AuthService>('AuthService', ['getRole']);
        gameService = jasmine.createSpyObj<GameService>('GameService', ['newGame', 'generateCharacter']);
        authService.getRole.and.returnValue('Admin');
        TestBed.configureTestingModule({
            imports: [
                FirstStepsComponent,
                HttpClientTestingModule,
                NoopAnimationsModule,
            ],
            providers: [
                { provide: AuthService, useValue: authService },
                { provide: GameService, useValue: gameService },
            ],
        });
        fixture = TestBed.createComponent(FirstStepsComponent);
        component = fixture.componentInstance;
        fixture.detectChanges();
    });

    it('should create', () => {
        expect(component).toBeTruthy();
    });

    it('keeps the creation cost tooltip focusable when Start game is disabled', () => {
        authService.getRole.and.returnValue('CommonUser');
        fixture.componentRef.setInput('sparkBalance', 1);
        fixture.detectChanges();

        const button = fixture.debugElement.query(By.css('button[type="submit"]'));
        const trigger = button.parent!;
        const tooltip = trigger.injector.get(MatTooltip);

        expect(button.nativeElement.disabled).toBeTrue();
        expect(trigger.nativeElement.tabIndex).toBe(0);
        expect(tooltip.disabled).toBeFalse();
        expect(tooltip.message).toBe('Creating the game costs 1 Spark. Starting the first scene costs 1 more.');
        expect(button.injector.get(MatTooltip).disabled).toBeTrue();
    });

    it('disables and ignores game creation for a common user without Sparks', () => {
        authService.getRole.and.returnValue('CommonUser');
        fixture.componentRef.setInput('sparkBalance', 0);
        fixture.detectChanges();

        const button = fixture.nativeElement.querySelector(
            'button[type="submit"]',
        ) as HTMLButtonElement;

        expect(button.disabled).toBeTrue();

        component.onSubmit();

        expect(gameService.newGame).not.toHaveBeenCalled();
    });

    it('retries a Free creation with the same identity and selects the saved game ID', () => {
        authService.getRole.and.returnValue('CommonUser');
        fixture.componentRef.setInput('sparkBalance', 1);
        component.gameFormGroup.patchValue({
            gameNameControl: 'Dusk', characterNameControl: 'Iris',
            characterDescriptionControl: 'Scout', characterRaceControl: 'Human',
        });
        gameService.newGame.and.returnValue(throwError(() => new HttpErrorResponse({ status: 0 })));
        component.onSubmit();

        const operationId = gameService.newGame.calls.mostRecent().args[0].operationId;
        const created = jasmine.createSpy('created');
        component.gameCreated.subscribe(created);
        fixture.componentRef.setInput('sparkBalance', 0);
        gameService.newGame.and.returnValue(of({ id: 'saved-id' } as Game));
        component.onSubmit();
        expect(operationId).toBeTruthy();
        expect(gameService.newGame.calls.mostRecent().args[0].operationId).toBe(operationId);
        expect(created).toHaveBeenCalledOnceWith('saved-id');
    });

    it('replaces the adventure title and all character fields while keeping the selected language', () => {
        authService.getRole.and.returnValue('CommonUser');
        fixture.componentRef.setInput('sparkBalance', 2);
        component.gameFormGroup.patchValue({
            gameNameControl: 'La Ciudad', gameLanguageControl: 'Spanish',
            characterNameControl: 'Iris', characterDescriptionControl: 'Scout',
            characterRaceControl: 'Human',
        });
        const generation = new Subject<GeneratedCharacter>();
        gameService.generateCharacter.and.returnValue(generation);
        const balanceChanged = jasmine.createSpy('balance changed');
        component.sparkStateChanged.subscribe(balanceChanged);
        fixture.detectChanges();
        const host: HTMLElement = fixture.nativeElement;
        host.querySelector<HTMLButtonElement>('.random-fill-actions button')!.click();
        fixture.detectChanges();
        expect(host.querySelector('.random-fill-actions mat-icon.rolling-die')).not.toBeNull();
        expect(host.querySelector('.form-grid.revealing-suggestion')).toBeNull();

        generation.next({
            protagonistName: 'Neris Vell',
            gameName: 'Costa Perdida',
            protagonistDescription: 'Una exploradora.',
            protagonistRace: 'Elf',
            skills: { strength: 14, dexterity: 12, constitution: 13, intelligence: 15, wisdom: 10, charisma: 14 },
            sparkCharged: true,
        });
        generation.complete();
        fixture.detectChanges();

        expect(host.querySelector('.random-fill-actions mat-icon.rolling-die')).toBeNull();
        const formGrid = host.querySelector('.form-grid.revealing-suggestion');
        expect(formGrid).not.toBeNull();
        formGrid?.dispatchEvent(new AnimationEvent('animationend'));
        fixture.detectChanges();
        expect(host.querySelector('.form-grid.revealing-suggestion')).toBeNull();

        expect(gameService.generateCharacter).toHaveBeenCalledOnceWith({
            gameLanguage: 'Spanish', operationId: jasmine.any(String),
        });
        expect(component.gameFormGroup.value).toEqual({
            gameNameControl: 'Costa Perdida', gameLanguageControl: 'Spanish',
            characterNameControl: 'Neris Vell', characterDescriptionControl: 'Una exploradora.',
            characterRaceControl: 'Elf',
            skillsGroup: { Strength: 14, Dexterity: 12, Constitution: 13, Intelligence: 15, Wisdom: 10, Charisma: 14 },
        });
        expect(component.currentSkillPointsDistributed).toBe(30);
        expect(balanceChanged).toHaveBeenCalledTimes(1);
        expect(gameService.newGame).not.toHaveBeenCalled();
        component.gameFormGroup.patchValue({
            characterRaceControl: 'Gnome', gameNameControl: 'Mi aventura',
        });
        expect(component.gameFormGroup.value.characterRaceControl).toBe('Gnome');
        expect(component.gameFormGroup.value.gameNameControl).toBe('Mi aventura');
    });

    it('keeps the draft after transport failure and recovers a paid result with the same operation ID', () => {
        authService.getRole.and.returnValue('CommonUser');
        fixture.componentRef.setInput('sparkBalance', 1);
        component.gameFormGroup.patchValue({ characterRaceControl: 'Human', gameNameControl: 'The original title' });
        const draft = component.gameFormGroup.getRawValue();
        gameService.generateCharacter.and.returnValue(throwError(() => new HttpErrorResponse({ status: 0 })));
        component.generateCharacter();

        const operationId = gameService.generateCharacter.calls.mostRecent().args[0].operationId;
        expect(operationId).toBeTruthy();
        expect(component.gameFormGroup.getRawValue()).toEqual(draft);
        fixture.componentRef.setInput('sparkBalance', 0);
        for (const status of [429, 401]) {
            gameService.generateCharacter.and.returnValue(throwError(() => new HttpErrorResponse({ status })));
            component.generateCharacter();
            expect(gameService.generateCharacter.calls.mostRecent().args[0].operationId).toBe(operationId);
        }
        gameService.generateCharacter.and.returnValue(of({
            protagonistName: 'Neris Vell',
            gameName: null,
            protagonistDescription: 'A traveler from the coast.',
            protagonistRace: 'Elf',
            skills: { strength: 14, dexterity: 12, constitution: 13, intelligence: 15, wisdom: 10, charisma: 14 },
            sparkCharged: true,
        }));
        component.generateCharacter();
        expect(gameService.generateCharacter.calls.mostRecent().args[0].operationId).toBe(operationId);
        expect(component.gameFormGroup.value.characterRaceControl).toBe('Elf');
        expect(component.gameFormGroup.value.gameNameControl).toBe('The original title');
    });

    it('places Fill randomly after the heading and before the first field', () => {
        authService.getRole.and.returnValue('CommonUser');
        fixture.componentRef.setInput('sparkBalance', 1);
        fixture.detectChanges();
        const heading = fixture.nativeElement.querySelector('h2') as HTMLElement;
        const actions = heading.nextElementSibling!;
        const button = actions.querySelector('button')!;
        const form = actions.nextElementSibling!;
        const title = form.querySelector('#gameName') as HTMLInputElement;
        expect(button.textContent).toContain('Fill randomly');
        expect(button.textContent).toContain('1 Spark');
        expect(form.tagName).toBe('FORM');
        expect(title.maxLength).toBe(20);
        expect(form.querySelector('mat-hint')?.textContent).toContain('/ 20');
    });
});
