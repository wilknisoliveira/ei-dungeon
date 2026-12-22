import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, EventEmitter, Output, ViewChild, inject, input, output, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CommonModule } from '@angular/common';
import {
    FormBuilder,
    FormGroup,
    Validators,
    NgForm,
    ReactiveFormsModule,
} from '@angular/forms';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatButtonModule } from '@angular/material/button';
import { MatSelectModule } from '@angular/material/select';
import { MatSliderModule } from '@angular/material/slider';
import { MatCardModule } from '@angular/material/card';
import { MatIconModule } from '@angular/material/icon';
import { MatTooltipModule } from '@angular/material/tooltip';
import { GameService } from 'src/app/service/game/game.service';
import { SnackbarService } from 'src/app/service/snackbar/snackbar.service';
import { LocaleService } from 'src/app/core/services/locale.service';
import { NewGame } from 'src/app/types/game/new-game';
import { LoadingComponent } from 'src/app/shared/loading/loading.component';
import { AuthService } from 'src/app/service/auth/auth.service';

@Component({
    standalone: true,
    imports: [
        CommonModule,
        ReactiveFormsModule,
        MatFormFieldModule,
        MatInputModule,
        MatButtonModule,
        MatSelectModule,
        MatSliderModule,
        MatCardModule,
        MatIconModule,
        MatTooltipModule,
        LoadingComponent,
    ],
    selector: 'app-first-steps',
    templateUrl: './first-steps.component.html',
    styleUrls: ['./first-steps.component.scss'],
})
export class FirstStepsComponent {
    @Output() gameCreated = new EventEmitter<string>();
    readonly createCostTooltip = $localize`:@@sparksCreateCost:Creating the game costs 1 Spark. Starting the first scene costs 1 more.`;
    readonly sparkBalance = input(0);
    readonly sparksRequested = output<void>();
    readonly sparkStateChanged = output<void>();
    private readonly destroyRef = inject(DestroyRef);
    private pendingGeneration?: { gameLanguage: string; operationId: string };
    private pendingCreation?: { fingerprint: string; id: string };

    @ViewChild('gameNgForm') gameNgForm!: NgForm;

    gameFormGroup: FormGroup;

    gameLanguages: { name: string; value: string; abbreviation: string }[] = [
        {
            name: $localize`Portuguese`,
            value: 'Portuguese',
            abbreviation: 'PT',
        },
        { name: $localize`English`, value: 'English', abbreviation: 'EN' },
        { name: $localize`Spanish`, value: 'Spanish', abbreviation: 'ES' },
    ];

    races: { name: string; value: string }[] = [
        { name: $localize`Human`, value: 'Human' },
        { name: $localize`Elf`, value: 'Elf' },
        { name: $localize`Dwarf`, value: 'Dwarf' },
        { name: $localize`Half Elf`, value: 'HalfElf' },
        { name: $localize`Halfling`, value: 'Halfling' },
        { name: $localize`Tiefling`, value: 'Tiefling' },
        { name: $localize`Dragonborn`, value: 'Dragonborn' },
        { name: $localize`Half Orc`, value: 'HalfOrc' },
        { name: $localize`Gnome`, value: 'Gnome' },
    ];

    skills: { name: string; value: string }[] = [
        { name: $localize`Strength`, value: 'Strength' },
        { name: $localize`Dexterity`, value: 'Dexterity' },
        { name: $localize`Intelligence`, value: 'Intelligence' },
        { name: $localize`Constitution`, value: 'Constitution' },
        { name: $localize`Charisma`, value: 'Charisma' },
        { name: $localize`Wisdom`, value: 'Wisdom' },
    ];

    racialBonus: { name: string; bonus: Record<string, number> }[] = [
        {
            name: 'Human',
            bonus: {
                Strength: 1,
                Dexterity: 1,
                Intelligence: 1,
                Constitution: 1,
                Charisma: 1,
                Wisdom: 1,
            },
        },
        { name: 'Elf', bonus: { Dexterity: 2 } },
        { name: 'Dwarf', bonus: { Constitution: 2 } },
        { name: 'HalfElf', bonus: { Intelligence: 1, Charisma: 2, Wisdom: 1 } },
        { name: 'Halfling', bonus: { Dexterity: 2 } },
        { name: 'Tiefling', bonus: { Intelligence: 1, Charisma: 2 } },
        { name: 'Dragonborn', bonus: { Strength: 2, Charisma: 1 } },
        { name: 'HalfOrc', bonus: { Strength: 2, Constitution: 1 } },
        { name: 'Gnome', bonus: { Intelligence: 2 } },
    ];

