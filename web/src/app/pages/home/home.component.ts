import { PremiumOfferService } from 'src/app/service/subscription/premium-offer.service';
import { Component, DestroyRef, NgZone, OnInit, computed, effect, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { CommonModule } from '@angular/common';
import { MatDialog, MatDialogModule } from '@angular/material/dialog';
import { ActivatedRoute, Router, RouterModule } from '@angular/router';
import { timer } from 'rxjs';
import { MatSidenavModule } from '@angular/material/sidenav';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatMenuModule } from '@angular/material/menu';

import { IsHandsetService } from 'src/app/shared/responsive/is-handset.service';
import { PagedSearch } from 'src/app/types/general/paged-search';
import { Game } from 'src/app/types/game/game';
import { SnackbarService } from 'src/app/service/snackbar/snackbar.service';
import { GameService } from 'src/app/service/game/game.service';
import { ConfirmationDialogComponent } from 'src/app/shared/confirmation-dialog/confirmation-dialog.component';
import { AuthService } from 'src/app/service/auth/auth.service';
import { SmallLoadingComponent } from 'src/app/shared/small-loading/small-loading.component';
import { LanguageSelectorComponent } from 'src/app/shared/components/language-selector/language-selector.component';
import { ThemeToggleComponent } from 'src/app/shared/theme-toggle/theme-toggle.component';
import { ChatComponent } from './components/chat/chat.component';
import { FirstStepsComponent } from './components/first-steps/first-steps.component';
import { SparksPanelComponent } from './components/sparks-panel/sparks-panel.component';
import { SparksService } from 'src/app/service/sparks/sparks.service';

@Component({
    standalone: true,
    imports: [
        CommonModule,
        RouterModule,
        MatDialogModule,
        MatSidenavModule,
        MatButtonModule,
        MatIconModule,
        MatMenuModule,
        SmallLoadingComponent,
        LanguageSelectorComponent,
        ThemeToggleComponent,
        ChatComponent,
        FirstStepsComponent,
    ],
    selector: 'app-home',
    templateUrl: './home.component.html',
    styleUrls: ['./home.component.scss'],
})
export class HomeComponent implements OnInit {
    readonly sparks = inject(SparksService);
    private readonly destroyRef = inject(DestroyRef);
    private readonly route = inject(ActivatedRoute);
    private readonly zone = inject(NgZone);
    private readonly now = signal(Date.now());
    private lastExpiredGrant: string | null = null;
    private lastSparkRefresh = 0;
    private sparksDialogOpen = false;
    readonly secondsRemaining = computed(() => {
        const expiresAt = this.sparks.status()?.expiresAt;
        return expiresAt ? Math.max(0, Math.ceil((Date.parse(expiresAt) - this.now() - this.sparks.serverOffset()) / 1000)) : 0;
    });
    readonly minutesRemaining = computed(() => Math.ceil(this.secondsRemaining() / 60));
    readonly sparkTimerText = computed(() => {
        const totalMinutes = this.minutesRemaining();
        if (totalMinutes === 0) return '';
        if (totalMinutes <= 60) return $localize`:@@sparksMinutesRemaining:${totalMinutes} min left`;

        const hours = Math.floor(totalMinutes / 60);
        const minutes = totalMinutes % 60;
        return minutes === 0
            ? $localize`:@@sparksHoursRemaining:${hours} h left`
            : $localize`:@@sparksHoursAndMinutesRemaining:${hours} h ${minutes} min left`;
    });
    readonly sparkBalance = computed(() => this.secondsRemaining() > 0 ? this.sparks.status()?.balance ?? 0 : 0);
    readonly sparkBalanceLabel = computed(() =>
        $localize`:@@sparksOpenBalance:Open Sparks balance, ${this.sparkBalance()} available`,
    );
    gameSelected = signal<string>('');
    pageSize = 0;
    enableShowMoreBtn = signal<boolean>(true);
    isLoadingGames = signal<boolean>(false);
    renamingGameId = signal<string | null>(null);
    renamingGameName = signal<string>('');

    /** True below 768px: the drawer becomes an overlay, closed by default. */
    isHandset = inject(IsHandsetService).isHandset;

