import { Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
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
    ];
    readonly sources: Record<CatalogSource, string> = {
        skeeto: 'Skeeto Fantasy Name Generator',
        ipip: 'IPIP',
        srd: 'D&D SRD 5.2.1',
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
    readonly adding = signal(false);
    readonly batchJson = signal('');
    readonly readingBatchFile = signal(false);
    readonly batchFileError = signal('');
    readonly batchExample = '[{"type": "Occupation", "value": "Cartographer"}]';
    readonly batch = computed(() => this.parseBatch(this.batchJson()));
    readonly source = 'skeeto';
    style = 'soft';
    quantity: number | null = 20;
    candidates: (CatalogCandidate & { selected: boolean })[] = [];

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

    async loadBatchFile(input: HTMLInputElement): Promise<void> {
        const file = input.files?.[0];
        input.value = '';
        if (!file || this.pending() || this.readingBatchFile()) return;

        this.batchFileError.set('');
        if (!file.name.toLowerCase().endsWith('.json')) {
            this.batchFileError.set('Choose a .json file.');
            return;
        }

        this.readingBatchFile.set(true);
        try {
            const json = await file.text();
            if (!json.trim()) {
                this.batchFileError.set('The JSON file is empty.');
                return;
            }
            this.batchJson.set(json);
        } catch {
            this.batchFileError.set('The JSON file could not be read.');
        } finally {
            this.readingBatchFile.set(false);
        }
    }

    importBatch(): void {
        if (this.readingBatchFile()) return;
        const { items } = this.batch();
        if (!items) return;

        this.run(this.catalog.importItems(items), result => {
            this.adding.set(false);
            this.batchJson.set('');
            this.batchFileError.set('');
            this.status.set(`${result.inserted} added, ${result.skipped.length} skipped.`);
            this.load();
        }, 'The import could not be saved.');
    }

    private parseBatch(json: string): { items?: CatalogCandidate[]; error?: string } {
        if (!json.trim()) return {};

        let input: unknown;
        try {
            input = JSON.parse(json);
        } catch {
            return { error: 'Invalid JSON syntax. Check quotation marks, commas and brackets.' };
        }

        if (!Array.isArray(input) || input.length < 1 || input.length > 1000)
            return { error: 'Enter a JSON array with 1 to 1,000 entries.' };

        const items: CatalogCandidate[] = [];
        for (const [index, entry] of input.entries()) {
            const row = index + 1;
            if (entry === null || typeof entry !== 'object' || Array.isArray(entry) ||
                Object.keys(entry).length !== 2 || !Object.hasOwn(entry, 'type') || !Object.hasOwn(entry, 'value'))
                return { error: `Item ${row} must contain exactly "type" and "value".` };

            const { type, value } = entry as Record<string, unknown>;
            if (typeof type !== 'string' || !this.types.some(option => option.value === type))
                return { error: `Item ${row} has an unsupported type. Use a type from the list below.` };

            if (typeof value !== 'string')
                return { error: `Item ${row} requires text in "value".` };

            const text = value.trim();
            const min = type === 'CharacterName' ? 4 : 1;
            const max = type === 'CharacterName' ? 50 : 300;
            if (text.length < min || text.length > max || /[\u0000-\u001f\u007f-\u009f]/.test(text))
                return { error: `Item ${row} must contain ${min}–${max} characters without control characters.` };

            items.push({ type, value: text });
        }
        return { items };
    }

    preview(): void {
        const quantity = this.quantity;
        if (quantity === null || !Number.isInteger(quantity) || quantity < 1 || quantity > 100) {
            this.actionError.set('Enter a whole number from 1 to 100.');
            return;
        }
        this.candidates = [];
        this.run(this.catalog.preview(this.source, this.style, quantity),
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
            this.candidates = [];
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