    loading: boolean = false;
    generatingCharacter = false;
    readonly revealingSuggestion = signal(false);

    minSkillPoints: number = 8;
    maxSkillPointsToDistribute: number = 30;
    currentSkillPointsDistributed: number = 0;

    get isCommonUser(): boolean {
        return ['CommonUser', 'PremiumUser'].includes(this.authService.getRole());
    }

    get creationBlocked(): boolean {
        return this.isCommonUser && this.sparkBalance() < 1 && !this.pendingCreation;
    }

    constructor(
        private _formBuilder: FormBuilder,
        private gameService: GameService,
        private snackBar: SnackbarService,
        private localeService: LocaleService,
        private authService: AuthService,
    ) {
        this.gameFormGroup = this._formBuilder.group({
            gameNameControl: ['', Validators.required],
            characterNameControl: ['', Validators.required],
            characterDescriptionControl: ['', Validators.required],
            characterRaceControl: ['', Validators.required],
            gameLanguageControl: [
                this.getDefaultGameLanguage(),
                Validators.required,
            ],
            skillsGroup: this._formBuilder.group({
                Strength: [8, Validators.required],
                Dexterity: [8, Validators.required],
                Constitution: [8, Validators.required],
                Intelligence: [8, Validators.required],
                Wisdom: [8, Validators.required],
                Charisma: [8, Validators.required],
            }),
        });

        const owner = this.authService.getUserInfo?.()?.id;
        if (owner) {
            const key = 'premium-character-' + owner;
            const draft = sessionStorage.getItem(key);
            if (draft) this.gameFormGroup.patchValue(JSON.parse(draft));
            this.gameFormGroup.valueChanges.subscribe(value => sessionStorage.setItem(key, JSON.stringify(value)));
        }
        const skillsGroup = this.gameFormGroup.get('skillsGroup') as FormGroup;
        skillsGroup.valueChanges.subscribe(() => {
            this.sumSkillPoints();
        });

        this.sumSkillPoints();
    }