    /** Drives the drawer opening. Open on desktop, toggled on handsets. */
    drawerOpened = signal(true);

    gamePagedSearch = signal<PagedSearch<Game> | null>(null);

    constructor(
        public dialog: MatDialog,
        private snackBar: SnackbarService,
        private gameService: GameService,
        private router: Router,
        private authService: AuthService,
    ) {
        let showCampaignList = this.router.currentNavigation()?.extras.info === 'show-campaign-list';
        effect(() => {
            this.drawerOpened.set(!this.isHandset() || showCampaignList);
            showCampaignList = false;
        });
        this.destroyRef.onDestroy(() => this.sparks.clear());
    }

    /** Closes the overlay drawer when a campaign is picked on a handset. */
    private closeDrawerIfHandset(): void {
        if (this.isHandset()) {
            this.drawerOpened.set(false);
        }
    }

    readonly plan = inject(PremiumOfferService);
    readonly warning = signal(false);

    dismissWarning(): void {
        this.warning.set(false);
        sessionStorage.setItem('premium-dismiss-' + this.authService.getUserInfo()?.id, '1');
    }

    ngOnInit(): void {
        const id = this.authService.getUserInfo?.()?.id;
        if (id && this.isCommonUser) {
            void this.plan.status().then(member => {
                this.warning.set(member.state === 'Pending' && !sessionStorage.getItem('premium-dismiss-' + id));
                if (member.state !== 'Pending') sessionStorage.removeItem('premium-dismiss-' + id);
            }).catch(() => {});
            const previous = sessionStorage.getItem('premium-game-' + id);
            if (previous) {
                sessionStorage.removeItem('premium-game-' + id);
                void this.gameService.getById(previous).then(game => {
                    if (game && !this.gameSelected()) this.gameSelected.set(previous);
                }).catch(() => {});
            }
        }
        this.showMore();
        if (this.isCommonUser) this.initializeSparks();
    }

    get isCommonUser(): boolean {
        return ['CommonUser', 'PremiumUser'].includes(this.authService.getRole());
    }

