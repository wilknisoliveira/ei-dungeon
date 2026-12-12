import { Component, DestroyRef, OnInit, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCheckboxModule } from '@angular/material/checkbox';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatSelectModule } from '@angular/material/select';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { Observable, Subscription, finalize } from 'rxjs';
import {
    AdminCharacterCatalogService,
    CatalogCandidate,
    CatalogImportResult,
    CatalogItem,
    CatalogSource,
} from 'src/app/service/admin/admin-character-catalog.service';

@Component({
    selector: 'app-admin-character-catalog',
    imports: [FormsModule, MatButtonModule, MatCheckboxModule, MatFormFieldModule,
        MatInputModule, MatPaginatorModule, MatSelectModule, MatProgressBarModule],
    templateUrl: './admin-character-catalog.component.html',
    styleUrl: './admin-character-catalog.component.scss',
    host: { lang: 'en' },
})
export class AdminCharacterCatalogComponent implements OnInit {
    private readonly catalog = inject(AdminCharacterCatalogService);
    private readonly destroyRef = inject(DestroyRef);
    private listRequest?: Subscription;

    readonly types = [
        { value: 'CharacterName', label: 'Name' },
        { value: 'PersonalityTrait', label: 'Personality trait' },
        { value: 'Occupation', label: 'Occupation' },
        { value: 'Background', label: 'Background' },
        { value: 'Motivation', label: 'Motivation' },
        { value: 'Complication', label: 'Complication' },
        { value: 'CharacterRace', label: 'Race' },
        { value: 'CharacterClass', label: 'Class' },
        { value: 'GameSystem', label: 'Game system' },
    ];
    readonly sources: Record<CatalogSource, string> = {
        skeeto: 'Skeeto Fantasy Name Generator',
        ipip: 'IPIP',
        srd: 'D&D SRD 5.2.1',
    };
    readonly skipReasons: Record<string, string> = {
        blank: 'Blank value', invalid_type: 'Invalid type', invalid_length: 'Invalid length',
        invalid_source: 'Invalid source information', duplicate: 'Already in the catalog or batch',
    };
    readonly items = signal<CatalogItem[]>([]);
    readonly selected = signal<ReadonlySet<string>>(new Set());
    readonly total = signal(0);
    readonly loading = signal(false);
    readonly pending = signal(false);
    readonly listError = signal('');
    readonly actionError = signal('');
    readonly status = signal('');
    pageIndex = 0;
    pageSize = 25;
    type = '';
    search = '';
    private appliedSearch = '';
    deleteConfirmation = false;
    editing?: { id: string; value: string };
    adding = false;
    newType = 'Occupation';
    newValue = '';
    source: CatalogSource = 'skeeto';
    style = 'soft';
    quantity: number | null = 20;
    candidates: (CatalogCandidate & { selected: boolean })[] = [];
    importResult?: CatalogImportResult;

    ngOnInit(): void {
        this.load();
    }

    labelFor(type: string): string {
        return this.types.find(item => item.value === type)?.label ?? type;
    }

    load(): void {
        this.listRequest?.unsubscribe();
        this.loading.set(true);
        this.listError.set('');
        this.listRequest = this.catalog.list(this.type, this.appliedSearch, this.pageIndex + 1, this.pageSize)
            .pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
                next: result => {
                    this.total.set(result.total);
                    const lastPage = Math.max(0, Math.ceil(result.total / this.pageSize) - 1);
                    if (this.pageIndex > lastPage) {
                        this.pageIndex = lastPage;
                        this.load();
                        return;
                    }
                    this.items.set(result.items);
                    this.loading.set(false);
                },
                error: () => {
                    this.listError.set('The catalog could not be loaded.');
                    this.loading.set(false);
                },
            });
    }

    applyFilters(): void {
        this.appliedSearch = this.search.trim();
        this.pageIndex = 0;
        this.load();
    }

    changePage(event: PageEvent): void {
        this.pageIndex = event.pageIndex;
        this.pageSize = event.pageSize;
        this.load();
    }

    toggleSelection(id: string, checked: boolean): void {
        const selection = new Set(this.selected());
        if (checked) selection.add(id);
        else selection.delete(id);
        this.selected.set(selection);
    }

    clearSelection(): void {
        this.selected.set(new Set());
        this.deleteConfirmation = false;
    }

    confirmDelete(): void {
        const ids = [...this.selected()];
        if (!ids.length || !this.deleteConfirmation) return;
        this.run(this.catalog.deleteSelected(ids), result => {
            this.clearSelection();
            this.status.set(`${result.deleted} deleted.`);
            this.load();
        }, 'The selected entries could not be deleted.');
    }

    saveEdit(): void {
        const edit = this.editing;
        if (!edit?.value.trim()) return;
        this.run(this.catalog.update(edit.id, edit.value), () => {
            this.editing = undefined;
            this.status.set('Entry updated.');
            this.load();
        }, 'The edit could not be saved. Check for duplicate or invalid text.');
    }

    addEntry(): void {
        if (!this.newValue.trim()) return;
        this.run(this.catalog.importItems([{ type: this.newType, value: this.newValue }]), result => {
            if (!result.inserted) {
                this.actionError.set(this.skipReasons[result.skipped[0]?.reason] ?? 'Entry could not be added.');
                return;
            }
            this.adding = false;
            this.newValue = '';
            this.status.set('Entry added.');
            this.load();
        }, 'The entry could not be added.');
    }

    changeSource(): void {
        this.candidates = [];
        this.importResult = undefined;
    }

    preview(): void {
        const useStyle = this.source === 'skeeto';
        const quantity = this.quantity;
        if (useStyle && (quantity === null || !Number.isInteger(quantity) || quantity < 1 || quantity > 100)) {
            this.actionError.set('Enter a whole number from 1 to 100.');
            return;
        }
        this.changeSource();
        this.run(this.catalog.preview(this.source, useStyle ? this.style : undefined, useStyle ? quantity! : undefined),
            candidates => {
                this.candidates = candidates.map(candidate => ({ ...candidate, selected: true }));
                this.status.set(`${candidates.length} candidates found.`);
            }, 'The source could not be loaded.');
    }

    readonly isSelected = (candidate: { selected: boolean }): boolean => candidate.selected;

    importCandidates(): void {
        const items = this.candidates.filter(candidate => candidate.selected)
            .map(({ selected, ...candidate }) => candidate);
        if (!items.length) return;
        this.run(this.catalog.importItems(items), result => {
            this.importResult = result;
            this.status.set(`${result.inserted} added, ${result.skipped.length} skipped.`);
            this.load();
        }, 'The import could not be saved.');
    }

    private run<T>(request: Observable<T>, success: (result: T) => void, error: string): void {
        if (this.pending()) return;
        this.pending.set(true);
        this.actionError.set('');
        this.status.set('');
        request.pipe(
            takeUntilDestroyed(this.destroyRef),
            finalize(() => this.pending.set(false)),
        ).subscribe({ next: success, error: () => this.actionError.set(error) });
    }
}