    generateCharacter(): void {
        const language = this.gameFormGroup.get('gameLanguageControl')!;
        const gameLanguage = language.value as string;
        if (this.loading || this.generatingCharacter || !gameLanguage) return;

        if (this.isCommonUser && this.pendingGeneration?.gameLanguage !== gameLanguage) {
            if (this.sparkBalance() < 1) {
                this.sparksRequested.emit();
                return;
            }
            this.pendingGeneration = { gameLanguage, operationId: crypto.randomUUID() };
        }

        this.revealingSuggestion.set(false);
        this.generatingCharacter = true;
        language.disable();
        this.gameService.generateCharacter({
            gameLanguage,
            operationId: this.isCommonUser ? this.pendingGeneration?.operationId : undefined,
        }).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
            next: result => {
                this.pendingGeneration = undefined;
                this.pendingCreation = undefined;
                this.generatingCharacter = false;
                language.enable();
                this.gameFormGroup.patchValue({
                    ...(result.gameName != null ? { gameNameControl: result.gameName } : {}),
                    characterNameControl: result.protagonistName,
                    characterDescriptionControl: result.protagonistDescription,
                    characterRaceControl: result.protagonistRace,
                    skillsGroup: {
                        Strength: result.skills.strength,
                        Dexterity: result.skills.dexterity,
                        Constitution: result.skills.constitution,
                        Intelligence: result.skills.intelligence,
                        Wisdom: result.skills.wisdom,
                        Charisma: result.skills.charisma,
                    },
                });
                this.revealingSuggestion.set(true);
                if (result.sparkCharged) this.sparkStateChanged.emit();
            },
            error: (error: HttpErrorResponse) => {
                this.generatingCharacter = false;
                language.enable();
                if (this.isCommonUser) this.sparkStateChanged.emit();
                const code = error.error?.code;
                if (['sparks_insufficient', 'sparks_invalid_operation', 'sparks_conflict', 'character_catalog_incomplete'].includes(code)) {
                    this.pendingGeneration = undefined;
                }
                if (code === 'sparks_insufficient') {
                    this.sparksRequested.emit();
                    return;
                }
                this.snackBar.addError(
                    $localize`:@@characterGenerationFailed:The form could not be filled. Please try again.`,
                );
            },
        });
    }

    finishSuggestionReveal(event: AnimationEvent): void {
        if (event.target === event.currentTarget) this.revealingSuggestion.set(false);
    }

    onSubmit(): void {
        if (this.loading || this.generatingCharacter || this.creationBlocked || this.gameFormGroup.invalid ||
            this.currentSkillPointsDistributed > this.maxSkillPointsToDistribute) return;

        const newGame: NewGame = {
            protagonistDescription: this.gameFormGroup.get(
                'characterDescriptionControl',
            )?.value,
            protagonistName: this.gameFormGroup.get('characterNameControl')
                ?.value,
            name: this.gameFormGroup.get('gameNameControl')?.value,
            protagonistRace: this.gameFormGroup.get('characterRaceControl')
                ?.value,
            gameLanguage: this.gameFormGroup.get('gameLanguageControl')?.value,
            skills: {
                Strength: this.gameFormGroup.get('skillsGroup.Strength')?.value,
                Dexterity: this.gameFormGroup.get('skillsGroup.Dexterity')
                    ?.value,
                Constitution: this.gameFormGroup.get('skillsGroup.Constitution')
                    ?.value,
                Intelligence: this.gameFormGroup.get('skillsGroup.Intelligence')
                    ?.value,
                Wisdom: this.gameFormGroup.get('skillsGroup.Wisdom')?.value,
                Charisma: this.gameFormGroup.get('skillsGroup.Charisma')?.value,
            },
        };

        if (this.isCommonUser) {
            const fingerprint = JSON.stringify(newGame);
            if (this.pendingCreation?.fingerprint !== fingerprint) {
                if (this.sparkBalance() < 1) {
                    this.sparksRequested.emit();
                    return;
                }
                this.pendingCreation = { fingerprint, id: crypto.randomUUID() };
            }
            newGame.operationId = this.pendingCreation.id;
        }
        this.loading = true;
        this.gameService.newGame(newGame).subscribe({
            next: game => {
                this.pendingCreation = undefined;
                sessionStorage.removeItem('premium-character-' + this.authService.getUserInfo?.()?.id);
                this.gameCreated.emit(game.id);
                this.loading = false;
                this.snackBar.addSuccess(
                    $localize`Game '${newGame.name}' created!`,
                );
            },
            error: (error: HttpErrorResponse) => {
                this.loading = false;
                this.sparkStateChanged.emit();
                if (error.error?.code === 'sparks_insufficient') {
                    this.pendingCreation = undefined;
                    this.sparksRequested.emit();
                    return;
                }
                this.snackBar.addError(
                    $localize`:@@sparksCreateFailed:The game could not be created. Please try again.`,
                );
            },
        });
    }

    sumSkillPoints(): void {
        const skillsGroup = this.gameFormGroup.get('skillsGroup') as FormGroup;
        let sum = 0;

        Object.keys(skillsGroup.controls).forEach((skillName) => {
            const skill = skillsGroup.get(skillName);
            sum += (skill?.value || 0) - this.minSkillPoints;
        });

        this.currentSkillPointsDistributed = sum;
    }

    getRacialBonusByRaceAndSkill(race: string, skill: string): number {
        const racialBonus = this.racialBonus.find(
            (bonus) => bonus.name === race,
        );

        return racialBonus?.bonus[skill] || 0;
    }

    private getDefaultGameLanguage(): string {
        const systemLang = this.localeService.getCurrentLanguage();
        const langMap: Record<string, string> = {
            en: 'English',
            'pt-BR': 'Portuguese',
            es: 'Spanish',
        };
        return langMap[systemLang] || 'English';
    }
}