    private initializeSparks(): void {
        this.route.queryParamMap.pipe(takeUntilDestroyed(this.destroyRef)).subscribe(params => {
            if (params.get('sparks') === '1') {
                this.openSparks();
                void this.router.navigate([], {
                    relativeTo: this.route,
                    queryParams: { sparks: null },
                    queryParamsHandling: 'merge',
                    replaceUrl: true,
                });
            } else {
                this.refreshSparks();
            }
        });
        this.zone.runOutsideAngular(() => timer(0, 1000).pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => {
            this.now.set(Date.now());
            const status = this.sparks.status();
            if (status?.expiresAt && this.secondsRemaining() === 0 && this.lastExpiredGrant !== status.expiresAt) {
                this.lastExpiredGrant = status.expiresAt;
                this.refreshSparks();
            } else if (status?.queueState === 'Waiting' && this.now() - this.lastSparkRefresh >= 60_000) {
                this.refreshSparks();
            }
        }));
    }

    openSparks(): void {
        if (!this.isCommonUser || this.sparksDialogOpen) return;
        this.refreshSparks();
        this.sparksDialogOpen = true;
        const owner = this.authService.getUserInfo?.()?.id;
        if (owner) sessionStorage.setItem('premium-game-' + owner, this.gameSelected());
        const ref = this.dialog.open(SparksPanelComponent, {
            width: '26rem',
            maxWidth: 'calc(100vw - 2rem)',
            data: { balance: this.sparkBalance, minutes: this.minutesRemaining },
        });
        ref.afterClosed().pipe(takeUntilDestroyed(this.destroyRef)).subscribe(() => {
            this.sparksDialogOpen = false;
        });
    }

    refreshSparks(): void {
        if (!this.isCommonUser) return;
        this.lastSparkRefresh = Date.now();
        void this.sparks.refresh();
    }

    async getGames(listSize: number): Promise<PagedSearch<Game> | null> {
        let result: PagedSearch<Game> | null = null;

        try {
            result = await this.gameService.getGames('desc', listSize, 1);
        } catch (error) {
            this.snackBar.addError(
                $localize`Something went wrong while attempting to get the game list.`,
            );
        }

        return result;
    }

    async showMore() {
        this.isLoadingGames.set(true);
        this.pageSize = this.pageSize + 10;

        this.gamePagedSearch.set(await this.getGames(this.pageSize));

        if (
            this.gamePagedSearch() &&
            this.pageSize >= this.gamePagedSearch()!.totalResults
        ) {
            this.enableShowMoreBtn.set(false);
        }

        this.isLoadingGames.set(false);
    }

    async setGame(gameId: string) {
        this.gameSelected.set(gameId);
        this.closeDrawerIfHandset();
    }

    clearGameSelection(): void {
        this.gameSelected.set('');
        this.closeDrawerIfHandset();
    }

    async gameCreated(gameId: string): Promise<void> {
        this.refreshSparks();
        await this.showMore();
        if (gameId) this.gameSelected.set(gameId);
    }

    async deleteGame(gameId: string): Promise<void> {
        this.gameService.deleteGame(gameId).subscribe({
            next: () => {
                if (this.gameSelected() === gameId) {
                    this.gameSelected.set('');
                }

                const items = this.gamePagedSearch()?.items;
                if (items) {
                    const index = items.findIndex((game) => game.id === gameId);
                    if (index > -1) {
                        items.splice(index, 1);
                    }
                }

                this.snackBar.addSuccess($localize`Game deleted successfully.`);
            },
            error: (error) => {
                this.snackBar.addError(
                    $localize`Something went wrong while attempting to delete the game.`,
                );
                console.log(`Error: ${error}`);
            },
        });
    }

    openDeleteDialog(gameId: string, gameName: string): void {
        const dialogRef = this.dialog.open(ConfirmationDialogComponent, {
            width: '250px',
            data: $localize`Are you sure you want to delete the game '${gameName}'?`,
        });

        dialogRef.afterClosed().subscribe((result: boolean): void => {
            if (result) {
                this.deleteGame(gameId);
            }
        });
    }

    startRename(gameId: string, currentName: string): void {
        this.renamingGameId.set(gameId);
        this.renamingGameName.set(currentName);
    }

    updateRenameName(value: string): void {
        this.renamingGameName.set(value);
    }

    confirmRename(): void {
        if (!this.renamingGameId()) return;

        const gameId = this.renamingGameId()!;
        const newName = this.renamingGameName().trim();

        this.cancelRename();

        if (!newName || newName.length < 2 || newName.length > 20) return;

        const game = this.gamePagedSearch()?.items.find((g) => g.id === gameId);
        if (game && newName === game.name) return;

        this.gameService.patchGame(gameId, { name: newName }).subscribe({
            next: (updatedGame) => {
                if (game) {
                    game.name = updatedGame.name;
                }
                this.snackBar.addSuccess($localize`Game renamed successfully.`);
            },
            error: (error) => {
                this.snackBar.addError(
                    $localize`Something went wrong while attempting to rename the game.`,
                );
                console.log(`Error: ${error}`);
            },
        });
    }

    cancelRename(): void {
        this.renamingGameId.set(null);
        this.renamingGameName.set('');
    }

    onRenameKeydown(event: KeyboardEvent, gameId: string): void {
        if (event.key === 'Enter') {
            event.preventDefault();
            this.confirmRename();
        } else if (event.key === 'Escape') {
            event.preventDefault();
            this.cancelRename();
        }
    }

    async logout(): Promise<void> {
        try {
            await this.authService.serverLogout();
            await this.router.navigate(['login']);
        } catch {
            this.snackBar.addError($localize`:@@signOutFailed:Could not sign out. Please try again.`);
        }
    }

    navigateToSettings(): void {
        this.router.navigate(['settings']);
    }

    get isAdmin(): boolean {
        return this.authService.getRole() === 'Admin';
    }

    navigateToAdmin(): void {
        if (this.isAdmin) {
            this.router.navigate(['admin']);
        }
    }

    onGamePlayed(gameId: string): void {
        this.refreshSparks();
        const items = this.gamePagedSearch()?.items;
        if (!items) return;

        const currentIndex = items.findIndex(
            (game) => game.id === gameId,
        );

        if (currentIndex > 0) {
            const [game] = items.splice(currentIndex, 1);
            items.unshift(game);
        }
    }
}
